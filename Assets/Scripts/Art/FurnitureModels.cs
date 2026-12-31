using System.Collections.Generic;
using UnityEngine;
using static RigRepair.ModelUtil;

namespace RigRepair
{
    /// <summary>Mağaza mobilyaları. Orijin tabanın ortası, ön yüz -Z, birim metre.</summary>
    public static class FurnitureModels
    {
        static readonly Color Oak = Hex("C69463"), Walnut = Hex("7D5236"), Steel = Hex("B9BEC6"), Dark = Hex("22262E"), White = Hex("F0F1F3"), Teal = Hex("2BB3A3"), Orange = Hex("F28C4B");

        /// <summary>Raf gözlerinin ön-orta taban noktaları.</summary>
        public static Vector3[] Slots(string id)
        {
            switch (id)
            {
                case "raf_parca": case "raf_aksesuar": return Grid(3, .62f, new[] { .34f, .86f, 1.38f }, -.02f);
                case "raf_oyun": return Grid(5, .375f, new[] { .36f, .84f, 1.32f }, -.02f);
                case "vitrin": return Grid(2, .42f, new[] { .5f, 1.02f }, 0);
                case "ada_raf": return Grid(3, .46f, new[] { .3f, .74f }, -.12f);
                case "platform": return new[] { new Vector3(-.5f, .16f, 0), new Vector3(.5f, .16f, 0) };
                default: return new Vector3[0];
            }
        }
        static Vector3[] Grid(int cols, float w, float[] ys, float z)
        {
            var l = new List<Vector3>(); for (int r = ys.Length - 1; r >= 0; r--) for (int i = 0; i < cols; i++) l.Add(new Vector3((i - (cols - 1) / 2f) * w, ys[r], z)); return l.ToArray();
        }
        /// <summary>Bir gözün ürün sığdırma ölçüsü.</summary>
        public static Vector3 SlotBox(string id) => id switch
        {
            "raf_oyun" => new(.34f, .36f, .36f), "vitrin" => new(.36f, .4f, .32f), "ada_raf" => new(.42f, .34f, .34f), "platform" => new(.85f, 1.2f, .85f), _ => new(.56f, .4f, .38f)
        };

