using System.Linq;

namespace RigRepair
{
    /// <summary>Para hareketleri, günlük giderler ve defter kaydı.</summary>
    public class EconomyManager : GameSystem
    {
        public int Money => Game.State.money;
        public int DailyRent => Game.Cfg.baseRent + Game.Store.OwnedAreas.Sum(a => a.dailyRent);
        public int DailyPower => Game.Cfg.baseElectricity + Game.State.expansions.Count * 25 + Game.State.employees.Count * 8;
        public int DailySalaries => Game.State.employees.Sum(e => e.salary);

        public void Earn(int amount, LedgerType type) { Game.State.money += amount; Game.State.today.ledger[(int)type] += amount; Game.Progress.Track(GoalKind.EarnMoney, amount); GameEvents.RaiseMoney(); }

        public bool Spend(int amount, LedgerType type, string what = null)
        {
            if (amount > Game.State.money) { GameEvents.Notify(Loc.F($"Kasada yeterli para yok: {Fmt.Money(amount)} gerekiyor."), ToastKind.Bad); GameEvents.Play("hata"); return false; }
            Charge(amount, type); return true;
        }
        void Charge(int amount, LedgerType type) { Game.State.money -= amount; Game.State.today.ledger[(int)type] += amount; GameEvents.RaiseMoney(); }

        /// <summary>Gün sonu faturaları. Kasa dibe vurursa faizsiz esnaf desteği verilir; oyun kaybedilmez.</summary>
        public void ChargeDailyBills()
        {
            Charge(DailyRent, LedgerType.Rent); Charge(DailyPower, LedgerType.Power); if (DailySalaries > 0) Charge(DailySalaries, LedgerType.Salary);
            var s = Game.State; if (s.money >= Game.Cfg.supportThreshold) return;
            bool stockLeft = s.stock.Any(x => x.depot > 0) || Game.Store.Shelves.Any(f => f.HasStock); if (stockLeft && s.money >= 0) return;
            int help = Game.Cfg.supportAmount - UnityEngine.Mathf.Min(0, s.money); s.money += help; s.today.ledger[(int)LedgerType.Reward] += help; s.today.supportReceived += help; GameEvents.RaiseMoney();
        }

        public static string LedgerName(LedgerType t) => t switch
        {
            LedgerType.Sales => Loc.T("Ürün satışları"), LedgerType.Repair => Loc.T("Teknik servis"), LedgerType.Build => Loc.T("PC toplama"), LedgerType.Setup => Loc.T("Setup tasarımı"), LedgerType.Bulk => Loc.T("Toplu siparişler"), LedgerType.Reward => Loc.T("Ödül ve destek"),
            LedgerType.Stock => Loc.T("Ürün alımı"), LedgerType.Parts => Loc.T("İş için parça"), LedgerType.Rent => Loc.T("Kira"), LedgerType.Power => Loc.T("Elektrik"), LedgerType.Salary => Loc.T("Maaşlar"), LedgerType.Equipment => Loc.T("Ekipman"), LedgerType.Expansion => Loc.T("Genişletme"),
            LedgerType.Furniture => Loc.T("Mobilya ve dekor"), LedgerType.Marketing => Loc.T("Pazarlama"), _ => Loc.T("İade ve diğer")
        };
    }
}
