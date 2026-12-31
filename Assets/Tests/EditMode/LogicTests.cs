using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RigRepair.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace RigRepair.Tests
{
    /// <summary>Sahne açmadan çalışan kural testleri.</summary>
    public class LogicTests
    {
        GameDatabase db;

        [OneTimeSetUp]
        public void Load()
        {
            db = ScriptableObject.CreateInstance<GameDatabase>(); db.config = ScriptableObject.CreateInstance<GameConfig>(); db.products = Catalog.Products(); db.furniture = Catalog.Furniture(); db.faults = Catalog.Faults(); db.customers = Catalog.Customers(); db.expansions = Catalog.Expansions(); db.equipment = Catalog.Equipment(); db.suppliers = Catalog.Suppliers(); db.events = Catalog.Events(i => db.Product(i));
        }
        PcPartDef P(string id) { var p = db.Part(id); Assert.IsNotNull(p, id); return p; }

        [Test] public void Katalog_KimliklerTekilVeFiyatlarKarli()
        {
            Assert.AreEqual(db.products.Count, db.products.Select(p => p.id).Distinct().Count()); Assert.GreaterOrEqual(db.products.Count, 100);
            foreach (var p in db.products) { Assert.Greater(p.marketPrice, p.buyPrice, p.id); Assert.That(p.quality, Is.InRange(1, 5), p.id); Assert.That(p.print, Is.InRange(0, 24), p.id); }
            foreach (Category c in Enum.GetValues(typeof(Category))) Assert.IsTrue(db.products.Any(p => p.category == c), c + " kategorisi boş");
            foreach (FaultKind k in Enum.GetValues(typeof(FaultKind))) Assert.IsTrue(db.faults.Any(f => f.kind == k), k + " arızası tanımsız"); foreach (EquipmentEffect e in Enum.GetValues(typeof(EquipmentEffect))) Assert.IsTrue(db.equipment.Any(x => x.effect == e), e + " ekipmanı yok"); Assert.AreEqual(10, db.expansions.Count); Assert.AreEqual(6, db.customers.Count);
            foreach (Genre g in Enum.GetValues(typeof(Genre))) if (g != Genre.None) Assert.IsTrue(db.products.Any(p => p.genre == g && p.category == Category.Game), g + " türünde oyun yok");
        }

        [Test] public void Ceviriler_TamVeYerTutucularAyni()
        {
            string Holes(string x) => string.Join(",", System.Text.RegularExpressions.Regex.Matches(x, @"\{(\d+)").Cast<System.Text.RegularExpressions.Match>().Select(m => m.Groups[1].Value).Distinct().OrderBy(v => v));
            var cat = db.products.SelectMany(p => new[] { p.displayName, p.description, p.brand }).Concat(db.furniture.SelectMany(f => new[] { f.displayName })).Concat(db.faults.SelectMany(f => f.complaints.Concat(new[] { f.complaintTitle, f.diagnosisName, f.hint }))).Concat(db.customers.SelectMany(c => c.greetings.Concat(c.shelfQuestions).Append(c.displayName))).Concat(db.expansions.SelectMany(e => new[] { e.displayName, e.description })).Concat(db.equipment.SelectMany(e => new[] { e.displayName, e.description })).Concat(db.suppliers.SelectMany(e => new[] { e.displayName, e.description })).Concat(db.events.SelectMany(e => new[] { e.displayName, e.description })).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
            var code = Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories).Where(f => !f.Contains("Testing") && !f.EndsWith("Loc.cs")).SelectMany(f => System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(f), @"Loc\.(?:T|Key)\(""((?:[^""\\]|\\.)*)""").Cast<System.Text.RegularExpressions.Match>().Select(m => m.Groups[1].Value.Replace("\\n", "\n").Replace("\\\"", "\""))).Distinct().ToList(); Assert.Greater(code.Count, 400);
            int keep = Loc.Index; try
            {
                foreach (int l in new[] { 0, 2 }) { Loc.Set(l, false); Loc.Missing.Clear(); foreach (var k in cat.Concat(code)) { var v = Loc.T(k); Assert.IsFalse(string.IsNullOrWhiteSpace(v), k); Assert.AreEqual(Holes(k), Holes(v), k); } Assert.IsEmpty(Loc.Missing, Loc.Codes[l] + ": " + string.Join(" | ", Loc.Missing)); }
                Loc.Set(0, false); int n = 1; Assert.AreEqual("1 day", Loc.F($"{n} gün")); n = 3; Assert.AreEqual("3 days", Loc.F($"{n} gün")); Loc.Set(2, false); Assert.AreEqual("3 días", Loc.F($"{n} gün"));
            }
            finally { Loc.Set(keep, false); }
        }

        [Test] public void YeniOyun_BaslangicStokuVeYerlesimGecerli()
        {
            var s = NewGame.Create(db); Assert.GreaterOrEqual(s.stock.Sum(x => x.depot), 20); var used = new Dictionary<Vector2Int, string>(); var wall = new Dictionary<Vector2Int, string>(); var area = db.expansions.Find(e => e.id == s.expansions[0]).area;
            foreach (var f in s.furniture)
            {
                var d = db.Furniture(f.def); Assert.IsNotNull(d, f.def); if (d.kind == FurnitureKind.Rug) continue; var map = d.kind == FurnitureKind.WallDecor ? wall : used; var fp = FurnitureInstance.Footprint(d, f.rot);
                for (int x = 0; x < fp.x; x++) for (int z = 0; z < fp.y; z++) { var c = new Vector2Int(f.x + x, f.z + z); Assert.IsFalse(map.ContainsKey(c), $"{f.def} çakışıyor: {(map.TryGetValue(c, out var o) ? o : "")} {c}"); map[c] = f.def; Assert.IsTrue(c.x >= area.xMin * 2 && c.x < area.xMax * 2 && c.y >= area.yMin * 2 && c.y < area.yMax * 2, f.def + " mağaza dışında"); }
            }
            foreach (var c in wall.Keys) if (used.TryGetValue(c, out var o2)) Assert.Less(db.Furniture(o2).height, 1.26f, "Duvar süsü yüksek mobilyanın arkasında: " + o2);
        }

        [Test] public void Mobilya_ModeliAyakIzineSigar()
        {
            var art = ScriptableObject.CreateInstance<ArtLibrary>();
            foreach (var d in db.furniture) { var g = FurnitureModels.Build(d.id, art).Create(art); var b = ModelUtil.LocalBounds(g); UnityEngine.Object.DestroyImmediate(g); Assert.Greater(b.size.y, 0, d.id + " modeli boş"); float slack = d.id.StartsWith("bitki") ? .9f : .12f; Assert.LessOrEqual(b.size.x, d.size.x * .5f + slack, d.id + " genişlik"); Assert.LessOrEqual(b.size.z, d.size.y * .5f + slack, d.id + " derinlik"); }
        }

        [Test] public void Urun_HerModelUretilebiliyor()
        {
            var art = ScriptableObject.CreateInstance<ArtLibrary>(); foreach (var p in db.products) { var g = ProductModels.Create(p, art); var b = ModelUtil.LocalBounds(g); UnityEngine.Object.DestroyImmediate(g); Assert.Greater(b.size.magnitude, .01f, p.id); Assert.Less(b.size.magnitude, 3f, p.id); }
        }

        [Test] public void Uyumluluk_YanlisParcalarReddedilir()
        {
            int keep = Loc.Index; Loc.Set(1, false); try { UyumlulukDenetle(); } finally { Loc.Set(keep, false); } // Mesajlar Türkçe aranır.
        }
        void UyumlulukDenetle()
        {
            Assert.IsNotNull(Compatibility.BoardCpu(P("mb_v_m"), P("cpu_a4_5"))); Assert.IsNull(Compatibility.BoardCpu(P("mb_a4_m"), P("cpu_a4_5"))); Assert.IsNotNull(Compatibility.BoardRam(P("mb_v_m"), P("ram_d4_8"))); Assert.IsNotNull(Compatibility.CaseBoard(P("case_mini"), P("mb_v_atx"))); Assert.IsNotNull(Compatibility.CaseGpu(P("case_ofis"), P("gpu_p_50"))); Assert.IsNull(Compatibility.CaseGpu(P("case_zirve"), P("gpu_p_50"))); Assert.IsNotNull(Compatibility.CpuCooler(P("cpu_v_9"), P("cool_temel"))); Assert.IsNotNull(Compatibility.CpuCooler(P("cpu_a4_3"), P("cool_dev")));
            var r = Compatibility.Check(new[] { P("mb_v_m"), P("cpu_v_9"), P("gpu_p_50"), P("psu_550"), P("case_zirve") }); Assert.IsTrue(r.Any(x => x.Contains("Güç kaynağı"))); Assert.IsTrue(Compatibility.Check(new[] { P("mb_a4_m"), P("cpu_a4_5") }).Any(x => x.Contains("dahili grafik")));
        }

        [Test] public void Siparis_HerAmacGercekciButceyleToplanabilir()
        {
            var need = new (Purpose p, int budget, int level)[] { (Purpose.Student, 21000, 1), (Purpose.Office, 20000, 1), (Purpose.Gaming1080, 32000, 1), (Purpose.Design, 45000, 2), (Purpose.Gaming1440, 52000, 2), (Purpose.Stream, 60000, 3), (Purpose.VideoEdit, 62000, 4), (Purpose.Gaming4K, 95000, 6) }; float last = 0;
            foreach (var (p, budget, level) in need)
            {
                var r = BuildAdvisor.Best(p, budget, db.products.Where(x => x.unlockLevel <= level && x.releaseDay == 0)); Assert.IsNotNull(r, $"{p}: {budget} TL ile seviye {level}'de sistem yok"); Assert.IsEmpty(Compatibility.Check(r.parts), p.ToString()); Assert.IsEmpty(Compatibility.Missing(r.parts), p.ToString()); Assert.LessOrEqual(r.price + BuildAdvisor.Fee(r.price, 0), budget * 1.03f);
                var t = PcTester.Run(PcFactory.Assemble(r.parts, db), db); Assert.IsTrue(t.Healthy, $"{p}: {string.Join(" / ", t.issues.Select(i => i.cause))}"); if (p is Purpose.Gaming1080 or Purpose.Gaming1440 or Purpose.Gaming4K) { Assert.Greater(t.gaming, last, p.ToString()); last = t.gaming; }
            }
        }

        [Test] public void Tamir_HerArizaGorunurVeGiderilebilir([Values(1, 7, 42, 99, 1234)] int seed)
        {
            foreach (FaultKind k in Enum.GetValues(typeof(FaultKind)))
                for (int i = 0; i < 6; i++)
                {
                    Rng.Seed(seed * 100 + i); int lv = 1 + i; string at = $"{k} seed={seed} i={i}"; var s = PcFactory.Random(db, lv); var t0 = PcTester.Run(s, db); Assert.IsTrue(t0.Healthy, at + " sağlam değil: " + string.Join(" / ", t0.issues.Select(x => x.cause)));
                    PcFactory.Apply(s, k, db); var t1 = PcTester.Run(s, db); Assert.IsFalse(PcFactory.Fixed(s, k, db), at + " daha baştan giderilmiş"); Assert.IsNotEmpty(t1.issues, at + " belirti vermiyor");
                    Repair(s, k); Assert.IsTrue(PcFactory.Fixed(s, k, db), at + " giderilemedi"); var t2 = PcTester.Run(s, db); Assert.IsTrue(t2.Healthy, at + " sonrası: " + string.Join(" / ", t2.issues.Select(x => x.cause)));
                }
        }
        void Repair(PcState s, FaultKind k)
        {
            void Off(Slot sl) { if (!s[sl].cable) return; Assert.IsNull(s.CanToggleCable(sl, db), $"{k}: {sl} kablosu çıkmıyor"); s[sl].cable = false; }
            void Swap(Slot sl, PcPartDef p) { if (s.Has(sl)) { Off(sl); if (sl == Slot.Psu) { Off(Slot.Motherboard); Off(Slot.Gpu); } s[sl].screws = 0; if (sl != Slot.Motherboard && sl != Slot.Cpu) Assert.IsNull(s.CanRemove(sl, db), $"{k}: {sl} sökülemiyor"); } s.Remove(sl); if (sl == Slot.Psu) foreach (var c in new[] { Slot.Motherboard, Slot.Gpu }) s[c].cable = s.NeedsCable(c, db); Assert.IsNull(s.CanInstall(sl, p, db), $"{k} {p.id}"); s.Install(sl, p.id); s[sl].screws = PcState.ScrewMask(sl); s[sl].cable = s.NeedsCable(sl, db); } s.panelOn = false; var mb = s.Part(Slot.Motherboard, db);
            switch (k)
            {
                case FaultKind.DeadPsu: case FaultKind.WeakPsu: Swap(Slot.Psu, db.Parts(Category.Psu).OrderByDescending(p => p.watts).First()); break;
                case FaultKind.BadRam: foreach (var r in s.RamSlots().Where(s.Has).ToList()) if (s[r].faulty) Swap(r, db.Part(s[r].part)); break;
                case FaultKind.SingleRam: s.Install(Slot.RamB2, db.Parts(Category.Ram).Where(p => p.ramType == mb.ramType).OrderBy(p => p.marketPrice).First().id); break;
                case FaultKind.BadSsd: case FaultKind.SlowDisk: { var g = s.Has(Slot.Gpu) ? s.Part(Slot.Gpu, db) : null; if (g != null) { if (mb.formFactor != FormFactor.ITX) Assert.IsNotNull(new PcStateProbe(s, db).SsdBlocked(), "Kart takılıyken SSD yuvasına ulaşılmamalı"); s.Remove(Slot.Gpu); } Swap(Slot.Ssd, P("ssd_1000")); if (g != null) Swap(Slot.Gpu, g); break; } case FaultKind.BadGpu: case FaultKind.LooseGpu: Swap(Slot.Gpu, s.Part(Slot.Gpu, db)); break;
                case FaultKind.DryPaste: s.oldPaste = 0; s.paste = .5f; break; case FaultKind.Dust: s.dustBoard = s.dustCooler = s.dustFan = s.dustGpu = 0; break; case FaultKind.BadFan: Swap(Slot.FanRear, P("fan_basic")); break; case FaultKind.Malware: s.malware.Clear(); s.driversOld = false; break;
            }
            s.panelOn = true; s.panelScrews = PcState.PanelMask;
        }

        class PcStateProbe { readonly PcState s; readonly GameDatabase db; public PcStateProbe(PcState s, GameDatabase db) { this.s = s; this.db = db; } public string SsdBlocked() => s.Has(Slot.Ssd) ? s.Part(Slot.Ssd, db).category == Category.Hdd ? "disk" : s.CanScrew(Slot.Ssd, db) : s.CanInstall(Slot.Ssd, db.Part("ssd_1000"), db); }

        [Test] public void Montaj_KurallarSiraylaIsler()
        {
            var s = PcState.Empty("case_mesh"); s.panelOn = false; Assert.IsNotNull(s.CanInstall(Slot.Cpu, P("cpu_a4_5"), db), "Anakartsız işlemci takılmamalı"); s.Install(Slot.Motherboard, "mb_a4_m"); Assert.IsNotNull(s.CanInstall(Slot.Cpu, P("cpu_v_5"), db), "Yanlış soket"); Assert.IsNotNull(s.CanInstall(Slot.RamA2, P("ram_d5_16"), db), "Yanlış RAM türü"); Assert.IsNotNull(s.CanInstall(Slot.Gpu, P("ram_d4_8"), db), "RAM, PCIe yuvasına girmemeli"); s.panelOn = true; Assert.IsNotNull(s.CanInstall(Slot.Gpu, P("gpu_p_20"), db), "Kapak kapalıyken takılmamalı");
        }

        [Test] public void Kayit_GidisDonusVeBozukDosyaYedegeDoner()
        {
            string dir = Path.Combine(Path.GetTempPath(), "rigrepair_test_" + Guid.NewGuid().ToString("N")); SaveManager.Folder = dir; int last = PlayerPrefs.GetInt("lastSlot", -1);
            try
            {
                var s = NewGame.Create(db, "Deneme"); s.money = 12345; s.jobs.Add(new JobData { id = 9, title = "Test", pc = PcFactory.Random(db, 1) }); Assert.IsTrue(SaveManager.Save(1, s)); s.money = 99999; Assert.IsTrue(SaveManager.Save(1, s)); var r = SaveManager.Load(1, out bool bak); Assert.IsFalse(bak); Assert.AreEqual(99999, r.money); Assert.AreEqual("Deneme", r.shopName); Assert.AreEqual(s.furniture.Count, r.furniture.Count); Assert.AreEqual(s.jobs[0].pc.slots.Count, r.jobs[0].pc.slots.Count);
                File.WriteAllText(SaveManager.PathOf(1), "{ bozuk"); r = SaveManager.Load(1, out bak); Assert.IsTrue(bak); Assert.AreEqual(12345, r.money); File.WriteAllText(SaveManager.PathOf(1) + ".bak", ""); UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true; Assert.IsNull(SaveManager.Load(1, out _)); Assert.IsTrue(SaveManager.Info(1).corrupt); SaveManager.Delete(1); Assert.IsFalse(SaveManager.Info(1).exists);
            }
            finally { SaveManager.Folder = null; PlayerPrefs.SetInt("lastSlot", last); if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }

        [Test] public void Fiyat_YukseldikceSatinAlmaIhtimaliDuser()
        {
            float prev = 2; foreach (var r in new[] { .7f, .9f, 1, 1.1f, 1.25f, 1.5f }) { float c = ProductManager.BuyChance(r, 3, 1, .4f, 0, 0, 0); Assert.LessOrEqual(c, prev); prev = c; } Assert.Less(ProductManager.BuyChance(1.5f, 3, 1, .4f, 0, 0, 0), .1f); Assert.Greater(ProductManager.BuyChance(1, 3, 1, .4f, 5, 0, 0), ProductManager.BuyChance(1, 3, 1, .4f, 0, 0, 0));
        }

        [Test] public void Setup_IyiTasarimYuksekPuanAlir()
        {
            var b = new SetupBrief { style = "Bembeyaz", tone = Tone.White, required = new() { Category.Desk, Category.Monitor, Category.Keyboard, Category.Mouse, Category.Headset, Category.Chair } }; SetupItemState I(string id, float x, float z, float y = .74f) { Assert.IsNotNull(db.Product(id), id); return new SetupItemState { id = id, x = x, z = z, y = y }; }
            var good = new[] { I("desk_white", 0, 1.1f, 0), I("mon_24w", 0, 1.25f), I("kb_white", -.05f, .95f), I("ms_white", .3f, .95f), I("hs_white", -.5f, 1.2f), I("ch_white", 0, .3f, 0), I("cable_kit", .5f, 1.35f) }; var bad = new[] { I("desk_black", 0, 1.1f, 0), I("kb_basic", .6f, 1.3f) }; var g = SetupScorer.Score(b, good, 25000, 1, db); var k = SetupScorer.Score(b, bad, 2000, 0, db); Assert.GreaterOrEqual(g.total, 80, string.Join(", ", g.rows.Select(r => $"{r.name} {r.got}/{r.max}"))); Assert.LessOrEqual(k.total, 45); Assert.AreEqual(100, g.rows.Sum(r => r.max));
        }

        [Test] public void Rapor_GelirGiderDogruToplanir()
        {
            var r = new DayReport(); r.ledger[0] = 1000; r.ledger[(int)LedgerType.Reward] = 250; r.ledger[(int)LedgerType.Stock] = 400; Assert.AreEqual(1250, r.Income); Assert.AreEqual(400, r.Expense);
        }
    }
}
