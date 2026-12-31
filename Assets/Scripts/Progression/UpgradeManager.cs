using System.Linq;

namespace RigRepair
{
    /// <summary>Ekipman, mağaza genişletme ve zemin/duvar kaplaması satın alma.</summary>
    public class UpgradeManager : GameSystem
    {
        /// <summary>Antistatik set, çalışan bilgisayarda iş kalitesine küçük bir katkı verir.</summary>
        public int CareBonus(int score, bool boots) => boots && Has(EquipmentEffect.AntiStatic) ? UnityEngine.Mathf.Min(100, score + 4) : score;
        public bool Has(EquipmentEffect e) => Game.Db.equipment.Any(x => x.effect == e && Game.State.equipment.Contains(x.id));

        public string WhyNot(EquipmentDef e) => Game.State.equipment.Contains(e.id) ? Loc.T("Sahipsin") : e.shopLevel > Game.State.shopLevel ? Loc.F($"Mağaza seviyesi {e.shopLevel} gerekli") : null;
        public bool Buy(EquipmentDef e)
        {
            if (WhyNot(e) != null || !Game.Economy.Spend(e.price, LedgerType.Equipment)) return false;
            Game.State.equipment.Add(e.id); GameEvents.Notify(Loc.F($"{e.Title} satın alındı."), ToastKind.Good); GameEvents.Play("seviye"); GameEvents.RaiseProgress(); return true;
        }

        public string WhyNot(ExpansionDef e)
        {
            var s = Game.State; if (s.expansions.Contains(e.id)) return Loc.T("Alan açık"); var prev = Game.Db.expansions.Where(x => x.order < e.order).OrderByDescending(x => x.order).FirstOrDefault();
            if (prev && !s.expansions.Contains(prev.id)) return Loc.F($"Önce: {prev.Title}"); if (s.shopLevel < e.shopLevel) return Loc.F($"Mağaza seviyesi {e.shopLevel} gerekli"); return s.reputation < e.reputation ? Loc.F($"İtibar {e.reputation} gerekli") : null;
        }
        public bool Buy(ExpansionDef e)
        {
            if (WhyNot(e) != null || !Game.Economy.Spend(e.price, LedgerType.Expansion)) return false;
            Game.State.expansions.Add(e.id); Game.Store.RebuildShell(); GameEvents.Notify(Loc.F($"Yeni alan açıldı: {e.Title}!"), ToastKind.Level); GameEvents.Play("seviye"); GameEvents.RaiseProgress(); Game.Manager.Autosave(); return true;
        }

        public bool SetFloor(int i)
        {
            var s = Game.State; if (!s.ownedFloors.Contains(i)) { if (!Game.Economy.Spend(ArtLibrary.FloorPrices[i], LedgerType.Furniture)) return false; s.ownedFloors.Add(i); }
            s.floorStyle = i; Game.Store.RebuildShell(); GameEvents.Play("yerlestir"); return true;
        }
        public void SetWall(int i) { Game.State.wallStyle = i; Game.Store.RebuildShell(); GameEvents.Play("yerlestir"); }
    }
}