        public static ModelBuilder Build(string id, ArtLibrary art)
        {
            var b = new ModelBuilder(id); var k = b.body;
            switch (id)
            {
                case "raf_parca": Shelf(k, 2f, .48f, 1.78f, Hex("3A4150"), Hex("596377"), Teal, new[] { .34f, .86f, 1.38f }); break;
                case "raf_aksesuar": Shelf(k, 2f, .48f, 1.78f, Hex("E9EBEE"), Oak, Orange, new[] { .34f, .86f, 1.38f }); break;
                case "raf_oyun": Shelf(k, 2f, .48f, 1.74f, Hex("4B3A66"), Hex("6B5591"), Hex("F2C14E"), new[] { .36f, .84f, 1.32f }); break;
                case "ada_raf":
                    k.Paint(Oak, .3f).Box(0, .05f, 0, 1.45f, .1f, .9f, .02f); k.Paint(Hex("E9EBEE"), .4f).Box(0, .55f, 0, 1.4f, .95f, .04f, .01f);
                    foreach (var y in new[] { .28f, .72f }) { k.Paint(Oak, .3f).Box(0, y, -.2f, 1.42f, .035f, .42f, .01f).Box(0, y, .2f, 1.42f, .035f, .42f, .01f); k.Paint(Teal, .5f, 0, .6f).Box(0, y - .004f, -.412f, 1.4f, .02f, .008f, .002f); }
                    break;
                case "vitrin":
                    k.Paint(Dark, .5f, .2f).Box(0, .2f, 0, .96f, .4f, .48f, .02f).Box(0, 1.62f, 0, .96f, .06f, .48f, .015f); foreach (var x in new[] { -1, 1 }) foreach (var z in new[] { -1, 1 }) k.Paint(Steel, .7f, .7f).Box(x * .46f, 1f, z * .22f, .025f, 1.2f, .025f, .006f);
                    k.Paint(Hex("FFE7B8"), .5f, 0, 2.2f).Box(0, 1.585f, -.1f, .8f, .01f, .03f, 0); b.glass.Paint(Color.white).Box(0, 1.01f, 0, .92f, .018f, .44f, 0).Box(0, 1f, -.225f, .9f, 1.18f, .01f, 0).Box(-.462f, 1f, 0, .01f, 1.18f, .42f, 0).Box(.462f, 1f, 0, .01f, 1.18f, .42f, 0); k.Paint(Hex("3B404B"), .5f).Box(0, .485f, 0, .9f, .02f, .44f, .004f).Box(0, 1f, .225f, .92f, 1.2f, .015f, .003f); break;
                case "platform":
                    k.Paint(Hex("2C313B"), .5f).Box(0, .07f, 0, 1.94f, .14f, .94f, .03f); k.Paint(Hex("444B59"), .35f).Box(0, .145f, 0, 1.86f, .02f, .86f, .006f); k.Paint(Teal, .5f, 0, 2.2f).Box(0, .05f, -.472f, 1.86f, .018f, .008f, .003f).Box(0, .05f, .472f, 1.86f, .018f, .008f, .003f); break;
                case "kasa": Counter(b, art); break;
                case "tamir_masasi": Bench(b, art, Hex("2F6F6A"), true); break;
                case "toplama_masasi": Bench(b, art, Hex("35507E"), false); break;
                case "setup_masasi": SetupTable(b, art); break;
                case "depo_rafi":
                    foreach (var x in new[] { -.95f, .95f }) foreach (var z in new[] { -.2f, .2f }) k.Paint(Hex("E07B39"), .45f, .2f).Box(x, .95f, z, .05f, 1.9f, .05f, .008f);
                    foreach (var y in new[] { .15f, .72f, 1.29f, 1.86f }) { k.Paint(Hex("5A6270"), .45f, .3f).Box(0, y, 0, 1.92f, .04f, .46f, .008f); k.Paint(Hex("E07B39"), .45f, .2f).Box(0, y - .01f, -.235f, 1.9f, .06f, .02f, .005f); } break;
                case "bitki_buyuk": ProductModels.Plant(k, Vector3.zero, .2f, White, 17, .85f); break;
                case "bitki_kucuk": k.Paint(Oak, .3f).Cyl(new Vector3(0, .5f, 0), new Vector3(0, .53f, 0), .2f, -1, 24); for (int i = 0; i < 3; i++) k.Push(Vector3.zero, 0, i * 120, 0).Capsule(new Vector3(.1f, .5f, 0), new Vector3(.17f, .01f, 0), .013f).Pop(); ProductModels.Plant(k, new Vector3(0, .53f, 0), .13f, Hex("E3A08A"), 13, .34f); break;
                case "koltuk":
                    k.Paint(Hex("3F8C86"), .2f).Box(new Vector3(0, .26f, 0), new Vector3(1.42f, .26f, .8f), .07f, 2).Box(new Vector3(0, .56f, .31f), new Vector3(1.42f, .5f, .2f), .08f, 2).Box(new Vector3(-.64f, .43f, -.02f), new Vector3(.18f, .32f, .8f), .07f, 2).Box(new Vector3(.64f, .43f, -.02f), new Vector3(.18f, .32f, .8f), .07f, 2);
                    k.Paint(Hex("55A8A1"), .2f).Box(new Vector3(-.27f, .43f, -.08f), new Vector3(.52f, .14f, .62f), .055f, 2).Box(new Vector3(.27f, .43f, -.08f), new Vector3(.52f, .14f, .62f), .055f, 2); k.Paint(Hex("F2C14E"), .2f).Push(new Vector3(-.4f, .6f, .1f), 18, 10, 12).Box(Vector3.zero, new Vector3(.32f, .32f, .1f), .05f, 2).Pop();
                    foreach (var x in new[] { -.6f, .6f }) foreach (var z in new[] { -.3f, .3f }) k.Paint(Walnut, .4f).Cyl(new Vector3(x, .14f, z), new Vector3(x, 0, z), .03f, .02f); break;
                case "sehpa":
                    k.Paint(Oak, .4f).Cyl(new Vector3(0, .38f, 0), new Vector3(0, .42f, 0), .4f, -1, 32); for (int i = 0; i < 3; i++) k.Paint(Dark, .5f).Push(Vector3.zero, 0, i * 120, 0).Capsule(new Vector3(.16f, .38f, 0), new Vector3(.3f, .015f, 0), .016f).Pop();
                    k.Paint(Hex("4C78C0"), .4f).Push(new Vector3(-.12f, .427f, 0), 0, 25, 0).Box(0, 0, 0, .2f, .012f, .27f, .002f).Pop(); k.Paint(Hex("E2685C"), .4f).Push(new Vector3(-.1f, .438f, .02f), 0, -10, 0).Box(0, 0, 0, .2f, .01f, .27f, .002f).Pop(); k.Paint(White, .6f).Cyl(new Vector3(.18f, .42f, .08f), new Vector3(.18f, .5f, .08f), .035f, .04f, 18); break;
                case "lambader":
                    k.Paint(Dark, .5f, .3f).Cyl(Vector3.zero, new Vector3(0, .025f, 0), .17f, -1, 28).Cyl(new Vector3(0, .025f, 0), new Vector3(0, 1.5f, 0), .013f); k.Paint(Hex("FFE3B0"), .3f, 0, 1.5f).Lathe(new[] { new Vector2(.2f, 1.42f), new Vector2(.14f, 1.74f), new Vector2(0, 1.74f) }, 28); b.Light(new Vector3(0, 1.45f, -.1f), Hex("FFD59A"), 4.2f, 1.6f); break;
                case "hali_dikdortgen": k.Paint(Hex("35507E"), .05f).Box(0, .008f, 0, 1.96f, .014f, 1.46f, .006f); k.Paint(Hex("F2C14E"), .05f); foreach (var z in new[] { -.62f, .62f }) k.Box(0, .0155f, z, 1.8f, .003f, .04f, 0); foreach (var x in new[] { -.88f, .88f }) k.Box(x, .0155f, 0, .04f, .003f, 1.2f, 0); k.Paint(Hex("5C84C4"), .05f); for (int i = -2; i <= 2; i++) k.Push(new Vector3(i * .32f, .0155f, 0), 0, 45, 0).Box(0, 0, 0, .2f, .003f, .2f, 0).Pop(); break;
                case "hali_yuvarlak": k.Paint(Hex("E8DCC4"), .05f).Cyl(Vector3.zero, new Vector3(0, .014f, 0), .97f, -1, 48, .006f); foreach (var r in new[] { .3f, .55f, .8f }) k.Paint(Hex("D9805F"), .05f).Torus(new Vector3(0, .0145f, 0), Vector3.up, r, .006f, 56, 5); break;
                case "poster_1": case "poster_2": case "poster_3": case "poster_4": Poster(b, art, 16 + id[7] - '1'); break;
                case "neon":
                    k.Paint(Hex("1A1C22"), .5f).Box(0, 1.75f, .21f, .96f, .5f, .03f, .012f); k.Paint(Hex("FF4FA0"), .5f, 0, 3.2f).Tube(new[] { new Vector3(-.36f, 1.86f, .17f), new Vector3(-.36f, 1.62f, .17f), new Vector3(-.12f, 1.62f, .17f), new Vector3(-.12f, 1.86f, .17f), new Vector3(-.36f, 1.86f, .17f) }, .012f, 8, 3);
                    k.Paint(Hex("42E3F5"), .5f, 0, 3.2f).Torus(new Vector3(.2f, 1.75f, .17f), Vector3.forward, .13f, .012f, 36, 8).Tube(new[] { new Vector3(.2f, 1.75f, .17f), new Vector3(.2f, 1.93f, .17f) }, .012f); b.Light(new Vector3(0, 1.7f, 0), Hex("D46BE0"), 2.8f, 1.1f); break;
                case "rgb_panel": for (int i = 0; i < 12; i++) { int r = i / 4, c = i % 4; k.Paint(Color.HSVToRGB((.5f + i * .045f) % 1, .7f, 1), .5f, 0, 2.4f).Box(-.36f + c * .24f, 1.5f + r * .24f, .215f, .22f, .22f, .025f, .008f); } b.Light(new Vector3(0, 1.7f, -.1f), Hex("5EA2FF"), 2.8f, 1f); break;
                case "saat": k.Paint(White, .5f).Push(new Vector3(0, 1.9f, .22f), -90, 0, 0).Cyl(Vector3.zero, new Vector3(0, .03f, 0), .2f, -1, 36).Pop(); k.Paint(Dark, .5f).Torus(new Vector3(0, 1.9f, .195f), Vector3.forward, .2f, .014f, 40, 8).Box(0, 1.95f, .185f, .014f, .11f, .004f, 0).Push(new Vector3(.04f, 1.9f, .185f), 0, 0, 0).Box(0, 0, 0, .09f, .012f, .004f, 0).Pop(); break;
                case "tabela_ayakli":
                    k.Paint(Dark, .5f).Box(0, .02f, 0, .4f, .035f, .34f, .012f).Box(0, .55f, .02f, .04f, 1.1f, .04f, .01f).Box(0, 1.15f, 0, .46f, .62f, .03f, .012f); { var t = b.Textured(art.prints, "baski"); t.UvRect = ArtLibrary.PrintRect(20); t.Paint(Color.white, .4f, 0, .25f).Face(new Vector3(0, 1.15f, -.017f), Vector3.right * .42f, Vector3.up * .58f); } break;
                case "atari": Arcade(b, art); break;
                case "kahve":
                    k.Paint(Walnut, .35f).Box(0, .42f, .04f, .46f, .84f, .4f, .015f); k.Paint(Hex("5E3D28"), .3f).Box(-.112f, .42f, -.162f, .2f, .72f, .01f, .004f).Box(.112f, .42f, -.162f, .2f, .72f, .01f, .004f); k.Paint(Dark, .6f, .3f).Box(-.02f, 1.02f, .06f, .3f, .34f, .3f, .025f).Box(-.02f, .87f, -.1f, .24f, .03f, .1f, .006f); k.Paint(Hex("D8493E"), .6f, 0, .5f).Ball(new Vector3(.08f, 1.12f, -.092f), .012f); k.Paint(Steel, .75f, .8f).Cyl(new Vector3(-.02f, 1.02f, -.1f), new Vector3(-.02f, .97f, -.1f), .02f); k.Paint(White, .7f).Cyl(new Vector3(-.02f, .885f, -.1f), new Vector3(-.02f, .945f, -.1f), .025f, .032f, 18).Cyl(new Vector3(.18f, .84f, 0), new Vector3(.18f, .97f, 0), .03f, .036f, 18); break;
                case "vitrin_pc":
                    k.Paint(White, .5f).Box(0, .36f, 0, .9f, .72f, .9f, .03f); k.Paint(Teal, .5f, 0, 2.2f).Box(0, .7f, -.452f, .84f, .016f, .006f, .002f).Box(-.452f, .7f, 0, .006f, .016f, .84f, .002f); { var pc = ScriptableObject.CreateInstance<ProductDef>(); pc.tone = Tone.White; pc.accentColor = Hex("42D6F5"); pc.quality = 5; pc.rgb = true; pc.mainColor = White; var src = PartModels.FinishedPc(pc); Object.DestroyImmediate(pc); k.Append(src.body, new Vector3(0, .73f, 0), Quaternion.Euler(0, 25, 0), .1f); b.glass.Paint(Color.white).Push(new Vector3(0, .73f, 0), 0, 25, 0).Box(0, .225f, -.107f, .41f, .42f, .003f, 0).Pop(); } break;
                case "sandalye": k.Paint(Orange, .4f).Box(new Vector3(0, .45f, 0), new Vector3(.4f, .05f, .4f), .02f, 2).Box(new Vector3(0, .72f, .18f), new Vector3(.38f, .3f, .04f), .018f, 2); foreach (var x in new[] { -.16f, .16f }) foreach (var z in new[] { -.16f, .16f }) k.Paint(Walnut, .4f).Capsule(new Vector3(x, .43f, z), new Vector3(x * 1.2f, .015f, z * 1.2f), .015f); break;
            }
            return b;
        }

