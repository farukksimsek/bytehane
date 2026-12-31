using UnityEngine;
using static RigRepair.ModelUtil;

namespace RigRepair
{
    /// <summary>Ürün modelleri. Birim metre; ön yüz -Z, taban y = 0.</summary>
    public static class ProductModels
    {
        static readonly Color Steel = Hex("B9BEC6"), Dark = Hex("1B1E24"), Walnut = Hex("8A5A3B");

        static Color Body(ProductDef p) => p.tone switch
        {
            Tone.White => Hex("EEF0F3"), Tone.Grey => Hex("8E949D"), Tone.Wood => Hex("A9754B"), Tone.Pink => Hex("F2A9C4"), _ => p.mainColor
        };

        public static GameObject Create(ProductDef p, ArtLibrary art, Transform parent = null, int layer = 0)
        {
            if (p is PcPartDef part)
            {
                var root = new GameObject(p.id) { layer = layer }; if (parent) root.transform.SetParent(parent, false);
                var m = PartModels.Build(part).Create(art, root.transform, layer); m.transform.localScale = Vector3.one * .1f;
                return root;
            }
            if (p.category == Category.Prebuilt)
            {
                var root = new GameObject(p.id) { layer = layer }; if (parent) root.transform.SetParent(parent, false);
                var m = PartModels.FinishedPc(p).Create(art, root.transform, layer); m.transform.localScale = Vector3.one * .1f; m.transform.localPosition = new Vector3(0, .01f, 0);
                return root;
            }
            var b = Build(p, art); var go = b.Create(art, parent, layer); go.name = p.id; return go;
        }

