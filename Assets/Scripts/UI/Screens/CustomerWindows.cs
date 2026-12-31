using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace RigRepair
{
    /// <summary>Müşteri kartı: ad, tip ve sabır.</summary>
    static class CustomerCard
    {
        public static VisualElement Make(CustomerAI c) => Ui.Box("cust", Ui.Box("avatar", Ui.Icon("people", Ui.White, 34)), Ui.Col(Ui.Text(c.DisplayName, "h2"), Ui.Text(c.Type.Title, "muted")), Ui.Grow(), Ui.Col(Ui.Text(Loc.T("Memnuniyet"), "muted"), Ui.Bar(c.Satisfaction, c.Satisfaction > .6f ? Ui.Green : Ui.Orange, "w160")));
    }

    /// <summary>Kasa: ürünleri tek tek okut, indirim ve ek ürün öner, ödemeyi al.</summary>
    public class CheckoutWindow : UiWindow
    {
        readonly CustomerAI c; readonly HashSet<BasketItem> scanned = new(); int discount; ProductDef upsell; bool offered, accepted; string say = Loc.T("Bunları alacağım.");
        public CheckoutWindow(CustomerAI c) : base(Loc.T("Satış kasası"), "cart", "w-m") { this.c = c; upsell = Suggest(); Closed += () => { if (c) c.Serving = false; }; }

        ProductDef Suggest()
        {
            var cats = c.Basket.Select(b => b.product.category).ToHashSet(); int left = c.Budget - c.Basket.Sum(b => b.price); return Game.State.stock.Where(s => s.depot > 0).Select(s => Game.Db.Product(s.id)).Where(p => p && !cats.Contains(p.category) && p.marketPrice < 2500 && Game.Products.Price(p) <= left && c.Type.interests.Any(i => i.category == p.category)).OrderByDescending(Game.Products.Demand).FirstOrDefault();
        }

        protected override void Build()
        {
            var belt = Ui.Box("belt"); foreach (var b in c.Basket) { var it = b; bool ok = scanned.Contains(b); var card = Ui.Box("scan" + (ok ? " ok" : ""), Ui.Thumb(b.product, 120), Ui.Text(b.product.Title, "scan-t"), Ui.Text(Fmt.Money(b.price), "price"), ok ? Ui.Row(Ui.Icon("check", Ui.Green, 22), Ui.Text(Loc.T("Okundu"), "good")) : Ui.Text(Loc.T("Okutmak için tıkla"), "muted")); card.RegisterCallback<ClickEvent>(_ => { if (scanned.Add(it)) { GameEvents.Play("bip"); MarkDirty(); } }); belt.Add(card); }
            int gross = c.Basket.Where(scanned.Contains).Sum(b => b.price) + (accepted ? Game.Products.Price(upsell) : 0); bool all = scanned.Count == c.Basket.Count; var disc = Ui.Row(Ui.Text(Loc.T("İndirim"), "line-name")); foreach (var d in new[] { 0, 5, 10 }) { int dd = d; disc.Add(Ui.Btn(d == 0 ? Loc.T("Yok") : Fmt.Pc(d), () => { discount = dd; MarkDirty(); }, "small pill" + (discount == d ? " on" : ""))); }
            var side = Ui.Box("side", Ui.Text("“" + say + "”", "quote"), upsell && !offered ? Ui.Box("card upsell", Ui.Row(Ui.Thumb(upsell, 64), Ui.Col(Ui.Text(upsell.Title, "b"), Ui.Text(Fmt.Money(Game.Products.Price(upsell)), "price"))), Ui.Btn(Loc.T("Bunu da öner"), Offer, "small", "chat")) : null, disc, Ui.Line(Loc.T("Ara toplam"), Fmt.Money(gross)), discount > 0 ? Ui.Line(Loc.T("İndirim"), "-" + Fmt.Money(Mathf.RoundToInt(gross * discount / 100f)), "bad") : null, Ui.Box("line total", Ui.Text(Loc.T("Toplam"), "h2"), Ui.Text(Fmt.Money(Mathf.RoundToInt(gross * (100 - discount) / 100f)), "h1")));
            body.With(CustomerCard.Make(c), Ui.Box("row grow", Ui.Scroll(null, belt).Cls("grow"), side)); foot.With(Ui.Text(all ? Loc.T("Bütün ürünler okundu.") : Loc.F($"{scanned.Count}/{c.Basket.Count} ürün okundu"), "muted"), Ui.Grow(), all ? null : Ui.Btn(Loc.T("Hepsini okut"), () => { foreach (var b in c.Basket) scanned.Add(b); GameEvents.Play("bip"); MarkDirty(); }, "", "tag"), Ui.Btn(Loc.T("Ödemeyi al"), Pay, "primary", "money", all));
        }
        void Offer() { offered = true; accepted = Rng.Chance(.38f + Game.Progress.Skill(SkillId.Sales) * .06f + (c.Satisfaction - .6f) * .3f); say = accepted ? Loc.T("Aslında işime yarar, onu da ekleyin.") : Loc.T("Teşekkürler, şimdilik bu kadar."); Game.Progress.UseSkill(SkillId.Sales, 3); GameEvents.Play(accepted ? "bip" : "tik"); MarkDirty(); }
        void Pay() { Game.Customers.CompleteSale(c, discount, accepted ? upsell : null); Close(); }
    }

    /// <summary>Yeni tamir / PC / setup siparişinin kabul ekranı.</summary>
    public class OfferWindow : UiWindow
    {
        readonly CustomerAI c; bool decided;
        public OfferWindow(CustomerAI c) : base(c.Intent switch { CustomerIntent.RepairDrop => Loc.T("Yeni servis kaydı"), CustomerIntent.BuildOrder => Loc.T("Bilgisayar siparişi"), _ => Loc.T("Setup siparişi") }, c.Intent == CustomerIntent.RepairDrop ? "wrench" : c.Intent == CustomerIntent.BuildOrder ? "cpu" : "monitor", "w-s2") { this.c = c; Closed += () => { if (c && !decided) c.Serving = false; }; }
        protected override void Build()
        {
            var j = c.Job; body.With(CustomerCard.Make(c), Ui.Text("“" + j.Request + "”", "quote"), JobInfo.Lines(j)); if (j.special) body.Add(Ui.Badge(Loc.T("Özel iş: daha yüksek itibar"), "gold"));
            foot.With(Ui.Btn(Loc.T("Reddet"), () => { decided = true; Game.Customers.DeclineOffer(c); Close(); }), Ui.Grow(), Ui.Btn(j.type == JobType.Repair ? Loc.T("Teslim al") : Loc.T("Siparişi al"), () => { decided = true; Game.Customers.AcceptOffer(c); Close(); }, "primary", "check"));
        }
    }

    public static class JobInfo
    {
        public static VisualElement Lines(JobData j)
        {
            var b = Ui.Box("lines"); if (j.type == JobType.Repair) b.With(Ui.Line(Loc.T("Bilgisayar"), j.pcModel), Ui.Line(Loc.T("Şikâyet"), j.Title), Ui.Line(Loc.T("Tahmini işçilik"), Fmt.Money(j.fee)), Ui.Line(Loc.T("Tahmini parça"), j.partsEstimate > 0 ? Fmt.Money(j.partsEstimate) : Loc.T("Gerekmeyebilir")));
            else if (j.type == JobType.Build) b.With(Ui.Line(Loc.T("Kullanım"), CategoryInfo.PurposeName(j.purpose)), Ui.Line(Loc.T("Bütçe"), Fmt.Money(j.budget) + (j.quantity > 1 ? $" x {j.quantity}" : "")), Ui.Line(Loc.T("İstenen performans"), Loc.F($"{j.targetScore} puan")), Ui.Line(Loc.T("En az RAM"), Loc.F($"{j.minRam} GB")), j.wantsRgb ? Ui.Line(Loc.T("Tercih"), Loc.T("RGB aydınlatma")) : null);
            else b.With(Ui.Line(Loc.T("Tarz"), Loc.T(j.brief.style)), Ui.Line(Loc.T("Renk"), CategoryInfo.ToneName(j.brief.tone)), Ui.Line(Loc.T("Bütçe"), Fmt.Money(j.budget)), Ui.Line(Loc.T("İstenenler"), string.Join(", ", j.brief.required.Select(CategoryInfo.Name)) + (j.brief.dualMonitor ? Loc.T(" (2 monitör)") : "")));
            return b.With(Ui.Line(Loc.T("Teslim"), j.dueDay == Game.State.day ? Loc.T("Bugün") : Loc.F($"{j.dueDay}. gün ({Fmt.DayName(j.dueDay)})")));
        }
        public static string Status(JobData j) => j.status switch { JobStatus.Waiting => j.assignedTo != 0 ? Loc.T("Uzmanda") : Loc.T("Bekliyor"), JobStatus.InProgress => Loc.T("Sürüyor"), JobStatus.Ready => Loc.T("Teslime hazır"), JobStatus.Delivered => Loc.T("Teslim edildi"), _ => Loc.T("İptal") };
    }

    public class PickupWindow : UiWindow
    {
        readonly CustomerAI c; public PickupWindow(CustomerAI c) : base(Loc.T("Teslimat"), "check", "w-s2") { this.c = c; Closed += () => { if (c && c.Job.status == JobStatus.Ready) c.Serving = false; }; }
        protected override void Build()
        {
            var j = c.Job; body.With(CustomerCard.Make(c), Ui.Box("center", Ui.Text(j.Title, "h2"), Ui.Stars(JobManager.Stars(j.score), 40), Ui.Text(Loc.F($"İş kalitesi: {j.score}/100"), "muted")), Ui.Box("lines", Ui.Line(Loc.T("Ücret"), Fmt.Money(j.fee)), j.partsCharge > 0 ? Ui.Line(j.type == JobType.Setup ? Loc.T("Ürünler") : Loc.T("Parçalar"), Fmt.Money(j.partsCharge)) : null, j.quantity > 1 ? Ui.Line(Loc.T("Adet"), j.quantity.ToString()) : null, Ui.Line(Loc.T("Toplam"), Fmt.Money(j.Total), "b")));
            if (JobManager.Stars(j.score) <= 1) body.Add(Ui.Text(Loc.T("Müşteri işi yetersiz buldu, ücretin %75'ini ödeyecek."), "bad p")); foot.With(Ui.Grow(), Ui.Btn(Loc.T("Teslim et ve ödemeyi al"), () => { Game.Customers.CompletePickup(c); Close(); }, "primary", "money"));
        }
    }

    /// <summary>Raf başında gelen soruya verilen yanıt satın alma ihtimalini değiştirir.</summary>
    public class QuestionWindow : UiWindow
    {
        readonly CustomerAI c; readonly List<(string text, float bonus, string reply)> options = new(); string reply; bool answered;
        public QuestionWindow(CustomerAI c) : base(Loc.T("Müşteri sorusu"), "chat", "w-s2")
        {
            this.c = c; var p = c.AskedProduct; float ratio = Game.Products.Price(p) / (float)Mathf.Max(1, p.marketPrice); bool good = p.quality >= 3 && ratio <= 1.12f; bool wantsBudget = c.Type.priceSensitivity > 1.05f;
            options.Add(($"{p.Title}: {p.SpecLine}. {(good ? Loc.T("Fiyatına göre çok iyi bir seçim.") : Loc.T("Temel ihtiyaçları rahat karşılar."))}", .12f, Loc.T("Açıklama için teşekkürler, aklıma yattı."))); options.Add((Loc.T("Bu gördüğünüz en iyi ürün, düşünmeden alın!"), good ? .06f : -.18f, good ? Loc.T("Bu kadar güveniyorsanız bir bakayım.") : Loc.T("Hmm, biraz abarttınız sanki."))); options.Add((wantsBudget ? Loc.T("Bütçeniz neyse söyleyin, ona göre en mantıklısını seçelim.") : Loc.T("Nasıl kullanacağınızı anlatın, doğru ürünü birlikte bulalım."), c.Type.qualityFocus > .55f || wantsBudget ? .18f : .1f, Loc.T("Çok ilgilisiniz, sağ olun.")));
            for (int i = options.Count - 1; i > 0; i--) { int k = Rng.Range(0, i + 1); (options[i], options[k]) = (options[k], options[i]); } Closed += () => { if (c && !answered) c.Serving = false; };
        }
        protected override void Build()
        {
            var p = c.AskedProduct; body.With(CustomerCard.Make(c), Ui.Row(Ui.Thumb(p, 110), Ui.Col(Ui.Text(p.Title, "h3"), Ui.Text(p.SpecLine, "muted"), Ui.Row(Ui.Quality(p.quality), Ui.Text(Fmt.Money(Game.Products.Price(p)), "price")))), Ui.Text("“" + (reply ?? c.Question) + "”", "quote"));
            if (reply != null) { foot.With(Ui.Grow(), Ui.Btn(Loc.T("Tamam"), Close, "primary")); return; } foreach (var o in options) { var oo = o; body.Add(Ui.Btn(o.text, () => { answered = true; reply = oo.reply; Game.Progress.UseSkill(SkillId.Service, 6); c.Serving = false; c.Answered(oo.bonus); MarkDirty(); }, "answer")); }
        }
    }
}