        static void Shelf(MeshKit k, float w, float d, float h, Color frame, Color board, Color accent, float[] ys)
        {
            k.Paint(frame, .4f).Box(-w / 2 + .025f, h / 2, 0, .05f, h, d, .012f).Box(w / 2 - .025f, h / 2, 0, .05f, h, d, .012f).Box(0, h / 2, d / 2 - .015f, w - .06f, h - .05f, .03f, .006f).Box(0, .09f, .01f, w - .08f, .18f, d - .05f, .01f).Box(0, h - .04f, 0, w - .06f, .08f, d, .012f);
            foreach (var y in ys) { k.Paint(board, .35f).Box(0, y - .02f, 0, w - .08f, .035f, d - .03f, .008f); k.Paint(White, .4f).Box(0, y - .02f, -d / 2 + .005f, w - .1f, .045f, .012f, .003f); for (int i = 0; i < 6; i++) k.Paint(i % 2 == 0 ? accent : Hex("FFFFFF"), .3f).Box(-w / 2 + .22f + i * (w - .44f) / 5, y - .02f, -d / 2 - .003f, .07f, .03f, .004f, 0); }
            k.Paint(accent, .5f, 0, .9f).Box(0, h - .04f, -d / 2 - .004f, w - .2f, .035f, .01f, .003f); k.Paint(Hex("FFF3DA"), .5f, 0, 1.8f); foreach (var y in ys) k.Box(0, y + .43f, -d / 2 + .05f, w - .14f, .008f, .012f, 0);
        }

