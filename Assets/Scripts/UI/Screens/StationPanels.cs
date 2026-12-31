using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace RigRepair
{
    /// <summary>İş istasyonu arayüzlerinin ortak iskeleti: üst çubuk, sol/sağ panel, alet çubuğu, mesaj ve imleç etiketi.</summary>
    public abstract class StationPanel : VisualElement
    {
        protected readonly VisualElement top = Ui.Box("st-top"), left = Ui.Box("st-left"), right = Ui.Box("st-right"), bottom = Ui.Box("st-bottom").Ghost(); readonly Label msg = Ui.Text("", "st-msg"), tip = Ui.Text("", "tip"); bool dirty; float msgTime;
        protected StationPanel() { this.Cls("layer"); pickingMode = PickingMode.Ignore; this.With(top, left, right, bottom, Ui.Box("st-msgbox", msg).Ghost(), tip); }
        public void MarkDirty() => dirty = true;
        public void Rebuild() { top.Clear(); left.Clear(); right.Clear(); bottom.Clear(); Build(); left.style.display = left.childCount > 0 ? DisplayStyle.Flex : DisplayStyle.None; }
        protected abstract void Build(); protected virtual string TipText => null; protected virtual void OnTick() { }
        public abstract void Leave();
        public void AskLeave() => Game.UI.Confirm(Loc.T("Tezgâhtan ayrıl"), Loc.T("Yaptığın her şey kaydedilir, işe sonra kaldığın yerden devam edebilirsin."), Loc.T("Ayrıl"), Leave);
        public void Tick()
        {
            if (dirty && !GameInput.ClickHeld && !GameInput.ClickUp) { dirty = false; Rebuild(); } OnTick(); if (msgTime > 0 && (msgTime -= Time.deltaTime) <= 0) msg.RemoveFromClassList("on"); string t = Game.UI.Modal ? null : TipText; tip.style.display = t == null ? DisplayStyle.None : DisplayStyle.Flex; if (t == null) return; tip.text = t; var p = Game.UI.ToPanel(GameInput.Pointer); tip.style.left = p.x + 22; tip.style.top = p.y + 18;
        }
        public void Message(string m, bool bad) { msg.text = m; msg.AddToClassList("on"); msg.EnableInClassList("bad", bad); msgTime = 3.8f; }
        protected VisualElement Title(string icon, string t, string s) => Ui.Row(Ui.Box("win-icon", Ui.Icon(icon, Ui.White, 28)), Ui.Col(Ui.Text(t, "h2"), Ui.Text(s, "muted")));
        protected static string ToolIcon(Tool t) => t switch { Tool.Hand => "hand", Tool.Screwdriver => "screwdriver", Tool.Brush => "brush", Tool.Air => "air", Tool.Cloth => "cloth", Tool.Paste => "paste", _ => "tester" };
        protected void Tools(PcBench b, params Tool[] tools)
        {
            var bar = Ui.Box("toolbar"); int n = 1; foreach (var t in tools) { var tt = t; bar.Add(Ui.Btn(PcBench.ToolName(t), () => b.SetTool(tt), "tool" + (b.Tool == t ? " on" : "")).Do(x => { x.Insert(0, Ui.Icon(ToolIcon(t), b.Tool == t ? Ui.White : Ui.Ink, 34)); x.Add(Ui.Box("key small", Ui.Text((n++).ToString())).Ghost()); x.name = "alet-" + t; })); } bottom.Add(Ui.Text(PcBench.ToolHint(b.Tool), "tool-hint")); bottom.Add(bar);
        }
        protected static void ToolKeys(PcBench b, params Tool[] tools) { var k = UnityEngine.InputSystem.Keyboard.current; if (k == null || Game.UI.Modal) return; for (int i = 0; i < tools.Length; i++) if (k[(UnityEngine.InputSystem.Key)((int)UnityEngine.InputSystem.Key.Digit1 + i)].wasPressedThisFrame) b.SetTool(tools[i]); }
        /// <summary>Macun miktarı ve doğru aralık göstergesi.</summary>
        protected static VisualElement PasteGauge(PcBench b)
        {
            var (a, z) = PcBench.PasteRange; bool guide = Game.Upgrades.Has(EquipmentEffect.PasteGuide); var g = Ui.Box("gauge"); var ok = Ui.Box("gauge-ok"); float lo = guide ? a : a - .06f, hi = guide ? z : z + .08f; ok.style.left = Length.Percent(lo / 1.2f * 100); ok.style.width = Length.Percent((hi - lo) / 1.2f * 100); var f = Ui.Box("gauge-fill"); f.name = "macun"; g.With(ok, f); return Ui.Box("card", Ui.Row(Ui.Icon("paste", Ui.Teal, 22), Ui.Text(Loc.T("Macun miktarı"), "b")), g, Ui.Text(guide ? Loc.T("Ölçülü şırınga: yeşil alan kesin sınırdır.") : Loc.T("Yeşil alana kadar sür."), "muted")).Ghost();
        }
        protected void UpdateGauge(PcBench b) { var f = this.Q("macun"); if (f != null) f.style.width = Length.Percent(Mathf.Min(1, b.State.paste / 1.2f) * 100); }
    }

    /// <summary>Tamir tezgâhı arayüzü.</summary>
    public class RepairPanel : StationPanel
    {
        static readonly Tool[] All = { Tool.Hand, Tool.Screwdriver, Tool.Brush, Tool.Air, Tool.Cloth, Tool.Paste, Tool.Tester }; readonly RepairManager m = Game.Repairs; string tab = "teshis"; Category cat = Category.Ram; PcBench B => m.Bench;
        public RepairPanel() { B.Changed += MarkDirty; B.Message += Message; }
        protected override string TipText => B ? B.HoverText : null; public override void Leave() => m.Close();
        protected override void OnTick() { if (!B) return; ToolKeys(B, All); UpdateGauge(B); }
        protected override void Build()
        {
            var j = m.Job; if (j == null || !B) return; top.With(Title("wrench", j.Title, $"{j.customer} · {j.pcModel}"), Ui.Grow(), B.Powered ? Ui.Btn(Loc.T("Bilgisayarı kapat"), () => { B.PowerOff(); MarkDirty(); }, "", "power") : Ui.Btn(Loc.T("Çalıştır ve test et"), Test, "", "power"), Ui.Btn(Loc.T("Teslime hazırla"), Finish, "primary", "check"), Ui.Btn("", AskLeave, "small", "close"));
            left.With(Ui.Text(Loc.T("Servis kaydı"), "h3"), Ui.Text("“" + j.Request + "”", "quote"), JobInfo.Lines(j)); Dust(); if (B.Tool is Tool.Paste or Tool.Cloth) left.Add(PasteGauge(B)); if (m.DiagnosisRight) { var f = Game.Db.Fault(j.diagnosis); left.Add(Ui.Box("card tip-card", Ui.Row(Ui.Icon("light", Ui.Orange, 24), Ui.Text(Loc.T("Yapılacak"), "b")), Ui.Text(f.Hint, "p"))); }
            right.Add(Ui.Tabs(new[] { ("teshis", Loc.T("Teşhis"), "search"), ("parca", Loc.T("Parça"), "cpu"), ("test", Loc.T("Test"), "monitor") }, tab, t => { tab = t; MarkDirty(); }, "stretch")); if (tab == "teshis") Diagnosis(j); else if (tab == "parca") Parts(j); else Report(m.Report, right, true); Tools(B, All);
        }
        void Dust()
        {
            if (B.State.panelOn) return; var s = B.State; if (Mathf.Max(Mathf.Max(s.dustBoard, s.dustCooler), Mathf.Max(s.dustFan, s.dustGpu)) < .05f) return; var c = Ui.Box("card", Ui.Text(Loc.T("Toz durumu"), "b")); foreach (var d in B.View.dust) c.Add(Ui.Row(Ui.Text(Loc.T(d.name), "line-name grow"), Ui.Bar(1 - d.Amount, d.Amount < .1f ? Ui.Green : d.Amount < .35f ? Ui.Gold : Ui.Red, "w120"))); left.Add(c);
        }
        void Diagnosis(JobData j)
        {
            right.Add(Ui.Text(Loc.T("Bilgisayarı çalıştır, belirtilere bak, şüpheli parçayı ölç; sonra arızayı seç. Yanlış teşhis puan düşürür."), "muted p")); var l = Ui.Scroll("teshis").Cls("grow"); foreach (var f in m.DiagnosisOptions()) { var ff = f; bool cur = j.diagnosis == f.id, ok = cur && m.DiagnosisRight; var b = Ui.Btn(f.Diagnosis, () => { if (m.DiagnosisRight) return; bool r = m.Diagnose(ff); Message(r ? Loc.T("Doğru teşhis! Şimdi sorunu gider.") : Loc.T("Belirtiler bununla uyuşmuyor, tekrar bak."), !r); MarkDirty(); }, "answer" + (ok ? " right-a" : cur ? " wrong-a" : "")); if (cur) b.Add(Ui.Icon(ok ? "check" : "close", Ui.White, 22)); l.Add(b); } right.Add(l);
        }
        void Parts(JobData j)
        {
            var c = Ui.Box("row wrap"); foreach (var k in RepairManager.PartCategories) { var kk = k; c.Add(Ui.Btn(CategoryInfo.Name(k), () => { cat = kk; MarkDirty(); }, "small pill" + (cat == k ? " on" : ""))); } right.Add(c); right.Add(Ui.Text(Loc.T("Seçtiğin parça tezgâha gelir. Depoda yoksa kurye %12 farkla getirir."), "muted p")); var l = Ui.Scroll("tparca").Cls("grow");
            foreach (var p in m.Replacements(cat)) { var pp = p; int d = Game.Inventory.Depot(p.id); var r = Ui.Box("pick", Ui.Thumb(p, 60), Ui.Col(Ui.Text(p.Title, "b"), Ui.Text(p.SpecLine, "muted"), Ui.Text(d > 0 ? Loc.F($"Depoda {d}") : Loc.F($"Kurye {Fmt.Money(Game.Inventory.JobPartCost(p))}"), d > 0 ? "good" : "muted")).Cls("grow"), Ui.Text(Fmt.Money(p.marketPrice), "price"), Ui.Icon("plus", Ui.Teal, 24)); r.RegisterCallback<ClickEvent>(_ => { if (m.BuyPart(pp)) Message(Loc.F($"{pp.Title} tezgâhta. Yuvasına sürükle."), false); MarkDirty(); }); l.Add(r); } right.Add(l); right.Add(Ui.Line(Loc.T("Müşteriye yansıyan parça"), Fmt.Money(j.partsCharge)));
        }
        void Test() { var r = m.Test(); tab = "test"; Rebuild(); Game.UI.Show(new TestWindow(r, false, B.State, null)); }
        public static void Report(TestReport r, VisualElement to, bool software)
        {
            if (r == null) { to.Add(Ui.Text(Loc.T("Henüz test yapılmadı. “Çalıştır ve test et” ile bilgisayarı aç."), "p muted")); return; } to.Add(Ui.Box("card " + (r.Healthy ? "okcard" : "badcard"), Ui.Row(Ui.Icon(r.Healthy ? "check" : "warn", r.Healthy ? Ui.Green : Ui.Red, 26), Ui.Text(r.Healthy ? Loc.T("Sorun bulunmadı") : r.boots ? Loc.T("Açıldı, sorun var") : Loc.T(r.post), "h3")))); var l = Ui.Scroll("rapor").Cls("grow"); bool deep = Game.Upgrades.Has(EquipmentEffect.Benchmark); foreach (var i in r.issues) l.Add(Ui.Box("card", Ui.Text(i.symptom, "p"), deep ? Ui.Text(Loc.T("Muhtemel neden: ") + i.cause, "muted") : null)); if (r.boots) l.Add(Ui.Box("lines", Ui.Line(Loc.T("İşlemci sıcaklığı"), r.cpuTemp + "°C", r.cpuTemp >= 88 ? "bad" : "good"), r.gpuTemp > 0 ? Ui.Line(Loc.T("Ekran kartı sıcaklığı"), r.gpuTemp + "°C") : null, Ui.Line(Loc.T("RAM"), Loc.F($"{r.ramGb} GB") + (r.dualChannel ? Loc.T(", çift kanal") : Loc.T(", tek kanal"))), Ui.Line(Loc.T("Güç"), $"{r.loadWatts}W / {r.psuWatts}W"), Ui.Line(Loc.T("Oyun puanı"), r.gaming.ToString()), Ui.Line(Loc.T("İş puanı"), r.work.ToString()))); to.Add(l); if (software && r.boots && Game.Repairs.Bench.Powered) to.Add(Ui.Btn(Loc.T("Yazılım servisi"), () => Game.UI.Show(new SoftwareWindow()), "primary", "monitor"));
        }
        void Finish()
        {
            var s = B.State; if (B.Powered) B.PowerOff(); if (!s.PanelFastened) { Message(s.panelOn ? Loc.T("Kapağın vidalarını sıkmadan teslim olmaz.") : Loc.T("Kasa kapağı açık. Kapat ve vidala."), true); GameEvents.Play("hata"); MarkDirty(); return; } int score = m.Preview(out var t); bool ok = PcFactory.Fixed(s, Game.Db.Fault(m.Job.faultId).kind, Game.Db) && t.boots; Game.UI.Show(new FinishWindow(m.Job, score, t, ok ? null : Loc.T("Bildirilen arıza hâlâ duruyor!"), m.Finish));
        }
    }

    /// <summary>PC toplama tezgâhı arayüzü.</summary>
    public class AssemblyPanel : StationPanel
    {
        static readonly Tool[] All = { Tool.Hand, Tool.Screwdriver, Tool.Paste, Tool.Cloth }; readonly PCBuilderManager m = Game.Builder; PcBench B => m.Bench; string step;
        public AssemblyPanel() { B.Changed += MarkDirty; B.Message += Message; }
        protected override string TipText => B ? B.HoverText : null; public override void Leave() => m.Close();
        protected override void OnTick() { if (!B) return; ToolKeys(B, All); UpdateGauge(B); var n = m.NextStep(); if (n != step) MarkDirty(); }
        protected override void Build()
        {
            var j = m.Job; if (j == null || !B) return; var s = B.State; step = m.NextStep(); top.With(Title("cpu", j.Title, Loc.F($"{j.customer} · Bütçe {Fmt.Money(j.budget)}")), Ui.Grow(), B.Powered ? Ui.Btn(Loc.T("Bilgisayarı kapat"), () => { B.PowerOff(); MarkDirty(); }, "", "power") : Ui.Btn(Loc.T("Çalıştır ve benchmark yap"), Test, m.Report == null && s.PanelFastened ? "primary" : "", "power"), Ui.Btn(Loc.T("Teslime hazırla"), Finish, "primary", "check", m.Report != null && m.Report.boots), Ui.Btn("", AskLeave, "small", "close"));
            left.With(Ui.Box("card tip-card", Ui.Row(Ui.Icon("light", Ui.Orange, 26), Ui.Text(Loc.T("Sıradaki adım"), "b")), Ui.Text(step, "h3 wrap-t")), Ui.Text("“" + j.Request + "”", "quote"), JobInfo.Lines(j)); if (B.Tool is Tool.Paste or Tool.Cloth) left.Add(PasteGauge(B));
            right.Add(Ui.Text(Loc.T("Parçalar"), "h3")); var l = Ui.Scroll("aparca").Cls("grow"); foreach (var st in s.slots.Where(x => x.Filled)) { bool done = s.Screwed(st.slot) && (!s.NeedsCable(st.slot, Game.Db) || st.cable); l.Add(PartRow(st.part, PcState.SlotName(st.slot) + (done ? Loc.T(": tamam") : !s.Screwed(st.slot) ? Loc.T(": vida bekliyor") : Loc.T(": kablo bekliyor")), done ? "check" : "wrench", done ? Ui.Green : Ui.Orange)); } for (int i = 0; i < s.tray.Count; i++) { int n = i; var r = PartRow(s.tray[i].part, Loc.T("Tezgâhta, sürükle"), "hand", Ui.Teal); r.RemoveFromClassList("flat"); r.RegisterCallback<PointerDownEvent>(e => { if (e.button == 0) B.PickTray(n); }); l.Add(r); } right.Add(l);
            right.Add(Ui.Row(Ui.Icon("cable", Ui.Teal, 24), Ui.Text(Loc.T("Kablo düzeni"), "b"), Ui.Bar(s.cableTidy, Ui.Teal, "grow"))); right.Add(Ui.BtnWhy(Loc.T("Kabloları topla"), s.panelOn ? Loc.T("Kapak açıkken yapılır") : s.cableTidy >= 1 ? Loc.T("Tertemiz") : !s[Slot.Motherboard].cable ? Loc.T("Önce kabloları bağla") : null, B.TidyCables, "primary", "cable")); if (m.Report != null) right.Add(Ui.Btn(Loc.T("Son test raporu"), () => Game.UI.Show(new TestWindow(m.Report, true, s, j, true)), "small", "chart")); Tools(B, All);
        }
        static VisualElement PartRow(string id, string state, string icon, Color c) { var p = Game.Db.Product(id); return Ui.Box("pick flat", Ui.Thumb(p, 52), Ui.Col(Ui.Text(p.Title, "b"), Ui.Text(state, "muted")).Cls("grow"), Ui.Icon(icon, c, 22)); }
        void Test() { var r = m.Test(); Rebuild(); Game.UI.Show(new TestWindow(r, true, B.State, m.Job)); }
        void Finish()
        {
            if (B.Powered) B.PowerOff(); var s = B.State; if (!s.PanelFastened) { Message(Loc.T("Teslimden önce kapağı kapatıp vidalarını sık."), true); GameEvents.Play("hata"); MarkDirty(); return; } var t = PcTester.Run(s, Game.Db); int score = m.Score(t, out _); Game.UI.Show(new FinishWindow(m.Job, score, t, t.boots ? null : Loc.T("Bilgisayar açılmıyor!"), m.Finish));
        }
    }

    /// <summary>Setup tasarım odası arayüzü. Kartı odaya sürükle ya da + ile yerleştir.</summary>
    public class SetupPanel : StationPanel
    {
        readonly SetupDesignerManager m = Game.Setups; Category cat = Category.Desk; SetupBoard B => m.Board;
        public SetupPanel() { B.Changed += MarkDirty; } public override void Leave() => m.Close();
        protected override string TipText => B ? B.Problem : null;
        protected override void Build()
        {
            var j = m.Job; if (j == null || !B) return; var sc = m.Score(); top.With(Title("monitor", j.Title, Loc.F($"{j.customer} · Bütçe {Fmt.Money(j.budget)}")), Ui.Grow(), Ui.Box("chip light", Ui.Icon("money", Ui.Gold, 24), Ui.Text($"{Fmt.Money(m.Price)} / {Fmt.Money(j.budget)}", m.Price > j.budget ? "b bad" : "b")), Ui.Btn(Loc.T("Teslime hazırla"), () => Game.UI.Confirm(Loc.T("Setup hazır mı?"), Loc.F($"Puan {m.Score().total}/100. Eksik ürünler için {Fmt.Money(m.BuyCost)} harcanacak, müşteri {Fmt.Money(m.Price + m.Fee)} ödeyecek."), Loc.T("Hazır"), () => m.Finish()), "primary", "check"), Ui.Btn("", AskLeave, "small", "close"));
            var b = j.brief; var want = Ui.Box("row wrap", Ui.Badge(CategoryInfo.ToneName(b.tone)), b.wantsRgb ? Ui.Badge(Loc.T("RGB")) : null, b.minimal ? Ui.Badge(Loc.T("Sade")) : null, b.dualMonitor ? Ui.Badge(Loc.T("Çift monitör")) : null); foreach (var c in b.required) { bool has = j.items.Any(i => Game.Db.Product(i.id)?.category == c); want.Add(Ui.Badge((has ? "✓ " : "") + CategoryInfo.Name(c), has ? "green" : "gold")); }
            left.With(Ui.Text("“" + j.Request + "”", "quote"), want, Ui.Row(Ui.Text(Loc.T("Değerlendirme"), "h3"), Ui.Grow(), Ui.Text($"{sc.total}/100", "h2"))); foreach (var (n, got, max, note) in sc.rows) left.Add(Ui.Box("score", Ui.Row(Ui.Text(n, "b"), Ui.Grow(), Ui.Text($"{got}/{max}", "muted")), Ui.Bar(got / (float)max, got >= max * .8f ? Ui.Green : got >= max * .5f ? Ui.Gold : Ui.Red, "thin"), Ui.Text(note, "muted")));
            var cs = Ui.Box("row wrap"); foreach (var c in SetupDesignerManager.Categories) { var cc = c; if (!Game.Products.Available.Any(p => p.category == c)) continue; cs.Add(Ui.Btn(CategoryInfo.Name(c), () => { cat = cc; Ui.ForgetScroll("setup"); MarkDirty(); }, "small pill" + (cat == c ? " on" : ""))); } right.Add(cs); var l = Ui.Scroll("setup").Cls("grow");
            foreach (var p in Game.Products.Available.Where(p => p.category == cat).OrderBy(p => p.tone != b.tone).ThenBy(p => p.marketPrice)) { var pp = p; int d = Game.Inventory.Depot(p.id); var r = Ui.Box("pick", Ui.Thumb(p, 72), Ui.Col(Ui.Text(p.Title, "b"), Ui.Text(CategoryInfo.ToneName(p.tone) + (p.rgb ? Loc.T(" · RGB") : "") + (d > 0 ? Loc.F($" · Depoda {d}") : ""), p.tone == b.tone ? "good" : "muted"), Ui.Text(Fmt.Money(p.marketPrice), "price")).Cls("grow"), Ui.Btn("", () => { if (!B.QuickAdd(pp)) GameEvents.Notify(B.Problem ?? Loc.T("Uygun boş yer bulunamadı."), ToastKind.Bad); }, "small", "plus")); r.RegisterCallback<PointerDownEvent>(e => { if (e.button == 0 && !(e.target is Button)) B.StartNew(pp); }); l.Add(r); } right.Add(l);
            var sel = B.SelectedProduct; bottom.Add(Ui.Text(sel ? sel.Title : Loc.T("Kartı odaya sürükle. Sağ tuşla kamerayı çevir."), "tool-hint")); bottom.Add(Ui.Box("toolbar", Ui.Btn(Loc.T("Döndür (R)"), B.RotateSelected, "", "rotate", sel), Ui.Btn(Loc.T("Kaldır (X)"), B.RemoveSelected, "", "trash", sel), Ui.BtnWhy(Loc.T("Kabloları topla"), j.cableTidy >= 1 ? Loc.T("Kablolar tertemiz") : null, B.Tidy, "", "cable"), Ui.Btn(Loc.T("Görünümü sıfırla"), () => StationRoot.Current.ResetView(), "", "search")));
        }
    }
}
