using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace RigRepair
{
    public class PauseWindow : UiWindow
    {
        public PauseWindow() : base(Loc.T("Mola"), "clock", "w-s") { }
        protected override void Build()
        {
            body.Add(Ui.Text(Loc.F($"{Game.State.shopName} · {Game.State.day}. gün · {Fmt.Money(Game.State.money)}"), "muted")); body.With(Ui.Btn(Loc.T("Devam et"), Close, "primary big", "play"), Ui.Btn(Loc.T("Kaydet"), () => Game.Manager.Autosave(), "big", "save"), Ui.Btn(Loc.T("Ayarlar"), () => Game.UI.Show(new SettingsWindow()), "big", "gear"), Ui.Btn(Loc.T("Kontroller"), () => Game.UI.Show(new HelpWindow()), "big", "list"), Ui.Btn(Loc.T("Ana menüye dön"), Game.Manager.ToMainMenu, "big", "home"), Ui.Btn(Loc.T("Oyundan çık"), Game.Manager.Quit, "big", "door"));
        }
    }

    public class HelpWindow : UiWindow
    {
        public HelpWindow() : base(Loc.T("Kontroller"), "list", "w-s2") { }
        protected override void Build() { foreach (var (k, t) in new[] { ("WASD", Loc.T("Yürü")), (Loc.T("Fare tekerleği"), Loc.T("Yakınlaş / uzaklaş")), (Loc.T("E veya sol tık"), Loc.T("Etkileşim")), ("TAB", Loc.T("Yönetim paneli")), ("J", Loc.T("Servis ve siparişler")), ("R", Loc.T("Mobilya ya da ürünü döndür")), (Loc.T("X veya Delete"), Loc.T("Seçili nesneyi kaldır")), (Loc.T("Sağ tık + sürükle"), Loc.T("Tezgâhta kamerayı çevir")), ("ESC", Loc.T("Geri / duraklat")) }) body.Add(Ui.Box("line", Ui.Box("key", Ui.Text(k)), Ui.Text(t, "b"))); }
    }

    /// <summary>Hem ana menüde hem oyunda kullanılan ayarlar içeriği.</summary>
    public static class SettingsView
    {
        static int res = -1, mode;
        public static VisualElement Build(Action redraw)
        {
            var all = GameSettings.Resolutions; if (res < 0) { res = Mathf.Max(0, Array.FindIndex(all, r => r.x == Screen.width && r.y == Screen.height)); mode = GameSettings.Mode; } res = Mathf.Clamp(res, 0, all.Length - 1); int Wrap(int v, int n) => (v % n + n) % n; void Do(Action a) { a(); redraw(); } int fps = Mathf.Max(0, Array.IndexOf(GameSettings.FpsOptions, GameSettings.FpsCap)); bool changed = all[res].x != Screen.width || all[res].y != Screen.height || mode != GameSettings.Mode;
            var langs = Ui.Row(); for (int i = 0; i < Loc.Codes.Length; i++) { int k = i; langs.Add(Ui.Btn(Loc.LangNames[i], () => Do(() => Loc.Set(k)), "small pill" + (Loc.Index == i ? " on" : ""))); }
            return Ui.Scroll(null, Ui.Section(Loc.T("Dil"), Ui.Box("setting", Ui.Text(Loc.T("Oyunun dili"), "setting-name"), langs)), Ui.Section(Loc.T("Görüntü"), Ui.Choice(Loc.T("Çözünürlük"), $"{all[res].x} x {all[res].y}", d => Do(() => res = Wrap(res + d, all.Length))), Ui.Choice(Loc.T("Ekran modu"), Loc.T(GameSettings.ModeNames[mode]), d => Do(() => mode = Wrap(mode + d, 3))), Ui.Row(Ui.Grow(), Ui.Btn(Loc.T("Görüntüyü uygula"), () => { GameSettings.SetDisplay(all[res], mode); redraw(); }, changed ? "primary small" : "small", "check", changed)), Ui.Choice(Loc.T("Grafik kalitesi"), Loc.T(GameSettings.QualityNames[GameSettings.Quality]), d => Do(() => GameSettings.Quality = Wrap(GameSettings.Quality + d, 3))), Ui.Choice(Loc.T("Kare hızı sınırı"), GameSettings.FpsCap == 0 ? Loc.T("Sınırsız") : GameSettings.FpsCap + " FPS", d => Do(() => GameSettings.FpsCap = GameSettings.FpsOptions[Wrap(fps + d, GameSettings.FpsOptions.Length)])), Ui.Choice(Loc.T("Dikey eşitleme"), GameSettings.VSync ? Loc.T("Açık") : Loc.T("Kapalı"), _ => Do(() => GameSettings.VSync = !GameSettings.VSync))),
                Ui.Section(Loc.T("Ses"), Ui.Slider(Loc.T("Ana ses"), GameSettings.Master, v => GameSettings.Master = v), Ui.Slider(Loc.T("Müzik"), GameSettings.Music, v => GameSettings.Music = v), Ui.Slider(Loc.T("Efektler"), GameSettings.Sfx, v => GameSettings.Sfx = v)),
                Ui.Section(Loc.T("Kayıtlar"), Ui.Box("setting", Ui.Text(Loc.T("Oyunun kayıtları bu bilgisayarda saklanır."), "p muted grow"), Ui.Btn(Loc.T("Klasörü aç"), SaveManager.OpenFolder, "small", "box")))).Cls("grow");
        }
        public static void Reset() => res = -1;
    }
    public class SettingsWindow : UiWindow { public SettingsWindow() : base(Loc.T("Ayarlar"), "gear", "w-m2") => SettingsView.Reset(); protected override void Build() => body.Add(SettingsView.Build(MarkDirty)); }

    /// <summary>Dekorasyon modu paneli: kategoriler, mobilya kartları ve seçili nesne düğmeleri.</summary>
    public class DecorPanel : VisualElement
    {
        static readonly (string id, string name, FurnitureKind[] kinds)[] Groups = { ("raf", "Raf ve vitrin", new[] { FurnitureKind.Shelf, FurnitureKind.DepotRack }), ("masa", "Tezgâh ve masa", new[] { FurnitureKind.Counter, FurnitureKind.RepairBench, FurnitureKind.BuildBench, FurnitureKind.SetupBench }), ("dekor", "Dekor", new[] { FurnitureKind.Decor }), ("hali", "Halı", new[] { FurnitureKind.Rug }), ("duvar", "Duvar", new[] { FurnitureKind.WallDecor }) };
        string group = "raf"; bool dirty; string key = ""; readonly VisualElement list = Ui.Box("decor-bar"), info = Ui.Box("decor-info").Ghost();
        public DecorPanel() { this.Cls("layer"); pickingMode = PickingMode.Ignore; Add(info); Add(list); }
        public void MarkDirty() => dirty = true;
        public void Tick()
        {
            if (dirty && !GameInput.ClickHeld && !GameInput.ClickUp) { dirty = false; Rebuild(); } var pm = Game.Placement; string k = (pm.Held ? pm.Held.id : "") + pm.Problem + (pm.Selected ? pm.Selected.Data.uid : 0); if (k == key) return; key = k; info.Clear();
            if (pm.Held) info.Add(Ui.Box("card dark hint", Ui.Row(Ui.Icon(pm.Problem == null ? "check" : "warn", pm.Problem == null ? Ui.Green : Ui.Red, 28), Ui.Text(pm.Problem ?? Loc.F($"{pm.Held.Title}: yerleştirmek için tıkla"), "b light-t")), Ui.Text(Loc.T("R döndür · Sağ tık bırak"), "muted-l"))); else if (pm.Selected) info.Add(Ui.Box("card dark hint", Ui.Text(pm.Selected.Def.Title, "b light-t"), Ui.Row(Ui.Btn(Loc.T("Taşı"), () => pm.PickUp(pm.Selected), "small", "hand"), Ui.Btn(Loc.T("Depoya kaldır"), () => pm.Store(pm.Selected), "small", "trash")))); else info.Add(Ui.Box("card dark hint", Ui.Text(Loc.T("Bir mobilyayı sürükle ya da aşağıdan yenisini seç. WASD ile kamerayı gezdir."), "light-t")));
        }
        public void Rebuild()
        {
            list.Clear(); var tabs = Ui.Row(); foreach (var g in Groups) { var id = g.id; tabs.Add(Ui.Btn(Loc.T(g.name), () => { group = id; dirty = true; }, "tab" + (g.id == group ? " on" : ""))); } tabs.With(Ui.Grow(), Ui.Box("chip light", Ui.Icon("trophy", Ui.Gold, 24), Ui.Text(Loc.F($"Prestij {Game.Store.Prestige}"), "b")), Ui.Box("chip light", Ui.Icon("money", Ui.Gold, 24), Ui.Text(Fmt.Money(Game.State.money), "b")), Ui.Btn(Loc.T("Bitti"), Game.UI.EndDecor, "primary", "check")); list.Add(tabs);
            var row = new ScrollView(ScrollViewMode.Horizontal) { mouseWheelScrollSize = 900 }.Cls("scroll decor-scroll"); var kinds = Groups.First(g => g.id == group).kinds; foreach (var d in Game.Db.furniture.Where(d => kinds.Contains(d.kind)).OrderBy(d => d.unlockLevel).ThenBy(d => d.price)) { var dd = d; int own = Game.State.ownedFurniture.Count(x => x == d.id); bool open = d.unlockLevel <= Game.State.shopLevel || own > 0; var c = Ui.Box("fcard" + (open ? "" : " locked"), Ui.Thumb(d.Icon, 104, "box"), Ui.Text(d.Title, "slot-t"), Ui.Text(!open ? Loc.F($"Seviye {d.unlockLevel}") : own > 0 ? Loc.F($"Elinde {own}") : Fmt.Money(d.price), own > 0 ? "good" : "price"), Ui.Text(Loc.F($"Prestij +{d.prestige}"), "muted")); if (open) c.RegisterCallback<ClickEvent>(_ => { GameEvents.Play("tik"); Game.Placement.Hold(dd); }); row.Add(c); } list.Add(row);
        }
    }
}
