using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace RigRepair
{
    /// <summary>
    /// Vektör ikon. 24x24 ızgarada kısa bir yol diliyle tanımlanır:
    /// M/L/Q yol, O daire, R yuvarlak köşeli dikdörtgen, Z kapat; "f:" ile başlayan bölüm dolgudur.
    /// </summary>
    public class IconView : VisualElement
    {
        static readonly Dictionary<string, string> Paths = new()
        {
            ["money"] = "R 2 6 20 12 2.5|O 12 12 3|M 5.5 12 L 5.6 12|M 18.5 12 L 18.6 12", ["star"] = "f:M 12 2.5 L 14.9 8.7 L 21.6 9.5 L 16.6 14.1 L 18 20.8 L 12 17.4 L 6 20.8 L 7.4 14.1 L 2.4 9.5 L 9.1 8.7 Z",
            ["clock"] = "O 12 12 9|M 12 7 L 12 12 L 15.5 14", ["box"] = "M 12 2.5 L 20.5 7 L 20.5 17 L 12 21.5 L 3.5 17 L 3.5 7 Z|M 3.5 7 L 12 11.5 L 20.5 7|M 12 11.5 L 12 21.5", ["cart"] = "M 2.5 4 L 5.5 4 L 8 15 L 18.5 15 L 20.8 7.5 L 6.3 7.5|O 9 19 1.4|O 17.5 19 1.4",
            ["wrench"] = "M 20.5 6.5 L 17 10 L 14 7 L 17.5 3.5 Q 13.5 2 11 4.5 Q 9 6.8 10 9.8 L 3.6 16.2 Q 2.4 17.8 4.3 19.7 Q 6.2 21.6 7.8 20.4 L 14.2 14 Q 17.2 15 19.5 13 Q 22 10.5 20.5 6.5 Z", ["cpu"] = "R 6 6 12 12 2|R 9.5 9.5 5 5 .8|M 9 2.5 L 9 6|M 15 2.5 L 15 6|M 9 18 L 9 21.5|M 15 18 L 15 21.5|M 2.5 9 L 6 9|M 2.5 15 L 6 15|M 18 9 L 21.5 9|M 18 15 L 21.5 15",
            ["monitor"] = "R 2.5 4 19 12.5 2|M 12 16.5 L 12 20|M 8 20.5 L 16 20.5", ["people"] = "O 9 8 3.4|M 2.5 20 Q 2.8 13.8 9 13.8 Q 15.2 13.8 15.5 20|M 15.5 4.9 Q 18.6 5.6 18.6 8.3 Q 18.4 10.6 16.2 11.2|M 17.6 14.3 Q 21.3 15.5 21.5 19.5", ["chart"] = "M 3 3 L 3 21 L 21 21|M 7.5 17 L 7.5 12|M 12 17 L 12 7|M 16.5 17 L 16.5 10",
            ["gear"] = "O 12 12 3.2|M 12 2.8 L 12 5.6|M 12 18.4 L 12 21.2|M 2.8 12 L 5.6 12|M 18.4 12 L 21.2 12|M 5.5 5.5 L 7.5 7.5|M 16.5 16.5 L 18.5 18.5|M 18.5 5.5 L 16.5 7.5|M 7.5 16.5 L 5.5 18.5|O 12 12 6.6", ["home"] = "M 3 11 L 12 3.5 L 21 11|M 5.5 9.5 L 5.5 20.5 L 18.5 20.5 L 18.5 9.5|M 10 20.5 L 10 14.5 L 14 14.5 L 14 20.5",
            ["paint"] = "R 4 3 14 6 1.5|M 18 6 L 20.5 6 L 20.5 11.5 L 12 11.5 L 12 14.5|R 10.3 14.5 3.4 7 1.2", ["close"] = "M 5.5 5.5 L 18.5 18.5|M 18.5 5.5 L 5.5 18.5", ["plus"] = "M 12 4.5 L 12 19.5|M 4.5 12 L 19.5 12", ["minus"] = "M 4.5 12 L 19.5 12", ["check"] = "M 4 12.5 L 9.5 18 L 20 6.5",
            ["bell"] = "M 5 17 Q 7 15 7 10.5 Q 7 4.5 12 4.5 Q 17 4.5 17 10.5 Q 17 15 19 17 Z|M 10 20 Q 12 21.8 14 20", ["play"] = "f:M 7 4 L 20 12 L 7 20 Z", ["back"] = "M 10.5 5 L 3.5 12 L 10.5 19|M 3.5 12 L 20.5 12", ["next"] = "M 13.5 5 L 20.5 12 L 13.5 19|M 20.5 12 L 3.5 12",
            ["hand"] = "M 8 21 L 4.2 14.5 Q 3 12 5.2 12 L 7.5 14 L 7.5 5.5 Q 7.5 4 9 4 Q 10.4 4 10.4 5.5 L 10.4 11 L 10.4 4 Q 10.4 2.5 11.9 2.5 Q 13.3 2.5 13.3 4 L 13.3 11 L 13.3 5 Q 13.3 3.6 14.7 3.6 Q 16.2 3.6 16.2 5 L 16.2 11.5 L 16.2 7.5 Q 16.2 6.2 17.6 6.2 Q 19 6.2 19 7.5 L 19 15 Q 19 18.5 17 21 Z",
            ["screwdriver"] = "M 21 3 L 11.5 12.5|M 13.8 14.8 L 9.2 10.2 L 3.2 16.2 Q 2.2 17.6 4.3 19.7 Q 6.4 21.8 7.8 20.8 Z", ["brush"] = "M 20.5 3.5 L 12 12|M 9 10 L 14 15 L 11.5 17.5 Q 8 21.5 3 21 Q 4.5 19.5 4.5 17 Q 4.8 14 9 10 Z", ["air"] = "M 2.5 9 L 14 9 Q 17.5 9 17.5 6 Q 17.5 3.5 15 3.5 Q 13 3.5 12.6 5.3|M 2.5 13 L 18.5 13 Q 21.8 13 21.8 16 Q 21.8 18.8 19 18.8 Q 16.8 18.8 16.5 17|M 2.5 17 L 10 17 Q 12.5 17 12.5 19 Q 12.5 21 10.6 21",
            ["cloth"] = "M 3.5 6 Q 8 3 12 5.5 Q 16 8 20.5 5 L 20.5 17.5 Q 16 20.5 12 18 Q 8 15.5 3.5 18.5 Z|M 8 9.5 Q 10 8.8 12 10", ["paste"] = "M 14.5 3 L 21 9.5|M 16 6 L 18.5 8.5 L 9 18 L 5.5 14.5 L 15 5 Z|M 7.2 16.2 L 3 20.8|M 8.8 11.5 L 11.8 14.5", ["tester"] = "R 5 2.5 14 19 2.5|R 8 5.5 8 5 1|O 12 15.5 2.6|M 12 15.5 L 13.6 13.9",
            ["rotate"] = "M 20 5 L 20 10 L 15 10|M 19.6 10 Q 17.5 4.5 12 4.5 Q 4.5 4.5 4.5 12 Q 4.5 19.5 12 19.5 Q 17.5 19.5 19.4 14.8", ["trash"] = "M 4 6.5 L 20 6.5|M 9 6.5 L 9.5 3.5 L 14.5 3.5 L 15 6.5|M 6 6.5 L 7 20.5 L 17 20.5 L 18 6.5|M 10 10.5 L 10.3 16.8|M 14 10.5 L 13.7 16.8", ["save"] = "M 4 4 L 16.5 4 L 20 7.5 L 20 20 L 4 20 Z|R 8 13 8 7 .8|M 8 4 L 8 8.5 L 14.5 8.5 L 14.5 4",
            ["lock"] = "R 4.5 10.5 15 10.5 2|M 8 10.5 L 8 7.5 Q 8 3.5 12 3.5 Q 16 3.5 16 7.5 L 16 10.5", ["light"] = "M 9 17.5 Q 9 15.5 7.3 13.8 Q 5.5 12 5.5 9.2 Q 5.5 3 12 3 Q 18.5 3 18.5 9.2 Q 18.5 12 16.7 13.8 Q 15 15.5 15 17.5 Z|M 9.8 21 L 14.2 21", ["chat"] = "M 4 4 L 20 4 Q 21.5 4 21.5 5.5 L 21.5 15 Q 21.5 16.5 20 16.5 L 11 16.5 L 6 21 L 6 16.5 L 4 16.5 Q 2.5 16.5 2.5 15 L 2.5 5.5 Q 2.5 4 4 4 Z",
            ["truck"] = "R 1.5 5.5 12.5 11 1.2|M 14 9 L 18.5 9 L 22 12.8 L 22 16.5 L 14 16.5|O 6 18 2|O 17.5 18 2", ["tag"] = "M 3 3.5 L 11.5 3.5 L 21 13 L 13 21 L 3 11.5 Z|O 7.5 8 1.3", ["trophy"] = "M 7 3.5 L 17 3.5 L 17 9 Q 17 14 12 14 Q 7 14 7 9 Z|M 7 5.5 L 3.5 5.5 Q 3.5 10 7.4 10.5|M 17 5.5 L 20.5 5.5 Q 20.5 10 16.6 10.5|M 12 14 L 12 18|M 8 20.5 L 16 20.5 L 15 18 L 9 18 Z", ["power"] = "M 12 3 L 12 11.5|M 7.2 6 Q 4 8.4 4 12.7 Q 4 20.5 12 20.5 Q 20 20.5 20 12.7 Q 20 8.4 16.8 6",
            ["list"] = "M 8.5 6 L 21 6|M 8.5 12 L 21 12|M 8.5 18 L 21 18|M 3.8 6 L 4 6|M 3.8 12 L 4 12|M 3.8 18 L 4 18", ["search"] = "O 10.5 10.5 7|M 15.7 15.7 L 21 21", ["warn"] = "M 12 3.5 L 22 20.5 L 2 20.5 Z|M 12 10 L 12 14.8|M 12 17.6 L 12 17.7", ["cable"] = "M 5 3 L 5 8|M 9 3 L 9 8|M 3 8 L 11 8 L 11 11 Q 11 14 7 14 Q 3 14 3 11 Z|M 7 14 L 7 17 Q 7 21 11 21 Q 15 21 15 17 L 15 10 Q 15 5.5 21 5.5", ["game"] = "M 7 7 L 17 7 Q 21 7 21.8 13 Q 22.4 18.5 19.6 18.5 Q 18 18.5 16 15.5 L 8 15.5 Q 6 18.5 4.4 18.5 Q 1.6 18.5 2.2 13 Q 3 7 7 7 Z|M 8 9.5 L 8 13|M 6.2 11.2 L 9.8 11.2|M 15.5 10 L 15.6 10|M 17.6 12.4 L 17.7 12.4",
            ["door"] = "M 5 21 L 5 3.5 L 16 3.5 L 16 21|M 2.5 21 L 21.5 21|M 12.5 12 L 12.6 12.2|M 16 7 L 19 7 L 19 21", ["heart"] = "f:M 12 20.5 Q 2.5 14 2.5 8.5 Q 2.5 4 7 4 Q 10.3 4 12 7 Q 13.7 4 17 4 Q 21.5 4 21.5 8.5 Q 21.5 14 12 20.5 Z", ["flag"] = "M 5 21.5 L 5 3|M 5 4 L 18.5 4 L 15.5 8.7 L 18.5 13.5 L 5 13.5", ["dot"] = "f:O 12 12 6", ["menu"] = "M 3.5 6 L 20.5 6|M 3.5 12 L 20.5 12|M 3.5 18 L 20.5 18"
        };
        readonly string[] parts; Color color;
        public Color Tint { get => color; set { color = value; MarkDirtyRepaint(); } }
        public IconView(string name, Color c, float size)
        {
            parts = (Paths.TryGetValue(name, out var p) ? p : Paths["dot"]).Split('|'); color = c; style.width = style.height = size; style.flexShrink = 0; pickingMode = PickingMode.Ignore; generateVisualContent += Draw; AddToClassList("icon");
        }

        void Draw(MeshGenerationContext ctx)
        {
            float s = contentRect.width / 24; if (s <= 0) return; var g = ctx.painter2D; g.lineWidth = 2 * s; g.lineCap = LineCap.Round; g.lineJoin = LineJoin.Round; g.strokeColor = g.fillColor = color;
            foreach (var part in parts)
            {
                bool fill = part.StartsWith("f:"); var t = (fill ? part.Substring(2) : part).Split(' '); int i = 0; float N() => float.Parse(t[i++], CultureInfo.InvariantCulture) * s; Vector2 V() { float x = N(); return new Vector2(x, N()); } g.BeginPath();
                while (i < t.Length) switch (t[i++])
                {
                    case "M": g.MoveTo(V()); break; case "L": g.LineTo(V()); break; case "Q": { var a = V(); g.QuadraticCurveTo(a, V()); break; } case "O": { var c = V(); g.Arc(c, N(), 0, 360); g.ClosePath(); break; } case "Z": g.ClosePath(); break;
                    case "R": { float x = N(), y = N(), w = N(), h = N(), r = N(); g.MoveTo(new(x + r, y)); g.ArcTo(new(x + w, y), new(x + w, y + h), r); g.ArcTo(new(x + w, y + h), new(x, y + h), r); g.ArcTo(new(x, y + h), new(x, y), r); g.ArcTo(new(x, y), new(x + w, y), r); g.ClosePath(); break; }
                }
                if (fill) g.Fill(); else g.Stroke();
            }
        }
    }
}
