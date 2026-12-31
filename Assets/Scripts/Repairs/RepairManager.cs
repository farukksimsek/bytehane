using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RigRepair
{
    /// <summary>Tamir oturumu: teşhis, parça alma, test ve teslim.</summary>
    public class RepairManager : GameSystem
    {
        public JobData Job { get; private set; }
        public PcBench Bench { get; private set; }
        public TestReport Report { get; private set; }
        FaultDef Fault => Game.Db.Fault(Job.faultId);

        public void Open(JobData j)
        {
            if (j.assignedTo != 0) { GameEvents.Notify(Loc.T("Bu işle teknik uzman ilgileniyor."), ToastKind.Info); return; }
            Job = j; Report = null; j.status = JobStatus.InProgress; Game.Manager.EnterStation("Workshop", root => { Bench = PcBench.Create(root, j.pc); Game.UI.OpenRepair(); });
        }

        /// <summary>Teşhis listesi; Arıza Tespiti becerisi yanlış seçenekleri eler.</summary>
        public List<FaultDef> DiagnosisOptions()
        {
            var all = Game.Db.faults.Where(f => f.unlockLevel <= Game.State.shopLevel || f.id == Job.faultId || f.id == Job.secondFaultId).ToList(); var wrong = all.Where(f => f.id != Job.faultId && f.id != Job.secondFaultId).OrderBy(f => (f.id.GetHashCode() ^ Job.id * 7919) & 0xffff).Take(Game.Progress.Skill(SkillId.Diagnosis) + (Game.Upgrades.Has(EquipmentEffect.Diagnose) ? 2 : 0)).ToList(); all.RemoveAll(wrong.Contains); return all;
        }
        public bool DiagnosisRight => Job.diagnosis == Job.faultId || Job.diagnosis != "" && Job.diagnosis == Job.secondFaultId;
        public bool Diagnose(FaultDef f)
        {
            Job.diagnosis = f.id; Job.diagnosisTries++; bool ok = DiagnosisRight; if (ok) { Game.Progress.UseSkill(SkillId.Diagnosis, Job.diagnosisTries == 1 ? 14 : 6); GameEvents.Play("temiz"); } else GameEvents.Play("hata"); return ok;
        }

        /// <summary>Bu bilgisayara takılabilecek satın alınabilir parçalar.</summary>
        public IEnumerable<PcPartDef> Replacements(Category c)
        {
            var s = Job.pc; var mb = s.Part(Slot.Motherboard, Game.Db); var cs = Game.Db.Part(s.caseId); var cpu = s.Part(Slot.Cpu, Game.Db);
            return Game.Db.Parts(c).Where(p => (Game.Products.Unlocked(p) || Game.Inventory.Depot(p.id) > 0) && c switch { Category.Ram => Compatibility.BoardRam(mb, p) == null, Category.Gpu => Compatibility.CaseGpu(cs, p) == null, Category.Cooler => Compatibility.CpuCooler(cpu, p) == null && Compatibility.CaseCooler(cs, p) == null, _ => true }).OrderBy(p => p.marketPrice);
        }
        public static readonly Category[] PartCategories = { Category.Ram, Category.Ssd, Category.Gpu, Category.Psu, Category.Fan, Category.Cooler };

        public bool BuyPart(ProductDef p)
        {
            if (Job.pc.tray.Count >= 12) { GameEvents.Notify(Loc.T("Tezgâhta yer kalmadı."), ToastKind.Bad); return false; }
            int cost = Game.Inventory.TakeForJob(p); if (cost < 0) return false; Job.partsUsed.Add(p.id); Job.partsCharge += p.marketPrice; Job.partsCost += cost; Bench.AddToTray(p.id); GameEvents.Play("koli"); return true;
        }

        public TestReport Test() { Report = Bench.PowerOn(); return Report; }

        /// <summary>Müşterinin zararlı uygulamalarını kaldırma ekranı buradan çalışır.</summary>
        public bool RemoveApp(string name)
        {
            if (Job.pc.malware.Remove(name)) { GameEvents.Play("temiz"); Game.Progress.UseSkill(SkillId.Diagnosis, 2); return true; } Job.pc.mistakes++; GameEvents.Play("hata"); return false;
        }
        public void UpdateDrivers() { Job.pc.driversOld = false; GameEvents.Play("temiz"); }
        static readonly string[] GoodApps = { "Güvenlik Merkezi", "Ses Yöneticisi", "Ekran Kartı Paneli", "Yazıcı Hizmeti", "Takvim", "Bulut Yedekleme" };
        public List<string> AppList() { var l = GoodApps.Concat(Job.pc.malware).ToList(); return l.OrderBy(a => (a.GetHashCode() ^ Job.id * 104729) & 0xffff).ToList(); }

        void ReturnUnused()
        {
            var s = Job.pc; for (int i = s.tray.Count - 1; i >= 0; i--)
            { var t = s.tray[i]; if (t.faulty || !Job.partsUsed.Contains(t.part)) continue; var p = Game.Db.Product(t.part); Job.partsUsed.Remove(t.part); Job.partsCharge -= p.marketPrice; Job.partsCost = Mathf.Max(0, Job.partsCost - p.buyPrice); Game.State.Stock(p.id).depot++; s.tray.RemoveAt(i); }
        }

        public int Preview(out TestReport t)
        {
            t = PcTester.Run(Job.pc, Game.Db); float q = Job.partsUsed.Count == 0 ? 3 : (float)Job.partsUsed.Average(i => Game.Db.Product(i).quality); int score = Game.Upgrades.CareBonus(JobManager.RepairScore(Job, t, DiagnosisRight, Mathf.Max(0, Job.diagnosisTries - 1), q, Game.Jobs.Late(Job)), t.boots);
            return PcFactory.Fixed(Job.pc, Fault.kind, Game.Db) ? score : Mathf.Min(score, 35); // Bildirilen arıza duruyorsa iş başarılı sayılmaz.
        }

        public void Finish()
        {
            ReturnUnused(); int score = Preview(out var t); if (PcFactory.Fixed(Job.pc, Fault.kind, Game.Db) && t.boots) { Game.Progress.UseSkill(SkillId.PartSwap, Job.partsUsed.Count > 0 ? 12 : 4); if (Job.secondFaultId != "" || Fault.difficulty >= 3) Game.Progress.UseSkill(SkillId.AdvancedRepair, 14); } var j = Job; Close(); Game.Jobs.MarkReady(j, score); GameEvents.RaiseStock(); Game.Manager.Autosave();
        }
        public void Close() { if (Bench) Bench.PowerOff(); Bench = null; Job = null; Game.Manager.ExitStation(); }

        /// <summary>Teknik uzmanın oyuncu olmadan bitirdiği iş.</summary>
        public void AutoComplete(JobData j, int skill)
        {
            foreach (var id in new[] { j.faultId, j.secondFaultId })
            {
                var f = Game.Db.Fault(id); if (!f || !f.needsPart) continue; Job = j; var p = Replacements(f.partCategory).Where(x => f.kind != FaultKind.WeakPsu || x.watts >= 650).FirstOrDefault(); Job = null; if (!p) continue;
                int c = Game.Inventory.JobPartCost(p); if (c > Game.State.money) { j.autoProgress = .9f; return; } j.partsCost += Game.Inventory.TakeForJob(p); j.partsCharge += p.marketPrice;
            }
            Game.Jobs.MarkReady(j, Mathf.Clamp(62 + skill * 7 + Rng.Range(-6, 7), 0, 100));
        }
    }
}