        static ModelBuilder Build(ProductDef p, ArtLibrary art)
        {
            var b = new ModelBuilder(p.id); var k = b.body; Color c = Body(p), a = p.accentColor; float glow = p.rgb ? 2f : .12f;
            switch (p.category)
            {
                case Category.Monitor: Monitor(b, p, art, c, a); break;
                case Category.Keyboard: Keyboard(k, p, c, a); break;
                case Category.Mouse:
                    k.Paint(c, .55f).Ball(new Vector3(0, .012f, 0), new Vector3(.032f, .028f, .058f), 20, 0, 90).Box(0, .008f, 0, .062f, .016f, .108f, .007f);
                    k.Paint(c.Mul(.6f), .5f).Box(0, .03f, -.03f, .003f, .016f, .05f, .001f); k.Paint(a, .5f, 0, glow).Cyl(new Vector3(-.004f, .036f, -.032f), new Vector3(.004f, .036f, -.032f), .008f, -1, 14);
                    k.Box(0, .005f, 0, .066f, .004f, .112f, .002f);
                    if (p.variant > 0) k.Paint(a, .5f, 0, glow).Box(0, .038f, .025f, .016f, .004f, .016f, .002f); break;
                case Category.Headset: Headset(k, c, a, glow, p.variant); break;
                case Category.Microphone:
                    if (p.variant == 0) k.Paint(c, .5f).Cyl(Vector3.zero, new Vector3(0, .014f, 0), .055f, -1, 28).Cyl(new Vector3(0, .014f, 0), new Vector3(0, .07f, 0), .009f);
                    else { k.Paint(c, .5f).Cyl(Vector3.zero, new Vector3(0, .012f, 0), .06f, -1, 28).Cyl(new Vector3(0, .012f, 0), new Vector3(0, .07f, 0), .012f); k.Paint(Steel, .7f, .7f).Torus(new Vector3(0, .15f, 0), Vector3.forward, .055f, .004f, 28, 6); }
                    k.Paint(c, .5f).Capsule(new Vector3(0, .09f, 0), new Vector3(0, .16f, 0), .031f, .031f, 20);
                    k.Paint(Steel, .6f, .7f).Capsule(new Vector3(0, .145f, 0), new Vector3(0, .19f, 0), .033f, .033f, 20);
                    for (int i = 0; i < 6; i++) k.Paint(Dark, .4f).Torus(new Vector3(0, .15f + i * .011f, 0), Vector3.up, .0335f, .0012f, 20, 5);
                    k.Paint(a, .5f, 0, glow).Torus(new Vector3(0, .138f, 0), Vector3.up, .033f, .003f, 24, 6); break;
                case Category.Speaker:
                    foreach (var x in new[] { -.085f, .085f })
                    {
                        k.Paint(c, .45f).Box(x, .1f, 0, .1f, .2f, .12f, .012f); k.Paint(Dark, .3f).Cyl(new Vector3(x, .07f, -.058f), new Vector3(x, .07f, -.063f), .038f, -1, 24, 0);
                        k.Paint(a, .5f, 0, glow).Torus(new Vector3(x, .07f, -.062f), Vector3.forward, .038f, .003f, 28, 6); k.Paint(c.Mul(.6f), .6f).Ball(new Vector3(x, .07f, -.058f), new Vector3(.018f, .018f, .01f));
                        k.Paint(Dark, .3f).Cyl(new Vector3(x, .15f, -.058f), new Vector3(x, .15f, -.063f), .02f, -1, 20, 0); k.Paint(Steel, .7f, .6f).Ball(new Vector3(x, .15f, -.061f), new Vector3(.01f, .01f, .006f));
                    }
                    break;
                case Category.Mousepad:
                    k.Paint(c, .15f).Box(0, .002f, 0, .9f, .004f, .4f, .0015f); k.Paint(a, .2f, 0, p.rgb ? 1.6f : 0);
                    k.Box(0, .003f, .198f, .9f, .004f, .005f, .001f).Box(0, .003f, -.198f, .9f, .004f, .005f, .001f).Box(.448f, .003f, 0, .005f, .004f, .4f, .001f).Box(-.448f, .003f, 0, .005f, .004f, .4f, .001f);
                    k.Paint(Color.Lerp(c, a, .5f), .15f).Push(new Vector3(.26f, .0045f, 0), 0, 30, 0).Box(0, 0, 0, .012f, .001f, .3f, 0).Box(.03f, 0, 0, .006f, .001f, .26f, 0).Box(.05f, 0, 0, .003f, .001f, .22f, 0).Pop(); break;
                case Category.Webcam:
                    k.Paint(c, .5f).Box(0, .045f, 0, .095f, .032f, .034f, .013f).Box(0, .018f, .012f, .05f, .03f, .012f, .005f).Box(0, .004f, .004f, .05f, .008f, .05f, .003f);
                    k.Paint(Dark, .9f).Cyl(new Vector3(0, .045f, -.015f), new Vector3(0, .045f, -.021f), .013f, -1, 20); k.Paint(Hex("3D6FB5"), .95f).Ball(new Vector3(0, .045f, -.02f), new Vector3(.007f, .007f, .003f)); k.Paint(a, .5f, 0, 2).Ball(new Vector3(.032f, .045f, -.017f), .002f, 8); break;
                case Category.Chair: Chair(k, c, a, p.quality); break;
                case Category.Game: GameBox(b, p, art, .135f, .19f, .016f, a); break;
                case Category.GameCode:
                    k.Paint(c, .5f).Box(0, .075f, 0, .1f, .15f, .004f, .0015f); { var t = b.Textured(art.prints, "kapak"); t.UvRect = ArtLibrary.PrintRect(p.print); t.Paint(Color.white, .5f).Face(new Vector3(0, .085f, -.0025f), Vector3.right * .092f, Vector3.up * .092f); }
                    k.Paint(a, .5f, 0, .3f).Box(0, .022f, -.002f, .08f, .018f, .002f, .0005f); k.Paint(Steel, .6f, .5f).Box(0, .012f, 0, .11f, .024f, .06f, .004f); break;
                case Category.GameAccessory: Accessory(k, p, c, a, glow); break;
                case Category.Collectible: Figure(k, p, c, a); break;
                case Category.Desk: Desk(k, p, c, a); break;
                case Category.MonitorArm:
                    k.Paint(c, .5f, .2f).Cyl(Vector3.zero, new Vector3(0, .02f, 0), .05f, -1, 24).Cyl(new Vector3(0, .02f, 0), new Vector3(0, .38f, 0), .016f).Capsule(new Vector3(0, .34f, 0), new Vector3(.02f, .38f, -.1f), .017f).Box(.02f, .38f, -.115f, .1f, .1f, .012f, .004f);
                    k.Paint(a, .5f, 0, glow * .5f).Torus(new Vector3(0, .34f, 0), Vector3.up, .02f, .004f); break;
                case Category.MicArm:
                    k.Paint(c, .5f).Cyl(Vector3.zero, new Vector3(0, .05f, 0), .02f).Capsule(new Vector3(0, .05f, 0), new Vector3(.12f, .36f, 0), .009f).Capsule(new Vector3(.12f, .36f, 0), new Vector3(.3f, .3f, -.18f), .009f);
                    k.Paint(a, .5f).Ball(new Vector3(.12f, .36f, 0), .014f); k.Paint(Dark, .5f).Capsule(new Vector3(.3f, .28f, -.18f), new Vector3(.3f, .19f, -.18f), .027f); k.Paint(Steel, .6f, .7f).Capsule(new Vector3(.3f, .22f, -.18f), new Vector3(.3f, .18f, -.18f), .029f); break;
                case Category.RgbLight:
                    if (p.variant == 0) { k.Paint(Dark, .5f).Cyl(Vector3.zero, new Vector3(0, .012f, 0), .06f, -1, 24); for (int i = 0; i < 8; i++) k.Paint(Color.HSVToRGB((i / 8f + .55f) % 1, .7f, 1), .5f, 0, 2.6f).Box(0, .035f + i * .05f, 0, .022f, .05f, .022f, .004f); }
                    else for (int i = 0; i < 7; i++) { float ang = i * 60 * Mathf.Deg2Rad; var o = i == 6 ? Vector2.zero : new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * .17f; Hexagon(k, new Vector3(o.x, .3f + o.y, 0), .092f, Color.HSVToRGB((.5f + i * .07f) % 1, .65f, 1)); }
                    break;
                case Category.LedStrip:
                    for (int i = 0; i < 24; i++) k.Paint(p.rgb ? Color.HSVToRGB(i / 24f, .8f, 1) : a, .5f, 0, 3f).Box(-.69f + i * .06f, .01f, 0, .058f, .014f, .012f, .003f);
                    k.Paint(Hex("E6E8EB"), .4f).Box(0, .01f, .008f, 1.46f, .02f, .006f, .002f); break;
                case Category.DeskDecor: Decor(k, p, c, a); break;
                case Category.CableKit:
                    k.Paint(c, .4f).Box(0, .04f, 0, .34f, .08f, .1f, .012f); k.Paint(Dark, .3f).Box(0, .081f, 0, .26f, .004f, .02f, .001f);
                    for (int i = 0; i < 3; i++) k.Paint(a, .4f).Torus(new Vector3(-.09f + i * .09f, .1f, 0), Vector3.up, .025f, .004f, 20, 6); break;
            }
            return b;
        }