        static void Counter(ModelBuilder b, ArtLibrary art)
        {
            var k = b.body; k.Paint(Hex("EDE6DA"), .35f).Box(0, .46f, 0, 2.3f, .9f, .62f, .03f); k.Paint(Hex("2F3540"), .4f).Box(0, .05f, 0, 2.24f, .1f, .56f, .01f);
            k.Paint(Oak, .4f).Box(0, .935f, 0, 2.44f, .055f, .78f, .018f); for (int i = 0; i < 14; i++) k.Paint(i % 2 == 0 ? Oak : Oak.Mul(.9f), .35f).Box(-1.06f + i * .163f, .47f, -.315f, .15f, .74f, .02f, .006f);
            k.Paint(Teal, .5f, 0, 2f).Box(0, .895f, -.385f, 2.36f, .014f, .008f, .003f);
            // yazar kasa ekranı, klavye, POS, fiş yazıcı
            k.Paint(Dark, .5f).Box(.45f, .975f, .08f, .2f, .02f, .16f, .008f).Box(.45f, 1.05f, .12f, .04f, .16f, .02f, .006f); k.Push(new Vector3(.45f, 1.17f, .08f), -8, 180, 0).Box(0, 0, 0, .4f, .26f, .025f, .01f).Pop();
            { var s = b.Textured(art.screen, "ekran"); s.Paint(Color.white, .6f, 0, 1f).Push(new Vector3(.45f, 1.17f, .08f), -8, 180, 0).Face(new Vector3(0, 0, -.0135f), Vector3.right * .37f, Vector3.up * .22f).Pop(); }
            k.Paint(Hex("3A3F4A"), .5f).Push(new Vector3(-.1f, .975f, -.12f), 18, 0, 0).Box(0, 0, 0, .09f, .022f, .16f, .008f).Pop(); k.Paint(Hex("7FE0C4"), .6f, 0, 1f).Push(new Vector3(-.1f, .992f, -.085f), 18, 0, 0).Box(0, 0, 0, .07f, .003f, .05f, 0).Pop();
            k.Paint(White, .5f).Box(.85f, 1.02f, .05f, .16f, .12f, .2f, .02f); k.Paint(Color.white, .2f).Box(.85f, 1.09f, .02f, .08f, .06f, .002f, 0);
            k.Paint(Hex("E2685C"), .4f).Cyl(new Vector3(-.95f, .96f, .1f), new Vector3(-.95f, 1.06f, .1f), .035f, .04f, 18); for (int i = 0; i < 4; i++) k.Paint(new[] { Teal, Orange, Dark, Hex("4C78C0") }[i], .5f).Capsule(new Vector3(-.95f + (i - 1.5f) * .012f, 1f, .1f), new Vector3(-.95f + (i - 1.5f) * .03f, 1.13f, .1f), .005f, -1, 6);
            ProductModels.Plant(k, new Vector3(-1.08f, .96f, -.12f), .05f, White, 9, .11f);
        }

