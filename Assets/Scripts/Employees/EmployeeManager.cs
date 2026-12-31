using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RigRepair
{
    /// <summary>İşe alım, maaş ve çalışanların otomatik işleri.</summary>
    public class EmployeeManager : GameSystem
    {
        public const int UnlockLevel = 4; public readonly List<EmployeeAI> Staff = new();
        public int MaxStaff => 2 + Game.State.expansions.Count / 2 + Game.State.shopLevel / 5;
        public bool Unlocked => Game.State.shopLevel >= UnlockLevel;
        public override void Init() { foreach (var e in Game.State.employees) SpawnAI(e); if (Game.State.candidates.Count == 0) RefreshCandidates(); }

        public void RefreshCandidates()
        {
            var c = Game.State.candidates; c.Clear(); foreach (EmployeeRole r in System.Enum.GetValues(typeof(EmployeeRole))) { int sk = Mathf.Clamp(Rng.Range(1, 3) + Game.State.shopLevel / 6, 1, 5); c.Add(new EmployeeData { uid = Game.State.NewId(), name = Names.Person(), role = r, skill = sk, salary = Salary(r, sk), look = Rng.Range(1, 9999) }); }
        }
        public static int Salary(EmployeeRole r, int skill) => (r switch { EmployeeRole.Cashier => 380, EmployeeRole.Stocker => 340, EmployeeRole.Sales => 420, EmployeeRole.Technician => 620, _ => 780 }) + skill * 90;
        public static string Duty(EmployeeRole r) => r switch { EmployeeRole.Cashier => Loc.T("Kasadaki satışları ve teslimatları kendi başına yapar."), EmployeeRole.Sales => Loc.T("Müşteri sorularını yanıtlar, satış ihtimalini artırır."), EmployeeRole.Technician => Loc.T("Bekleyen tamir işlerini sırayla tamamlar."), EmployeeRole.Stocker => Loc.T("Boşalan rafları depodan doldurur."), _ => Loc.T("Gün sonunda azalan ürünleri sipariş eder, ekibi hızlandırır.") };

        public string WhyNot(EmployeeData e) => !Unlocked ? Loc.F($"Mağaza seviyesi {UnlockLevel} gerekli") : Game.State.employees.Count >= MaxStaff ? Loc.T("Kadro dolu; mağazayı büyüt") : e.role == EmployeeRole.Manager && Game.State.shopLevel < 8 ? Loc.T("Mağaza seviyesi 8 gerekli") : e.role != EmployeeRole.Technician && e.role != EmployeeRole.Stocker && Game.State.employees.Any(x => x.role == e.role) ? Loc.T("Bu görevde biri var") : null;
        public bool Hire(EmployeeData e) { if (WhyNot(e) != null) return false; Game.State.candidates.Remove(e); Game.State.employees.Add(e); SpawnAI(e); GameEvents.Notify(Loc.F($"{e.name} ekibe katıldı ({CategoryInfo.RoleName(e.role)})."), ToastKind.Good); GameEvents.RaiseProgress(); return true; }
        public void Fire(EmployeeData e) { Game.State.employees.Remove(e); var a = Staff.Find(s => s.Data == e); if (a) { Staff.Remove(a); a.Release(); Destroy(a.gameObject); } GameEvents.RaiseProgress(); }
        void SpawnAI(EmployeeData e) { var g = new GameObject("Calisan_" + e.name); g.transform.SetParent(transform); g.transform.position = Game.Store.DoorPoint + Vector3.forward; var a = g.AddComponent<EmployeeAI>(); a.Setup(e); Staff.Add(a); }

        public float Boost => Game.State.employees.Any(e => e.role == EmployeeRole.Manager) ? 1.2f + Game.State.employees.First(e => e.role == EmployeeRole.Manager).skill * .04f : 1;
        public bool Sales(out int skill) { var e = Game.State.employees.Find(x => x.role == EmployeeRole.Sales); skill = e?.skill ?? 0; return e != null; }

        public void EndOfDay()
        {
            foreach (var e in Game.State.employees) { e.xp += 10; if (e.skill < 5 && e.xp >= e.skill * 60) { e.xp = 0; e.skill++; e.salary = Salary(e.role, e.skill); GameEvents.Notify(Loc.F($"{e.name} gelişti: beceri {e.skill}. Yeni maaş {Fmt.Money(e.salary)}/gün."), ToastKind.Good); } }
            if (Game.State.employees.Any(e => e.role == EmployeeRole.Manager) && Game.State.autoRestock) AutoRestock();
        }

        /// <summary>Müdür, rafta olup depoda azalan ürünleri kasanın en çok üçte biriyle yeniler.</summary>
        public void AutoRestock()
        {
            int budget = Game.State.money / 3, room = Game.Inventory.DepotCapacity - Game.Inventory.DepotUsed - Game.Inventory.Incoming; var sup = Game.Inventory.Suppliers.OrderBy(s => s.priceMultiplier).ToList(); var ids = Game.State.furniture.SelectMany(f => f.slots).Where(s => !string.IsNullOrEmpty(s.id)).Select(s => s.id).Distinct();
            foreach (var group in ids.Select(i => Game.Db.Product(i)).Where(p => p && Game.Inventory.Depot(p.id) + Game.Inventory.OnOrder(p.id) < 2).GroupBy(p => sup.FirstOrDefault(s => s.tier >= p.supplierTier)))
            {
                if (!group.Key) continue; var lines = new List<DeliveryLine>(); budget -= group.Key.shippingFee; foreach (var p in group.OrderByDescending(Game.Products.Demand)) { int n = p.buyPrice > 15000 ? 1 : 3, c = Game.Inventory.UnitCost(p, group.Key) * n, v = CategoryInfo.Volume(p.category) * n; if (c > budget || v > room) continue; budget -= c; room -= v; lines.Add(new DeliveryLine { id = p.id, count = n }); } if (lines.Count > 0) Game.Inventory.Order(group.Key, lines);
            }
        }
        public void NewDay() { if (Game.State.day % 3 == 0) RefreshCandidates(); }
    }
}