        static void Hexagon(MeshKit k, Vector3 c, float r, Color col)
        {
            var poly = new Vector2[6]; for (int i = 0; i < 6; i++) { float a = (i * 60 + 30) * Mathf.Deg2Rad; poly[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; }
            k.Push(c, -90, 0, 0); k.Paint(Hex("22252C"), .5f).Prism(poly, -.014f, 0); for (int i = 0; i < 6; i++) poly[i] *= .92f; k.Paint(col, .5f, 0, 1.8f).Prism(poly, 0, .008f); k.Pop();
        }

        static void Monitor(ModelBuilder b, ProductDef p, ArtLibrary art, Color c, Color a)
        {
            var k = b.body; bool ultra = p.variant == 2; float w = ultra ? .8f : p.variant == 1 ? .61f : .54f, h = ultra ? .345f : p.variant == 1 ? .355f : .315f, y = .13f + h / 2;
            k.Paint(c, .5f).Box(0, .008f, .03f, .24f, .016f, .18f, .007f).Box(0, .16f, .07f, .05f, .3f, .022f, .008f);
            k.Box(0, y, .02f, w, h, .024f, .008f).Box(0, y, .045f, w * .55f, h * .5f, .03f, .012f);
            k.Paint(Dark, .7f).Box(0, y + .004f, .0065f, w - .012f, h - .02f, .004f, .001f);
            k.Paint(a, .5f, 0, p.rgb ? 2.2f : .3f).Box(0, .128f + .006f, .006f, .05f, .003f, .003f, 0); if (p.rgb) k.Torus(new Vector3(0, y, .062f), Vector3.forward, .06f, .004f, 32, 6);
            var s = b.Textured(art.screen ? art.screen : art.main, "ekran"); s.Paint(Color.white, .7f, 0, 1f).Face(new Vector3(0, y + .004f, .0042f), Vector3.right * (w - .02f), Vector3.up * (h - .03f));
        }

        static void Keyboard(MeshKit k, ProductDef p, Color c, Color a)
        {
            bool full = p.variant == 0; int cols = full ? 19 : 15; float pitch = .0215f, w = cols * pitch + .012f;
            k.Paint(c.Mul(.85f), .45f).Push(new Vector3(0, .011f, 0), 4, 0, 0).Box(0, 0, 0, w, .018f, .135f, .006f);
            if (p.rgb) k.Paint(a, .4f, 0, .9f).Box(0, .0092f, 0, w - .014f, .001f, .12f, 0);
            for (int r = 0; r < 5; r++)
                for (int i = 0; i < cols; i++)
                {
                    if (full && i == 15) continue;
                    if (r == 4 && i > 3 && i < 10) { if (i == 4) k.Paint(c.Mul(1.15f), .4f).Box((-cols / 2f + 7f) * pitch, .0155f, .048f, pitch * 6 - .003f, .011f, .018f, .003f); continue; }
                    bool hot = (r == 0 && i == 0) || (r == 2 && i == 14) || (p.rgb && r == 1 && i == 2) || (p.rgb && r == 2 && i is 1 or 2 or 3 && r == 2);
                    k.Paint(hot ? a : c.Mul(1.15f), .4f, 0, hot && p.rgb ? .8f : 0).Box((-cols / 2f + i + .5f) * pitch, .0155f, .048f - (4 - r) * .0235f + .0f, .0185f, .011f, .0195f, .003f);
                }
            k.Pop();
        }

        static void Headset(MeshKit k, Color c, Color a, float glow, int variant)
        {
            var pts = new Vector3[9]; for (int i = 0; i < 9; i++) { float t = Mathf.PI * i / 8; pts[i] = new Vector3(Mathf.Cos(t) * .088f, .1f + Mathf.Sin(t) * .1f, 0); }
            k.Paint(c, .5f).Tube(pts, .009f, 8, 4); for (int i = 2; i < 7; i++) k.Paint(Dark, .2f).Capsule(pts[i] * .97f + Vector3.up * .001f, pts[i + (i < 6 ? 1 : 0)] * .97f, .0125f);
            foreach (var s in new[] { -1, 1 })
            {
                k.Paint(Dark, .2f).Cyl(new Vector3(s * .062f, .075f, 0), new Vector3(s * .085f, .075f, 0), .042f, -1, 22, .008f); k.Paint(c, .55f).Cyl(new Vector3(s * .083f, .075f, 0), new Vector3(s * .104f, .075f, 0), .04f, .034f, 22);
                k.Paint(a, .5f, 0, glow).Torus(new Vector3(s * .104f, .075f, 0), Vector3.right, .024f, .003f, 24, 6);
            }
            if (variant == 0) { k.Paint(Dark, .4f).Tube(new[] { new Vector3(-.095f, .06f, -.02f), new Vector3(-.09f, .035f, -.07f), new Vector3(-.045f, .025f, -.1f) }, .0035f); k.Ball(new Vector3(-.042f, .025f, -.1f), .009f, 10); }
        }

        static void Chair(MeshKit k, Color c, Color a, int q)
        {
            k.Paint(Hex("25282F"), .5f, .2f); for (int i = 0; i < 5; i++) { k.Push(Vector3.zero, 0, i * 72, 0).Capsule(new Vector3(0, .09f, 0), new Vector3(0, .065f, .3f), .024f, .018f); k.Cyl(new Vector3(-.022f, .032f, .3f), new Vector3(.022f, .032f, .3f), .032f, -1, 14); k.Pop(); }
            k.Paint(Steel, .7f, .8f).Cyl(new Vector3(0, .09f, 0), new Vector3(0, .4f, 0), .025f); k.Paint(Hex("25282F"), .5f).Box(0, .41f, 0, .28f, .04f, .26f, .015f);
            k.Paint(c, .35f).Box(new Vector3(0, .475f, -.02f), new Vector3(.42f, .1f, .48f), .045f, 2); k.Paint(a, .35f).Box(new Vector3(-.235f, .495f, -.02f), new Vector3(.1f, .11f, .46f), .045f, 2).Box(new Vector3(.235f, .495f, -.02f), new Vector3(.1f, .11f, .46f), .045f, 2);
            k.Push(new Vector3(0, .5f, .22f), 11, 0, 0);
            k.Paint(c, .35f).Box(new Vector3(0, .4f, 0), new Vector3(.38f, .78f, .09f), .042f, 2); k.Paint(a, .35f).Box(new Vector3(-.215f, .36f, -.02f), new Vector3(.09f, .6f, .1f), .042f, 2).Box(new Vector3(.215f, .36f, -.02f), new Vector3(.09f, .6f, .1f), .042f, 2);
            k.Paint(a, .35f).Box(new Vector3(0, .72f, -.055f), new Vector3(.24f, .13f, .06f), .028f, 2); k.Paint(Hex("25282F"), .3f).Box(new Vector3(0, .17f, -.06f), new Vector3(.3f, .16f, .05f), .024f, 2);
            k.Paint(Hex("0E1014"), .3f).Box(-.09f, .6f, -.044f, .07f, .035f, .012f, .005f).Box(.09f, .6f, -.044f, .07f, .035f, .012f, .005f); k.Pop();
            foreach (var s in new[] { -1, 1 }) { k.Paint(Hex("25282F"), .5f).Box(s * .3f, .56f, .02f, .035f, .22f, .05f, .012f); k.Paint(q >= 4 ? a : Hex("2E323A"), .35f).Box(new Vector3(s * .3f, .68f, -.02f), new Vector3(.08f, .035f, .26f), .016f); }
        }

        public static void GameBox(ModelBuilder b, ProductDef p, ArtLibrary art, float w, float h, float d, Color a)
        {
            b.body.Paint(a.Mul(.75f), .6f).Box(0, h / 2, 0, w, h, d, .002f);
            var t = b.Textured(art.prints, "kapak"); t.UvRect = ArtLibrary.PrintRect(p.print); t.Paint(Color.white, .7f).Face(new Vector3(0, h / 2, -d / 2 - .0006f), Vector3.right * (w - .006f), Vector3.up * (h - .006f));
        }

        static void Accessory(MeshKit k, ProductDef p, Color c, Color a, float glow)
        {
            if (p.variant == 0)
            {   // oyun kolu
                k.Paint(c, .5f).Box(new Vector3(0, .05f, 0), new Vector3(.11f, .04f, .06f), .018f, 2).Capsule(new Vector3(-.052f, .055f, 0), new Vector3(-.068f, .03f, -.05f), .023f, .018f).Capsule(new Vector3(.052f, .055f, 0), new Vector3(.068f, .03f, -.05f), .023f, .018f);
                k.Paint(Dark, .4f).Cyl(new Vector3(-.025f, .065f, -.012f), new Vector3(-.025f, .078f, -.012f), .009f, .012f).Cyl(new Vector3(.025f, .065f, -.012f), new Vector3(.025f, .078f, -.012f), .009f, .012f).Box(-.045f, .072f, .01f, .022f, .006f, .007f, .002f).Box(-.045f, .072f, .01f, .007f, .006f, .022f, .002f);
                var cs = new[] { Hex("F25C5C"), Hex("5CC98B"), Hex("5C9CF2"), Hex("F2C45C") }; for (int i = 0; i < 4; i++) { float q = i * Mathf.PI / 2; k.Paint(cs[i], .6f, 0, .3f).Cyl(new Vector3(.045f + Mathf.Cos(q) * .01f, .069f, .01f + Mathf.Sin(q) * .01f), new Vector3(.045f + Mathf.Cos(q) * .01f, .075f, .01f + Mathf.Sin(q) * .01f), .0045f, -1, 10); }
                k.Paint(a, .5f, 0, glow).Ball(new Vector3(0, .07f, .012f), new Vector3(.007f, .004f, .007f), 12);
            }
            else if (p.variant == 1)
            {   // direksiyon
                k.Paint(Dark, .4f).Box(0, .05f, .05f, .14f, .1f, .12f, .02f).Cyl(new Vector3(0, .12f, .03f), new Vector3(0, .13f, -.02f), .025f); k.Paint(c, .3f).Torus(new Vector3(0, .13f, -.03f), new Vector3(0, .25f, -1), .1f, .012f, 36, 10);
                k.Paint(a, .5f).Box(0, .13f, -.028f, .18f, .02f, .01f, .004f).Box(0, .09f, -.02f, .02f, .08f, .01f, .004f); k.Paint(Steel, .7f, .6f).Ball(new Vector3(0, .13f, -.032f), new Vector3(.026f, .026f, .01f));
            }
            else
            {   // VR başlığı
                k.Paint(c, .55f).Box(new Vector3(0, .08f, -.03f), new Vector3(.18f, .1f, .08f), .035f, 2); k.Paint(Dark, .8f).Box(new Vector3(0, .08f, -.066f), new Vector3(.16f, .08f, .014f), .006f); k.Paint(a, .5f, 0, glow + .5f).Box(0, .08f, -.0745f, .1f, .004f, .002f, 0);
                k.Paint(Dark, .3f).Torus(new Vector3(0, .085f, .05f), new Vector3(0, 1, -.15f), .085f, .012f, 32, 8);
            }
        }

        static void Figure(MeshKit k, ProductDef p, Color c, Color a)
        {
            k.Paint(Dark, .6f).Cyl(Vector3.zero, new Vector3(0, .018f, 0), .055f, -1, 28); k.Paint(a, .6f, 0, .5f).Torus(new Vector3(0, .018f, 0), Vector3.up, .05f, .002f);
            if (p.variant == 0)
            {   // robot
                k.Paint(c, .6f, .3f).Box(0, .095f, 0, .052f, .06f, .036f, .01f).Box(0, .15f, 0, .042f, .036f, .034f, .012f).Capsule(new Vector3(-.014f, .06f, 0), new Vector3(-.018f, .03f, 0), .01f).Capsule(new Vector3(.014f, .06f, 0), new Vector3(.018f, .03f, 0), .01f).Capsule(new Vector3(-.034f, .115f, 0), new Vector3(-.05f, .08f, -.015f), .009f).Capsule(new Vector3(.034f, .115f, 0), new Vector3(.052f, .15f, -.01f), .009f);
                k.Paint(a, .7f, 0, 1.8f).Box(0, .152f, -.017f, .028f, .01f, .003f, .001f).Ball(new Vector3(0, .1f, -.018f), .007f, 10);
            }
            else if (p.variant == 1)
            {   // ejderha heykelciği
                k.Paint(c, .5f).Tube(new[] { new Vector3(.04f, .025f, .01f), new Vector3(-.03f, .035f, .02f), new Vector3(-.02f, .08f, 0), new Vector3(.02f, .12f, 0), new Vector3(0, .16f, -.02f) }, .014f, 10, 6).Ball(new Vector3(0, .165f, -.03f), new Vector3(.018f, .014f, .026f)); k.Paint(a, .5f);
                foreach (var s in new[] { -1, 1 }) k.Push(new Vector3(s * .02f, .12f, .015f), 0, s * 25, s * 35).Box(s * .03f, 0, 0, .06f, .004f, .04f, .002f).Pop(); k.Paint(Hex("FFD75E"), .6f, 0, 1.5f).Ball(new Vector3(-.01f, .17f, -.048f), .003f, 8).Ball(new Vector3(.01f, .17f, -.048f), .003f, 8);
            }
            else { k.Paint(a, .7f, .8f).Cyl(new Vector3(0, .018f, 0), new Vector3(0, .06f, 0), .02f, .008f); k.Lathe(new[] { new Vector2(.008f, .06f), new Vector2(.035f, .09f), new Vector2(.042f, .14f), new Vector2(.038f, .14f), new Vector2(.028f, .095f), new Vector2(0, .07f) }, 24, true).Torus(new Vector3(.045f, .115f, 0), Vector3.forward, .016f, .003f).Torus(new Vector3(-.045f, .115f, 0), Vector3.forward, .016f, .003f); }
        }

        public static readonly Vector3[] DeskSizes = { new(1.2f, .74f, .6f), new(1.4f, .74f, .7f), new(1.6f, .75f, .75f), new(1.8f, .76f, .8f) };
        static void Desk(MeshKit k, ProductDef p, Color c, Color a)
        {
            var s = DeskSizes[Mathf.Clamp(p.variant, 0, 3)]; float hx = s.x / 2, hz = s.z / 2; Color leg = p.tone == Tone.White ? Hex("DfE2E6") : Hex("23262D");
            k.Paint(c, p.tone == Tone.Wood ? .3f : .45f).Box(0, s.y - .015f, 0, s.x, .03f, s.z, .008f); if (p.tone == Tone.Wood) for (int i = 0; i < 6; i++) k.Paint(c.Mul(.88f), .3f).Box(0, s.y + .0002f, -hz + (i + .7f) * s.z / 6.5f, s.x * .98f, .0008f, .003f, 0);
            foreach (var x in new[] { -1, 1 }) { k.Paint(leg, .5f, .3f).Box(x * (hx - .1f), .02f, 0, .06f, .03f, s.z * .92f, .01f).Box(x * (hx - .1f), s.y / 2, 0, .06f, s.y - .05f, .09f, .015f).Box(x * (hx - .1f), s.y - .045f, 0, .06f, .03f, s.z * .8f, .01f); }
            k.Box(0, s.y - .06f, hz * .4f, s.x - .25f, .05f, .03f, .008f); k.Paint(Hex("15171B"), .4f).Cyl(new Vector3(hx - .16f, s.y, hz - .09f), new Vector3(hx - .16f, s.y + .002f, hz - .09f), .03f, -1, 20, 0);
            if (p.rgb) k.Paint(a, .5f, 0, 2.4f).Box(0, s.y - .035f, -hz - .002f, s.x * .96f, .008f, .006f, .002f);
        }

        static void Decor(MeshKit k, ProductDef p, Color c, Color a)
        {
            switch (p.variant)
            {
                case 0: Plant(k, Vector3.zero, .1f, c, 11, .16f); break;
                case 1: // masa lambası
                    k.Paint(c, .5f).Cyl(Vector3.zero, new Vector3(0, .015f, 0), .06f, -1, 24).Capsule(new Vector3(0, .015f, .02f), new Vector3(0, .26f, .05f), .007f).Capsule(new Vector3(0, .26f, .05f), new Vector3(0, .36f, -.08f), .007f);
                    k.Push(new Vector3(0, .35f, -.1f), -20, 0, 0).Lathe(new[] { new Vector2(.052f, -.03f), new Vector2(.03f, .03f), new Vector2(0, .034f) }, 20); k.Paint(Hex("FFE2A8"), .5f, 0, 2.5f).Cyl(new Vector3(0, -.026f, 0), new Vector3(0, -.02f, 0), .045f, -1, 20, 0); k.Pop(); break;
                case 2: // kupa + kitaplar
                    k.Paint(Hex("5C7FB8"), .3f).Box(0, .015f, 0, .16f, .03f, .22f, .003f); k.Paint(Hex("E2A14C"), .3f).Push(new Vector3(.005f, .042f, 0), 0, 8, 0).Box(0, 0, 0, .15f, .024f, .21f, .003f).Pop();
                    k.Paint(c, .7f).Lathe(new[] { new Vector2(0, .054f), new Vector2(.036f, .054f), new Vector2(.038f, .14f), new Vector2(.033f, .14f), new Vector2(.03f, .07f), new Vector2(0, .07f) }, 22); k.Torus(new Vector3(.048f, .097f, 0), Vector3.forward, .02f, .005f); k.Paint(Hex("5A3825"), .8f).Cyl(new Vector3(0, .07f, 0), new Vector3(0, .125f, 0), .033f, -1, 20, 0); break;
                default: Figure(k, p, c, a); break;
            }
        }

        public static void Plant(MeshKit k, Vector3 o, float r, Color pot, int leaves, float len)
        {
            k.Push(o); k.Paint(pot, .4f).Lathe(new[] { new Vector2(0, 0), new Vector2(r * .62f, 0), new Vector2(r * .85f, r * 1.25f), new Vector2(r * .9f, r * 1.25f), new Vector2(r * .9f, r * 1.4f), new Vector2(r * .76f, r * 1.4f), new Vector2(r * .72f, r * 1.2f), new Vector2(0, r * 1.2f) }, 20);
            k.Paint(Hex("4A3528"), .1f).Cyl(new Vector3(0, r, 0), new Vector3(0, r * 1.25f, 0), r * .72f, -1, 18, 0);
            for (int i = 0; i < leaves; i++)
            {
                float ang = i * 137.5f, tilt = 18 + 52 * (i / (float)leaves), l = len * (1.1f - .35f * i / leaves); var g = Color.Lerp(Hex("3F8F54"), Hex("8CC66A"), (i * 7 % 5) / 5f);
                k.Push(new Vector3(0, r * 1.2f, 0), 0, ang, 0).Push(Vector3.zero, tilt, 0, 0); k.Paint(g.Mul(.8f), .3f).Capsule(Vector3.zero, new Vector3(0, l * .5f, 0), len * .018f, len * .012f, 6);
                k.Paint(g, .35f).Push(new Vector3(0, l * .75f, 0), 22, 0, 0).Ball(Vector3.zero, new Vector3(l * .17f, l * .36f, l * .025f), 10).Pop(); k.Pop().Pop();
            }
            k.Pop();
        }

        /// <summary>Küçük parçalar için raftaki perakende kutusu.</summary>
        public static ModelBuilder RetailBox(ProductDef p)
        {
            var b = new ModelBuilder("kutu"); var k = b.body; Color c = p.tone == Tone.White ? Hex("E9ECF0") : p.mainColor.Mul(1.15f);
            k.Paint(c, .45f).Box(0, .12f, 0, .2f, .24f, .1f, .005f); k.Paint(p.accentColor, .5f, 0, .1f).Box(0, .035f, -.0505f, .2f, .03f, .002f, 0).Box(-.085f, .12f, -.0505f, .012f, .2f, .002f, 0);
            k.Paint(c.Mul(.55f), .6f).Box(.01f, .14f, -.0505f, .15f, .15f, .002f, 0); return b;
        }
    }
}
