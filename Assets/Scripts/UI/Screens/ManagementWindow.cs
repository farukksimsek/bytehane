using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace RigRepair
{
    /// <summary>TAB ile açılan yönetim paneli. Her sekme kendi dosyasındaki bir sayfadır.</summary>
    public class ManagementWindow : UiWindow
    {
        static string last = "ozet"; string tab;
        static readonly (string id, string name, string icon, Action<VisualElement, ManagementWindow> build)[] Pages =
        {
            ("ozet", "Özet", "home", OverviewPage.Build), ("urunler", "Ürün kataloğu", "tag", CatalogPage.Build), ("stok", "Stok yönetimi", "box", StockPage.Build), ("tedarik", "Tedarikçiler", "truck", SupplyPage.Build), ("isler", "Servis ve siparişler", "wrench", JobsPage.Build),
            ("gelisim", "Geliştirmeler", "star", UpgradePage.Build), ("finans", "Finansal raporlar", "chart", FinancePage.Build), ("personel", "Personel", "people", StaffPage.Build), ("magaza", "Mağaza ve dekorasyon", "paint", StorePage.Build)
        };
        public ManagementWindow(string t) : base(Loc.T("Yönetim"), "home", "w-l") => tab = Pages.Any(p => p.id == t) ? t : last;
        public void Go(string t) { tab = last = t; MarkDirty(); }
        protected override void Build()
        {
            var nav = Ui.Box("nav"); foreach (var p in Pages) { var id = p.id; bool on = id == tab; var b = Ui.Btn(Loc.T(p.name), () => Go(id), "nav-btn" + (on ? " on" : "")); b.Insert(0, Ui.Icon(p.icon, on ? Ui.White : Ui.Ink, 26)); b.name = "sekme-" + id; nav.Add(b); }
            var page = Ui.Box("page"); body.Add(Ui.Box("row grow", nav, page)); var cur = Pages.First(p => p.id == tab); SetTitle(Loc.T(cur.name)); headRight.With(Ui.Box("chip light", Ui.Icon("money", Ui.Gold, 26), Ui.Text(Fmt.Money(Game.State.money), "b")), Ui.Box("chip light", Ui.Icon("star", Ui.Orange, 24), Ui.Text(Loc.F($"Seviye {Game.State.shopLevel}"), "b"))); cur.build(page, this);
        }
    }

    static class OverviewPage
    {
        public static void Build(VisualElement p, ManagementWindow w)
        {
            var s = Game.State; var t = s.today; p.Add(Ui.Box("stats", Ui.Stat(Loc.T("Bugünkü gelir"), Fmt.Money(t.Income), "good"), Ui.Stat(Loc.T("Bugünkü gider"), Fmt.Money(t.Expense)), Ui.Stat(Loc.T("Müşteri"), t.customers.ToString()), Ui.Stat(Loc.T("Satılan ürün"), t.itemsSold.ToString()), Ui.Stat(Loc.T("Memnuniyet"), t.satisfactionCount == 0 ? "-" : Fmt.Pct(t.Satisfaction)), Ui.Stat(Loc.T("Prestij"), Game.Store.Prestige.ToString())));
            var goals = Ui.Section(Loc.T("Hedefler")); foreach (var g in s.goals) goals.Add(Ui.Box("card", Ui.Row(Ui.Icon(g.done ? "check" : "flag", g.done ? Ui.Green : Ui.Orange, 24), Ui.Col(Ui.Text(ProgressionManager.GoalText(g), "b"), Ui.Text((g.weekly ? Loc.T("Haftalık") : Loc.T("Günlük")) + Loc.F($" · Ödül {Fmt.Money(g.rewardMoney)} + {g.rewardXp} tecrübe"), "muted")).Cls("grow"), Ui.Text($"{Fmt.Num(g.progress)}/{Fmt.Num(g.target)}", "b")), Ui.Bar(g.progress / (float)g.target, g.done ? Ui.Green : Ui.Gold)));
            var ev = Ui.Section(Loc.T("Etkinlik")); var cur = Game.Events.Current.ToList(); if (cur.Count == 0) ev.Add(Ui.Text(Loc.T("Şu an etkinlik yok. Birkaç günde bir festival, kampanya ya da özel sipariş gelir."), "muted")); foreach (var e in cur) { int end = s.events.Find(x => x.id == e.id).endDay; ev.Add(Ui.Box("card", Ui.Text(e.Title, "h3"), Ui.Text(e.Desc, "p"), Ui.Text(Loc.F($"{end}. gün sonunda bitiyor"), "muted"))); }
            var rev = Ui.Section(Loc.T("Müşteri yorumları")); if (s.reviews.Count == 0) rev.Add(Ui.Text(Loc.T("Henüz yorum yok."), "muted")); foreach (var r in s.reviews.Take(14)) rev.Add(Ui.Box("card", Ui.Row(Ui.Text(r.name, "b"), Ui.Grow(), Ui.Stars(r.stars, 18)), Ui.Text(Loc.T(r.text), "p"), Ui.Text(Loc.F($"{r.day}. gün"), "muted")));
            p.Add(Ui.Box("row grow", Ui.Scroll("ozet1", goals, ev).Cls("grow half"), Ui.Scroll("ozet2", rev).Cls("grow half")));
        }
    }

    /// <summary>Katalogda ortak kategori süzgeci.</summary>
    static class Filter
    {
        static readonly Dictionary<string, CategoryGroup> group = new(); static readonly Dictionary<string, Category?> cat = new();
        public static VisualElement Bar(string key, ManagementWindow w)
        {
            var g = group.TryGetValue(key, out var gg) ? gg : CategoryGroup.Components; var c = cat.TryGetValue(key, out var cc) ? cc : null; var r1 = Ui.Row(); foreach (CategoryGroup x in Enum.GetValues(typeof(CategoryGroup))) { var xx = x; r1.Add(Ui.Btn(CategoryInfo.GroupName(x), () => { group[key] = xx; cat[key] = null; Ui.ForgetScroll(key); w.MarkDirty(); }, "tab" + (x == g ? " on" : ""))); }
            var r2 = Ui.Box("row wrap"); r2.Add(Ui.Btn(Loc.T("Tümü"), () => { cat[key] = null; w.MarkDirty(); }, "small pill" + (c == null ? " on" : ""))); foreach (Category x in Enum.GetValues(typeof(Category))) if (CategoryInfo.Group(x) == g) { var xx = x; r2.Add(Ui.Btn(CategoryInfo.Name(x), () => { cat[key] = xx; Ui.ForgetScroll(key); w.MarkDirty(); }, "small pill" + (c == x ? " on" : ""))); } return Ui.Box("filter", r1, r2);
        }
        public static bool Pass(string key, ProductDef p) { var g = group.TryGetValue(key, out var gg) ? gg : CategoryGroup.Components; return CategoryInfo.Group(p.category) == g && (!cat.TryGetValue(key, out var c) || c == null || c == p.category); }
    }

    static class CatalogPage
    {
        public static void Build(VisualElement p, ManagementWindow w)
        {
            p.Add(Filter.Bar("kat", w)); var grid = Ui.Box("grid"); foreach (var x in Game.Db.products.Where(x => Filter.Pass("kat", x)).OrderBy(x => x.category).ThenBy(x => x.unlockLevel).ThenBy(x => x.marketPrice)) grid.Add(Card(x)); p.Add(Ui.Scroll("kat", grid).Cls("grow"));
        }
        static VisualElement Card(ProductDef x)
        {
            bool open = Game.Products.Unlocked(x); string why = x.releaseDay > Game.State.day ? Loc.F($"{x.releaseDay}. gün çıkıyor") : x.unlockLevel > Game.State.shopLevel ? Loc.F($"Seviye {x.unlockLevel}") : Loc.T("Premium tedarikçi gerekli"); float d = Game.Products.Demand(x); var c = Ui.Box("pcard" + (open ? "" : " locked"), Ui.Thumb(x, 130), Ui.Text(x.Title, "scan-t"), Ui.Text($"{Loc.T(x.brand)} · {CategoryInfo.Name(x.category)}", "muted"), Ui.Text(x.SpecLine, "spec"), Ui.Row(Ui.Quality(x.quality), Ui.Grow(), Ui.Text(d > 1.3f ? Loc.T("Çok istenen") : d > .75f ? Loc.T("İyi talep") : Loc.T("Az talep"), d > 1.3f ? "good" : "muted")), Ui.Row(Ui.Text(Loc.T("Alış ") + Fmt.Money(x.buyPrice), "muted"), Ui.Grow(), Ui.Text(Fmt.Money(x.marketPrice), "price")));
            if (!open) c.Add(Ui.Box("lockrow", Ui.Icon("lock", Ui.White, 18), Ui.Text(why))); else if (Game.Products.IsNew(x)) c.Add(Ui.Badge(Loc.T("Yeni çıktı"), "gold corner")); return c;
        }
    }

    static class StockPage
    {
        public static void Build(VisualElement p, ManagementWindow w)
        {
            var inv = Game.Inventory; p.Add(Ui.Box("row stats", Ui.Stat(Loc.T("Depo"), Loc.F($"{inv.DepotUsed}/{inv.DepotCapacity} birim")), Ui.Stat(Loc.T("Yolda"), Loc.F($"{inv.Incoming} birim")), Ui.Grow(), Ui.Btn(Loc.T("Bütün rafları doldur"), () => { int n = Game.Store.Shelves.Sum(f => inv.AutoFill(f)); GameEvents.Notify(n > 0 ? Loc.F($"{n} ürün raflara yerleştirildi.") : Loc.T("Raflara konacak ürün yok."), n > 0 ? ToastKind.Good : ToastKind.Info); GameEvents.Play("yerlestir"); }, "primary", "box")));
            var list = Game.State.stock.Where(s => s.depot > 0 || inv.OnShelves(s.id) > 0 || inv.OnOrder(s.id) > 0).Select(s => (s, p: Game.Db.Product(s.id))).Where(x => x.p).OrderBy(x => x.p.category).ThenBy(x => x.p.marketPrice).ToList(); var col = Ui.Col(Ui.Box("thead", Ui.Text(Loc.T("Ürün"), "c-name"), Ui.Text(Loc.T("Depo"), "c-n"), Ui.Text(Loc.T("Raf"), "c-n"), Ui.Text(Loc.T("Yolda"), "c-n"), Ui.Text(Loc.T("Satış fiyatı"), "c-price"), Ui.Text(Loc.T("İndirim"), "c-disc"), Ui.Text(Loc.T("Alıcı ilgisi"), "c-chance")));
            foreach (var (s, x) in list)
            {
                int price = Game.Products.ListPrice(x), step = Mathf.Max(1, Mathf.RoundToInt(x.marketPrice * .01f)); void Set(int v) => Game.Products.SetPrice(x, v); float ch = Game.Products.BuyChance(x, null); int disc = s.discount;
                col.Add(Ui.Box("trow", Ui.Row(Ui.Thumb(x, 56), Ui.Col(Ui.Text(x.Title, "b"), Ui.Text(Loc.F($"Alış {Fmt.Money(x.buyPrice)} · Piyasa {Fmt.Money(x.marketPrice)}"), "muted"))).Cls("c-name"), Ui.Text(s.depot.ToString(), "c-n b"), Ui.Text(inv.OnShelves(x.id).ToString(), "c-n b"), Ui.Text(inv.OnOrder(x.id).ToString(), "c-n"),
                    Ui.Row(Ui.Btn("-5%", () => Set(price - step * 5), "small mini"), Ui.Btn("", () => Set(price - step), "small mini", "minus"), Ui.Text(Fmt.Num(price), "price-in" + (price > x.marketPrice * 1.15f ? " bad" : "")), Ui.Btn("", () => Set(price + step), "small mini", "plus"), Ui.Btn("+5%", () => Set(price + step * 5), "small mini")).Cls("c-price"),
                    Ui.Row(Ui.Btn("", () => Game.Products.SetDiscount(x, disc - 5), "small mini", "minus"), Ui.Text(Fmt.Pc(disc), "disc"), Ui.Btn("", () => Game.Products.SetDiscount(x, disc + 5), "small mini", "plus")).Cls("c-disc"), Ui.Row(Ui.Bar(ch, ch > .7f ? Ui.Green : ch > .45f ? Ui.Gold : Ui.Red, "w100"), Ui.Text(Fmt.Pct(ch), "muted")).Cls("c-chance")));
            }
            if (list.Count == 0) col.Add(Ui.Text(Loc.T("Stokta ürün yok. Tedarikçiler sekmesinden sipariş ver."), "p muted")); p.Add(Ui.Scroll("stok", col).Cls("grow"));
        }
    }

    static class SupplyPage
    {
        static string sup; static readonly Dictionary<string, int> cart = new();
        public static void Build(VisualElement p, ManagementWindow w)
        {
            var inv = Game.Inventory; var list = Game.Db.suppliers.OrderBy(s => s.tier).ToList(); var cur = inv.Suppliers.FirstOrDefault(s => s.id == sup) ?? inv.Suppliers.OrderByDescending(s => s.tier).First(); sup = cur.id; var row = Ui.Row(); foreach (var s in list)
            { var ss = s; bool open = s.shopLevel <= Game.State.shopLevel; var c = Ui.Box("supplier" + (s == cur ? " on" : "") + (open ? "" : " locked"), Ui.Row(Ui.Icon(open ? "truck" : "lock", s == cur ? Ui.Teal : Ui.Muted, 28), Ui.Text(s.Title, "b")), Ui.Text(open ? s.Desc : Loc.F($"Mağaza seviyesi {s.shopLevel} ile açılır"), "muted"), Ui.Text(Loc.F($"Kargo {Fmt.Money(s.shippingFee)} · {(s.deliveryMinutes > 0 ? Loc.F($"~{s.deliveryMinutes / 60f:0.#} saat") : Loc.T("ertesi sabah"))} · Hasar %{s.defectRate * 100:0}"), "muted")); if (open) c.RegisterCallback<ClickEvent>(_ => { sup = ss.id; GameEvents.Play("tik"); w.MarkDirty(); }); row.Add(c); }
            p.Add(row); p.Add(Filter.Bar("ted", w)); bool Can(ProductDef x) => x && Game.Products.Unlocked(x) && x.supplierTier <= cur.tier; var grid = Ui.Box("grid"); foreach (var x in Game.Products.Available.Where(x => Filter.Pass("ted", x) && Can(x)).OrderBy(x => x.category).ThenBy(x => x.marketPrice))
            {
                var xx = x; int n = cart.TryGetValue(x.id, out var k) ? k : 0; void Add(int d) { cart[xx.id] = Mathf.Clamp((cart.TryGetValue(xx.id, out var o) ? o : 0) + d, 0, 99); w.MarkDirty(); } int own = inv.Depot(x.id) + inv.OnShelves(x.id);
                grid.Add(Ui.Box("pcard" + (n > 0 ? " picked" : ""), Ui.Thumb(x, 104), Ui.Text(x.Title, "scan-t"), Ui.Text(x.SpecLine, "spec"), Ui.Row(Ui.Text(Loc.F($"Elinde {own}"), own == 0 ? "bad" : "muted"), Ui.Grow(), Ui.Text(Fmt.Money(inv.UnitCost(x, cur)), "price")), Ui.Text(Loc.F($"Birim kâr ~{Fmt.Money(Game.Products.Price(x) - inv.UnitCost(x, cur))}"), "good"), Ui.Row(Ui.Btn("", () => Add(-1), "small mini", "minus", n > 0), Ui.Text(n.ToString(), "count"), Ui.Btn("", () => Add(1), "small mini", "plus"), Ui.Btn("+5", () => Add(5), "small mini"))));
            }
            var lines = cart.Where(c => c.Value > 0 && Can(Game.Db.Product(c.Key))).Select(c => new DeliveryLine { id = c.Key, count = c.Value }).ToList(); int vol = lines.Sum(l => l.count * CategoryInfo.Volume(Game.Db.Product(l.id).category)), free = inv.DepotCapacity - inv.DepotUsed - inv.Incoming; int cost = lines.Count == 0 ? 0 : inv.OrderCost(cur, lines); var side = Ui.Box("side", Ui.Text(Loc.T("Sipariş sepeti"), "h3")); var items = Ui.Scroll("sepet").Cls("grow"); foreach (var l in lines) items.Add(Ui.Line($"{l.count} x {Game.Db.Product(l.id).Title}", Fmt.Money(inv.UnitCost(Game.Db.Product(l.id), cur) * l.count))); if (lines.Count == 0) items.Add(Ui.Text(Loc.T("Ürünlerdeki + ile sepete ekle."), "muted"));
            side.With(items, Ui.Line(Loc.T("Depo yeri"), Loc.F($"{vol} / {Mathf.Max(0, free)} boş"), vol > free ? "bad" : ""), Ui.Line(Loc.T("Kargo"), Fmt.Money(lines.Count == 0 ? 0 : cur.shippingFee)), Ui.Box("line total", Ui.Text(Loc.T("Toplam"), "h3"), Ui.Text(Fmt.Money(cost), "h2" + (cost > Game.State.money ? " bad" : ""))), Ui.Btn(Loc.T("Sipariş ver"), () => { if (inv.Order(cur, lines)) { cart.Clear(); GameEvents.Play("kasa"); } w.MarkDirty(); }, "primary", "truck", lines.Count > 0), lines.Count > 0 ? Ui.Btn(Loc.T("Sepeti boşalt"), () => { cart.Clear(); w.MarkDirty(); }, "small link") : null);
            foreach (var d in Game.State.deliveries) side.Add(Ui.Box("card", Ui.Row(Ui.Icon("truck", Ui.Orange, 22), Ui.Text(d.day == Game.State.day ? Loc.F($"Bugün ~{Fmt.Clock(d.minute)}") : Loc.T("Yarın sabah"), "b"), Ui.Grow(), Ui.Text(Loc.F($"{d.lines.Sum(l => l.count)} ürün"), "muted")))); p.Add(Ui.Box("row grow", Ui.Scroll("ted", grid).Cls("grow"), side));
        }
    }

    static class JobsPage
    {
        static JobType? type;
        public static void Build(VisualElement p, ManagementWindow w)
        {
            var tabs = Ui.Row(Ui.Btn(Loc.T("Hepsi"), () => { type = null; w.MarkDirty(); }, "tab" + (type == null ? " on" : ""))); foreach (var (t, n) in new[] { (JobType.Repair, Loc.T("Servis işleri")), (JobType.Build, Loc.T("PC siparişleri")), (JobType.Setup, Loc.T("Setup siparişleri")) }) { var tt = t; tabs.Add(Ui.Btn($"{n} ({Game.State.jobs.Count(j => j.type == t)})", () => { type = tt; w.MarkDirty(); }, "tab" + (type == t ? " on" : ""))); } p.Add(tabs);
            var grid = Ui.Box("grid"); var jobs = Game.State.jobs.Where(j => type == null || j.type == type).OrderBy(j => j.status == JobStatus.Ready).ThenBy(j => j.dueDay).ToList(); foreach (var j in jobs) grid.Add(JobCard.Make(j)); if (jobs.Count == 0) grid.Add(Ui.Text(Loc.T("Açık iş yok. Müşteriler kasada tamir ve sipariş bırakır."), "p muted")); p.Add(Ui.Scroll("isler", grid).Cls("grow")); p.Add(Ui.Text(Loc.F($"Tamamlanan: {Game.State.totalRepairs} tamir · {Game.State.totalBuilds} bilgisayar · {Game.State.totalSetups} setup"), "muted"));
        }
    }

    static class JobCard
    {
        public static VisualElement Make(JobData j)
        {
            var c = Ui.Box("jcard", Ui.Row(Ui.Icon(Hud.JobIcon(j.type), Ui.Teal, 30), Ui.Col(Ui.Text(j.Title, "h3"), Ui.Text(j.customer, "muted")).Cls("grow"), Ui.Badge(JobInfo.Status(j), j.status == JobStatus.Ready ? "green" : j.status == JobStatus.InProgress ? "gold" : "")), Ui.Text("“" + j.Request + "”", "muted p"), JobInfo.Lines(j)); int left = j.dueDay - Game.State.day; if (j.Open && left < 0) c.Add(Ui.Text(Loc.T("Teslim tarihi geçti"), "bad"));
            if (j.status == JobStatus.Ready) { c.Add(Ui.Row(Ui.Stars(JobManager.Stars(j.score), 20), Ui.Grow(), Ui.Text(Fmt.Money(j.Total), "price"))); return c; }
            bool bench = Game.Store.First(j.type switch { JobType.Repair => FurnitureKind.RepairBench, JobType.Build => FurnitureKind.BuildBench, _ => FurnitureKind.SetupBench }); string why = j.assignedTo != 0 ? Loc.F($"Uzman çalışıyor (%{j.autoProgress * 100:0})") : bench ? null : Loc.T("Uygun masa yok");
            c.Add(Ui.Row(Ui.Btn(Loc.T("İşi iptal et"), () => Game.UI.Confirm(Loc.T("İş iptal edilsin mi?"), Loc.F($"{j.customer} memnun kalmaz ve itibarın düşer. Alınmış yeni parçalar depoya döner."), Loc.T("İşi iptal et"), () => Game.Jobs.Cancel(j), true), "small", null, j.assignedTo == 0), Ui.Grow(), Ui.BtnWhy(j.status == JobStatus.InProgress ? Loc.T("Devam et") : Loc.T("Başla"), why, () => Start(j), "primary", "play"))); return c;
        }
        public static void Start(JobData j) { Game.UI.CloseAll(); switch (j.type) { case JobType.Repair: Game.Repairs.Open(j); break; case JobType.Build: Game.Builder.Open(j); break; default: Game.Setups.Open(j); break; } }
    }

    /// <summary>Masaya yaklaşınca açılan, yalnızca o masanın işlerini gösteren pencere.</summary>
    public class JobsWindow : UiWindow
    {
        readonly JobType t; public JobsWindow(JobType t) : base(t switch { JobType.Repair => Loc.T("Tamir masası"), JobType.Build => Loc.T("PC toplama masası"), _ => Loc.T("Setup tasarım masası") }, Hud.JobIcon(t), "w-m") => this.t = t;
        protected override void Build()
        {
            var grid = Ui.Box("grid"); var l = Game.State.jobs.Where(j => j.type == t).OrderBy(j => j.status == JobStatus.Ready).ThenBy(j => j.dueDay).ToList(); foreach (var j in l) grid.Add(JobCard.Make(j)); if (l.Count == 0) grid.Add(Ui.Box("empty", Ui.Icon(Hud.JobIcon(t), Ui.Muted, 64), Ui.Text(t switch { JobType.Repair => Loc.T("Bekleyen tamir yok. Müşteriler bilgisayarını kasada bırakır."), JobType.Build => Loc.T("Bekleyen PC siparişi yok. Siparişler kasada alınır."), _ => Loc.T("Bekleyen setup siparişi yok. Siparişler kasada alınır.") }, "p muted"))); body.Add(Ui.Scroll("masa", grid).Cls("grow"));
        }
    }

    static class UpgradePage
    {
        static string sub = "beceri";
        public static void Build(VisualElement p, ManagementWindow w)
        {
            p.Add(Ui.Tabs(new[] { ("beceri", Loc.T("Yetenekler"), "star"), ("ekipman", Loc.T("Ekipman"), "wrench"), ("alan", Loc.T("Mağaza genişletme"), "home") }, sub, s => { sub = s; w.MarkDirty(); })); if (sub == "beceri") Skills(p); else if (sub == "ekipman") Equipment(p); else Expansions(p);
        }
        static void Skills(VisualElement p)
        {
            var s = Game.State; p.Add(Ui.Box("card", Ui.Row(Ui.Text(Loc.F($"Oyuncu seviyesi {s.playerLevel}"), "h3"), Ui.Grow(), Ui.Badge(Loc.F($"{s.skillPoints} yetenek puanı"), s.skillPoints > 0 ? "gold" : "")), Ui.Bar(s.playerXp / ProgressionManager.PlayerXpNeed(s.playerLevel), Ui.Teal), Ui.Text(Loc.T("Beceriler işi yaptıkça kendiliğinden de gelişir."), "muted")));
            VisualElement Group(string t, SkillId[] ids) { var b = Ui.Section(t); foreach (var id in ids) { var i = id; int lv = Game.Progress.Skill(id); var dots = Ui.Row(); for (int k = 0; k < ProgressionManager.MaxSkill; k++) dots.Add(Ui.Box("pip" + (k < lv ? " on" : ""))); b.Add(Ui.Box("card", Ui.Row(Ui.Col(Ui.Text(ProgressionManager.SkillName(id), "b"), Ui.Text(ProgressionManager.SkillEffect(id), "muted")).Cls("grow"), dots, Ui.Btn("", () => Game.Progress.SpendPoint(i), "primary small", "plus", s.skillPoints > 0 && lv < ProgressionManager.MaxSkill)), lv < ProgressionManager.MaxSkill ? Ui.Bar(s.skillXp[(int)id] / ProgressionManager.SkillXpNeed(lv), Ui.Orange, "thin") : null)); } return b; }
            p.Add(Ui.Box("row grow", Ui.Scroll("bec1", Group(Loc.T("Teknik"), ProgressionManager.Technical)).Cls("grow half"), Ui.Scroll("bec2", Group(Loc.T("Ticari"), ProgressionManager.Commercial)).Cls("grow half")));
        }
        static void Equipment(VisualElement p)
        {
            var g = Ui.Box("grid"); foreach (var e in Game.Db.equipment.OrderBy(e => e.shopLevel).ThenBy(e => e.price)) { var ee = e; bool own = Game.State.equipment.Contains(e.id); g.Add(Ui.Box("jcard", Ui.Row(Ui.Icon(e.iconGlyph, own ? Ui.Green : Ui.Teal, 38), Ui.Text(e.Title, "h3").Cls("grow"), own ? Ui.Badge(Loc.T("Sahipsin"), "green") : null), Ui.Text(e.Desc, "p"), own ? null : Ui.Row(Ui.Text(Fmt.Money(e.price), "price"), Ui.Grow(), Ui.BtnWhy(Loc.T("Satın al"), Game.Upgrades.WhyNot(e), () => Game.Upgrades.Buy(ee), "primary", "cart")))); } p.Add(Ui.Scroll("ekip", g).Cls("grow"));
        }
        static void Expansions(VisualElement p)
        {
            var c = Ui.Col(); foreach (var e in Game.Db.expansions.OrderBy(e => e.order)) { var ee = e; bool own = Game.State.expansions.Contains(e.id); c.Add(Ui.Box("card exp" + (own ? " own" : ""), Ui.Row(Ui.Box("num", Ui.Text((e.order + 1).ToString(), "h2")), Ui.Col(Ui.Text(e.Title, "h3"), Ui.Text(e.Desc, "muted"), Ui.Text($"{e.area.width * e.area.height} m²" + (e.depotCapacity > 0 ? Loc.F($" · Depo +{e.depotCapacity}") : "") + (e.customerBonus > 0 ? Loc.F($" · Müşteri +%{e.customerBonus * 100:0}") : "") + Loc.F($" · Prestij +{e.prestige} · Kira +{Fmt.Money(e.dailyRent)}/gün"), "muted")).Cls("grow"), own ? Ui.Badge(Loc.T("Alan açık"), "green") : Ui.Col(Ui.Text(Fmt.Money(e.price), "price right"), Ui.BtnWhy(Loc.T("Alanı aç"), Game.Upgrades.WhyNot(e), () => { if (Game.Upgrades.Buy(ee)) Game.UI.CloseAll(); }, "primary", "plus"))))); } p.Add(Ui.Scroll("alan", c).Cls("grow"));
        }
    }

    static class StaffPage
    {
        public static void Build(VisualElement p, ManagementWindow w)
        {
            var em = Game.Employees; var s = Game.State; p.Add(Ui.Box("row stats", Ui.Stat(Loc.T("Kadro"), $"{s.employees.Count}/{em.MaxStaff}"), Ui.Stat(Loc.T("Günlük maaş"), Fmt.Money(Game.Economy.DailySalaries)))); if (!em.Unlocked) p.Add(Ui.Box("card", Ui.Row(Ui.Icon("lock", Ui.Orange, 28), Ui.Text(Loc.F($"Çalışanlar mağaza seviyesi {EmployeeManager.UnlockLevel} ile açılır. O zamana kadar bütün işler sende!"), "p"))));
            var a = Ui.Section(Loc.T("Ekibin")); foreach (var e in s.employees) { var ee = e; var ai = em.Staff.Find(x => x.Data == e); a.Add(Ui.Box("card", Head(e), Ui.Text(Loc.T("Şu an: ") + (ai ? ai.Status : "-"), "muted"), Ui.Row(Ui.Text(e.skill < 5 ? Loc.F($"Gelişim {e.xp:0}/{e.skill * 60}") : Loc.T("En üst beceri"), "muted"), Ui.Grow(), Ui.Btn(Loc.T("İşten çıkar"), () => Game.UI.Confirm(Loc.T("İşten çıkarılsın mı?"), Loc.F($"{ee.name} ekipten ayrılacak."), Loc.T("Çıkar"), () => em.Fire(ee), true), "small")))); } if (s.employees.Count == 0) a.Add(Ui.Text(Loc.T("Henüz çalışan yok."), "muted"));
            if (s.employees.Any(e => e.role == EmployeeRole.Manager)) a.Add(Ui.Box("card", Ui.Row(Ui.Col(Ui.Text(Loc.T("Otomatik stok yenileme"), "b"), Ui.Text(Loc.T("Yönetici gün sonunda kasanın en çok üçte biriyle eksikleri sipariş eder."), "muted")).Cls("grow"), Ui.Btn(s.autoRestock ? Loc.T("Açık") : Loc.T("Kapalı"), () => { s.autoRestock = !s.autoRestock; w.MarkDirty(); }, s.autoRestock ? "primary" : ""))));
            var b = Ui.Section(Loc.T("Adaylar")); foreach (var e in s.candidates) { var ee = e; b.Add(Ui.Box("card", Head(e), Ui.Text(EmployeeManager.Duty(e.role), "p"), Ui.Row(Ui.Grow(), Ui.BtnWhy(Loc.T("İşe al"), em.WhyNot(e), () => em.Hire(ee), "primary", "plus")))); } p.Add(Ui.Box("row grow", Ui.Scroll("per1", a).Cls("grow half"), Ui.Scroll("per2", b).Cls("grow half")));
        }
        static VisualElement Head(EmployeeData e) => Ui.Row(Ui.Box("avatar", Ui.Icon("people", Ui.White, 28)), Ui.Col(Ui.Text(e.name, "b"), Ui.Text(CategoryInfo.RoleName(e.role), "muted")).Cls("grow"), Ui.Col(Ui.Stars(e.skill, 16), Ui.Text(Fmt.Money(e.salary) + Loc.T("/gün"), "right")));
    }

    static class StorePage
    {
        static CategoryGroup cg = CategoryGroup.Games; static int pct = 15, days = 3;
        public static void Build(VisualElement p, ManagementWindow w)
        {
            var s = Game.State; var left = Ui.Section(Loc.T("Dekorasyon"), Ui.Box("card", Ui.Text(Loc.T("Mobilyaları sürükle, R ile döndür, yeni raf ve süsler al."), "p"), Ui.Btn(Loc.T("Dekorasyon modunu aç"), Game.UI.BeginDecor, "primary", "paint"))); var fl = Ui.Box("row wrap"); for (int i = 0; i < ArtLibrary.FloorNames.Length; i++) { int k = i; bool own = s.ownedFloors.Contains(i); fl.Add(Ui.Btn(Loc.T(ArtLibrary.FloorNames[i]) + (own ? "" : $" ({Fmt.Money(ArtLibrary.FloorPrices[i])})"), () => { Game.Upgrades.SetFloor(k); w.MarkDirty(); }, "small pill" + (s.floorStyle == i ? " on" : ""))); } left.With(Ui.Text(Loc.T("Zemin kaplaması"), "b"), fl);
            var wl = Ui.Box("row wrap"); for (int i = 0; i < ArtLibrary.WallNames.Length; i++) { int k = i; var sw = Ui.Box("swatch"); sw.style.backgroundColor = ArtLibrary.WallColors[i]; var b = Ui.Btn(Loc.T(ArtLibrary.WallNames[i]), () => { Game.Upgrades.SetWall(k); w.MarkDirty(); }, "small pill" + (s.wallStyle == i ? " on" : "")); b.Insert(0, sw); wl.Add(b); } left.With(Ui.Text(Loc.T("Duvar rengi"), "b"), wl);
            var hours = Ui.Section(Loc.T("Çalışma saatleri"), Ui.Box("card", Ui.Choice(Loc.T("Açılış"), Fmt.Hour(s.openHour), d => { s.openHour = Mathf.Clamp(s.openHour + d, 7, 12); if (Game.Day.BeforeOpening) s.minute = (s.openHour - .5f) * 60; w.MarkDirty(); }), Ui.Choice(Loc.T("Kapanış"), Fmt.Hour(s.closeHour), d => { s.closeHour = Mathf.Clamp(s.closeHour + d, Mathf.Max(16, (int)(s.minute / 60) + 1), 22); w.MarkDirty(); }), Ui.Text(Loc.T("Uzun gün daha çok müşteri demektir."), "muted"))); left.Add(hours);
            var camp = Ui.Section(Loc.T("Kampanya")); var gr = Ui.Box("row wrap"); foreach (CategoryGroup g in Enum.GetValues(typeof(CategoryGroup))) { var gg = g; gr.Add(Ui.Btn(CategoryInfo.GroupName(g), () => { cg = gg; w.MarkDirty(); }, "small pill" + (cg == g ? " on" : ""))); } var active = s.campaigns.Where(c => c.endDay >= s.day).ToList(); int cost = Game.Products.CampaignCost(pct, days);
            camp.Add(Ui.Box("card", Ui.Text(Loc.T("Seçilen gruptaki bütün ürünler indirime girer, mağazaya daha çok müşteri gelir."), "p"), gr, Ui.Choice(Loc.T("İndirim"), Fmt.Pc(pct), d => { pct = Mathf.Clamp(pct + d * 5, 5, 40); w.MarkDirty(); }), Ui.Choice(Loc.T("Süre"), Loc.F($"{days} gün"), d => { days = Mathf.Clamp(days + d, 1, 7); w.MarkDirty(); }), Ui.Row(Ui.Text(Fmt.Money(cost), "price"), Ui.Grow(), Ui.Btn(Loc.T("Kampanyayı başlat"), () => Game.Products.StartCampaign(cg, pct, days), "primary", "tag", Game.State.money >= cost)))); foreach (var c in active) camp.Add(Ui.Box("card", Ui.Row(Ui.Icon("tag", Ui.Orange, 24), Ui.Text($"{CategoryInfo.GroupName(c.group)}: {Fmt.Pc(c.percent)}", "b"), Ui.Grow(), Ui.Text(Loc.F($"{c.endDay}. güne kadar"), "muted"))));
            p.Add(Ui.Box("row grow", Ui.Scroll("mag1", left).Cls("grow half"), Ui.Scroll("mag2", camp).Cls("grow half")));
        }
    }
}
