using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace RigRepair
{
    /// <summary>Mağazada görünen çalışan; rolüne göre işini yapar.</summary>
    public class EmployeeAI : MonoBehaviour
    {
        public EmployeeData Data { get; private set; }
        public string Status { get; private set; } = Loc.T("Hazır");
        NavMeshAgent agent; CharacterRig rig; float timer; Vector3 look; FurnitureInstance target; bool carrying; JobData job; CustomerAI client;
        bool Arrived => !agent.pathPending && agent.remainingDistance < .3f;

        public void Setup(EmployeeData d)
        {
            Data = d; gameObject.layer = Layers.Character; agent = gameObject.AddComponent<NavMeshAgent>(); agent.radius = .22f; agent.height = 1.5f; agent.speed = 1.8f; agent.acceleration = 8; agent.updateRotation = false; agent.avoidancePriority = 20 + d.uid % 10; rig = CharacterRig.Create(CharacterLook.Staff(d.look, d.role), Game.Art, transform);
        }
        public void Release() { if (job != null) job.assignedTo = 0; if (client) client.Serving = false; }
        void Go(Vector3 p) { if (NavMesh.SamplePosition(p, out var h, 1.2f, NavMesh.AllAreas) && agent.isOnNavMesh) agent.SetDestination(h.position); }

        void Update()
        {
            bool paused = Game.Day.Paused; agent.isStopped = paused; if (paused) { agent.velocity = Vector3.zero; rig.speed = 0; return; }
            rig.speed = agent.velocity.magnitude; var d = agent.velocity; d.y = 0; if (d.sqrMagnitude < .05f) { d = look - transform.position; d.y = 0; } if (d.sqrMagnitude > .02f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(-d), 1 - Mathf.Exp(-9 * Time.deltaTime));
            float dt = Time.deltaTime * Game.Employees.Boost; switch (Data.role) { case EmployeeRole.Cashier: Cashier(dt); break; case EmployeeRole.Stocker: Stocker(dt); break; case EmployeeRole.Technician: Technician(dt); break; default: Wander(dt); break; }
        }

        void Cashier(float dt)
        {
            var c = Game.Store.First(FurnitureKind.Counter); if (!c) return; look = c.CustomerPoint; if ((transform.position - c.FrontPoint).sqrMagnitude > .3f && Arrived) Go(c.FrontPoint + c.transform.right * .5f);
            if (client) { rig.pose = CharacterRig.Pose.Work; if ((timer -= dt) > 0) return; if (client.Intent == CustomerIntent.Pickup) Game.Customers.CompletePickup(client); else Game.Customers.CompleteSale(client, 0); client = null; rig.pose = CharacterRig.Pose.Normal; Status = Loc.T("Kasada"); return; }
            rig.pose = CharacterRig.Pose.Normal; var w = Game.Customers.WaitingAtCounter; if (w && w.Intent is CustomerIntent.Shop or CustomerIntent.Pickup && Arrived) { client = w; w.Serving = true; timer = 6.5f - Data.skill * .8f; Status = Loc.T("Satış yapıyor"); }
        }

        void Stocker(float dt)
        {
            if ((timer -= dt) > 0) return;
            if (!target)
            {
                target = Game.Store.Shelves.FirstOrDefault(f => f.Data.slots.Any(s => s.count == 0 ? Game.State.stock.Any(x => x.depot > 0 && Game.Db.Product(x.id) is { } p && f.Def.Accepts(p.category) && Game.Inventory.OnShelves(x.id) == 0) || !string.IsNullOrEmpty(s.id) && Game.Inventory.Depot(s.id) > 0 : s.count < 2 && Game.Inventory.Depot(s.id) > 0));
                if (!target) { Status = Loc.T("Raflar dolu"); timer = 2; return; } var depot = Game.Store.First(FurnitureKind.DepotRack); if (depot) Go(depot.FrontPoint); Status = Loc.T("Depodan alıyor"); timer = .3f; return;
            }
            if (!Arrived) { timer = .2f; return; } if (!carrying) { carrying = true; rig.SetCarry(WorldModels.CardboardBox(Data.uid).Create(Game.Art, null, Layers.Character)); Go(target.FrontPoint); look = target.transform.position; Status = Loc.T("Raf dolduruyor"); timer = .6f; return; }
            Game.Inventory.AutoFill(target, 4 + Data.skill * 2); rig.SetCarry(null); rig.Play(CharacterRig.Pose.Interact, .8f); carrying = false; target = null; timer = 4.5f - Data.skill * .6f;
        }

        void Technician(float dt)
        {
            var b = Game.Store.First(FurnitureKind.RepairBench); if (!b) return; look = b.transform.position; if (job != null && (!Game.State.jobs.Contains(job) || !job.Open || job.assignedTo != Data.uid)) job = null;
            if (job == null)
            {
                rig.pose = CharacterRig.Pose.Normal; Status = Loc.T("İş bekliyor"); job = Game.State.jobs.Find(j => j.type == JobType.Repair && j.assignedTo == Data.uid && j.Open) ?? Game.State.jobs.Find(j => j.type == JobType.Repair && j.status == JobStatus.Waiting && j.assignedTo == 0); if (job != null) { job.assignedTo = Data.uid; GameEvents.RaiseJobs(); } return;
            }
            Go(b.FrontPoint + b.transform.right * .45f); if ((transform.position - b.FrontPoint).sqrMagnitude > 1) return; rig.pose = CharacterRig.Pose.Work; Status = $"{job.Title} ({Fmt.Pct(job.autoProgress)})"; job.autoProgress += dt / (95 - Data.skill * 11); if (job.autoProgress < 1) return; Game.Repairs.AutoComplete(job, Data.skill); job = null;
        }

        void Wander(float dt)
        {
            if ((timer -= dt) > 0 || !Arrived) return; timer = Rng.Range(3f, 7f); var c = Game.Customers.Active.Where(a => a.Mode is CustomerAI.State.Inspecting or CustomerAI.State.Asking).OrderBy(a => (a.transform.position - transform.position).sqrMagnitude).FirstOrDefault(); Status = c ? Loc.T("Müşteriyle ilgileniyor") : Loc.T("Reyonda");
            if (c) { look = c.transform.position; Go(c.transform.position + (transform.position - c.transform.position).normalized * .9f); } else if (Rng.Pick(Game.Store.Shelves.ToList()) is { } s) { look = s.transform.position; Go(s.FrontPoint + s.transform.right * Rng.Range(-.8f, .8f)); }
        }
    }
}
