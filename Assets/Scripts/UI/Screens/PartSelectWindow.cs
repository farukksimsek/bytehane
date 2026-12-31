using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace RigRepair
{
    /// <summary>PC siparişi için parça seçimi; uyumluluk, bütçe ve beklenen performans anında hesaplanır.</summary>
    public class PartSelectWindow : UiWindow
    {
        static readonly Category[] Cats = { Category.Case, Category.Motherboard, Category.Cpu, Category.Cooler, Category.Ram, Category.Ssd, Category.Psu, Category.Gpu, Category.Fan }; readonly JobData j; readonly List<PcPartDef> sel = new(); Category cat = Category.Cpu; bool onlyFit = true;
        public PartSelectWindow(JobData j) : base(Loc.T("Parça seçimi"), "cpu", "w-l") { this.j = j; sel.AddRange(PCBuilderManager.Resolve(j.chosen)); }
        static int Max(Category c) => c == Category.Ram ? 4 : c == Category.Fan ? 2 : 1;
        List<string> With(PcPartDef p) { var l = sel.Where(x => Max(p.category) > 1 || x.category != p.category).ToList(); l.Add(p); var before = Compatibility.Check(sel.Where(x => Max(p.category) > 1 || x.category != p.category).ToList()); return Compatibility.Check(l).Where(e => !before.Contains(e) && e != Loc.T("Bu işlemcide dahili grafik yok; ekran kartı gerekli.")).ToList(); }

        public void Suggest()
        {
            var av = Game.Products.Available.Concat(Game.State.stock.Where(s => s.depot > 0).Select(s => Game.Db.Product(s.id)).Where(p => p)).Distinct(); var best = BuildAdvisor.Best(j.purpose, j.budget, av, j.wantsRgb); if (best == null) { GameEvents.Notify(Loc.T("Bu bütçeye uygun öneri çıkmadı, parçaları elle seç."), ToastKind.Bad); return; } sel.Clear(); sel.AddRange(best.parts); GameEvents.Play("temiz"); MarkDirty();
        }
        void Toggle(PcPartDef p, int d)
        {
            if (d < 0) sel.Remove(p); else { if (Max(p.category) == 1) sel.RemoveAll(x => x.category == p.category); else { sel.RemoveAll(x => x.category == p.category && x != p && p.category == Category.Ram); if (sel.Count(x => x.category == p.category) >= Max(p.category)) return; } sel.Add(p); } GameEvents.Play("tik"); MarkDirty();
        }
        protected override void Build()
        {
            var nav = Ui.Box("nav parts"); foreach (var c in Cats) { var cc = c; var ps = sel.Where(p => p.category == c).ToList(); bool opt = !Compatibility.Required.Contains(c); var b = Ui.Btn("", () => { cat = cc; Ui.ForgetScroll("sec"); MarkDirty(); }, "part-nav" + (cat == c ? " on" : "")); b.RemoveFromClassList("btn-icon"); b.Add(Ui.Icon(ps.Count > 0 ? "check" : opt ? "minus" : "plus", cat == c ? Ui.White : ps.Count > 0 ? Ui.Green : Ui.Muted, 24)); b.Add(Ui.Col(Ui.Text(CategoryInfo.Name(c), "b"), Ui.Text(ps.Count > 0 ? (ps.Count > 1 ? ps.Count + " x " : "") + ps[0].Title : opt ? Loc.T("İsteğe bağlı") : Loc.T("Seçilmedi"), "sub")).Cls("grow left-t")); nav.Add(b); }
            var list = Ui.Scroll("sec").Cls("grow"); int hidden = 0; foreach (var p in Game.Db.Parts(cat).Where(p => Game.Products.Unlocked(p) || Game.Inventory.Depot(p.id) > 0).OrderBy(p => p.marketPrice))
            {
                var bad = With(p); int n = sel.Count(x => x == p); if (onlyFit && bad.Count > 0 && n == 0) { hidden++; continue; } var pp = p; int d = Game.Inventory.Depot(p.id); var r = Ui.Box("pick big" + (n > 0 ? " picked" : ""), Ui.Thumb(p, 92), Ui.Col(Ui.Row(Ui.Text(p.Title, "h3"), p.rgb ? Ui.Badge(Loc.T("RGB")) : null), Ui.Text(p.SpecLine, "muted"), bad.Count > 0 ? Ui.Text(bad[0], "bad") : Ui.Text(d > 0 ? Loc.F($"Depoda {d}") : Loc.T("Kurye ile gelir (+%12 maliyet)"), d > 0 ? "good" : "muted")).Cls("grow"), Ui.Col(Ui.Text(Fmt.Money(p.marketPrice), "price right"), Ui.Quality(p.quality)));
                if (Max(cat) > 1) r.With(Ui.Btn("", () => Toggle(pp, -1), "small mini", "minus", n > 0), Ui.Text(n.ToString(), "count"), Ui.Btn("", () => Toggle(pp, 1), "small mini", "plus")); else r.RegisterCallback<ClickEvent>(_ => Toggle(pp, n > 0 ? -1 : 1)); list.Add(r);
            }
            if (hidden > 0) list.Add(Ui.Text(Loc.F($"{hidden} uyumsuz parça gizli."), "muted p"));
            var miss = Compatibility.Missing(sel); var errs = Compatibility.Check(sel); int parts = sel.Sum(p => p.marketPrice), fee = Game.Builder.Fee(sel), total = parts + fee; float est = Game.Builder.Estimate(sel, j.purpose); int load = Compatibility.LoadWatts(sel); int ram = sel.Where(p => p.category == Category.Ram).Sum(p => p.capacityGb);
            var side = Ui.Box("side", Ui.Text("“" + j.Request + "”", "quote"), Ui.Row(Ui.Text(Loc.T("Bütçe"), "b"), Ui.Grow(), Ui.Text($"{Fmt.Money(total)} / {Fmt.Money(j.budget)}", total > j.budget ? "bad b" : "b")), Ui.Bar(total / (float)j.budget, total > j.budget ? Ui.Red : Ui.Teal), Ui.Row(Ui.Text(Loc.T("Beklenen performans"), "b"), Ui.Grow(), Ui.Text($"{est:0} / {j.targetScore}", est >= j.targetScore ? "good b" : "b")), Ui.Bar(est / Mathf.Max(1, j.targetScore), est >= j.targetScore ? Ui.Green : Ui.Gold), Ui.Line(Loc.T("Parçalar"), Fmt.Money(parts)), Ui.Line(Loc.T("Toplama ücretin"), Fmt.Money(fee)), Ui.Line(Loc.T("RAM"), Loc.F($"{ram} GB / en az {j.minRam} GB"), ram >= j.minRam ? "" : "bad"), Ui.Line(Loc.T("Tahmini güç"), Loc.F($"{load}W, önerilen {Compatibility.RecommendedPsu(load)}W"))); if (j.quantity > 1) side.Add(Ui.Line(Loc.T("Adet"), j.quantity.ToString()));
            var notes = Ui.Scroll(null).Cls("grow"); foreach (var e in errs) notes.Add(Ui.Row(Ui.Icon("warn", Ui.Red, 20), Ui.Text(e, "bad p grow"))); if (miss.Count > 0) notes.Add(Ui.Text(Loc.T("Eksik: ") + string.Join(", ", miss), "muted p")); if (j.wantsRgb && sel.Count > 0 && !sel.Any(p => p.rgb)) notes.Add(Ui.Text(Loc.T("Müşteri RGB istemişti."), "muted p")); if (errs.Count == 0 && miss.Count == 0) notes.Add(Ui.Row(Ui.Icon("check", Ui.Green, 22), Ui.Text(Loc.T("Bütün parçalar uyumlu."), "good"))); side.Add(notes);
            body.Add(Ui.Box("row grow", nav, Ui.Box("col grow", list), side)); foot.With(Ui.Btn(onlyFit ? Loc.T("Uyumsuzları göster") : Loc.T("Uyumsuzları gizle"), () => { onlyFit = !onlyFit; MarkDirty(); }), Ui.Btn(Loc.T("Öneri al"), Suggest, "", "light"), Ui.Grow(), Ui.BtnWhy(Loc.T("Montaja başla"), miss.Count > 0 ? Loc.T("Eksik parça var") : errs.Count > 0 ? Loc.T("Uyumsuz parça var") : null, () => { var l = sel.ToList(); if (Game.Builder.Confirm(j, l)) Close(); }, "primary", "next"));
        }
    }
}
