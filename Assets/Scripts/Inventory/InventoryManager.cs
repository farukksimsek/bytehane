using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RigRepair
{
    /// <summary>Depo, raflar, tedarikçi siparişleri ve işler için parça çıkışı.</summary>
    public class InventoryManager : GameSystem
    {
        public override void Init() => GameEvents.StockChanged += RefreshRacks;
        void OnDestroy() => GameEvents.StockChanged -= RefreshRacks;
        void RefreshRacks() { foreach (var f in Game.Store.Items) if (f.Def.kind == FurnitureKind.DepotRack) f.RefreshShelf(); }

        public int DepotUsed => Game.State.stock.Sum(s => s.depot * Vol(s.id));
        public int Incoming => Game.State.deliveries.Sum(d => d.lines.Sum(l => l.count * Vol(l.id)));
        public int DepotCapacity => Mathf.RoundToInt((Game.Cfg.baseDepotCapacity + Game.Store.OwnedAreas.Sum(a => a.depotCapacity) + Game.Store.Items.Sum(i => i.Def.depotCapacity)) * (1 + Game.Progress.Skill(SkillId.Stock) * .06f));
        static int Vol(string id) { var p = Game.Db.Product(id); return p ? CategoryInfo.Volume(p.category) : 1; }

        public int Depot(string id) => Game.State.stock.Find(s => s.id == id)?.depot ?? 0;
        public int OnShelves(string id) => Game.State.furniture.Sum(f => f.slots.Where(s => s.id == id).Sum(s => s.count));
        public int OnOrder(string id) => Game.State.deliveries.Sum(d => d.lines.Where(l => l.id == id).Sum(l => l.count));

        // ---------------- Tedarik ----------------
        public IEnumerable<SupplierDef> Suppliers => Game.Db.suppliers.Where(s => s.shopLevel <= Game.State.shopLevel);
        public int UnitCost(ProductDef p, SupplierDef s) => Mathf.RoundToInt(p.buyPrice * s.priceMultiplier * (1 - Game.Progress.Skill(SkillId.Stock) * .012f));
        public int OrderCost(SupplierDef s, List<DeliveryLine> lines) => lines.Sum(l => UnitCost(Game.Db.Product(l.id), s) * l.count) + s.shippingFee;

        public bool Order(SupplierDef s, List<DeliveryLine> lines)
        {
            lines = lines.Where(l => l.count > 0).ToList(); if (lines.Count == 0) return false;
            if (lines.Any(l => Game.Db.Product(l.id).supplierTier > s.tier)) { GameEvents.Notify(Loc.T("Bu tedarikçi seçilen ürünlerden birini getirmiyor."), ToastKind.Bad); return false; }
            int vol = lines.Sum(l => l.count * Vol(l.id)); if (DepotUsed + Incoming + vol > DepotCapacity) { GameEvents.Notify(Loc.F($"Depoda yer yok: {vol} birim gerekiyor, {Mathf.Max(0, DepotCapacity - DepotUsed - Incoming)} boş."), ToastKind.Bad); GameEvents.Play("hata"); return false; }
            int cost = OrderCost(s, lines); if (!Game.Economy.Spend(cost, LedgerType.Stock)) return false;
            var d = new Delivery { supplier = s.id, cost = cost, lines = lines.Select(l => new DeliveryLine { id = l.id, count = l.count }).ToList() };
            float at = Mathf.Max(Game.State.minute, Game.State.openHour * 60) + s.deliveryMinutes; bool today = s.deliveryMinutes > 0 && at < Game.State.closeHour * 60 && !Game.State.closedToday;
            d.day = today ? Game.State.day : Game.State.day + 1; d.minute = today ? at : 0; Game.State.deliveries.Add(d); Game.Progress.UseSkill(SkillId.Stock, 6);
            GameEvents.Notify(today ? Loc.F($"Sipariş verildi, {Fmt.Clock(at)} civarı gelecek.") : Loc.T("Sipariş verildi, yarın sabah depoda."), ToastKind.Good); GameEvents.RaiseStock(); return true;
        }

        void Update() { if (Game.State != null && Game.State.deliveries.Count > 0) ReceiveDeliveries(); }

        public void ReceiveDeliveries()
        {
            var s = Game.State; bool any = false;
            for (int i = s.deliveries.Count - 1; i >= 0; i--)
            {
                var d = s.deliveries[i]; if (d.day > s.day || d.day == s.day && d.minute > s.minute) continue; s.deliveries.RemoveAt(i); any = true; var sup = Game.Db.Supplier(d.supplier); int n = 0, bad = 0, refund = 0;
                foreach (var l in d.lines) for (int k = 0; k < l.count; k++) if (sup && Rng.Chance(sup.defectRate)) { bad++; refund += UnitCost(Game.Db.Product(l.id), sup); } else { s.Stock(l.id).depot++; n++; }
                if (refund > 0) { s.money += refund; s.today.ledger[(int)LedgerType.Stock] -= refund; GameEvents.RaiseMoney(); }
                GameEvents.Notify(Loc.F($"Teslimat geldi: {n} ürün depoda.") + (bad > 0 ? Loc.F($" {bad} hasarlı ürün iade edildi (+{Fmt.Money(refund)}).") : ""), ToastKind.Good); GameEvents.Play("koli");
            }
            if (any) GameEvents.RaiseStock();
        }

        // ---------------- Raflar ----------------
        /// <summary>Depodan raf gözüne ürün koyar; yerleşen adedi döndürür.</summary>
        public int PutOnShelf(FurnitureInstance f, int slot, string id, int count)
        {
            var p = Game.Db.Product(id); if (!p || !f.Def.Accepts(p.category) || slot < 0 || slot >= f.Data.slots.Count) return 0; var s = f.Data.slots[slot]; if (s.count > 0 && s.id != id) return 0;
            var st = Game.State.Stock(id); int n = Mathf.Min(count, Mathf.Min(st.depot, CategoryInfo.StackSize(p.category) - s.count)); if (n <= 0) return 0;
            st.depot -= n; s.id = id; s.count += n; f.RefreshShelf(); GameEvents.RaiseStock(); return n;
        }
        public void ClearSlot(FurnitureInstance f, int slot)
        {
            var s = f.Data.slots[slot]; if (s.count > 0) Game.State.Stock(s.id).depot += s.count; s.count = 0; s.id = ""; f.RefreshShelf(); GameEvents.RaiseStock();
        }
        /// <summary>Önce eksik gözleri tamamlar, sonra boş gözlere rafta olmayan ürünleri koyar.</summary>
        public int AutoFill(FurnitureInstance f, int max = 999)
        {
            int moved = 0; for (int i = 0; i < f.Data.slots.Count && moved < max; i++) { var s = f.Data.slots[i]; if (s.count > 0 || !string.IsNullOrEmpty(s.id) && Depot(s.id) > 0) moved += PutOnShelf(f, i, s.id, max - moved); }
            for (int i = 0; i < f.Data.slots.Count && moved < max; i++)
            {
                if (f.Data.slots[i].count > 0) continue; var pick = Game.State.stock.Where(s => s.depot > 0 && Game.Db.Product(s.id) is { } p && f.Def.Accepts(p.category)).OrderBy(s => OnShelves(s.id)).ThenByDescending(s => Game.Products.Demand(Game.Db.Product(s.id))).FirstOrDefault(); if (pick == null) break; moved += PutOnShelf(f, i, pick.id, max - moved);
            }
            return moved;
        }
        public bool TakeFromShelf(FurnitureInstance f, int slot, string id)
        {
            var s = f.Data.slots[slot]; if (s.count <= 0 || s.id != id) return false; s.count--; f.RefreshShelf(); GameEvents.RaiseStock(); return true;
        }
        public void ReturnToDepot(string id) { Game.State.Stock(id).depot++; GameEvents.RaiseStock(); }

        // ---------------- İşler için parça ----------------
        public int JobPartCost(ProductDef p) => Depot(p.id) > 0 ? 0 : Mathf.RoundToInt(p.buyPrice * (1 + Game.Cfg.expressMarkup));
        /// <summary>Depoda varsa oradan, yoksa kurye farkıyla hemen satın alır. Gerçek maliyeti döndürür, -1 = olmadı.</summary>
        public int TakeForJob(ProductDef p)
        {
            if (Depot(p.id) > 0) { Game.State.Stock(p.id).depot--; GameEvents.RaiseStock(); return p.buyPrice; }
            int c = JobPartCost(p); return Game.Economy.Spend(c, LedgerType.Parts) ? c : -1;
        }
    }
}