        static void Bench(ModelBuilder b, ArtLibrary art, Color mat, bool repair)
        {
            var k = b.body; k.Paint(Oak, .4f).Box(0, .86f, 0, 1.96f, .06f, .92f, .016f); foreach (var x in new[] { -.9f, .9f }) foreach (var z in new[] { -.38f, .38f }) k.Paint(Hex("3A4150"), .5f, .2f).Box(x, .415f, z, .07f, .83f, .07f, .012f);
            k.Box(0, .2f, .05f, 1.75f, .03f, .7f, .008f); k.Paint(mat, .25f).Box(-.1f, .894f, -.08f, 1.2f, .008f, .62f, .004f); k.Paint(mat.Mul(1.5f), .25f); for (int i = 1; i < 6; i++) k.Box(-.7f + i * .2f, .8985f, -.08f, .004f, .001f, .58f, 0); for (int i = 1; i < 3; i++) k.Box(-.1f, .8985f, -.38f + i * .2f, 1.16f, .001f, .004f, 0);
            // delikli takım panosu
            k.Paint(repair ? Hex("DDE1E6") : Hex("E9DCC8"), .35f).Box(0, 1.33f, .44f, 1.92f, .84f, .03f, .012f); k.Paint(Hex("9AA1AC"), .3f); for (int r = 0; r < 6; r++) for (int i = 0; i < 16; i++) k.Box(-.86f + i * .115f, 1.02f + r * .125f, .4235f, .014f, .014f, .002f, 0);
            Color[] cs = { Hex("E2685C"), Hex("F2C14E"), Teal, Hex("4C78C0"), Orange };
            for (int i = 0; i < 5; i++) { float x = -.82f + i * .1f; k.Paint(cs[i], .5f).Capsule(new Vector3(x, 1.52f, .405f), new Vector3(x, 1.43f, .405f), .014f); k.Paint(Steel, .7f, .8f).Cyl(new Vector3(x, 1.42f, .405f), new Vector3(x, 1.3f + i * .012f, .405f), .004f); }
            k.Paint(Hex("D8493E"), .5f).Capsule(new Vector3(-.2f, 1.33f, .4f), new Vector3(-.16f, 1.48f, .4f), .012f).Capsule(new Vector3(-.12f, 1.33f, .4f), new Vector3(-.16f, 1.48f, .4f), .012f); k.Paint(Steel, .7f, .7f).Capsule(new Vector3(-.16f, 1.48f, .4f), new Vector3(-.16f, 1.58f, .4f), .011f);
            for (int i = 0; i < 4; i++) for (int j = 0; j < 2; j++) { k.Paint(cs[(i + j) % 5], .45f).Box(.35f + i * .15f, 1.06f + j * .13f, .36f, .13f, .1f, .12f, .01f); k.Paint(Dark, .3f).Box(.35f + i * .15f, 1.112f + j * .13f, .36f, .11f, .004f, .1f, 0); }
            k.Paint(Hex("F2C14E"), .5f).Torus(new Vector3(.2f, 1.5f, .4f), Vector3.forward, .06f, .014f, 24, 8);
            // lamba
            k.Paint(Dark, .5f).Cyl(new Vector3(.82f, .89f, .3f), new Vector3(.82f, .91f, .3f), .07f, -1, 20).Capsule(new Vector3(.82f, .9f, .3f), new Vector3(.86f, 1.28f, .3f), .009f).Capsule(new Vector3(.86f, 1.28f, .3f), new Vector3(.58f, 1.42f, .06f), .009f); k.Push(new Vector3(.56f, 1.4f, .04f), 14, 0, 14).Paint(cs[repair ? 2 : 3], .5f).Lathe(new[] { new Vector2(.1f, -.05f), new Vector2(.05f, .05f), new Vector2(0, .055f) }, 24).Paint(Hex("FFEFC9"), .5f, 0, 2.5f).Cyl(new Vector3(0, -.045f, 0), new Vector3(0, -.038f, 0), .085f, -1, 24, 0).Pop();
            b.Light(new Vector3(.4f, 1.3f, -.1f), Hex("FFE6BE"), 2.4f, 1.3f);
            // kutular
            k.Paint(Hex("C99A66"), .2f).Box(-.6f, .34f, .1f, .4f, .26f, .36f, .01f).Box(.1f, .32f, .1f, .34f, .22f, .32f, .01f); k.Paint(Hex("E3C79C"), .2f).Box(-.6f, .472f, .1f, .06f, .003f, .36f, 0).Box(.1f, .432f, .1f, .05f, .003f, .32f, 0);
            if (repair) { k.Paint(Hex("F2C14E"), .5f).Box(.62f, .95f, -.2f, .13f, .11f, .06f, .015f); k.Paint(Hex("B8E6C8"), .6f, 0, .8f).Box(.62f, .97f, -.232f, .09f, .04f, .003f, 0); k.Paint(Hex("D8493E"), .5f).Tube(new[] { new Vector3(.6f, .91f, -.23f), new Vector3(.5f, .905f, -.3f), new Vector3(.4f, .905f, -.2f) }, .004f); }
            else { k.Paint(Dark, .5f).Box(.68f, .91f, -.15f, .22f, .02f, .16f, .006f); k.Push(new Vector3(.68f, 1.06f, -.1f), -5, 0, 0).Box(0, 0, 0, .3f, .2f, .02f, .008f).Pop(); var s = b.Textured(art.screen, "ekran"); s.Paint(Color.white, .6f, 0, 1f).Push(new Vector3(.68f, 1.06f, -.1f), -5, 0, 0).Face(new Vector3(0, 0, -.011f), Vector3.right * .28f, Vector3.up * .18f).Pop(); }
        }

