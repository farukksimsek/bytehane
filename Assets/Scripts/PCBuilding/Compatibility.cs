using System;
using System.Collections.Generic;
using System.Linq;

namespace RigRepair
{
    /// <summary>Parça uyumluluk kuralları. Her kural tek başına test edilebilir; null = uyumlu.</summary>
    public static class Compatibility
    {
        public static string BoardCpu(PcPartDef mb, PcPartDef cpu) => mb == null || cpu == null || mb.socket == cpu.socket ? null
            : Loc.F($"Soket uyumsuz: işlemci {cpu.socket}, anakart {mb.socket}.");
        public static string BoardRam(PcPartDef mb, PcPartDef ram) => mb == null || ram == null || mb.ramType == ram.ramType ? null
            : Loc.F($"RAM türü uyumsuz: anakart {mb.ramType} istiyor, seçilen {ram.ramType}.");
        public static string CaseBoard(PcPartDef cs, PcPartDef mb) => cs == null || mb == null || mb.formFactor <= cs.formFactor ? null
            : Loc.F($"{PcPartDef.FormName(mb.formFactor)} anakart bu kasaya sığmaz (en fazla {PcPartDef.FormName(cs.formFactor)}).");
        public static string CaseGpu(PcPartDef cs, PcPartDef gpu) => cs == null || gpu == null || gpu.sizeMm <= cs.maxGpuMm ? null
            : Loc.F($"Ekran kartı kasaya sığmıyor: {gpu.sizeMm} mm > {cs.maxGpuMm} mm.");
        public static string CaseCooler(PcPartDef cs, PcPartDef cooler) => cs == null || cooler == null || cooler.sizeMm <= cs.maxCoolerMm ? null
            : Loc.F($"Soğutucu çok yüksek: {cooler.sizeMm} mm > {cs.maxCoolerMm} mm.");
        public static string CpuCooler(PcPartDef cpu, PcPartDef cooler)
        {
            if (cpu == null || cooler == null) return null;
            if (Array.IndexOf(cooler.supportedSockets, cpu.socket) < 0) return Loc.F($"Soğutucu {cpu.socket} soketini desteklemiyor.");
            return cooler.watts < cpu.watts ? Loc.F($"Soğutucu yetersiz: {cpu.watts}W işlemci için {cooler.watts}W kapasite.") : null;
        }

        public static int LoadWatts(IEnumerable<PcPartDef> parts)
        {
            int w = 45;
            foreach (var p in parts)
                if (p != null && p.category is Category.Cpu or Category.Gpu) w += p.watts;
                else if (p != null && p.category is Category.Ram or Category.Fan or Category.Ssd or Category.Hdd) w += 5;
            return w;
        }
        public static int RecommendedPsu(int load) => (int)Math.Ceiling(load * 1.25 / 50) * 50;

        /// <summary>Seçilen parça listesinin tüm sorunlarını döndürür (eksikler dahil değil).</summary>
        public static List<string> Check(IReadOnlyCollection<PcPartDef> parts)
        {
            PcPartDef G(Category c) => parts.FirstOrDefault(p => p != null && p.category == c);
            var r = new List<string>();
            void Add(string s) { if (s != null) r.Add(s); }
            var mb = G(Category.Motherboard); var cpu = G(Category.Cpu); var cs = G(Category.Case); var gpu = G(Category.Gpu);
            var cooler = G(Category.Cooler); var psu = G(Category.Psu);
            Add(BoardCpu(mb, cpu));
            foreach (var ram in parts.Where(p => p != null && p.category == Category.Ram).Distinct()) Add(BoardRam(mb, ram));
            int sticks = parts.Count(p => p != null && p.category == Category.Ram);
            if (mb != null && sticks > mb.ramSlots) r.Add(Loc.F($"Anakartta {mb.ramSlots} RAM yuvası var, {sticks} modül seçildi."));
            Add(CaseBoard(cs, mb)); Add(CaseGpu(cs, gpu)); Add(CaseCooler(cs, cooler)); Add(CpuCooler(cpu, cooler));
            int fans = parts.Count(p => p != null && p.category == Category.Fan);
            if (cs != null && fans > Math.Min(2, cs.fanSlots)) r.Add(Loc.F($"Kasaya en fazla {Math.Min(2, cs.fanSlots)} ek fan takılabilir."));
            if (psu != null)
            {
                int load = LoadWatts(parts);
                if (psu.watts < load * 1.15f) r.Add(Loc.F($"Güç kaynağı yetersiz: yaklaşık {RecommendedPsu(load)}W gerekli, seçilen {psu.watts}W."));
            }
            if (cpu != null && gpu == null && !cpu.integratedGraphics) r.Add(Loc.T("Bu işlemcide dahili grafik yok; ekran kartı gerekli."));
            return r;
        }

        public static readonly Category[] Required = { Category.Case, Category.Motherboard, Category.Cpu, Category.Cooler, Category.Ram, Category.Ssd, Category.Psu };
        public static List<string> Missing(IReadOnlyCollection<PcPartDef> parts) =>
            Required.Where(c => !parts.Any(p => p != null && p.category == c)).Select(CategoryInfo.Name).ToList();
    }
}
