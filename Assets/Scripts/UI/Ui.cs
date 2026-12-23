using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Bytehane
{
    /// <summary>Arayüz öğelerini kuran küçük yardımcılar. Görünüm UI/Bytehane.uss dosyasındadır.</summary>
    public static class Ui
    {
        public static readonly Color Ink = ModelUtil.Hex("232A36"), Muted = ModelUtil.Hex("7A7F88"), Teal = ModelUtil.Hex("1F9E90"), Orange = ModelUtil.Hex("E8833A"), Red = ModelUtil.Hex("D6493F"), Green = ModelUtil.Hex("3E9B4F"), Gold = ModelUtil.Hex("F0B429"), White = Color.white, Cream = ModelUtil.Hex("F8F4EB");

        public static VisualElement Box(string cls = "", params VisualElement[] kids) { var v = new VisualElement(); Cls(v, cls); foreach (var k in kids) if (k != null) v.Add(k); return v; }
        public static VisualElement Row(params VisualElement[] kids) => Box("row", kids);
        public static VisualElement Col(params VisualElement[] kids) => Box("col", kids);
        public static T Cls<T>(this T v, string cls) where T : VisualElement { foreach (var c in cls.Split(' ')) if (c.Length > 0) v.AddToClassList(c); return v; }
        public static T With<T>(this T v, params VisualElement[] kids) where T : VisualElement { foreach (var k in kids) if (k != null) v.Add(k); return v; }
        public static T Do<T>(this T v, Action<T> a) where T : VisualElement { a(v); return v; }
        public static Label Text(string t, string cls = "") => new Label(t) { pickingMode = PickingMode.Ignore }.Cls(cls);
        public static VisualElement Grow() => Box("grow").Ghost();
        public static T Ghost<T>(this T v) where T : VisualElement { v.pickingMode = PickingMode.Ignore; return v; }
        public static IconView Icon(string n, Color c, float size = 26) => new(n, c, size);

        public static Button Btn(string label, Action click, string cls = "", string icon = null, bool enabled = true)
        {
            var b = new Button(() => { GameEvents.Play("tik"); click?.Invoke(); }) { focusable = false }.Cls("btn " + cls); bool light = cls.Contains("primary") || cls.Contains("danger") || cls.Contains("dark"); if (icon != null) b.Add(Icon(icon, light ? White : Ink, cls.Contains("small") ? 20 : 24)); if (!string.IsNullOrEmpty(label)) b.Add(Text(label, "btn-text")); else b.AddToClassList("btn-icon"); b.SetEnabled(enabled); return b;
        }
        /// <summary>Koşul sağlanmıyorsa nedeni düğmenin üstünde yazar.</summary>
        public static Button BtnWhy(string label, string why, Action click, string cls = "primary", string icon = null) => Btn(why ?? label, click, why == null ? cls : cls.Replace("primary", "") + " why", why == null ? icon : "lock", why == null);

        public static VisualElement Thumb(ProductDef p, float size) => Thumb(p ? p.icon : null, size, p ? Glyph(p.category) : "box");
        public static VisualElement Thumb(Texture2D t, float size, string glyph = "box")
        {
            var v = Box("thumb"); v.style.width = v.style.height = size; if (t) v.style.backgroundImage = new StyleBackground(t); else v.Add(Icon(glyph, Muted, size * .5f)); v.pickingMode = PickingMode.Ignore; return v;
        }
        public static string Glyph(Category c) => CategoryInfo.Group(c) switch { CategoryGroup.Components => "cpu", CategoryGroup.Computers => "monitor", CategoryGroup.Games => "game", CategoryGroup.SetupItems => "light", _ => "box" };

        public static VisualElement Bar(float v, Color c, string cls = "") { var b = Box("bar " + cls); var f = Box("bar-fill"); f.style.width = Length.Percent(Mathf.Clamp01(v) * 100); f.style.backgroundColor = c; b.Add(f); return b.Ghost(); }
        public static VisualElement Stars(int n, float size = 20) { var r = Row(); for (int i = 0; i < 5; i++) r.Add(Icon("star", i < n ? Gold : new Color(0, 0, 0, .14f), size)); return r; }
        public static VisualElement Quality(int q) => Stars(q, 15);
        public static VisualElement Badge(string t, string cls = "") => Box("badge " + cls, Text(t)).Ghost();
        public static VisualElement Stat(string name, string val, string cls = "") => Box("stat", Text(name, "muted"), Text(val, "stat-val " + cls));
        public static VisualElement Line(string name, string val, string cls = "") => Box("line", Text(name, "line-name"), Text(val, "line-val " + cls));
        public static VisualElement Section(string t, params VisualElement[] kids) => Box("section", Text(t, "h3")).With(kids);

        static readonly Dictionary<string, Vector2> scrolls = new();
        /// <summary>Yeniden çizildiğinde kaydırma konumunu koruyan liste.</summary>
        public static ScrollView Scroll(string key, params VisualElement[] kids)
        {
            var s = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, mouseWheelScrollSize = 900 }; s.Cls("scroll"); foreach (var k in kids) if (k != null) s.Add(k);
            if (key != null) { if (scrolls.TryGetValue(key, out var o)) s.schedule.Execute(() => s.scrollOffset = o).ExecuteLater(1); s.verticalScroller.valueChanged += v => scrolls[key] = new Vector2(0, v); } return s;
        }
        public static void ForgetScroll(string key) => scrolls.Remove(key);

        public static VisualElement Tabs((string id, string name, string icon)[] tabs, string cur, Action<string> pick, string cls = "") { var r = Box("tabs " + cls); foreach (var t in tabs) { bool on = t.id == cur; var b = Btn(t.name, () => pick(t.id), "tab" + (on ? " on" : ""), null); if (t.icon != null) b.Insert(0, Icon(t.icon, on ? White : Ink, 24)); r.Add(b); } return r; }

        public static VisualElement Slider(string name, float v, Action<float> set) { var s = new Slider(0, 1) { value = v, focusable = false }.Cls("slider"); var val = Text(Fmt.Pct(v), "slider-val"); s.RegisterValueChangedCallback(e => { set(e.newValue); val.text = Fmt.Pct(e.newValue); }); return Box("setting", Text(name, "setting-name"), s, val); }
        public static VisualElement Choice(string name, string val, Action<int> step) => Box("setting", Text(name, "setting-name"), Btn("", () => step(-1), "small", "back"), Text(val, "choice-val"), Btn("", () => step(1), "small", "next"));

        // ---------------- Yazı tipi ----------------
        public const string FontResource = "BytehaneYazi";
        static FontAsset font; public static FontAsset Font => font;
        /// <summary>Oyunun içine gömülü yazı tipini kullanır; Windows'taki yazı tiplerine bağlı değildir.</summary>
        public static void ApplyFont(VisualElement root)
        {
            if (!font) font = Resources.Load<FontAsset>(FontResource); if (!font) Debug.LogError("Gömülü yazı tipi bulunamadı: " + FontResource);
            if (font) root.style.unityFontDefinition = FontDefinition.FromSDFFont(font); root.style.unityTextGenerator = TextGeneratorType.Standard;
            root.schedule.Execute(() => Guard(root, 0)).StartingIn(250);
        }

        /// <summary>Yazı gerçekten ölçülebiliyor mu? Ölçülemiyorsa sırayla diğer yolları dener, böylece menü hiçbir zaman yazısız kalmaz.</summary>
        static void Guard(VisualElement root, int step)
        {
            if (root.panel == null) return; var l = root.Q<Label>(); if (l == null) { root.schedule.Execute(() => Guard(root, step)).StartingIn(250); return; }
            if (Measures(l)) { if (step > 0) Debug.LogWarning($"Yazılar {step}. yedek yolla gösteriliyor."); return; }
            Debug.LogError($"Yazı çizilemiyor (yol {step}, yazı tipi {(font ? font.name : "yok")}, {SystemInfo.graphicsDeviceType}, {SystemInfo.operatingSystem}).");
            switch (step)
            {
                case 0: root.style.unityTextGenerator = TextGeneratorType.Advanced; break;
                case 1: root.style.unityFontDefinition = StyleKeyword.Null; root.style.unityTextGenerator = TextGeneratorType.Standard; break;
                case 2: root.style.unityFontDefinition = FontDefinition.FromFont(UnityEngine.Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Tahoma", "Verdana" }, 32)); break;
                default: return;
            }
            root.schedule.Execute(() => Guard(root, step + 1)).StartingIn(250);
        }
        public static bool Measures(UnityEngine.UIElements.TextElement l) { var m = l.MeasureTextSize("Ağşİ", 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined); return m.x > 4 && m.y > 4; }
    }
}
