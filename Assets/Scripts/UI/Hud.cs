using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace RigRepair
{
    /// <summary>Oyun ekranı: gün/saat, para, seviye, itibar, aktif işler, hedefler ve sahne üstü balonlar.</summary>
    public class Hud : VisualElement
    {
        readonly Label clock, day, money, level, rep, prompt; readonly VisualElement dayBar, levelFill, repFill, jobs, goals, dayAction, wait, promptBox, bubbles, tutorial, eventBox; readonly Dictionary<CustomerAI, Label> talk = new(); bool dirty = true; int shownMoney = int.MinValue; string waitKey = "", tutKey = "";

        public Hud()
        {
            this.Cls("layer"); pickingMode = PickingMode.Ignore; bubbles = Ui.Box("layer").Ghost(); Add(bubbles); clock = Ui.Text("", "clock"); day = Ui.Text("", "muted-l"); dayBar = Ui.Box("bar-fill"); dayAction = Ui.Row(); eventBox = Ui.Col();
            money = Ui.Text("", "money"); level = Ui.Text("", "chip-t"); rep = Ui.Text("", "chip-t"); levelFill = Ui.Box("bar-fill"); levelFill.style.backgroundColor = Ui.Orange; repFill = Ui.Box("bar-fill"); repFill.style.backgroundColor = Ui.Teal; jobs = Ui.Box("hud-list").Ghost(); goals = Ui.Box("hud-list").Ghost(); wait = Ui.Row().Ghost(); tutorial = Ui.Box("").Ghost();
            Add(Ui.Box("hud-tl", Ui.Box("card dark daycard", Ui.Row(Ui.Icon("clock", Ui.Gold, 34), Ui.Col(clock, day)), Ui.Box("bar thin", dayBar), dayAction), eventBox, tutorial, goals).Ghost());
            Add(Ui.Box("hud-tr", Ui.Row(Ui.Box("chip dark", Ui.Icon("home", Ui.Orange, 28), Ui.Col(level, Ui.Box("bar thin w120", levelFill))), Ui.Box("chip dark", Ui.Icon("heart", Ui.Teal, 28), Ui.Col(rep, Ui.Box("bar thin w120", repFill))), Ui.Box("chip dark", Ui.Icon("money", Ui.Gold, 32), money)).Ghost(), jobs).Ghost());
            Add(Ui.Box("hud-b", wait, Ui.Row(Ui.Btn(Loc.T("Yönetim"), () => Game.UI.OpenManagement(), "dark", "menu").With(Key("TAB")), Ui.Btn(Loc.T("İşler"), () => Game.UI.OpenManagement("isler"), "dark", "wrench").With(Key("J")), Ui.Btn(Loc.T("Dekorasyon"), () => Game.UI.BeginDecor(), "dark", "paint"), Ui.Btn("", () => Game.UI.Show(new PauseWindow()), "dark", "gear")).Ghost()).Ghost());
            prompt = Ui.Text("", "prompt-t"); promptBox = Ui.Box("prompt", Ui.Box("key", Ui.Text("E")), prompt).Ghost(); Add(promptBox);
        }
        static VisualElement Key(string k) => Ui.Box("key small", Ui.Text(k)).Ghost();
        public void MarkDirty() => dirty = true;

        void Rebuild()
        {
            var s = Game.State; level.text = Loc.F($"Seviye {s.shopLevel}"); levelFill.style.width = Length.Percent(100 * s.shopXp / ProgressionManager.ShopXpNeed(s.shopLevel)); rep.text = Loc.F($"İtibar {s.reputation:0}"); repFill.style.width = Length.Percent(s.reputation); dayAction.Clear();
            if (Game.Day.BeforeOpening) dayAction.Add(Ui.Btn(Loc.T("Mağazayı aç"), Game.Day.Open, "primary grow", "door")); else if (s.open) dayAction.Add(Ui.Btn(Loc.T("Erken kapat"), Game.Day.Close, "small grow", "lock")); else dayAction.Add(Ui.BtnWhy(Loc.T("Günü bitir"), Game.Day.CanEndDay ? null : Loc.T("Müşteriler çıkıyor…"), Game.UI.EndDay, "primary grow", "check"));
            eventBox.Clear(); foreach (var e in Game.Events.Current) eventBox.Add(Ui.Box("card dark evt", Ui.Row(Ui.Icon("flag", Ui.Orange, 22), Ui.Text(e.Title, "chip-t"))));
            jobs.Clear(); var list = s.jobs.Where(j => j.Open || j.status == JobStatus.Ready).OrderBy(j => j.status == JobStatus.Ready).ThenBy(j => j.dueDay).ToList(); foreach (var j in list.Take(5))
            {
                int left = j.dueDay - s.day; var jj = j; var c = Ui.Box("job-chip" + (j.status == JobStatus.Ready ? " ready" : left < 0 ? " late" : ""), Ui.Icon(JobIcon(j.type), Ui.Ink, 24), Ui.Col(Ui.Text(j.Title, "job-t"), Ui.Text(j.status == JobStatus.Ready ? Loc.T("Hazır, müşteri gelecek") : j.assignedTo != 0 ? Loc.T("Uzman ilgileniyor") : left < 0 ? Loc.T("Gecikti!") : left == 0 ? Loc.T("Bugün teslim") : Loc.F($"{left} gün var"), "muted")).Cls("grow")); c.RegisterCallback<ClickEvent>(_ => Game.UI.OpenManagement("isler")); jobs.Add(c);
            } if (list.Count > 5) jobs.Add(Ui.Text(Loc.F($"+{list.Count - 5} iş daha"), "chip-t shadow"));
            goals.Clear(); if (Tutorial.Current == null) { goals.Add(Ui.Text(Loc.T("Hedefler"), "chip-t shadow")); foreach (var g in s.goals.Where(g => !g.done).Take(4)) goals.Add(Ui.Box("goal", Ui.Row(Ui.Text(ProgressionManager.GoalText(g), "goal-t"), Ui.Grow(), Ui.Text(g.weekly ? Loc.T("hafta") : Loc.T("bugün"), "muted-l")), Ui.Bar(g.progress / (float)g.target, Ui.Gold, "thin")).Ghost()); }
        }
        public static string JobIcon(JobType t) => t switch { JobType.Repair => "wrench", JobType.Build => "cpu", _ => "monitor" };

        public void Tick()
        {
            var s = Game.State; if (dirty && !GameInput.ClickHeld && !GameInput.ClickUp) { dirty = false; Rebuild(); } clock.text = Fmt.Clock(s.minute); day.text = Loc.F($"{s.day}. gün, {Fmt.DayName(s.day)}"); dayBar.style.width = Length.Percent(Mathf.InverseLerp(s.openHour * 60, s.closeHour * 60, s.minute) * 100); dayBar.style.backgroundColor = s.open ? Ui.Gold : Ui.Muted;
            if (s.closedToday && Game.Day.CanEndDay != lastCan) { lastCan = Game.Day.CanEndDay; dirty = true; }
            if (shownMoney == int.MinValue) shownMoney = s.money; if (shownMoney != s.money) { int d = s.money - shownMoney; shownMoney += Mathf.Abs(d) < 5 ? d : (int)(d * Mathf.Min(1, Time.unscaledDeltaTime * 9)) + (d > 0 ? 1 : -1); money.EnableInClassList("up", d > 0); money.EnableInClassList("down", d < 0); } else { money.RemoveFromClassList("up"); money.RemoveFromClassList("down"); } money.text = Fmt.Money(shownMoney);
            Prompt(); Bubbles(); Waiting(); Tut();
        }
        bool lastCan;

        void Prompt()
        {
            var i = Game.UI.Blocking || Game.Placement.Active ? null : Game.Interaction.Hovered ? Game.Interaction.Hovered : Game.Interaction.Current; promptBox.style.display = i ? DisplayStyle.Flex : DisplayStyle.None; if (!i) return; prompt.text = i.Prompt(); Put(promptBox, i.LabelPoint, 12);
        }
        void Put(VisualElement v, Vector3 world, float lift) { var sp = Game.Camera.Cam.WorldToScreenPoint(world); if (sp.z < 0) { v.style.display = DisplayStyle.None; return; } var p = Game.UI.ToPanel(sp); v.style.left = p.x; v.style.top = p.y - lift; }

        void Bubbles()
        {
            foreach (var c in talk.Keys.Where(c => !c || c.Bubble == null).ToList()) { talk[c].RemoveFromHierarchy(); talk.Remove(c); }
            foreach (var c in Game.Customers.Active) { if (c.Bubble == null) continue; if (!talk.TryGetValue(c, out var l)) { l = Ui.Text("", "bubble"); bubbles.Add(l); talk[c] = l; } l.text = c.Bubble; l.EnableInClassList("ask", c.Mode == CustomerAI.State.Asking); Put(l, c.transform.position + Vector3.up * 1.95f, 0); }
        }

        void Waiting()
        {
            var w = Game.Customers.WaitingAtCounter; string key = w ? w.DisplayName : ""; if (key == waitKey) return; waitKey = key; wait.Clear(); if (!w) return; string what = w.Intent switch { CustomerIntent.Shop => Loc.T("ödeme yapacak"), CustomerIntent.Pickup => Loc.T("teslim alacak"), CustomerIntent.RepairDrop => Loc.T("tamir için geldi"), CustomerIntent.BuildOrder => Loc.T("bilgisayar toplatacak"), _ => Loc.T("setup istiyor") };
            var counter = Game.Store.First(FurnitureKind.Counter); var b = Ui.Btn(Loc.F($"Kasada: {w.DisplayName}, {what}"), () => { if (counter) Game.Interaction.GoAndTrigger(counter.GetComponent<Interactable>()); }, "primary", "bell"); wait.Add(b);
        }

        void Tut()
        {
            Tutorial.Tick(); var t = Tutorial.Current; string key = t == null ? "" : t.title + t.Progress; if (key == tutKey) return; tutKey = key; tutorial.Clear(); dirty = true; if (t == null) return; tutorial.Add(Ui.Box("card tut", Ui.Row(Ui.Icon("light", Ui.Orange, 26), Ui.Text(Loc.T(t.title), "h3"), Ui.Grow(), Ui.Btn(Loc.T("Geç"), Tutorial.Skip, "small link")), Ui.Text(Loc.T(t.text), "p"), Ui.Text(t.Progress, "muted")));
        }
    }

    /// <summary>İlk günün adım adım rehberi. Adımlar oyun durumundan izlenir.</summary>
    public class Tutorial
    {
        public string title, text; System.Func<bool> done; public string Progress => Loc.F($"Adım {Game.State.tutorialStep + 1}/{Steps.Length}");
        static Vector3? start;
        static readonly Tutorial[] Steps =
        {
            new() { title = "Hoş geldin!", text = "WASD ile mağazanda dolaş. Fare tekerleğiyle yakınlaş ve uzaklaş.", done = () => { var p = Game.Player.transform.position; start ??= p; return (p - start.Value).magnitude > 2; } },
            new() { title = "Rafları doldur", text = "Arka duvardaki raflardan birine yaklaş ve E'ye bas. Depodaki ürünleri rafa yerleştir.", done = () => Game.State.furniture.Sum(f => f.slots.Sum(x => x.count)) >= 6 },
            new() { title = "Kapıları aç", text = "Hazırsan sol üstteki “Mağazayı aç” düğmesine bas. Müşteriler gelmeye başlar.", done = () => Game.State.open || Game.State.closedToday || Game.State.day > 1 },
            new() { title = "İlk satış", text = "Müşteri kasaya gelince tezgâha git, E'ye bas ve ürünleri okut.", done = () => Game.State.totalSold > 0 },
            new() { title = "Servis işi", text = "Tamir isteyen müşterinin bilgisayarını teslim al. Sonra sağdaki tamir masasında işi başlat.", done = () => Game.State.totalRepairs > 0 || Game.State.jobs.Any(j => j.type == JobType.Repair && j.status != JobStatus.Waiting) },
            new() { title = "Stok yenile", text = "Yönetim (TAB) → Tedarik bölümünden sipariş ver. Ürünler depoya gelir, raflara sen yerleştirirsin.", done = () => Game.State.deliveries.Count > 0 || Game.State.day > 2 },
            new() { title = "Günü tamamla", text = "Saat 19.00'da mağaza kapanır. “Günü bitir” ile kazancını gör ve yeni güne geç.", done = () => Game.State.day > 1 },
        };
        public static Tutorial Current => Game.State.tutorialStep < Steps.Length ? Steps[Game.State.tutorialStep] : null;
        public static void Tick() { var c = Current; if (c == null || !c.done()) return; Game.State.tutorialStep++; GameEvents.Play("temiz"); }
        public static void Skip() => Game.State.tutorialStep = Steps.Length;
    }
}
