using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Bytehane
{
    /// <summary>Tamir, toplama ve setup siparişlerinin yaşam döngüsü: kayıt, teslim, puan, ödeme, yorum.</summary>
    public class JobManager : GameSystem
    {
        public IEnumerable<JobData> OpenJobs => Game.State.jobs.Where(j => j.Open);
        public int Count(JobType t) => Game.State.jobs.Count(j => j.type == t && j.Open);
        public JobData Find(int id) => Game.State.jobs.Find(j => j.id == id);
        public const int MaxOpen = 8;
        public bool Full => OpenJobs.Count() >= MaxOpen;
        float RepFactor => 1 + Game.State.reputation * .003f;

        // ---------------- Üretim (henüz kabul edilmemiş) ----------------
        public JobData CreateRepair(CustomerTypeDef c, string name, int look)
        {
            var s = Game.State; var f = Rng.Weighted(Game.Db.faults.Where(x => x.unlockLevel <= s.shopLevel).ToList(), x => 1f / x.difficulty + .3f); var j = Base(JobType.Repair, c, name, look); j.pcModel = Names.PcModel(); j.faultId = f.id; j.title = f.complaintTitle; j.request = Rng.Pick(f.complaints);
            j.pc = PcFactory.Random(Game.Db, s.shopLevel); PcFactory.Apply(j.pc, f.kind, Game.Db); float fee = f.laborFee;
            int adv = Game.Progress.Skill(SkillId.AdvancedRepair); if (adv > 0 && s.shopLevel >= 4 && Rng.Chance(.1f + adv * .07f))
            { var f2 = Rng.Pick(Game.Db.faults.Where(x => x.id != f.id && x.unlockLevel <= s.shopLevel && x.kind is FaultKind.Dust or FaultKind.DryPaste or FaultKind.BadFan or FaultKind.Malware && x.id != f.id).ToList()); if (f2) { PcFactory.Apply(j.pc, f2.kind, Game.Db); j.secondFaultId = f2.id; fee = (fee + f2.laborFee) * 1.25f; j.request += " Bir de başka bir tuhaflık daha var."; j.special = true; } }
            j.fee = Round50(fee * RepFactor * (1 + Game.Progress.Skill(SkillId.PartSwap) * .04f)); j.partsEstimate = f.needsPart ? EstimatePart(f, j.pc) : 0; j.dueDay = s.day + 2; j.budget = Round50((j.fee + j.partsEstimate) * 1.35f + 500); return j;
        }
        int EstimatePart(FaultDef f, PcState pc)
        {
            var old = pc.slots.Where(x => x.Filled).Select(x => Game.Db.Part(x.part)).FirstOrDefault(p => p.category == f.partCategory); if (old) return old.marketPrice; return Game.Db.Parts(f.partCategory).Min(p => p.marketPrice);
        }

        static readonly Dictionary<Purpose, (int min, int max)> Budgets = new()
        {
            { Purpose.Student, (21000, 29000) }, { Purpose.Office, (20000, 30000) }, { Purpose.Gaming1080, (32000, 46000) }, { Purpose.Design, (45000, 68000) }, { Purpose.Gaming1440, (52000, 76000) }, { Purpose.Stream, (60000, 90000) }, { Purpose.VideoEdit, (62000, 100000) }, { Purpose.Gaming4K, (95000, 165000) }
        };
        public JobData CreateBuild(CustomerTypeDef c, string name, int look)
        {
            var s = Game.State; var options = (c && c.buildPurposes.Length > 0 ? c.buildPurposes : new[] { Purpose.Student, Purpose.Office, Purpose.Gaming1080 }).Where(p => Budgets[p].min < 34000 + s.shopLevel * 9000 + s.reputation * 300).ToList(); if (options.Count == 0) options.Add(Purpose.Gaming1080);
            var j = Base(JobType.Build, c, name, look); j.purpose = Rng.Pick(options); var b = Budgets[j.purpose]; j.budget = Mathf.RoundToInt(Rng.Range(b.min, b.max) * (1 + s.reputation * .001f) / 500) * 500; j.wantsRgb = j.purpose is Purpose.Gaming1080 or Purpose.Gaming1440 or Purpose.Gaming4K or Purpose.Stream && Rng.Chance(.45f);
            var parts = Game.Products.Available.ToList(); var best = BuildAdvisor.Best(j.purpose, j.budget, parts, j.wantsRgb); for (int i = 0; best == null && i < 8; i++) { j.budget = Mathf.RoundToInt(j.budget * 1.15f / 500) * 500; best = BuildAdvisor.Best(j.purpose, j.budget, parts, j.wantsRgb); }
            if (best == null) { j.purpose = Purpose.Student; j.wantsRgb = false; j.budget = 45000; best = BuildAdvisor.Best(j.purpose, j.budget, parts); }
            j.targetScore = Mathf.Max(8, Mathf.FloorToInt((best?.score ?? 20) * Rng.Range(.78f, .9f))); j.minRam = BuildAdvisor.MinRam(j.purpose); j.title = CategoryInfo.PurposeName(j.purpose) + " bilgisayarı"; j.request = BuildLine(j); j.dueDay = s.day + 3; j.fee = 0; return j;
        }
        static string BuildLine(JobData j)
        {
            string what = j.purpose switch { Purpose.Gaming1080 => "Oyunları 1080p'de rahatça oynatacak bir bilgisayar istiyorum.", Purpose.Gaming1440 => "1440p'de yüksek ayar oyun oynamak istiyorum.", Purpose.Gaming4K => "4K oyun için canavar gibi bir sistem istiyorum.", Purpose.Stream => "Hem oynayıp hem yayın açacağım, takılmasın.", Purpose.Office => "Ofis işleri için sessiz ve güvenilir bir bilgisayar lazım.", Purpose.VideoEdit => "Video düzenliyorum, render süreleri kısalsın.", Purpose.Design => "Tasarım programları için güçlü bir bilgisayar arıyorum.", _ => "Okul için uygun fiyatlı bir bilgisayar istiyorum." };
            return $"{Fmt.Money(j.budget)} bütçem var. {what}" + (j.wantsRgb ? " RGB olursa güzel olur." : "");
        }

        static readonly (string style, Tone tone, bool rgb, bool min, bool dual, Category[] req, string line)[] Styles =
        {
            ("Minimalist", Tone.Wood, false, true, false, new[] { Category.Desk, Category.Monitor, Category.Keyboard, Category.Mouse, Category.Chair }, "Sade, ahşap ağırlıklı, göz yormayan bir masa istiyorum."),
            ("Bembeyaz", Tone.White, false, false, false, new[] { Category.Desk, Category.Monitor, Category.Keyboard, Category.Mouse, Category.Headset, Category.Chair }, "Her şey beyaz olsun; masa da, klavye de, koltuk da."),
            ("RGB tutkunu", Tone.Black, true, false, false, new[] { Category.Desk, Category.Monitor, Category.Keyboard, Category.Mouse, Category.Mousepad, Category.Headset, Category.Chair }, "Siyah zemin, bol RGB! Odaya girince ışıldasın."),
            ("Yayıncı", Tone.Black, true, false, true, new[] { Category.Desk, Category.Monitor, Category.Keyboard, Category.Mouse, Category.Microphone, Category.Webcam, Category.Chair }, "Yayın açacağım: çift monitör, mikrofon ve kamera şart."),
            ("Çift monitör", Tone.Black, false, false, true, new[] { Category.Desk, Category.Monitor, Category.Keyboard, Category.Mouse, Category.Chair }, "Yan yana iki monitörlü, düzenli bir masa arıyorum."),
            ("Profesyonel", Tone.Grey, false, true, true, new[] { Category.Desk, Category.Monitor, Category.Keyboard, Category.Mouse, Category.Webcam, Category.Chair }, "Evden çalışıyorum. Profesyonel ve derli toplu olsun."),
        };
        public JobData CreateSetup(CustomerTypeDef c, string name, int look, bool special = false)
        {
            var j = Base(JobType.Setup, c, name, look); var st = special ? Styles[3] : Styles[Rng.Range(0, Styles.Length)]; j.brief = new SetupBrief { style = st.style, tone = st.tone, wantsRgb = st.rgb, minimal = st.min, dualMonitor = st.dual, required = st.req.ToList() };
            var av = Game.Products.Available.ToList(); int Cheap(Category k) { var l = av.Where(p => p.category == k).OrderBy(p => p.marketPrice).ToList(); return l.Count == 0 ? 0 : (int)l.Take(Mathf.Max(1, (l.Count + 1) / 2)).Average(p => p.marketPrice); } int basis = st.req.Sum(Cheap) + (st.dual ? Cheap(Category.Monitor) : 0) + (st.rgb ? 3000 : 1200);
            j.budget = Mathf.CeilToInt(basis * Rng.Range(1.2f, 1.6f) * (special ? 1.4f : 1) / 500) * 500; j.title = st.style + " setup"; j.request = $"{st.line} Bütçem {Fmt.Money(j.budget)}."; j.dueDay = Game.State.day + 3; j.special = special; if (special) { j.request = "Kanalım için özel bir köşe lazım! " + j.request; Accept(j); } return j;
        }

        public void CreateBulk(string firm)
        {
            var j = Base(JobType.Build, Game.Db.Customer("ofis"), firm, 3); j.purpose = Purpose.Office; j.quantity = Rng.Range(4, 8); j.budget = 26000; var best = BuildAdvisor.Best(j.purpose, j.budget, Game.Products.Available); if (best == null) { j.budget = 34000; best = BuildAdvisor.Best(j.purpose, j.budget, Game.Products.Available); } if (best == null) return;
            j.targetScore = Mathf.FloorToInt(best.score * .8f); j.minRam = 16; j.special = true; j.title = $"Toplu ofis siparişi ({j.quantity} adet)"; j.request = $"Ofisimize {j.quantity} adet aynı bilgisayar lazım. Bilgisayar başına {Fmt.Money(j.budget)}. Örneğini toplayın, ekip kalanını aynısından hazırlar."; j.dueDay = Game.State.day + 4; Accept(j);
        }

        JobData Base(JobType t, CustomerTypeDef c, string name, int look) => new() { type = t, customer = name, customerType = c ? c.id : "", dayCreated = Game.State.day, look = look };
        static int Round50(float v) => Mathf.RoundToInt(v / 50) * 50;

        public void Accept(JobData j) { j.id = Game.State.NewId(); j.status = JobStatus.Waiting; Game.State.jobs.Add(j); GameEvents.Notify($"Yeni iş: {j.title} ({j.customer})", ToastKind.Good); GameEvents.RaiseJobs(); }

        public void Cancel(JobData j)
        {
            // Alınmış ama takılmamış ya da takılmış sipariş parçaları depoya döner
            if (j.type == JobType.Build && j.HasPc) foreach (var id in j.chosen) Game.State.Stock(id).depot += Mathf.Max(1, j.quantity);
            j.status = JobStatus.Cancelled; Game.State.jobs.Remove(j); Game.Progress.AddReputation(-2.5f); AddReview(j.customer, 1, "Siparişimi iptal ettiler, hiç memnun kalmadım."); GameEvents.RaiseStock(); GameEvents.RaiseJobs();
        }

        // ---------------- Puanlama ----------------
        public static int RepairScore(JobData j, TestReport t, bool diagnosisRight, int extraTries, float partQuality, bool late)
        {
            float s = 100; if (!diagnosisRight) s -= 18; s -= Mathf.Min(24, extraTries * 9); s -= Mathf.Min(20, j.pc.mistakes * 4); s += (partQuality - 3) * 3; float dust = Mathf.Max(j.pc.dustBoard, Mathf.Max(j.pc.dustCooler, Mathf.Max(j.pc.dustFan, j.pc.dustGpu))); s += dust < .08f ? 4 : 0; s -= t.boots ? t.issues.Count * 14 : 60; if (!j.pc.PanelFastened) s -= 10; if (j.Total > j.budget) s -= 12; if (late) s -= 15; return Mathf.Clamp(Mathf.RoundToInt(s), 0, 100);
        }
        public static int BuildScore(JobData j, TestReport t, float perf, bool rgb, bool late)
        {
            float s = 100, k = j.targetScore <= 0 ? 1 : perf / j.targetScore; s += k >= 1 ? Mathf.Min(6, (k - 1) * 30) : -(1 - k) * 130; int price = j.fee + j.partsCharge; if (price > j.budget) s -= 10 + (price / (float)j.budget - 1) * 160; if (t.ramGb < j.minRam) s -= 10; if (j.wantsRgb && !rgb) s -= 9; s -= t.boots ? t.issues.Count * 10 : 70; s -= Mathf.Min(16, j.pc.mistakes * 3); s += j.pc.cableTidy * 4; if (!j.pc.PanelFastened) s -= 10; if (late) s -= 15; return Mathf.Clamp(Mathf.RoundToInt(s), 0, 100);
        }
        public bool Late(JobData j) => Game.State.day > j.dueDay;

        /// <summary>İş hazır: müşteri mağaza açıkken gelip alır.</summary>
        public void MarkReady(JobData j, int score) { j.score = score; j.status = JobStatus.Ready; j.assignedTo = 0; GameEvents.Notify($"{j.title} hazır. {j.customer} teslim almaya gelecek.", ToastKind.Good); GameEvents.RaiseJobs(); }

        /// <summary>Müşteri teslim aldığında ödeme, itibar, tecrübe ve yorum.</summary>
        public int Deliver(JobData j)
        {
            j.status = JobStatus.Delivered; Game.State.jobs.Remove(j); int stars = Stars(j.score); int pay = j.Total; int cap = j.type == JobType.Repair ? int.MaxValue : Mathf.RoundToInt(j.budget * j.quantity * 1.05f) + (j.type == JobType.Setup ? j.fee : 0); pay = Mathf.Min(pay, cap); if (stars <= 1) pay = Mathf.RoundToInt(pay * .75f); else if (stars == 5) pay += Round50(Mathf.Min(pay * .03f, 1500));
            var led = j.quantity > 1 ? LedgerType.Bulk : j.type switch { JobType.Repair => LedgerType.Repair, JobType.Build => LedgerType.Build, _ => LedgerType.Setup }; Game.Economy.Earn(pay, led); GameEvents.Play("para"); var t = Game.State.today; t.jobsDone++; t.costOfGoods += j.partsCost;
            float w = j.special ? 1.7f : 1; Game.Progress.AddReputation((stars - 2.6f) * 1.5f * w); Rate(stars / 5f); float xp = j.type switch { JobType.Repair => 34, JobType.Build => 62, _ => 58 } * w * (.5f + j.score / 130f); Game.Progress.AddXp(xp, xp * .9f);
            if (j.type == JobType.Repair) { Game.State.totalRepairs++; Game.Progress.Track(GoalKind.Repairs, 1); } else if (j.type == JobType.Build) { Game.State.totalBuilds += j.quantity; Game.Progress.Track(GoalKind.Builds, 1); } else { Game.State.totalSetups++; Game.Progress.Track(GoalKind.Setups, 1); }
            AddReview(j.customer, stars, ReviewText(j, stars)); GameEvents.Notify($"{j.customer} {Fmt.Money(pay)} ödedi. {new string('★', stars)}", ToastKind.Money); GameEvents.RaiseJobs(); return pay;
        }
        public static int Stars(int score) => score >= 90 ? 5 : score >= 75 ? 4 : score >= 55 ? 3 : score >= 35 ? 2 : 1;
        public void Rate(float satisfaction01) { var t = Game.State.today; t.satisfactionSum += satisfaction01; t.satisfactionCount++; if (satisfaction01 >= .85f) Game.Progress.Track(GoalKind.Satisfaction, 1); }

        static string ReviewText(JobData j, int stars)
        {
            string[] good = j.type switch { JobType.Repair => new[] { "Bilgisayarım ilk günkü gibi, ellerinize sağlık!", "Sorunu hemen buldular, tertemiz teslim ettiler.", "Fiyat söylenen gibi çıktı, güvenilir servis." }, JobType.Build => new[] { "Tam istediğim gibi bir sistem, oyunlar akıyor!", "Kablolar bile tertemiz, işçilik harika.", "Bütçeme göre en iyisini topladılar." }, _ => new[] { "Odama girince gülümsüyorum, bayıldım!", "Her şey yerli yerinde, zevklerine sağlık.", "Arkadaşlarım nereden yaptırdığımı soruyor." } };
            if (stars >= 4) return Rng.Pick(good); if (stars == 3) return Rng.Pick(new[] { "Fena değil ama daha iyisi olabilirdi.", "İş görüyor, birkaç eksik vardı.", "Ortalama bir hizmet." });
            if (j.type == JobType.Repair) return j.diagnosisTries > 1 ? "Sorunu bulana kadar epey uğraştılar." : "Hâlâ tam düzelmedi, tekrar gelmem gerekecek."; if (j.type == JobType.Build) return j.fee + j.partsCharge > j.budget ? "Bütçemi aştılar, bunu beklemiyordum." : "İstediğim performansı alamadım."; return "İstediğim tarzla pek ilgisi yok.";
        }
        public void AddReview(string name, int stars, string text) { var r = Game.State.reviews; r.Insert(0, new Review { day = Game.State.day, name = name, stars = stars, text = text }); if (r.Count > 40) r.RemoveAt(r.Count - 1); }

        public void CheckOverdue()
        {
            foreach (var j in Game.State.jobs.Where(j => j.Open && Game.State.day == j.dueDay).ToList()) GameEvents.Notify($"{j.title} bugün teslim edilecekti. Gecikme puanı düşürür.", ToastKind.Bad);
            foreach (var j in Game.State.jobs.Where(j => j.Open && Game.State.day > j.dueDay + 3).ToList()) { GameEvents.Notify($"{j.customer} beklemekten vazgeçti.", ToastKind.Bad); Cancel(j); }
        }
        public void NewDay() { }
    }
}
