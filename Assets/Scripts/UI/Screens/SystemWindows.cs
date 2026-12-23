using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Bytehane
{
    public class PauseWindow : UiWindow
    {
        public PauseWindow() : base("Mola", "clock", "w-s") { }
        protected override void Build()
        {
            body.Add(Ui.Text($"{Game.State.shopName} · {Game.State.day}. gün · {Fmt.Money(Game.State.money)}", "muted")); body.With(Ui.Btn("Devam et", Close, "primary big", "play"), Ui.Btn("Kaydet", () => Game.Manager.Autosave(), "big", "save"), Ui.Btn("Ayarlar", () => Game.UI.Show(new SettingsWindow()), "big", "gear"), Ui.Btn("Kontroller", () => Game.UI.Show(new HelpWindow()), "big", "list"), Ui.Btn("Ana menüye dön", Game.Manager.ToMainMenu, "big", "home"), Ui.Btn("Oyundan çık", Game.Manager.Quit, "big", "door"));
        }
    }

    public class HelpWindow : UiWindow
    {
        public HelpWindow() : base("Kontroller", "list", "w-s2") { }
        protected override void Build() { foreach (var (k, t) in new[] { ("WASD", "Yürü"), ("Fare tekerleği", "Yakınlaş / uzaklaş"), ("E veya sol tık", "Etkileşim"), ("TAB", "Yönetim paneli"), ("J", "Servis ve siparişler"), ("R", "Mobilya ya da ürünü döndür"), ("X veya Delete", "Seçili nesneyi kaldır"), ("Sağ tık + sürükle", "Tezgâhta kamerayı çevir"), ("ESC", "Geri / duraklat") }) body.Add(Ui.Box("line", Ui.Box("key", Ui.Text(k)), Ui.Text(t, "b"))); }
    }

    /// <summary>Hem ana menüde hem oyunda kullanılan ayarlar içeriği.</summary>
    public static class SettingsView
    {
        static int res = -1, mode;
        public static VisualElement Build(Action redraw)
        {
            var all = GameSettings.Resolutions; if (res < 0) { res = Mathf.Max(0, Array.FindIndex(all, r => r.x == Screen.width && r.y == Screen.height)); mode = GameSettings.Mode; } res = Mathf.Clamp(res, 0, all.Length - 1); int Wrap(int v, int n) => (v % n + n) % n; void Do(Action a) { a(); redraw(); } int fps = Mathf.Max(0, Array.IndexOf(GameSettings.FpsOptions, GameSettings.FpsCap)); bool changed = all[res].x != Screen.width || all[res].y != Screen.height || mode != GameSettings.Mode;
            return Ui.Scroll(null, Ui.Section("Görüntü", Ui.Choice("Çözünürlük", $"{all[res].x} x {all[res].y}", d => Do(() => res = Wrap(res + d, all.Length))), Ui.Choice("Ekran modu", GameSettings.ModeNames[mode], d => Do(() => mode = Wrap(mode + d, 3))), Ui.Row(Ui.Grow(), Ui.Btn("Görüntüyü uygula", () => { GameSettings.SetDisplay(all[res], mode); redraw(); }, changed ? "primary small" : "small", "check", changed)), Ui.Choice("Grafik kalitesi", GameSettings.QualityNames[GameSettings.Quality], d => Do(() => GameSettings.Quality = Wrap(GameSettings.Quality + d, 3))), Ui.Choice("Kare hızı sınırı", GameSettings.FpsCap == 0 ? "Sınırsız" : GameSettings.FpsCap + " FPS", d => Do(() => GameSettings.FpsCap = GameSettings.FpsOptions[Wrap(fps + d, GameSettings.FpsOptions.Length)])), Ui.Choice("Dikey eşitleme", GameSettings.VSync ? "Açık" : "Kapalı", _ => Do(() => GameSettings.VSync = !GameSettings.VSync))),
                Ui.Section("Ses", Ui.Slider("Ana ses", GameSettings.Master, v => GameSettings.Master = v), Ui.Slider("Müzik", GameSettings.Music, v => GameSettings.Music = v), Ui.Slider("Efektler", GameSettings.Sfx, v => GameSettings.Sfx = v)),
                Ui.Section("Kayıtlar", Ui.Box("setting", Ui.Text("Oyunun kayıtları bu bilgisayarda saklanır.", "p muted grow"), Ui.Btn("Klasörü aç", SaveManager.OpenFolder, "small", "box")))).Cls("grow");
        }
        public static void Reset() => res = -1;
    }
    public class SettingsWindow : UiWindow { public SettingsWindow() : base("Ayarlar", "gear", "w-m2") => SettingsView.Reset(); protected override void Build() => body.Add(SettingsView.Build(MarkDirty)); }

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
            if (pm.Held) info.Add(Ui.Box("card dark hint", Ui.Row(Ui.Icon(pm.Problem == null ? "check" : "warn", pm.Problem == null ? Ui.Green : Ui.Red, 28), Ui.Text(pm.Problem ?? $"{pm.Held.displayName}: yerleştirmek için tıkla", "b light-t")), Ui.Text("R döndür · Sağ tık bırak", "muted-l"))); else if (pm.Selected) info.Add(Ui.Box("card dark hint", Ui.Text(pm.Selected.Def.displayName, "b light-t"), Ui.Row(Ui.Btn("Taşı", () => pm.PickUp(pm.Selected), "small", "hand"), Ui.Btn("Depoya kaldır", () => pm.Store(pm.Selected), "small", "trash")))); else info.Add(Ui.Box("card dark hint", Ui.Text("Bir mobilyayı sürükle ya da aşağıdan yenisini seç. WASD ile kamerayı gezdir.", "light-t")));
        }
        public void Rebuild()
        {
            list.Clear(); var tabs = Ui.Row(); foreach (var g in Groups) { var id = g.id; tabs.Add(Ui.Btn(g.name, () => { group = id; dirty = true; }, "tab" + (g.id == group ? " on" : ""))); } tabs.With(Ui.Grow(), Ui.Box("chip light", Ui.Icon("trophy", Ui.Gold, 24), Ui.Text($"Prestij {Game.Store.Prestige}", "b")), Ui.Box("chip light", Ui.Icon("money", Ui.Gold, 24), Ui.Text(Fmt.Money(Game.State.money), "b")), Ui.Btn("Bitti", Game.UI.EndDecor, "primary", "check")); list.Add(tabs);
            var row = new ScrollView(ScrollViewMode.Horizontal) { mouseWheelScrollSize = 900 }.Cls("scroll decor-scroll"); var kinds = Groups.First(g => g.id == group).kinds; foreach (var d in Game.Db.furniture.Where(d => kinds.Contains(d.kind)).OrderBy(d => d.unlockLevel).ThenBy(d => d.price)) { var dd = d; int own = Game.State.ownedFurniture.Count(x => x == d.id); bool open = d.unlockLevel <= Game.State.shopLevel || own > 0; var c = Ui.Box("fcard" + (open ? "" : " locked"), Ui.Thumb(d.icon, 104, "box"), Ui.Text(d.displayName, "slot-t"), Ui.Text(!open ? $"Seviye {d.unlockLevel}" : own > 0 ? $"Elinde {own}" : Fmt.Money(d.price), own > 0 ? "good" : "price"), Ui.Text($"Prestij +{d.prestige}", "muted")); if (open) c.RegisterCallback<ClickEvent>(_ => { GameEvents.Play("tik"); Game.Placement.Hold(dd); }); row.Add(c); } list.Add(row);
        }
    }
}
