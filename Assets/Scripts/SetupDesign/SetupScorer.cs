using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RigRepair
{
    public class SetupScore { public int total; public List<(string name, int got, int max, string note)> rows = new(); }

    /// <summary>Setup'ı bütçe, renk, ekipman, yerleşim ve kablo düzenine göre puanlar.</summary>
    public static class SetupScorer
    {
        /// <summary>Koordinatlar metre: x sağ, z duvara doğru, y yükseklik. Masanın merkezi kendi konumudur.</summary>
        public static SetupScore Score(SetupBrief b, IReadOnlyList<SetupItemState> items, int budget, float cableTidy, GameDatabase db)
        {
            var r = new SetupScore(); var list = items.Select(i => (s: i, p: db.Product(i.id))).Where(x => x.p).ToList(); int Count(Category c) => list.Count(x => x.p.category == c); void Row(string n, float v, int max, string note) => r.rows.Add((n, Mathf.RoundToInt(Mathf.Clamp01(v) * max), max, note));
            // Ekipman
            int have = b.required.Count(c => Count(c) > 0), need = b.required.Count; bool dualOk = !b.dualMonitor || Count(Category.Monitor) >= 2; if (b.dualMonitor) { need++; if (dualOk) have++; }
            var missing = b.required.Where(c => Count(c) == 0).Select(CategoryInfo.Name).ToList(); if (!dualOk) missing.Add(Loc.T("İkinci monitör")); Row(Loc.T("İstenen ekipman"), need == 0 ? 1 : have / (float)need, 30, missing.Count == 0 ? Loc.T("Hepsi var") : Loc.T("Eksik: ") + string.Join(", ", missing));
            // Renk
            var styled = list.Where(x => x.p.category is not (Category.CableKit or Category.LedStrip or Category.RgbLight or Category.DeskDecor)).ToList(); float match = styled.Count == 0 ? 0 : styled.Average(x => x.p.tone == b.tone ? 1f : Near(x.p.tone, b.tone) ? .55f : .1f); Row(Loc.T("Renk uyumu"), match, 15, Loc.F($"İstenen: {CategoryInfo.ToneName(b.tone)}"));
            // Tarz
            int lit = list.Count(x => x.p.rgb); float style; string sn; if (b.wantsRgb) { style = Mathf.Min(1, lit / 4f); sn = lit >= 4 ? Loc.T("Işıl ışıl") : Loc.T("Daha fazla RGB olabilir"); } else if (b.minimal) { int extra = list.Count(x => x.p.category is Category.DeskDecor or Category.RgbLight or Category.Collectible) + lit; style = 1 - Mathf.Clamp01((extra - 1) / 4f); sn = extra <= 1 ? Loc.T("Sade ve temiz") : Loc.T("Minimal istek için kalabalık"); } else { int d = list.Count(x => x.p.category is Category.DeskDecor or Category.RgbLight or Category.LedStrip or Category.Collectible); style = Mathf.Min(1, .4f + d * .3f); sn = d >= 2 ? Loc.T("Karakterli") : Loc.T("Birkaç dekor eklenebilir"); }
            Row(Loc.T("Tarz"), style, 15, sn);
            // Yerleşim
            var desk = list.FirstOrDefault(x => x.p.category == Category.Desk); float lay = 0; var notes = new List<string>();
            if (desk.p)
            {
                Vector3 L(SetupItemState i) => Quaternion.Inverse(Quaternion.Euler(0, desk.s.rot, 0)) * new Vector3(i.x - desk.s.x, 0, i.z - desk.s.z); float half = ProductModels.DeskSizes[Mathf.Clamp(desk.p.variant, 0, 3)].z / 2; var mons = list.Where(x => x.p.category == Category.Monitor).Select(x => L(x.s)).ToList(); float pts = 0, max = 0; void Test(bool applies, bool ok, float w, string bad) { if (!applies) return; max += w; if (ok) pts += w; else notes.Add(bad); }
                Test(mons.Count > 0, mons.Count > 0 && mons.All(m => m.z > -half * .2f), 2, Loc.T("monitör geride durmalı")); Test(mons.Count > 0, mons.Count > 0 && Mathf.Abs(mons.Average(m => m.x)) < .25f, 2, Loc.T("monitör ortalanmalı"));
                var kb = list.FirstOrDefault(x => x.p.category == Category.Keyboard); if (kb.p) { var k = L(kb.s); Test(true, k.z < 0 && Mathf.Abs(k.x) < .3f, 2, Loc.T("klavye önde ve ortada olmalı")); var ms = list.FirstOrDefault(x => x.p.category == Category.Mouse); if (ms.p) { var m = L(ms.s); Test(true, m.z < half * .4f && Mathf.Abs(m.x - k.x) is > .15f and < .6f, 2, Loc.T("mouse klavyenin yanında olmalı")); } }
                var ch = list.FirstOrDefault(x => x.p.category == Category.Chair); if (ch.p) { var c = L(ch.s); Test(true, c.z < -half * .6f && Mathf.Abs(c.x) < .45f, 2, Loc.T("koltuk masanın önünde olmalı")); }
                Test(true, Mathf.Abs(Mathf.DeltaAngle(desk.s.rot, 0)) < 5, 1, Loc.T("masa duvara paralel olmalı")); lay = max == 0 ? 0 : pts / max;
            }
            else notes.Add(Loc.T("masa yok")); Row(Loc.T("Yerleşim"), lay, 20, notes.Count == 0 ? Loc.T("Ergonomik") : char.ToUpper(notes[0][0]) + notes[0].Substring(1));
            // Kablo
            float cab = Mathf.Clamp01(cableTidy + (Count(Category.CableKit) > 0 ? .35f : 0)); Row(Loc.T("Kablo düzeni"), cab, 8, cab > .8f ? Loc.T("Tertemiz") : Loc.T("Kablolar görünüyor"));
            // Bütçe
            int price = Price(items, db); float over = budget <= 0 ? 0 : price / (float)budget; Row(Loc.T("Bütçe"), over <= 1 ? 1 : 1 - (over - 1) * 4, 12, over <= 1 ? Loc.F($"{Fmt.Money(budget - price)} altında") : Loc.F($"{Fmt.Money(price - budget)} aşıldı"));
            r.total = r.rows.Sum(x => x.got); if (!desk.p) r.total = Mathf.Min(r.total, 25); return r;
        }
        static bool Near(Tone a, Tone b) => (a, b) switch { (Tone.Grey, Tone.Black) or (Tone.Black, Tone.Grey) or (Tone.Grey, Tone.White) or (Tone.White, Tone.Pink) or (Tone.White, Tone.Wood) or (Tone.Black, Tone.Wood) or (Tone.Colorful, _) => true, _ => false };
        public static int Price(IEnumerable<SetupItemState> items, GameDatabase db) => items.Sum(i => db.Product(i.id) ? db.Product(i.id).marketPrice : 0);
    }
}
