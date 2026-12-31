using System.Collections.Generic;
using System.Linq;

namespace RigRepair
{
    /// <summary>Servise gelen bilgisayarları üretir ve arızayı gerçek parça durumuna işler.</summary>
    public static class PcFactory
    {
        static readonly string[] BadApps = { "SüperHızlandırıcı 3000", "BedavaOyunIndir", "ToolbarPlus", "KuponAvcısı", "SistemDoktoruPro", "GizliMadenci" };

        /// <summary>Verilen parçalardan, eksiksiz takılı sağlam bir bilgisayar.</summary>
        public static PcState Assemble(IEnumerable<PcPartDef> parts, GameDatabase db)
        {
            var l = parts.ToList(); PcPartDef G(Category c) => l.Find(p => p.category == c); var s = PcState.Empty(G(Category.Case).id); void Set(Slot k, PcPartDef p) { if (p) s[k].part = p.id; }
            Set(Slot.Motherboard, G(Category.Motherboard)); Set(Slot.Cpu, G(Category.Cpu)); Set(Slot.Cooler, G(Category.Cooler)); Set(Slot.Psu, G(Category.Psu)); Set(Slot.Gpu, G(Category.Gpu)); Set(Slot.Ssd, G(Category.Ssd) ? G(Category.Ssd) : G(Category.Hdd));
            var rams = l.Where(p => p.category == Category.Ram).ToList(); var order = new[] { Slot.RamA2, Slot.RamB2, Slot.RamA1, Slot.RamB1 }; for (int i = 0; i < rams.Count && i < 4; i++) Set(order[i], rams[i]);
            var fans = l.Where(p => p.category == Category.Fan).ToList(); if (fans.Count > 0) Set(Slot.FanRear, fans[0]); if (fans.Count > 1) Set(Slot.FanFront, fans[1]); s.paste = .5f; s.AssembleAll(db); return s;
        }

        public static PcState Random(GameDatabase db, int level)
        {
            var parts = db.products.OfType<PcPartDef>().Where(p => p.unlockLevel <= System.Math.Max(3, level + 1)).ToList(); int budget = Rng.Range(26000, 34000 + level * 5000); BuildAdvisor.Result r = null;
            for (int i = 0; i < 4 && r == null; i++) r = BuildAdvisor.Best(Rng.Chance(.5f) ? Purpose.Gaming1080 : Purpose.Student, budget + i * 9000, parts.Where(p => p.category is Category.Ram or Category.Case or Category.Ssd || Rng.Chance(.75f)));
            r ??= BuildAdvisor.Best(Purpose.Gaming1080, 90000, parts); var list = r.parts; var fan = db.Parts(Category.Fan).OrderBy(f => f.marketPrice).First(); list.Add(fan); if (Rng.Chance(.5f)) list.Add(fan);
            // Ucuz kasa çeşitliliği
            var cases = db.Parts(Category.Case).Where(c => c.quality <= 3 && Compatibility.CaseBoard(c, list.Find(p => p.category == Category.Motherboard)) == null && Compatibility.CaseGpu(c, list.Find(p => p.category == Category.Gpu)) == null && Compatibility.CaseCooler(c, list.Find(p => p.category == Category.Cooler)) == null).ToList();
            if (cases.Count > 0) { list.RemoveAll(p => p.category == Category.Case); list.Add(Rng.Pick(cases)); }
            var s = Assemble(list, db); s.dustBoard = Rng.Range(.02f, .18f); s.dustCooler = Rng.Range(.02f, .18f); s.dustFan = Rng.Range(.02f, .15f); s.dustGpu = Rng.Range(.02f, .15f); return s;
        }