        static void SetupTable(ModelBuilder b, ArtLibrary art)
        {
            var k = b.body; k.Paint(White, .45f).Box(0, .74f, 0, 1.94f, .04f, .9f, .014f); foreach (var x in new[] { -.86f, .86f }) k.Paint(Hex("8E6BD1"), .45f).Box(x, .36f, 0, .06f, .72f, .78f, .015f);
            k.Paint(Hex("35507E"), .2f).Push(new Vector3(-.2f, .764f, -.05f), 0, -4, 0).Box(0, 0, 0, .86f, .004f, .56f, .001f); k.Paint(Hex("BFD4F5"), .2f).Box(0, .003f, .1f, .5f, .001f, .006f, 0).Box(-.25f, .003f, 0, .006f, .001f, .2f, 0).Box(.25f, .003f, 0, .006f, .001f, .2f, 0).Box(0, .003f, -.12f, .3f, .001f, .006f, 0).Pop();
            // minyatür setup maketi
            k.Paint(Walnut, .4f).Box(.62f, .82f, .06f, .4f, .012f, .2f, .004f).Box(.45f, .79f, .06f, .012f, .05f, .18f, .003f).Box(.79f, .79f, .06f, .012f, .05f, .18f, .003f); k.Paint(Dark, .5f).Box(.62f, .9f, .1f, .2f, .11f, .01f, .004f); k.Paint(Hex("8A5CF5"), .5f, 0, 2f).Box(.62f, .9f, .094f, .18f, .09f, .002f, 0); k.Paint(Hex("8E6BD1"), .5f).Box(.76f, .87f, .06f, .05f, .09f, .09f, .006f);
            Color[] cs = { Hex("E2685C"), Hex("F2C14E"), Teal, Hex("4C78C0") }; for (int i = 0; i < 4; i++) k.Paint(cs[i], .5f).Box(-.78f + i * .075f, .766f, .28f, .06f, .008f, .1f, .003f);
            k.Paint(Orange, .5f).Push(new Vector3(.18f, .77f, -.25f), 90, 0, 30).Cyl(Vector3.zero, new Vector3(0, .16f, 0), .005f, -1, 8).Pop(); ProductModels.Plant(k, new Vector3(-.82f, .76f, .3f), .05f, Hex("E3A08A"), 9, .12f);
        }

