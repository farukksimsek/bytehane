using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Bytehane
{
    static class FinancePage
    {
        static bool week;
        public static void Build(VisualElement p, ManagementWindow w)
        {
            var s = Game.State; p.Add(Ui.Tabs(new[] { ("gun", "Bugün", "clock"), ("hafta", "Son 7 gün", "chart") }, week ? "hafta" : "gun", x => { week = x == "hafta"; w.MarkDirty(); })); var days = s.reports.Append(s.today).GroupBy(r => r.day).Select(g => g.Last()).ToList(); var list = week ? days.Skip(Math.Max(0, days.Count - 7)).ToList() : new List<DayReport> { s.today };
            p.Add(Ui.Box("stats", Ui.Stat("Gelir", Fmt.Money(list.Sum(r => r.Income)), "good"), Ui.Stat("Gider", Fmt.Money(list.Sum(r => r.Expense)), "bad"), Ui.Stat("Net nakit", Fmt.Signed(list.Sum(r => r.Net)), list.Sum(r => r.Net) >= 0 ? "good" : "bad"), Ui.Stat("Satışların maliyeti", Fmt.Money(list.Sum(r => r.costOfGoods)))));
            p.Add(Ui.Box("row grow", Ui.Scroll("fin1", Ledger(list)).Cls("grow half"), Ui.Scroll("fin2", Ui.Section("Net nakit, günlere göre", Chart(days.Skip(Math.Max(0, days.Count - 14)).ToList())), Ui.Section("Sabit günlük giderler", Ui.Box("lines", Ui.Line("Kira", Fmt.Money(Game.Economy.DailyRent)), Ui.Line("Elektrik", Fmt.Money(Game.Economy.DailyPower)), Ui.Line("Maaşlar", Fmt.Money(Game.Economy.DailySalaries))))).Cls("grow half")));
        }
        public static VisualElement Ledger(List<DayReport> list)
        {
            var inc = Ui.Section("Gelirler"); var exp = Ui.Section("Giderler"); foreach (LedgerType t in Enum.GetValues(typeof(LedgerType))) { int v = list.Sum(r => r.ledger[(int)t]); if (v == 0) continue; (t <= LedgerType.Reward ? inc : exp).Add(Ui.Line(EconomyManager.LedgerName(t), Fmt.Money(v))); } if (inc.childCount == 1) inc.Add(Ui.Text("Henüz gelir yok.", "muted")); if (exp.childCount == 1) exp.Add(Ui.Text("Henüz gider yok.", "muted")); return Ui.Col(inc, exp);
        }
        /// <summary>Sıfır çizgisinin üstünde kâr, altında zarar gösteren sütunlar.</summary>
        static VisualElement Chart(List<DayReport> days)
        {
            var c = Ui.Box("chart"); float max = Mathf.Max(1, days.Max(d => Mathf.Abs(d.Net))); foreach (var d in days) { float h = Mathf.Abs(d.Net) / max * 100; var up = Ui.Box("ch-half top"); var dn = Ui.Box("ch-half bot"); var b = Ui.Box("ch-bar"); b.style.height = Length.Percent(Mathf.Max(1.5f, h)); b.style.backgroundColor = d.Net >= 0 ? Ui.Teal : Ui.Red; (d.Net >= 0 ? up : dn).Add(b); c.Add(Ui.Box("ch-col", Ui.Text(Short(d.Net), "ch-val"), up, Ui.Box("ch-axis"), dn, Ui.Text(d.day + ".", "muted"))); } return c;
        }
        static string Short(int v) => Mathf.Abs(v) >= 1000 ? (v / 1000f).ToString("0.#").Replace('.', ',') + " B" : v.ToString();
    }

    /// <summary>Gün sonu özeti; kapanınca yeni gün başlar.</summary>
    public class DayReportWindow : UiWindow
    {
        readonly DayReport r; public DayReportWindow(DayReport r) : base($"{r.day}. gün tamamlandı", "chart", "w-m") { this.r = r; Closable = false; }
        protected override void Build()
        {
            float d = r.reputationEnd - r.reputationStart; body.Add(Ui.Box("stats", Ui.Stat("Net kazanç", Fmt.Signed(r.Net), r.Net >= 0 ? "good" : "bad"), Ui.Stat("Müşteri", r.customers.ToString()), Ui.Stat("Satılan ürün", r.itemsSold.ToString()), Ui.Stat("Teslim edilen iş", r.jobsDone.ToString()), Ui.Stat("Memnuniyet", r.satisfactionCount == 0 ? "-" : Fmt.Pct(r.Satisfaction)), Ui.Stat("İtibar", (d >= 0 ? "+" : "") + d.ToString("0.0").Replace('.', ','), d >= 0 ? "good" : "bad")));
            var notes = Ui.Section("Notlar"); if (r.supportReceived > 0) notes.Add(Ui.Text($"Esnaf dayanışması devreye girdi: {Fmt.Money(r.supportReceived)} destek aldın, geri ödemesi yok.", "p")); if (r.lostCustomers > 0) notes.Add(Ui.Text($"{r.lostCustomers} müşteri eli boş ayrıldı. Rafları dolu tut, kasada bekletme.", "p")); if (r.Expense > r.Income) notes.Add(Ui.Text("Bugün harcama gelirden fazla. Stok alımıysa sorun değil, satıldıkça geri döner.", "p")); var late = Game.State.jobs.Where(j => j.Open && j.dueDay <= r.day + 1).ToList(); if (late.Count > 0) notes.Add(Ui.Text($"Yarın teslimi olan {late.Count} iş var: {string.Join(", ", late.Take(3).Select(j => j.title))}.", "p")); if (notes.childCount == 1) notes.Add(Ui.Text("Her şey yolunda, eline sağlık!", "p"));
            body.Add(Ui.Box("row grow", Ui.Scroll(null, FinancePage.Ledger(new List<DayReport> { r })).Cls("grow half"), Ui.Scroll(null, notes).Cls("grow half"))); foot.With(Ui.Text($"Kasa: {Fmt.Money(Game.State.money)}", "h3"), Ui.Grow(), Ui.Btn("Yeni güne başla", () => { Close(); Game.Day.StartNextDay(); Game.UI.RefreshAll(); }, "primary", "next"));
        }
    }
}
