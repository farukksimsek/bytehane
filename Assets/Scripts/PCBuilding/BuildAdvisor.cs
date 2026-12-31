using System.Collections.Generic;
using System.Linq;

namespace RigRepair
{
    /// <summary>Verilen bütçe ve amaç için uyumlu en iyi sistemi arar. Sipariş hedefleri buradan türediği için her sipariş yapılabilir.</summary>
    public static class BuildAdvisor
    {
        public class Result { public List<PcPartDef> parts = new(); public float score; public int price; }

        public static float Fee(int partsPrice, int assemblySkill) => (500 + partsPrice * .06f) * (1 + assemblySkill * .05f);
        public static bool NeedsGpu(Purpose p) => p is Purpose.Gaming1080 or Purpose.Gaming1440 or Purpose.Gaming4K or Purpose.Stream or Purpose.VideoEdit or Purpose.Design;
        public static int MinRam(Purpose p) => p is Purpose.VideoEdit or Purpose.Stream or Purpose.Gaming4K ? 32 : 16;

        public static Result Best(Purpose purpose, int budget, IEnumerable<ProductDef> available, bool rgb = false, Tone? tone = null)
        {
            var all = available.OfType<PcPartDef>().ToList(); List<PcPartDef> Of(Category c) => all.Where(p => p.category == c).OrderBy(p => p.marketPrice).ToList();
            var cpus = Of(Category.Cpu); var gpus = Of(Category.Gpu); var mbs = Of(Category.Motherboard); var rams = Of(Category.Ram); var ssds = Of(Category.Ssd); var psus = Of(Category.Psu); var cases = Of(Category.Case); var coolers = Of(Category.Cooler);
            Result best = null; var gpuOpts = new List<PcPartDef>(gpus); if (!NeedsGpu(purpose)) gpuOpts.Insert(0, null); int need = MinRam(purpose);
            foreach (var cpu in cpus) foreach (var gpu in gpuOpts)
            {
                if (gpu == null && !cpu.integratedGraphics) continue;
                var mb = mbs.FirstOrDefault(m => m.socket == cpu.socket && rams.Any(r => r.ramType == m.ramType)); if (!mb) continue;
                var ram = Prefer(rams.Where(r => r.ramType == mb.ramType && r.capacityGb * 2 >= need)); if (!ram) continue;
                var cooler = Prefer(coolers.Where(c => Compatibility.CpuCooler(cpu, c) == null)); var ssd = ssds.FirstOrDefault(); if (!cooler || !ssd) continue;
                var cs = Prefer(cases.Where(c => Compatibility.CaseBoard(c, mb) == null && Compatibility.CaseGpu(c, gpu) == null && Compatibility.CaseCooler(c, cooler) == null)); if (!cs) continue;
                var parts = new List<PcPartDef> { cs, mb, cpu, cooler, ram, ram, ssd }; if (gpu) parts.Add(gpu); int load = Compatibility.LoadWatts(parts) + 5; var psu = psus.FirstOrDefault(p => p.watts >= load * 1.15f); if (!psu) continue; parts.Add(psu);
                int price = parts.Sum(p => p.marketPrice); if (price + Fee(price, 5) > budget) continue;
                var (g, w) = PcTester.Score(cpu, gpu, ram.capacityGb * 2, true, ssd); float s = PcTester.PurposeScore(purpose, g, w); if (best == null || s > best.score + .01f || System.Math.Abs(s - best.score) < .01f && price < best.price) best = new Result { parts = parts, score = s, price = price };
            }
            return best;
            PcPartDef Prefer(IEnumerable<PcPartDef> q) { var l = q.ToList(); if (l.Count == 0) return null; int cap = l[0].marketPrice * 2; return (rgb ? l.FirstOrDefault(p => p.rgb && p.marketPrice <= cap && (tone == null || p.tone == tone)) ?? l.FirstOrDefault(p => p.rgb && p.marketPrice <= cap) : null) ?? (tone != null ? l.FirstOrDefault(p => p.tone == tone && p.marketPrice <= cap) : null) ?? l[0]; }
        }
    }
}