        static void Poster(ModelBuilder b, ArtLibrary art, int print)
        {
            b.body.Paint(Hex("23262D"), .5f).Box(0, 1.65f, .235f, .66f, .92f, .025f, .008f); var t = b.Textured(art.prints, "baski"); t.UvRect = ArtLibrary.PrintRect(print); t.Paint(Color.white, .5f).Face(new Vector3(0, 1.65f, .2215f), Vector3.right * .61f, Vector3.up * .87f);
        }

        static void Arcade(ModelBuilder b, ArtLibrary art)
        {
            var k = b.body; Color c = Hex("5B3FA0"); foreach (var x in new[] { -.33f, .33f }) k.Paint(c, .5f).Box(x, .85f, .1f, .04f, 1.7f, .7f, .015f).Box(x, .62f, -.3f, .04f, .5f, .25f, .015f);
            k.Paint(Dark, .5f).Box(0, .45f, .02f, .64f, .88f, .66f, .012f).Box(0, 1.6f, .1f, .64f, .2f, .66f, .012f).Box(0, 1.15f, .3f, .64f, .8f, .3f, .012f); k.Push(new Vector3(0, .93f, -.26f), 12, 0, 0).Paint(Hex("2E323C"), .5f).Box(0, 0, 0, .62f, .05f, .32f, .01f); k.Paint(Hex("D8493E"), .6f).Cyl(new Vector3(-.16f, .02f, 0), new Vector3(-.16f, .09f, 0), .006f).Ball(new Vector3(-.16f, .1f, 0), .02f);
            for (int i = 0; i < 6; i++) k.Paint(Color.HSVToRGB(i / 6f, .7f, 1), .6f, 0, .8f).Cyl(new Vector3(.02f + (i % 3) * .07f, .024f, -.04f + (i / 3) * .07f), new Vector3(.02f + (i % 3) * .07f, .036f, -.04f + (i / 3) * .07f), .02f, -1, 14); k.Pop();
            var s = b.Textured(art.screen, "ekran"); s.Paint(Color.white, .7f, 0, 1f).Push(new Vector3(0, 1.22f, .12f), -14, 0, 0).Face(Vector3.zero, Vector3.right * .56f, Vector3.up * .42f).Pop(); var t = b.Textured(art.prints, "baski"); t.UvRect = ArtLibrary.PrintRect(19); t.Paint(Color.white, .4f, 0, .9f).Face(new Vector3(0, 1.6f, -.235f), Vector3.right * .6f, Vector3.up * .16f); b.Light(new Vector3(0, 1.2f, -.4f), Hex("8A7BFF"), 2f, .8f);
        }
    }
}
