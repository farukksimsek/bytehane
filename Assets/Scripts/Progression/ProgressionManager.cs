using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RigRepair
{
    /// <summary>Mağaza/oyuncu seviyesi, itibar, yetenekler ve görevler.</summary>
    public class ProgressionManager : GameSystem
    {
        public const int MaxSkill = 5;
        public static readonly SkillId[] Technical = { SkillId.Diagnosis, SkillId.Cleaning, SkillId.PartSwap, SkillId.Assembly, SkillId.Thermal, SkillId.AdvancedRepair };
        public static readonly SkillId[] Commercial = { SkillId.Sales, SkillId.Service, SkillId.Pricing, SkillId.Stock, SkillId.Marketing };

        public int Skill(SkillId s) => Game.State.skills[(int)s];
        public static int ShopXpNeed(int level) => Mathf.RoundToInt(90 + 85 * Mathf.Pow(level - 1, 1.38f));
        public static int PlayerXpNeed(int level) => Mathf.RoundToInt(70 + 55 * Mathf.Pow(level - 1, 1.3f));

        public void AddXp(float shop, float player)
        {
            var s = Game.State; s.shopXp += shop; s.playerXp += player; bool up = false;
            while (s.shopXp >= ShopXpNeed(s.shopLevel)) { s.shopXp -= ShopXpNeed(s.shopLevel); s.shopLevel++; up = true; int n = Game.Db.products.Count(p => p.unlockLevel == s.shopLevel); GameEvents.Notify(Loc.F($"Mağaza seviyesi {s.shopLevel}!") + (n > 0 ? Loc.F($" {n} yeni ürün açıldı.") : ""), ToastKind.Level); }
            while (s.playerXp >= PlayerXpNeed(s.playerLevel)) { s.playerXp -= PlayerXpNeed(s.playerLevel); s.playerLevel++; s.skillPoints++; up = true; GameEvents.Notify(Loc.F($"Oyuncu seviyesi {s.playerLevel}! 1 yetenek puanı kazandın."), ToastKind.Level); }
            if (up) GameEvents.Play("seviye"); GameEvents.RaiseProgress();
        }

        public void AddReputation(float d) { var s = Game.State; if (d > 0) d *= Mathf.Lerp(1.15f, .35f, s.reputation / 100); s.reputation = Mathf.Clamp(s.reputation + d, 0, 100); GameEvents.RaiseProgress(); }

        /// <summary>Beceriler kullanıldıkça da gelişir.</summary>
        public void UseSkill(SkillId id, float xp)
        {
            var s = Game.State; int i = (int)id; if (s.skills[i] >= MaxSkill) return; s.skillXp[i] += xp; float need = SkillXpNeed(s.skills[i]); if (s.skillXp[i] < need) return;
            s.skillXp[i] -= need; s.skills[i]++; GameEvents.Notify(Loc.F($"{SkillName(id)} becerin {s.skills[i]}. seviyeye çıktı."), ToastKind.Level); GameEvents.Play("seviye"); GameEvents.RaiseProgress();
        }
        public static float SkillXpNeed(int level) => 60 + level * 70;
        public bool SpendPoint(SkillId id)
        {
            var s = Game.State; if (s.skillPoints <= 0 || s.skills[(int)id] >= MaxSkill) return false; s.skillPoints--; s.skills[(int)id]++; GameEvents.Play("seviye"); GameEvents.RaiseProgress(); return true;
        }

        public static string SkillName(SkillId s) => s switch
        {
            SkillId.Diagnosis => Loc.T("Arıza Tespiti"), SkillId.Cleaning => Loc.T("Bilgisayar Temizliği"), SkillId.PartSwap => Loc.T("Parça Değiştirme"), SkillId.Assembly => Loc.T("Bilgisayar Montajı"), SkillId.Thermal => Loc.T("Termal Bakım"), SkillId.AdvancedRepair => Loc.T("İleri Seviye Tamir"),
            SkillId.Sales => Loc.T("Satış"), SkillId.Service => Loc.T("Müşteri Memnuniyeti"), SkillId.Pricing => Loc.T("Fiyatlandırma"), SkillId.Stock => Loc.T("Stok Yönetimi"), _ => Loc.T("Pazarlama")
        };
        public static string SkillEffect(SkillId s) => s switch
        {
            SkillId.Diagnosis => Loc.T("Her seviye teşhis listesinden bir yanlış seçeneği eler."), SkillId.Cleaning => Loc.T("Fırça ve hava üfleyici alanı seviye başına %15 büyür."), SkillId.PartSwap => Loc.T("Tamir işçilik ücreti seviye başına %4 artar."),
            SkillId.Assembly => Loc.T("PC toplama ücreti seviye başına %5 artar."), SkillId.Thermal => Loc.T("Doğru macun miktarı aralığı genişler."), SkillId.AdvancedRepair => Loc.T("Çift arızalı, yüksek ücretli işler gelir."),
            SkillId.Sales => Loc.T("Satın alma ihtimali seviye başına %2 artar."), SkillId.Service => Loc.T("Müşteriler daha sabırlı, puanlar daha yüksek."), SkillId.Pricing => Loc.T("Müşteri biraz daha yüksek fiyatı kabul eder."),
            SkillId.Stock => Loc.T("Depo %6 genişler, alışlar %1,2 ucuzlar."), _ => Loc.T("Kampanyalar ucuzlar, müşteri trafiği artar.")
        };

        // ---------------- Görevler ----------------
        public void NewDailyGoals()
        {
            var g = Game.State.goals; g.RemoveAll(x => !x.weekly); int lv = Game.State.shopLevel; float k = 1 + lv * .25f;
            g.Add(new GoalData { kind = GoalKind.SellItems, target = 5 + lv, rewardMoney = Round(350 * k), rewardXp = 20 });
            var cats = Game.Products.Available.Where(p => CategoryInfo.Group(p.category) != CategoryGroup.SetupItems && p.category != Category.Prebuilt && p.demand > .4f).Select(p => p.category).Distinct().ToList();
            g.Add(Rng.Chance(.5f) && cats.Count > 0 ? new GoalData { kind = GoalKind.SellCategory, category = Rng.Pick(cats), target = 2 + lv / 4, rewardMoney = Round(450 * k), rewardXp = 25 } : new GoalData { kind = GoalKind.EarnMoney, target = Round(6000 * k), rewardMoney = Round(400 * k), rewardXp = 25 });
            g.Add(Rng.Chance(.6f) ? new GoalData { kind = GoalKind.Repairs, target = 1 + lv / 5, rewardMoney = Round(500 * k), rewardXp = 30 } : new GoalData { kind = GoalKind.Satisfaction, target = 3 + lv / 3, rewardMoney = Round(400 * k), rewardXp = 25 });
            if (!g.Any(x => x.weekly) || Game.State.day % 7 == 1)
            {
                g.RemoveAll(x => x.weekly); g.Add(new GoalData { weekly = true, kind = GoalKind.Builds, target = 2 + lv / 4, rewardMoney = Round(2500 * k), rewardXp = 120 }); g.Add(new GoalData { weekly = true, kind = GoalKind.SellItems, target = 40 + lv * 6, rewardMoney = Round(2200 * k), rewardXp = 110 });
            }
            GameEvents.RaiseProgress();
        }
        static int Round(float v) => Mathf.RoundToInt(v / 50) * 50;

        public void Track(GoalKind kind, int amount, Category? cat = null)
        {
            if (Game.State.goals.Count == 0) return; bool any = false;
            foreach (var g in Game.State.goals.ToList())
            {
                if (g.done || g.kind != kind || kind == GoalKind.SellCategory && g.category != cat) continue; g.progress = Mathf.Min(g.target, g.progress + amount); any = true; if (g.progress < g.target) continue;
                g.done = true; Game.State.money += g.rewardMoney; Game.State.today.ledger[(int)LedgerType.Reward] += g.rewardMoney; GameEvents.RaiseMoney(); GameEvents.Notify(Loc.F($"Hedef tamam: {GoalText(g)} (+{Fmt.Money(g.rewardMoney)})"), ToastKind.Good); AddXp(g.rewardXp, g.rewardXp * .5f);
            }
            if (any) GameEvents.RaiseProgress();
        }
        public static string GoalText(GoalData g) => g.kind switch
        {
            GoalKind.SellItems => Loc.F($"{g.target} ürün sat"), GoalKind.SellCategory => Loc.F($"{g.target} adet {CategoryInfo.Name(g.category)} sat"), GoalKind.EarnMoney => Loc.F($"{Fmt.Money(g.target)} ciro yap"), GoalKind.Repairs => Loc.F($"{g.target} tamir tamamla"),
            GoalKind.Builds => Loc.F($"{g.target} bilgisayar topla"), GoalKind.Setups => Loc.F($"{g.target} setup tasarla"), _ => Loc.F($"{g.target} müşteriyi çok memnun et")
        };
    }
}
