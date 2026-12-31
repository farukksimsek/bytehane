using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace RigRepair
{
    public class BasketItem { public ProductDef product; public int price; }

    /// <summary>Tek bir müşterinin davranışı: gir, raflara bak, seç, sıraya geç, ayrıl.</summary>
    public class CustomerAI : MonoBehaviour
    {
        public enum State { Entering, ToShelf, Inspecting, Asking, ToQueue, InQueue, Leaving }
        public State Mode { get; private set; }
        public CustomerTypeDef Type { get; private set; }
        public CustomerIntent Intent { get; private set; }
        public string DisplayName { get; private set; }
        public int Budget { get; private set; }
        public int Look { get; private set; }
        public float Satisfaction { get; set; } = .72f;
        public JobData Job { get; private set; }
        public readonly List<BasketItem> Basket = new();
        public string Bubble { get; private set; }
        public string Question { get; private set; }
        public ProductDef AskedProduct { get; private set; }
        public bool Serving { get; set; }
        public bool Arrived => !agent.pathPending && agent.remainingDistance < .25f && agent.velocity.sqrMagnitude < .05f;
        public float Patience01 => Mathf.Clamp01(patience / maxPatience);

        NavMeshAgent agent; CharacterRig rig; Interactable ask; float timer, bubbleTimer, patience, maxPatience, bonus, stuck, closing, leaving; const float ClosingWait = 60, LeaveLimit = 40; int visits, emptyVisits; FurnitureInstance shelf; int slot; Vector3 lookAt; readonly HashSet<string> rejected = new();

        public void Setup(CustomerTypeDef type, CustomerIntent intent, JobData job, string name, int look)
        {
            Type = type; Intent = intent; Job = job; DisplayName = name; Look = look; Budget = Rng.Range(type.minBudget, type.maxBudget); gameObject.layer = Layers.Character;
            agent = gameObject.AddComponent<NavMeshAgent>(); agent.radius = .24f; agent.height = 1.5f; agent.speed = Rng.Range(1.35f, 1.75f); agent.acceleration = 7; agent.angularSpeed = 0; agent.updateRotation = false; agent.stoppingDistance = .08f; agent.avoidancePriority = Rng.Range(30, 70); agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            var col = gameObject.AddComponent<CapsuleCollider>(); col.radius = .26f; col.height = 1.6f; col.center = Vector3.up * .8f; col.isTrigger = true; rig = CharacterRig.Create(CharacterLook.FromSeed(look, type.outfitColors), Game.Art, transform);
            maxPatience = patience = type.patienceSeconds * (1 + Game.Progress.Skill(SkillId.Service) * .12f); visits = Rng.Range(2, 5);
            ask = gameObject.AddComponent<Interactable>(); ask.labelHeight = 1.95f; ask.radius = 1.6f; ask.priority = 3; ask.Prompt = () => Loc.F($"{DisplayName}: soru soruyor"); ask.Available = () => Mode == State.Asking && !Serving; ask.OnInteract = () => Game.UI.OpenQuestion(this);
            Mode = State.Entering; Go(Game.Store.DoorPoint + new Vector3(Rng.Range(-.4f, .4f), 0, .7f));
        }

        public void Say(string text, float seconds = 3.5f) { Bubble = text; bubbleTimer = seconds; }
        void Go(Vector3 p) { stuck = 0; if (NavMesh.SamplePosition(p, out var h, 1.2f, NavMesh.AllAreas)) p = h.position; if (agent.isOnNavMesh) agent.SetDestination(p); }

        void Update()
        {
            float dt = Time.deltaTime; bool paused = Game.Day.Paused; agent.isStopped = paused; if (paused) { agent.velocity = Vector3.zero; rig.speed = 0; return; }
            if (bubbleTimer > 0 && (bubbleTimer -= dt) <= 0) Bubble = null; rig.speed = agent.velocity.magnitude; Turn(dt);
            if (!Arrived) { stuck = agent.velocity.sqrMagnitude < .01f ? stuck + dt : 0; if (stuck > 5) { stuck = 0; if (Mode == State.Leaving) { Game.Customers.Remove(this); return; } agent.ResetPath(); if (Mode is State.ToShelf or State.Entering) NextStep(); else if (Mode is State.ToQueue or State.InQueue) Go(Game.Customers.QueuePoint(Game.Customers.QueueIndex(this))); } }
            // Kapanıştan sonra kimse içeride takılı kalmaz; gün her zaman bitirilebilir.
            if (Mode == State.Leaving) { if ((leaving += dt) > LeaveLimit) { Game.Customers.Remove(this); return; } }
            else if (Game.State.closedToday && !Serving && (closing += dt) > ClosingWait) { ReturnBasket(); Leave(Loc.T("Kapanıyorsunuz, yarın uğrarım."), false); return; }
            switch (Mode)
            {
                case State.Entering: if (Arrived) { if (Rng.Chance(.4f) || Intent != CustomerIntent.Shop) Say(Loc.T(Rng.Pick(Type.greetings))); NextStep(); } break;
                case State.ToShelf: if (Arrived) { Mode = State.Inspecting; timer = Rng.Range(1.8f, 3.6f); rig.pose = CharacterRig.Pose.Browse; lookAt = shelf ? shelf.transform.position : transform.position; } break;
                case State.Inspecting: if ((timer -= dt) <= 0) Decide(); break;
                case State.Asking: if (Serving) break; if ((timer -= dt) <= 0) { Say(Loc.T("Neyse, ben biraz daha bakayım.")); Satisfaction -= .05f; Finish(false); } else if (Game.Employees.Sales(out int sk) && timer < 14 - sk) { Answered(.12f + sk * .02f); Say(Loc.T("Danışman yardımcı oldu, teşekkürler!")); } break;
                case State.ToQueue: case State.InQueue: Queue(dt); break;
                case State.Leaving: if (Arrived) Game.Customers.Remove(this); break;
            }
        }

        void Turn(float dt)
        {
            Vector3 d = agent.velocity; d.y = 0; if (d.sqrMagnitude < .06f) { if (Mode is State.Inspecting or State.Asking or State.InQueue) d = lookAt - transform.position; d.y = 0; } if (d.sqrMagnitude > .02f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(-d), 1 - Mathf.Exp(-9 * dt));
        }

        void NextStep()
        {
            rig.pose = CharacterRig.Pose.Normal; if (Intent != CustomerIntent.Shop) { JoinQueue(); return; }
            int spent = Basket.Sum(b => b.price); if (Game.State.closedToday || visits-- <= 0 || Basket.Count >= 3 || spent > Budget * .75f) { if (Basket.Count > 0) JoinQueue(); else Leave(emptyVisits > 1 ? Loc.T("Aradığımı bulamadım.") : Loc.T("Şimdilik bakınıyordum, kolay gelsin!"), emptyVisits > 1); return; }
            var options = new List<(FurnitureInstance f, int slot, ProductDef p, float w)>();
            foreach (var f in Game.Store.Shelves) for (int i = 0; i < f.Data.slots.Count; i++) { var s = f.Data.slots[i]; if (s.count <= 0 || rejected.Contains(s.id)) continue; var p = Game.Db.Product(s.id); if (!p || Basket.Any(b => b.product == p)) continue; float w = Interest(p.category) * Game.Products.Demand(p); if (Game.Products.Price(p) > Budget - spent) w *= .06f; options.Add((f, i, p, w)); }
            if (options.Count == 0) { emptyVisits++; var any = Rng.Pick(Game.Store.Shelves.ToList()); if (!any || visits < 1) { if (Basket.Count > 0) JoinQueue(); else Leave(Loc.T("Raflar boşmuş, sonra uğrarım."), true); return; } shelf = any; slot = 0; Mode = State.ToShelf; Go(any.SlotPoint(Rng.Range(0, Mathf.Max(1, any.Data.slots.Count)))); return; }
            var pick = Rng.Weighted(options, o => o.w); if (!pick.f) pick = Rng.Pick(options); shelf = pick.f; slot = pick.slot; Mode = State.ToShelf; Go(shelf.SlotPoint(slot));
        }
        float Interest(Category c) { foreach (var i in Type.interests) if (i.category == c) return i.weight; return .08f; }

        void Decide()
        {
            if (!shelf || slot >= shelf.Data.slots.Count || shelf.Data.slots[slot].count <= 0) { emptyVisits++; NextStep(); return; }
            AskedProduct = Game.Db.Product(shelf.Data.slots[slot].id); if (!AskedProduct) { NextStep(); return; }
            if (bonus == 0 && Rng.Chance(.2f)) { Question = Loc.T(Rng.Pick(Type.shelfQuestions)); Mode = State.Asking; timer = 22; Say(Question, 22); GameEvents.Play("soru"); return; } Finish(true);
        }

        /// <summary>Danışmanın cevabı satın alma ihtimalini değiştirir.</summary>
        public void Answered(float b) { bonus = b == 0 ? .001f : b; Bubble = null; Satisfaction = Mathf.Clamp01(Satisfaction + b * .6f); Mode = State.Inspecting; Finish(true); }

        void Finish(bool consider)
        {
            rig.pose = CharacterRig.Pose.Normal; var p = AskedProduct; int spent = Basket.Sum(b => b.price), price = p ? Game.Products.Price(p) : 0;
            if (consider && p && shelf && price <= Budget - spent && Rng.Chance(Game.Products.BuyChance(p, Type, bonus)) && Game.Inventory.TakeFromShelf(shelf, slot, p.id))
            { Basket.Add(new BasketItem { product = p, price = price }); rig.Play(CharacterRig.Pose.Interact, .6f); Satisfaction = Mathf.Clamp01(Satisfaction + (p.quality - 2.5f) * .02f); if (Basket.Count == 1) rig.SetCarry(WorldModels.CardboardBox(Look).Create(Game.Art, null, Layers.Character)); if (Rng.Chance(.3f)) Say(Loc.T("Bunu alıyorum.")); }
            else if (p) { rejected.Add(p.id); float ratio = price / (float)Mathf.Max(1, p.marketPrice); if (ratio > 1.18f) { Say(Rng.Pick(new[] { Loc.T("Biraz pahalı geldi."), Loc.T("Bu fiyata almam."), Loc.T("Başka yerde daha ucuzdu.") })); Satisfaction -= .08f; if (ratio > 1.4f) Game.Progress.AddReputation(-.12f); } }
            bonus = 0; Mode = State.ToShelf; NextStep();
        }

        void JoinQueue() { rig.pose = CharacterRig.Pose.Normal; Mode = State.ToQueue; Game.Customers.Enqueue(this); Go(Game.Customers.QueuePoint(Game.Customers.QueueIndex(this))); }
        int lastIndex = -1;
        void Queue(float dt)
        {
            int i = Game.Customers.QueueIndex(this); if (i != lastIndex) { lastIndex = i; Go(Game.Customers.QueuePoint(i)); Mode = State.ToQueue; } if (Mode == State.ToQueue && Arrived) { Mode = State.InQueue; if (i == 0 && Intent != CustomerIntent.Shop && Intent != CustomerIntent.Pickup) Say(Intent switch { CustomerIntent.RepairDrop => Job.Request, _ => Loc.T("Merhaba, bir sipariş vermek istiyorum.") }, 6); }
            var c = Game.Store.First(FurnitureKind.Counter); if (c) lookAt = c.transform.position; if (Serving || Mode != State.InQueue) return; patience -= dt * (i == 0 ? 1 : .6f);
            if (patience <= 0) { if (Intent == CustomerIntent.Pickup) { patience = 20; Satisfaction -= .1f; return; } ReturnBasket(); Game.Progress.AddReputation(-.5f); Leave(Loc.T("Çok bekledim, gidiyorum."), true); }
        }

        void ReturnBasket() { foreach (var b in Basket) Game.Inventory.ReturnToDepot(b.product.id); Basket.Clear(); }
        public void Leave(string say, bool lost)
        {
            Game.Customers.Dequeue(this); Serving = false; rig.pose = CharacterRig.Pose.Normal; if (Basket.Count == 0) rig.SetCarry(null); if (say != null) Say(say); if (lost) { Game.State.today.lostCustomers++; Game.Progress.AddReputation(-.1f); Game.Jobs.Rate(.35f); }
            Mode = State.Leaving; Go(Game.Customers.ExitPoint);
        }
        public void Happy() => rig.Play(CharacterRig.Pose.Wave, 1.2f);
    }
}
