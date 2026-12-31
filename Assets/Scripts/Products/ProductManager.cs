using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RigRepair
{
    /// <summary>Fiyat, indirim, kampanya ve müşteri talebi hesapları.</summary>
    public class ProductManager : GameSystem
    {
        public int SupplierTier => Game.Db.suppliers.Where(s => s.shopLevel <= Game.State.shopLevel).Select(s => s.tier).DefaultIfEmpty(1).Max();
        public bool Unlocked(ProductDef p) => p.unlockLevel <= Game.State.shopLevel && p.releaseDay <= Game.State.day && p.supplierTier <= SupplierTier;
        public IEnumerable<ProductDef> Available => Game.Db.products.Where(Unlocked);
        public bool IsNew(ProductDef p) => p.releaseDay > 1 && Game.State.day >= p.releaseDay && Game.State.day - p.releaseDay < 7;

        public int ListPrice(ProductDef p) { var s = Game.State.stock.Find(e => e.id == p.id); return s != null && s.price > 0 ? s.price : p.marketPrice; }
        public int DiscountPercent(ProductDef p)
        {
            var s = Game.State.stock.Find(e => e.id == p.id); int d = s?.discount ?? 0; var g = CategoryInfo.Group(p.category);
            foreach (var c in Game.State.campaigns) if (c.group == g && c.endDay >= Game.State.day) d = Mathf.Max(d, c.percent); return d;
        }
        public int Price(ProductDef p) => Mathf.RoundToInt(ListPrice(p) * (100 - DiscountPercent(p)) / 100f);
        public void SetPrice(ProductDef p, int price) { Game.State.Stock(p.id).price = Mathf.Clamp(price, Mathf.Max(1, p.buyPrice / 3), p.marketPrice * 3); GameEvents.RaiseStock(); }
        public void SetDiscount(ProductDef p, int pct) { Game.State.Stock(p.id).discount = Mathf.Clamp(pct, 0, 50); GameEvents.RaiseStock(); }

        /// <summary>0-3 arası ilgi: temel talep × yenilik × etkinlik × indirim.</summary>
        public float Demand(ProductDef p)
        {
            float d = .15f + p.demand; if (IsNew(p)) d *= 1.8f; d *= Game.Events ? Game.Events.DemandMultiplier(p.category) : 1; d *= 1 + DiscountPercent(p) * .015f; return d;
        }

        /// <summary>Raftaki ürünü eline alan müşterinin satın alma ihtimali. Fiyat/piyasa oranı belirleyicidir.</summary>
        public float BuyChance(ProductDef p, CustomerTypeDef c, float bonus = 0) => BuyChance(Price(p) / (float)Mathf.Max(1, p.marketPrice), p.quality, c ? c.priceSensitivity : 1, c ? c.qualityFocus : .4f,
            Game.Progress.Skill(SkillId.Sales), Game.Progress.Skill(SkillId.Pricing), bonus + Mathf.Min(.08f, Game.Store.Prestige * .0006f));

        public static float BuyChance(float ratio, int quality, float sensitivity, float qualityFocus, int salesSkill, int pricingSkill, float bonus)
        {
            ratio -= pricingSkill * .015f; float c = .82f - (ratio - 1) * 2.1f * sensitivity; if (ratio < 1) c = .82f + (1 - ratio) * .6f;
            c += (quality - 3) * .05f * qualityFocus * 2 + salesSkill * .02f + bonus; return Mathf.Clamp(c, .02f, .97f);
        }

        public bool StartCampaign(CategoryGroup g, int percent, int days)
        {
            int cost = CampaignCost(percent, days); if (!Game.Economy.Spend(cost, LedgerType.Marketing)) return false;
            Game.State.campaigns.RemoveAll(c => c.group == g); Game.State.campaigns.Add(new Campaign { group = g, percent = percent, endDay = Game.State.day + days - 1 }); Game.Progress.UseSkill(SkillId.Marketing, 12);
            GameEvents.Notify(Loc.F($"{CategoryInfo.GroupName(g)} kampanyası başladı: %{percent}, {days} gün."), ToastKind.Good); GameEvents.RaiseStock(); return true;
        }
        public int CampaignCost(int percent, int days) => Mathf.RoundToInt((300 + percent * 12) * days * (1 - Game.Progress.Skill(SkillId.Marketing) * .06f));
        public float CampaignTraffic => 1 + Game.State.campaigns.Where(c => c.endDay >= Game.State.day).Sum(c => .06f + c.percent * .006f);
    }
}
