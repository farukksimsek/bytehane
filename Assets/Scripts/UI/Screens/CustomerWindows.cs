using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Bytehane
{
    /// <summary>Müşteri kartı: ad, tip ve sabır.</summary>
    static class CustomerCard
    {
        public static VisualElement Make(CustomerAI c) => Ui.Box("cust", Ui.Box("avatar", Ui.Icon("people", Ui.White, 34)), Ui.Col(Ui.Text(c.DisplayName, "h2"), Ui.Text(c.Type.displayName, "muted")), Ui.Grow(), Ui.Col(Ui.Text("Memnuniyet", "muted"), Ui.Bar(c.Satisfaction, c.Satisfaction > .6f ? Ui.Green : Ui.Orange, "w160")));
    }

    /// <summary>Kasa: ürünleri tek tek okut, indirim ve ek ürün öner, ödemeyi al.</summary>
    public class CheckoutWindow : UiWindow
    {
        readonly CustomerAI c; readonly HashSet<BasketItem> scanned = new(); int discount; ProductDef upsell; bool offered, accepted; string say = "Bunları alacağım.";
        public CheckoutWindow(CustomerAI c) : base("Kasa", "cart", "w-m") { this.c = c; upsell = Suggest(); Closed += () => { if (c) c.Serving = false; }; }

        ProductDef Suggest()
        {
            var cats = c.Basket.Select(b => b.product.category).ToHashSet(); int left = c.Budget - c.Basket.Sum(b => b.price); return Game.State.stock.Where(s => s.depot > 0).Select(s => Game.Db.Product(s.id)).Where(p => p && !cats.Contains(p.category) && p.marketPrice < 2500 && Game.Products.Price(p) <= left && c.Type.interests.Any(i => i.category == p.category)).OrderByDescending(Game.Products.Demand).FirstOrDefault();
        }

        protected override void Build()
        {
            var belt = Ui.Box("belt"); foreach (var b in c.Basket) { var it = b; bool ok = scanned.Contains(b); var card = Ui.Box("scan" + (ok ? " ok" : ""), Ui.Thumb(b.product, 120), Ui.Text(b.product.displayName, "scan-t"), Ui.Text(Fmt.Money(b.price), "price"), ok ? Ui.Row(Ui.Icon("check", Ui.Green, 22), Ui.Text("Okundu", "good")) : Ui.Text("Okutmak için tıkla", "muted")); card.RegisterCallback<ClickEvent>(_ => { if (scanned.Add(it)) { GameEvents.Play("bip"); MarkDirty(); } }); belt.Add(card); }
            int gross = c.Basket.Where(scanned.Contains).Sum(b => b.price) + (accepted ? Game.Products.Price(upsell) : 0); bool all = scanned.Count == c.Basket.Count; var disc = Ui.Row(Ui.Text("İndirim", "line-name")); foreach (var d in new[] { 0, 5, 10 }) { int dd = d; disc.Add(Ui.Btn(d == 0 ? "Yok" : "%" + d, () => { discount = dd; MarkDirty(); }, "small pill" + (discount == d ? " on" : ""))); }
            var side = Ui.Box("side", Ui.Text("“" + say + "”", "quote"), upsell && !offered ? Ui.Box("card upsell", Ui.Row(Ui.Thumb(upsell, 64), Ui.Col(Ui.Text(upsell.displayName, "b"), Ui.Text(Fmt.Money(Game.Products.Price(upsell)), "price"))), Ui.Btn("Bunu da öner", Offer, "small", "chat")) : null, disc, Ui.Line("Ara toplam", Fmt.Money(gross)), discount > 0 ? Ui.Line("İndirim", "-" + Fmt.Money(Mathf.RoundToInt(gross * discount / 100f)), "bad") : null, Ui.Box("line total", Ui.Text("Toplam", "h2"), Ui.Text(Fmt.Money(Mathf.RoundToInt(gross * (100 - discount) / 100f)), "h1")));
            body.With(CustomerCard.Make(c), Ui.Box("row grow", Ui.Scroll(null, belt).Cls("grow"), side)); foot.With(Ui.Text(all ? "Bütün ürünler okundu." : $"{scanned.Count}/{c.Basket.Count} ürün okundu", "muted"), Ui.Grow(), all ? null : Ui.Btn("Hepsini okut", () => { foreach (var b in c.Basket) scanned.Add(b); GameEvents.Play("bip"); MarkDirty(); }, "", "tag"), Ui.Btn("Ödemeyi al", Pay, "primary", "money", all));
        }
        void Offer() { offered = true; accepted = Rng.Chance(.38f + Game.Progress.Skill(SkillId.Sales) * .06f + (c.Satisfaction - .6f) * .3f); say = accepted ? "Aslında işime yarar, onu da ekleyin." : "Teşekkürler, şimdilik bu kadar."; Game.Progress.UseSkill(SkillId.Sales, 3); GameEvents.Play(accepted ? "bip" : "tik"); MarkDirty(); }
        void Pay() { Game.Customers.CompleteSale(c, discount, accepted ? upsell : null); Close(); }
    }

    /// <summary>Yeni tamir / PC / setup siparişinin kabul ekranı.</summary>
    public class OfferWindow : UiWindow
    {
        readonly CustomerAI c; bool decided;
        public OfferWindow(CustomerAI c) : base(c.Intent switch { CustomerIntent.RepairDrop => "Yeni servis kaydı", CustomerIntent.BuildOrder => "Bilgisayar siparişi", _ => "Setup siparişi" }, c.Intent == CustomerIntent.RepairDrop ? "wrench" : c.Intent == CustomerIntent.BuildOrder ? "cpu" : "monitor", "w-s2") { this.c = c; Closed += () => { if (c && !decided) c.Serving = false; }; }
        protected override void Build()
        {
            var j = c.Job; body.With(CustomerCard.Make(c), Ui.Text("“" + j.request + "”", "quote"), JobInfo.Lines(j)); if (j.special) body.Add(Ui.Badge("Özel iş: daha yüksek itibar", "gold"));
            foot.With(Ui.Btn("Reddet", () => { decided = true; Game.Customers.DeclineOffer(c); Close(); }), Ui.Grow(), Ui.Btn(j.type == JobType.Repair ? "Teslim al" : "Siparişi al", () => { decided = true; Game.Customers.AcceptOffer(c); Close(); }, "primary", "check"));
        }
    }

    public static class JobInfo
    {
        public static VisualElement Lines(JobData j)
        {
            var b = Ui.Box("lines"); if (j.type == JobType.Repair) b.With(Ui.Line("Bilgisayar", j.pcModel), Ui.Line("Şikâyet", j.title), Ui.Line("Tahmini işçilik", Fmt.Money(j.fee)), Ui.Line("Tahmini parça", j.partsEstimate > 0 ? Fmt.Money(j.partsEstimate) : "Gerekmeyebilir"));
            else if (j.type == JobType.Build) b.With(Ui.Line("Kullanım", CategoryInfo.PurposeName(j.purpose)), Ui.Line("Bütçe", Fmt.Money(j.budget) + (j.quantity > 1 ? $" x {j.quantity}" : "")), Ui.Line("İstenen performans", $"{j.targetScore} puan"), Ui.Line("En az RAM", $"{j.minRam} GB"), j.wantsRgb ? Ui.Line("Tercih", "RGB aydınlatma") : null);
            else b.With(Ui.Line("Tarz", j.brief.style), Ui.Line("Renk", CategoryInfo.ToneName(j.brief.tone)), Ui.Line("Bütçe", Fmt.Money(j.budget)), Ui.Line("İstenenler", string.Join(", ", j.brief.required.Select(CategoryInfo.Name)) + (j.brief.dualMonitor ? " (2 monitör)" : "")));
            return b.With(Ui.Line("Teslim", j.dueDay == Game.State.day ? "Bugün" : $"{j.dueDay}. gün ({Fmt.DayName(j.dueDay)})"));
        }
        public static string Status(JobData j) => j.status switch { JobStatus.Waiting => j.assignedTo != 0 ? "Uzmanda" : "Bekliyor", JobStatus.InProgress => "Sürüyor", JobStatus.Ready => "Teslime hazır", JobStatus.Delivered => "Teslim edildi", _ => "İptal" };
    }

    public class PickupWindow : UiWindow
    {
        readonly CustomerAI c; public PickupWindow(CustomerAI c) : base("Teslimat", "check", "w-s2") { this.c = c; Closed += () => { if (c && c.Job.status == JobStatus.Ready) c.Serving = false; }; }
        protected override void Build()
        {
            var j = c.Job; body.With(CustomerCard.Make(c), Ui.Box("center", Ui.Text(j.title, "h2"), Ui.Stars(JobManager.Stars(j.score), 40), Ui.Text($"İş kalitesi: {j.score}/100", "muted")), Ui.Box("lines", Ui.Line("Ücret", Fmt.Money(j.fee)), j.partsCharge > 0 ? Ui.Line(j.type == JobType.Setup ? "Ürünler" : "Parçalar", Fmt.Money(j.partsCharge)) : null, j.quantity > 1 ? Ui.Line("Adet", j.quantity.ToString()) : null, Ui.Line("Toplam", Fmt.Money(j.Total), "b")));
            if (JobManager.Stars(j.score) <= 1) body.Add(Ui.Text("Müşteri işi yetersiz buldu, ücretin %75'ini ödeyecek.", "bad p")); foot.With(Ui.Grow(), Ui.Btn("Teslim et ve ödemeyi al", () => { Game.Customers.CompletePickup(c); Close(); }, "primary", "money"));
        }
    }

    /// <summary>Raf başında gelen soruya verilen yanıt satın alma ihtimalini değiştirir.</summary>
    public class QuestionWindow : UiWindow
    {
        readonly CustomerAI c; readonly List<(string text, float bonus, string reply)> options = new(); string reply; bool answered;
        public QuestionWindow(CustomerAI c) : base("Müşteri sorusu", "chat", "w-s2")
        {
            this.c = c; var p = c.AskedProduct; float ratio = Game.Products.Price(p) / (float)Mathf.Max(1, p.marketPrice); bool good = p.quality >= 3 && ratio <= 1.12f; bool wantsBudget = c.Type.priceSensitivity > 1.05f;
            options.Add(($"{p.displayName}: {p.SpecLine}. {(good ? "Fiyatına göre çok iyi bir seçim." : "Temel ihtiyaçları rahat karşılar.")}", .12f, "Açıklama için teşekkürler, aklıma yattı.")); options.Add(("Bu gördüğünüz en iyi ürün, düşünmeden alın!", good ? .06f : -.18f, good ? "Bu kadar güveniyorsanız bir bakayım." : "Hmm, biraz abarttınız sanki.")); options.Add((wantsBudget ? "Bütçeniz neyse söyleyin, ona göre en mantıklısını seçelim." : "Nasıl kullanacağınızı anlatın, doğru ürünü birlikte bulalım.", c.Type.qualityFocus > .55f || wantsBudget ? .18f : .1f, "Çok ilgilisiniz, sağ olun."));
            for (int i = options.Count - 1; i > 0; i--) { int k = Rng.Range(0, i + 1); (options[i], options[k]) = (options[k], options[i]); } Closed += () => { if (c && !answered) c.Serving = false; };
        }
        protected override void Build()
        {
            var p = c.AskedProduct; body.With(CustomerCard.Make(c), Ui.Row(Ui.Thumb(p, 110), Ui.Col(Ui.Text(p.displayName, "h3"), Ui.Text(p.SpecLine, "muted"), Ui.Row(Ui.Quality(p.quality), Ui.Text(Fmt.Money(Game.Products.Price(p)), "price")))), Ui.Text("“" + (reply ?? c.Question) + "”", "quote"));
            if (reply != null) { foot.With(Ui.Grow(), Ui.Btn("Tamam", Close, "primary")); return; } foreach (var o in options) { var oo = o; body.Add(Ui.Btn(o.text, () => { answered = true; reply = oo.reply; Game.Progress.UseSkill(SkillId.Service, 6); c.Serving = false; c.Answered(oo.bonus); MarkDirty(); }, "answer")); }
        }
    }
}
