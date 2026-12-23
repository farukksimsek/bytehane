using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Bytehane
{
    /// <summary>Müşteri akışı, kasa sırası ve satışın tamamlanması.</summary>
    public class CustomerManager : GameSystem
    {
        public readonly List<CustomerAI> Active = new(); readonly List<CustomerAI> queue = new(); float timer = 3; Vector3 queueDir = Vector3.right; Vector3 exit;
        public Vector3 ExitPoint => exit;
        public override void Init() { GameEvents.LayoutChanged += PlanQueue; exit = new Vector3(-6, 0, -1.6f); PlanQueue(); }
        void OnDestroy() => GameEvents.LayoutChanged -= PlanQueue;

        public int MaxCustomers => Mathf.Min(16, Game.Cfg.baseMaxCustomers + Game.State.shopLevel / 2 + Game.State.expansions.Count);
        public float SpawnInterval
        {
            get { var s = Game.State; float t = 1 + s.reputation * .008f + s.shopLevel * .04f + Game.Store.OwnedAreas.Sum(a => a.customerBonus) + Game.Progress.Skill(SkillId.Marketing) * .04f; t *= Game.Events.CustomerMultiplier * Game.Products.CampaignTraffic; if (Game.Db.products.Any(p => p.genre != Genre.None && Game.Products.IsNew(p) && Game.Inventory.OnShelves(p.id) > 0)) t *= 1.12f; return Game.Cfg.baseSpawnInterval / t; }
        }

        void Update()
        {
            if (Game.State == null || Game.Day.Paused || !Game.State.open) return; if ((timer -= Time.deltaTime) > 0 || Active.Count >= MaxCustomers) return;
            if (Game.State.minute > Game.State.closeHour * 60 - 25) return; timer = SpawnInterval * Rng.Range(.65f, 1.35f); SpawnRandom();
        }

        public CustomerAI SpawnRandom()
        {
            var ready = Game.State.jobs.FirstOrDefault(j => j.status == JobStatus.Ready && !Active.Any(a => a.Job == j)); if (ready != null && Rng.Chance(.55f)) return Spawn(Game.Db.Customer(ready.customerType) ?? Game.Db.customers[0], CustomerIntent.Pickup, ready);
            // İlk gün oyuncu her iş türünü tanısın
            if (Game.State.day == 1 && Game.State.today.customers == 2) return Spawn(Game.Db.customers[0], CustomerIntent.RepairDrop); if (Game.State.day == 1 && Game.State.today.customers == 5) return Spawn(Game.Db.customers[0], CustomerIntent.BuildOrder);
            var t = Rng.Weighted(Game.Db.customers.Where(c => c.unlockLevel <= Game.State.shopLevel).ToList(), c => c.spawnWeight); float r = Rng.Value; bool room = !Game.Jobs.Full && Active.Count(a => a.Intent is not (CustomerIntent.Shop or CustomerIntent.Pickup)) < 2;
            bool setup = Game.Store.First(FurnitureKind.SetupBench) && Game.State.shopLevel >= 3; var intent = !room ? CustomerIntent.Shop : r < t.repairChance ? CustomerIntent.RepairDrop : r < t.repairChance + t.buildChance ? CustomerIntent.BuildOrder : setup && r < t.repairChance + t.buildChance + t.setupChance ? CustomerIntent.SetupOrder : CustomerIntent.Shop; return Spawn(t, intent);
        }

        public CustomerAI Spawn(CustomerTypeDef t, CustomerIntent intent, JobData job = null)
        {
            bool left = Rng.Chance(.5f); var p = new Vector3(left ? -7 : 17, 0, -1.6f + Rng.Range(-.5f, .5f)); if (!NavMesh.SamplePosition(p, out var h, 2, NavMesh.AllAreas)) return null; int look = job != null ? job.look : Rng.Range(1, 100000); string name = job != null ? job.customer : Names.Person();
            if (intent == CustomerIntent.RepairDrop) job = Game.Jobs.CreateRepair(t, name, look); else if (intent == CustomerIntent.BuildOrder) job = Game.Jobs.CreateBuild(t, name, look); else if (intent == CustomerIntent.SetupOrder) job = Game.Jobs.CreateSetup(t, name, look);
            var g = new GameObject("Musteri_" + name); g.transform.SetParent(transform); g.transform.position = h.position; var c = g.AddComponent<CustomerAI>(); c.Setup(t, intent, job, name, look); Active.Add(c); Game.State.today.customers++; exit = new Vector3(left ? 17 : -7, 0, -1.6f); return c;
        }
        public void Remove(CustomerAI c) { queue.Remove(c); Active.Remove(c); if (c) Destroy(c.gameObject); }
        public void ClearAll() { foreach (var c in Active.ToList()) { foreach (var b in c.Basket) Game.Inventory.ReturnToDepot(b.product.id); c.Basket.Clear(); Remove(c); } }

        // ---------------- Sıra ----------------
        void PlanQueue()
        {
            var c = Game.Store ? Game.Store.First(FurnitureKind.Counter) : null; if (!c) return; float best = -1; foreach (var d in new[] { c.transform.right, -c.transform.right, -c.transform.forward }) { var o = c.CustomerPoint; if (!NavMesh.SamplePosition(o, out var h, .6f, NavMesh.AllAreas)) continue; NavMesh.Raycast(h.position, h.position + d * 6, out var hit, NavMesh.AllAreas); if (hit.distance > best + .3f) { best = hit.distance; queueDir = d; } }
        }
        public Vector3 QueuePoint(int i) { var c = Game.Store.First(FurnitureKind.Counter); return c.CustomerPoint + queueDir * (Mathf.Max(0, i) * .78f); }
        public int QueueIndex(CustomerAI c) => queue.IndexOf(c);
        public void Enqueue(CustomerAI c) { if (!queue.Contains(c)) queue.Add(c); }
        public void Dequeue(CustomerAI c) => queue.Remove(c);
        public CustomerAI WaitingAtCounter => queue.Count > 0 && queue[0].Mode == CustomerAI.State.InQueue && !queue[0].Serving ? queue[0] : null;

        public void ServeNext()
        {
            var c = WaitingAtCounter; if (!c) return; c.Serving = true;
            switch (c.Intent) { case CustomerIntent.Shop: Game.UI.OpenCheckout(c); break; case CustomerIntent.Pickup: Game.UI.OpenPickup(c); break; default: Game.UI.OpenOffer(c); break; }
        }

        // ---------------- Satış ----------------
        public int CompleteSale(CustomerAI c, int discountPercent, ProductDef upsell = null)
        {
            if (upsell && Game.Inventory.Depot(upsell.id) > 0) { Game.State.Stock(upsell.id).depot--; c.Basket.Add(new BasketItem { product = upsell, price = Game.Products.Price(upsell) }); }
            int gross = c.Basket.Sum(b => b.price), total = Mathf.RoundToInt(gross * (100 - discountPercent) / 100f); var t = Game.State.today; foreach (var b in c.Basket) { t.costOfGoods += b.product.buyPrice; t.itemsSold++; Game.State.totalSold++; Game.Progress.Track(GoalKind.SellItems, 1); Game.Progress.Track(GoalKind.SellCategory, 1, b.product.category); }
            Game.Economy.Earn(total, LedgerType.Sales); float sat = Mathf.Clamp01(c.Satisfaction + discountPercent * .012f + c.Patience01 * .12f + Game.Progress.Skill(SkillId.Service) * .02f + Game.Store.Prestige * .0008f); Game.Jobs.Rate(sat); Game.Progress.AddReputation((sat - .6f) * 1.1f); Game.Progress.AddXp(3 + Mathf.Sqrt(total) * .12f, 2 + Mathf.Sqrt(total) * .08f); Game.Progress.UseSkill(SkillId.Sales, 2.5f);
            if (Rng.Chance(.14f)) Game.Jobs.AddReview(c.DisplayName, sat > .85f ? 5 : sat > .7f ? 4 : 3, sat > .85f ? "İlgili çalışanlar, geniş ürün yelpazesi." : sat > .7f ? "Aradığımı buldum, teşekkürler." : "Fena değil, fiyatlar biraz daha iyi olabilir.");
            GameEvents.Play("kasa"); GameEvents.Play("para"); GameEvents.RaiseStock(); c.Happy(); c.Leave(sat > .8f ? "Teşekkürler, yine geleceğim!" : "Teşekkürler, iyi günler.", false); return total;
        }

        public int CompletePickup(CustomerAI c) { int pay = Game.Jobs.Deliver(c.Job); c.Happy(); c.Leave(JobManager.Stars(c.Job.score) >= 4 ? "Harika olmuş, çok teşekkürler!" : "Peki, teşekkürler.", false); return pay; }
        public void AcceptOffer(CustomerAI c) { Game.Jobs.Accept(c.Job); Game.Progress.UseSkill(SkillId.Service, 5); c.Leave(c.Intent == CustomerIntent.RepairDrop ? "Size emanet, haber beklerim." : "Harika, heyecanla bekliyorum!", false); }
        public void DeclineOffer(CustomerAI c) { Game.Progress.AddReputation(-.15f); c.Leave("Peki, başka bir yere sorarım.", false); }
    }
}
