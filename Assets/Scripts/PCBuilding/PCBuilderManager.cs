using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RigRepair
{
    /// <summary>PC toplama oturumu: parça seçimi, montaj, benchmark ve teslim.</summary>
    public class PCBuilderManager : GameSystem
    {
        public JobData Job { get; private set; }
        public PcBench Bench { get; private set; }
        public TestReport Report { get; private set; }

        public void Open(JobData j) { Job = j; Report = null; if (j.HasPc) EnterAssembly(); else Game.UI.OpenPartSelect(j); }

        public static List<PcPartDef> Resolve(IEnumerable<string> ids) => ids.Select(i => Game.Db.Part(i)).Where(p => p).ToList();
        public int Fee(IEnumerable<PcPartDef> parts) => Mathf.RoundToInt(BuildAdvisor.Fee(parts.Sum(p => p.marketPrice), Game.Progress.Skill(SkillId.Assembly)) / 50) * 50;
        public float Estimate(IReadOnlyCollection<PcPartDef> parts, Purpose purpose)
        {
            var cpu = parts.FirstOrDefault(p => p.category == Category.Cpu); if (!cpu) return 0; var rams = parts.Where(p => p.category == Category.Ram).ToList(); var (g, w) = PcTester.Score(cpu, parts.FirstOrDefault(p => p.category == Category.Gpu), rams.Sum(r => r.capacityGb), rams.Count >= 2, parts.FirstOrDefault(p => p.category == Category.Ssd)); return PcTester.PurposeScore(purpose, g, w);
        }

        /// <summary>Seçilen parçaları depodan/kuryeden alır ve montaja başlar.</summary>
        public bool Confirm(JobData j, List<PcPartDef> parts)
        {
            if (Compatibility.Missing(parts).Count > 0 || Compatibility.Check(parts).Count > 0) return false; int n = Mathf.Max(1, j.quantity); int need = 0; foreach (var g in parts.GroupBy(p => p)) { int want = g.Count() * n, own = Mathf.Min(want, Game.Inventory.Depot(g.Key.id)); need += (want - own) * Mathf.RoundToInt(g.Key.buyPrice * (1 + Game.Cfg.expressMarkup)); }
            if (need > Game.State.money) { GameEvents.Notify(Loc.F($"Eksik parçalar için {Fmt.Money(need)} gerekiyor."), ToastKind.Bad); GameEvents.Play("hata"); return false; }
            j.partsCost = 0; foreach (var p in parts) for (int i = 0; i < n; i++) j.partsCost += Mathf.Max(0, Game.Inventory.TakeForJob(p));
            j.chosen = parts.Select(p => p.id).ToList(); j.partsCharge = parts.Sum(p => p.marketPrice); j.fee = Fee(parts); j.pc = PcState.Empty(parts.First(p => p.category == Category.Case).id); foreach (var p in parts.Where(p => p.category != Category.Case)) j.pc.tray.Add(new SlotState { part = p.id }); j.status = JobStatus.InProgress; Job = j; Game.Manager.Autosave(); EnterAssembly(); return true;
        }

        void EnterAssembly() => Game.Manager.EnterStation("PCAssembly", root => { Bench = PcBench.Create(root, Job.pc); Game.UI.OpenAssembly(); });

        /// <summary>Sıradaki montaj adımı; oyuncuya rehberlik eder.</summary>
        public string NextStep()
        {
            var s = Job.pc; var db = Game.Db; bool T(Category c) => s.tray.Any(t => db.Product(t.part).category == c); string Fast(Slot x) => !s.Screwed(x) ? Loc.F($"{PcState.SlotName(x)} vidalarını sık.") : null; if (s.panelOn) return s.PanelFastened ? Loc.T("Bilgisayarı çalıştırıp benchmark yap.") : Loc.T("Kapak vidalarını sık.");
            if (!s.Has(Slot.Motherboard)) return Loc.T("Anakartı kasaya yerleştir."); if (Fast(Slot.Motherboard) is { } a) return a; if (!s.Has(Slot.Cpu)) return Loc.T("İşlemciyi sokete tak."); if (!s.Has(Slot.Cooler) && s.paste < PcBench.PasteRange.min) return Loc.T("İşlemciye termal macun sür."); if (!s.Has(Slot.Cooler)) return Loc.T("Soğutucuyu işlemcinin üzerine oturt."); if (Fast(Slot.Cooler) is { } b) return b;
            if (T(Category.Ram)) return s.RamCount() == 0 ? Loc.T("İlk RAM'i A2 yuvasına tak.") : Loc.T("Sonraki RAM'i B2 yuvasına tak (çift kanal)."); if (T(Category.Ssd)) return Loc.T("SSD'yi M.2 yuvasına tak."); if (s.Has(Slot.Ssd) && Fast(Slot.Ssd) is { } c) return c; if (!s.Has(Slot.Psu)) return Loc.T("Güç kaynağını yerleştir."); if (Fast(Slot.Psu) is { } d) return d; if (T(Category.Fan)) return Loc.T("Kasa fanlarını tak."); if (T(Category.Gpu)) return Loc.T("Ekran kartını PCIe yuvasına tak."); if (s.Has(Slot.Gpu) && Fast(Slot.Gpu) is { } e) return e;
            foreach (var st in s.slots) if (s.NeedsCable(st.slot, db) && !st.cable) return Loc.F($"{PcState.SlotName(st.slot)} kablosunu bağla."); return s.cableTidy < 1 ? Loc.T("İstersen kabloları topla, sonra yan kapağı kapat.") : Loc.T("Yan kapağı kapat.");
        }

        public TestReport Test() { Report = Bench.PowerOn(); return Report; }
        public int Score(TestReport t, out float perf) { perf = PcTester.PurposeScore(Job.purpose, t.gaming, t.work); bool rgb = Job.chosen.Any(i => Game.Db.Product(i).rgb); return Game.Upgrades.CareBonus(JobManager.BuildScore(Job, t, perf, rgb, Game.Jobs.Late(Job)), t.boots); }

        public void Finish()
        {
            var j = Job; int n = Mathf.Max(1, j.quantity); for (int i = j.pc.tray.Count - 1; i >= 0; i--) { var p = Game.Db.Product(j.pc.tray[i].part); j.partsCharge -= p.marketPrice; j.partsCost -= p.buyPrice * n; j.chosen.Remove(p.id); Game.State.Stock(p.id).depot += n; j.pc.tray.RemoveAt(i); }
            int s = Score(PcTester.Run(j.pc, Game.Db), out _); Game.Progress.UseSkill(SkillId.Assembly, 22); Close(); Game.Jobs.MarkReady(j, s); GameEvents.RaiseStock(); Game.Manager.Autosave();
        }
        public void Close() { if (Bench) Bench.PowerOff(); Bench = null; Job = null; Game.Manager.ExitStation(); }
    }
}
