using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace RigRepair
{
    /// <summary>Monitör görünümlü açılış ve benchmark ekranı. Satırlar sırayla belirir.</summary>
    public class TestWindow : UiWindow
    {
        readonly TestReport r; readonly bool bench; readonly PcState s; readonly JobData j; float t; int shown; readonly List<(string text, string cls)> lines = new(); VisualElement log, result; ScrollView scroll; bool done; readonly bool skip;
        public TestWindow(TestReport r, bool bench, PcState s, JobData j, bool skip = false) : base(bench ? Loc.T("Benchmark") : Loc.T("Açılış testi"), "monitor", "w-m") { this.r = r; this.bench = bench; this.s = s; this.j = j; this.skip = skip; Script(); }
        void Script()
        {
            void L(string x, string c = "") => lines.Add((x, c)); if (r.post == "GÜÇ YOK") { foreach (var i in r.issues) L(i.symptom, "bad"); return; } var cpu = s.Part(Slot.Cpu, Game.Db); L("RIG BIOS v4.2"); if (cpu) L(Loc.T("İşlemci: ") + cpu.Title); int ram = s.RamSlots().Where(s.Has).Sum(x => Game.Db.Part(s[x].part).capacityGb); L(Loc.F($"Bellek: {ram} GB")); if (r.post == "POST HATASI") { foreach (var i in r.issues.Where(i => i.fatal)) L(i.symptom, "bad"); return; }
            var gpu = s.Part(Slot.Gpu, Game.Db); L(Loc.T("Görüntü: ") + (gpu ? gpu.Title : Loc.T("Dahili grafik"))); var d = s.Part(Slot.Ssd, Game.Db); L(Loc.T("Disk: ") + (d ? d.Title : Loc.T("bulunamadı"))); if (!r.boots) { foreach (var i in r.issues.Where(i => i.fatal)) L(i.symptom, "bad"); return; }
            L(Loc.T("Sistem yükleniyor…")); L(Loc.T("Masaüstü hazır."), "good"); if (bench) { L(Loc.T("Isı testi çalışıyor…")); L(Loc.F($"İşlemci {r.cpuTemp}°C") + (r.gpuTemp > 0 ? Loc.F($", ekran kartı {r.gpuTemp}°C") : ""), r.cpuTemp >= 88 ? "bad" : "good"); L(Loc.T("Oyun testi çalışıyor…")); L(Loc.T("İş testi çalışıyor…")); } foreach (var i in r.issues) L(i.symptom, "warn-t"); if (r.issues.Count == 0) L(Loc.T("Bütün testler geçti."), "good");
        }
        protected override void Build()
        {
            log = Ui.Col(); scroll = Ui.Scroll(null, log); result = Ui.Box("bench"); body.Add(Ui.Box("screen", scroll.Cls("grow"), result)); for (int i = 0; i < shown; i++) Line(i); if (skip) { while (shown < lines.Count) Line(shown++); done = true; } if (done) Result(); foot.With(Ui.Grow(), Ui.Btn(Loc.T("Kapat"), Close, "primary"));
        }
        void Line(int i) => log.Add(Ui.Text("> " + lines[i].text, "term " + lines[i].cls));
        protected override void OnTick()
        {
            if (done) return; t += Time.unscaledDeltaTime; if (t < (shown < 2 ? .35f : .24f)) return; t = 0; if (shown < lines.Count) { Line(shown++); GameEvents.Play("tus"); scroll.scrollOffset = new Vector2(0, 9999); return; } done = true; Result(); GameEvents.Play(r.Healthy ? "temiz" : "hata");
        }
        void Result()
        {
            if (!bench || !r.boots) return; void G(string n, int v, float max) => result.Add(Ui.Box("bench-row", Ui.Text(n, "term w200"), Ui.Bar(v / max, Ui.Teal, "grow big"), Ui.Text(v.ToString(), "term val"))); G(Loc.T("Oyun puanı"), r.gaming, 130); G(Loc.T("İş puanı"), r.work, 130); if (r.fps1080 > 0) result.Add(Ui.Text(Loc.F($"1080p {r.fps1080} FPS   ·   1440p {r.fps1440} FPS   ·   4K {r.fps4k} FPS"), "term")); if (j == null) return; float p = PcTester.PurposeScore(j.purpose, r.gaming, r.work); bool ok = p >= j.targetScore; result.Add(Ui.Text(Loc.F($"{CategoryInfo.PurposeName(j.purpose)}: {p:0} puan, istenen {j.targetScore}. ") + (ok ? Loc.T("Hedef tamam!") : Loc.T("Hedefin altında.")), "term " + (ok ? "good" : "bad")));
        }
    }

    /// <summary>Zararlı uygulamaları bulup kaldırma ve sürücü güncelleme.</summary>
    public class SoftwareWindow : UiWindow
    {
        readonly RepairManager m = Game.Repairs; List<string> apps; readonly HashSet<string> safe = new(); float update = -1; VisualElement bar;
        public SoftwareWindow() : base(Loc.T("Yazılım servisi"), "monitor", "w-m") { apps = m.AppList(); }
        protected override void Build()
        {
            var s = m.Job.pc; body.Add(Ui.Text(Loc.T("Yüklü uygulamalar: şüpheli olanları kaldır. Gerekli bir uygulamayı silmeye kalkmak puan düşürür."), "p muted")); var g = Ui.Box("grid"); foreach (var a in apps) { var aa = a; bool cpu = s.malware.Contains(a); g.Add(Ui.Box("card app", Ui.Row(Ui.Icon(safe.Contains(a) ? "check" : "box", Ui.Teal, 26), Ui.Col(Ui.Text(Loc.T(a), "b"), Ui.Text(Loc.F($"İşlemci kullanımı %{(cpu ? 18 + a.Length : 1 + a.Length % 4)}"), "muted")).Cls("grow"), Ui.Btn(Loc.T("Kaldır"), () => { if (m.RemoveApp(aa)) { apps.Remove(aa); GameEvents.Notify(Loc.F($"{Loc.T(aa)} kaldırıldı."), ToastKind.Good); } else { safe.Add(aa); GameEvents.Notify(Loc.F($"{Loc.T(aa)} gerekli bir uygulama, kaldırılmadı."), ToastKind.Bad); } MarkDirty(); }, "small", "trash", !safe.Contains(a))))); }
            body.Add(Ui.Scroll("uyg", g).Cls("grow")); bar = null; if (update >= 0 && s.driversOld) { bar = Ui.Bar(update, Ui.Teal, "big"); body.Add(Ui.Box("card", Ui.Text(Loc.T("Sürücüler güncelleniyor…"), "b"), bar)); } bool clean = s.malware.Count == 0; foot.With(Ui.Text(clean && !s.driversOld ? Loc.T("Sistem temiz ve güncel.") : Loc.F($"{s.malware.Count} şüpheli uygulama kaldı.") + (s.driversOld ? Loc.T(" Sürücüler eski.") : ""), clean && !s.driversOld ? "good" : "muted"), Ui.Grow(), Ui.BtnWhy(Loc.T("Sürücüleri güncelle"), s.driversOld ? null : Loc.T("Sürücüler güncel"), () => { if (update < 0) update = 0; MarkDirty(); }, "primary", "rotate"), Ui.Btn(Loc.T("Bitti"), Close));
        }
        protected override void OnTick() { if (update < 0 || !m.Job.pc.driversOld) return; update += Time.unscaledDeltaTime * .45f; if (bar != null) bar[0].style.width = Length.Percent(Mathf.Min(1, update) * 100); if (update >= 1) { m.UpdateDrivers(); MarkDirty(); } }
        public override void RequestClose() { if (Game.Repairs.Bench) Game.Repairs.Test(); Close(); Game.UI.Station?.MarkDirty(); }
    }

    /// <summary>İşin teslim öncesi değerlendirmesi.</summary>
    public class FinishWindow : UiWindow
    {
        readonly JobData j; readonly int score; readonly TestReport t; readonly string warn; readonly Action ok;
        public FinishWindow(JobData j, int score, TestReport t, string warn, Action ok) : base(Loc.T("Teslim öncesi kontrol"), "check", "w-s2") { this.j = j; this.score = score; this.t = t; this.warn = warn; this.ok = ok; }
        protected override void Build()
        {
            body.Add(Ui.Box("center", Ui.Stars(JobManager.Stars(score), 44), Ui.Text($"{score}/100", "h1"))); if (warn != null) body.Add(Ui.Box("card badcard", Ui.Row(Ui.Icon("warn", Ui.Red, 28), Ui.Text(warn, "h3")))); foreach (var i in t.issues.Take(4)) body.Add(Ui.Row(Ui.Icon("warn", Ui.Orange, 22), Ui.Text(i.symptom, "p grow"))); if (j.type == JobType.Repair && !Game.Repairs.DiagnosisRight) body.Add(Ui.Row(Ui.Icon("search", Ui.Orange, 22), Ui.Text(Loc.T("Teşhis işaretlenmedi ya da yanlış (-18 puan)."), "p grow")));
            int price = j.fee + j.partsCharge; body.Add(Ui.Box("lines", Ui.Line(Loc.T("İşçilik"), Fmt.Money(j.fee)), Ui.Line(Loc.T("Parçalar"), Fmt.Money(j.partsCharge)), Ui.Line(Loc.T("Müşterinin bütçesi"), Fmt.Money(j.budget), price > j.budget ? "bad" : "good"))); foot.With(Ui.Btn(Loc.T("Çalışmaya devam et"), Close), Ui.Grow(), Ui.Btn(Loc.T("Teslime hazırla"), () => { Close(); ok(); }, warn == null ? "primary" : "danger", "check"));
        }
    }
}