        public static void Apply(PcState s, FaultKind k, GameDatabase db)
        {
            switch (k)
            {
                case FaultKind.DeadPsu: s[Slot.Psu].faulty = true; break;
                case FaultKind.WeakPsu:
                    EnsureGpu(s, db); var weak = db.Parts(Category.Psu).OrderBy(p => p.watts).First(); s[Slot.Psu].part = weak.id;
                    if (weak.watts >= Load(s, db) * 1.1f)
                    {   // Sistem bu PSU'ya hafif geliyorsa müşterinin "yeni taktığı" daha güçlü kartı ekle; sığmıyorsa kasa da ona uygun olsun.
                        foreach (var g in db.Parts(Category.Gpu).OrderBy(x => x.marketPrice)) { s[Slot.Gpu].part = g.id; if (weak.watts < Load(s, db) * 1.1f) break; }
                        var need = s.Part(Slot.Gpu, db); if (Compatibility.CaseGpu(db.Part(s.caseId), need) != null) s.caseId = db.Parts(Category.Case).Where(c => Compatibility.CaseGpu(c, need) == null && Compatibility.CaseBoard(c, s.Part(Slot.Motherboard, db)) == null && Compatibility.CaseCooler(c, s.Part(Slot.Cooler, db)) == null).OrderBy(c => c.marketPrice).First().id;
                        s[Slot.Gpu].screws = PcState.ScrewMask(Slot.Gpu); s[Slot.Gpu].cable = s.NeedsCable(Slot.Gpu, db);
                    }
                    break;
                case FaultKind.BadRam: s[Rng.Chance(.5f) && s.Has(Slot.RamB2) ? Slot.RamB2 : Slot.RamA2].faulty = true; break;
                case FaultKind.SingleRam: foreach (var r in s.RamSlots()) if (r != Slot.RamA2) s[r].part = ""; var mb = s.Part(Slot.Motherboard, db); s[Slot.RamA2].part = db.Parts(Category.Ram).Where(p => p.ramType == mb.ramType).OrderBy(p => p.capacityGb).ThenBy(p => p.marketPrice).First().id; break;
                case FaultKind.BadSsd: s[Slot.Ssd].faulty = true; break;
                case FaultKind.BadGpu: EnsureGpu(s, db); s[Slot.Gpu].faulty = true; break;
                case FaultKind.LooseGpu: EnsureGpu(s, db); s[Slot.Gpu].loose = true; break;
                case FaultKind.DryPaste: s.oldPaste = 1; s.paste = 0; break;
                case FaultKind.Dust: s.dustBoard = Rng.Range(.8f, 1f); s.dustCooler = Rng.Range(.85f, 1f); s.dustFan = Rng.Range(.8f, 1f); s.dustGpu = Rng.Range(.75f, 1f); break;
                case FaultKind.BadFan: s[Slot.FanRear].faulty = true; break;
                case FaultKind.Malware: s.driversOld = true; foreach (var a in BadApps.OrderBy(_ => Rng.Value).Take(3)) s.malware.Add(a); break;
                case FaultKind.SlowDisk: s[Slot.Ssd].part = db.Parts(Category.Hdd).First().id; break;
            }
        }
        static int Load(PcState s, GameDatabase db) => Compatibility.LoadWatts(s.slots.Where(x => x.Filled).Select(x => db.Part(x.part)));
        static void EnsureGpu(PcState s, GameDatabase db)
        {
            if (s.Has(Slot.Gpu)) return; var g = db.Parts(Category.Gpu).Where(x => x.watts > 75 && Compatibility.CaseGpu(db.Part(s.caseId), x) == null).OrderBy(x => x.marketPrice).First(); s[Slot.Gpu].part = g.id; s[Slot.Gpu].screws = 1; s[Slot.Gpu].cable = s.NeedsCable(Slot.Gpu, db);
            int load = Load(s, db); if (s.Part(Slot.Psu, db).watts < load * 1.15f) s[Slot.Psu].part = db.Parts(Category.Psu).Where(p => p.watts >= load * 1.15f).OrderBy(p => p.watts).First().id;
        }

        /// <summary>Arızanın fiilen giderilip giderilmediği.</summary>
        public static bool Fixed(PcState s, FaultKind k, GameDatabase db) => k switch
        {
            FaultKind.DeadPsu => s.Has(Slot.Psu) && !s[Slot.Psu].faulty, FaultKind.WeakPsu => s.Has(Slot.Psu) && s.Part(Slot.Psu, db).watts >= Load(s, db) * 1.1f, FaultKind.BadRam => s.RamCount() > 0 && s.RamSlots().All(r => !s[r].faulty),
            FaultKind.SingleRam => s.RamSlots().Where(s.Has).Sum(r => db.Part(s[r].part).capacityGb) >= 16, FaultKind.BadSsd => s.Has(Slot.Ssd) && !s[Slot.Ssd].faulty, FaultKind.BadGpu => s.Has(Slot.Gpu) && !s[Slot.Gpu].faulty, FaultKind.LooseGpu => s.Has(Slot.Gpu) && !s[Slot.Gpu].loose,
            FaultKind.DryPaste => s.oldPaste <= .15f && s.paste >= .3f, FaultKind.Dust => System.Math.Max(System.Math.Max(s.dustBoard, s.dustCooler), System.Math.Max(s.dustFan, s.dustGpu)) <= .3f, FaultKind.BadFan => !s[Slot.FanRear].faulty && s.Has(Slot.FanRear), FaultKind.Malware => s.malware.Count == 0 && !s.driversOld, _ => s.Has(Slot.Ssd) && s.Part(Slot.Ssd, db).category == Category.Ssd
        };
    }
}
