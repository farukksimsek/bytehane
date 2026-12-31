using UnityEngine;
using static RigRepair.ModelUtil;

namespace RigRepair
{
    /// <summary>
    /// PC iç parçalarının modelleri. Birim: desimetre (1 = 10 cm). Parçalar -Z yönüne (açık kasa kapağına) bakar.
    /// </summary>
    public static class PartModels
    {
        static readonly Color Steel = Hex("B9BEC6"), Dark = Hex("1D2026"), Gold = Hex("D9A441"), Pcb = Hex("16342C"), Copper = Hex("C97B4A");
        static Color Shell(ProductDef p) => p.tone == Tone.White ? Hex("ECEEF1") : p.tone == Tone.Grey ? Hex("8A9099") : p.mainColor;

        public static ModelBuilder Build(PcPartDef p) => p.category switch
        {
            Category.Cpu => Cpu(p), Category.Gpu => Gpu(p), Category.Motherboard => Motherboard(p), Category.Ram => Ram(p),
            Category.Ssd => Ssd(p), Category.Hdd => Hdd(p), Category.Psu => Psu(p), Category.Cooler => Cooler(p),
            Category.Fan => Fan(p.mainColor, p.accentColor, p.rgb), _ => CaseClosed(p)
        };

        static ModelBuilder Cpu(PcPartDef p)
        {
            var b = new ModelBuilder("islemci"); var k = b.body;
            k.Paint(Hex("1F6B45"), .5f).Box(0, 0, -.02f, .45f, .45f, .035f, .008f);
            k.Paint(Hex("C9CDD3"), .75f, .8f).Box(0, 0, -.055f, .36f, .36f, .05f, .02f);
            k.Paint(Hex("9DA3AB"), .6f, .7f).Box(0, .05f, -.081f, .2f, .03f, .003f, 0).Box(-.02f, 0, -.081f, .16f, .02f, .003f, 0).Box(0, -.05f, -.081f, .2f, .02f, .003f, 0);
            k.Paint(p.accentColor, .5f).Box(.12f, -.12f, -.081f, .06f, .06f, .003f, 0);
            k.Paint(Gold, .7f, .8f); for (int i = -4; i <= 4; i++) k.Box(i * .045f, .205f, -.04f, .02f, .02f, .008f, 0).Box(i * .045f, -.205f, -.04f, .02f, .02f, .008f, 0);
            return b;
        }

        static ModelBuilder Motherboard(PcPartDef p)
        {
            var b = new ModelBuilder("anakart"); var k = b.body; Vector2 s = RigLayout.BoardSize(p.formFactor);
            bool white = p.tone == Tone.White; Color pcb = white ? Hex("DfE3E8") : p.mainColor, sink = white ? Hex("F4F5F7") : Hex("3A3F49"), acc = p.accentColor;
            k.Paint(pcb, .55f).Box(s.x / 2, -s.y / 2, -.03f, s.x, s.y, .05f, .015f);
            // Baskı devre yolları
            k.Paint(Color.Lerp(pcb, acc, .3f), .6f);
            for (int i = 0; i < 9; i++) { k.Box(.35f + i * .06f, -s.y + .28f, -.057f, .014f, .42f, .004f, 0); k.Box(s.x - .32f, -.25f - i * .06f, -.057f, .4f, .012f, .004f, 0); }
            // Arka panel bloğu
            k.Paint(sink, .5f, .3f).Box(.17f, -.72f, -.24f, .32f, 1.25f, .4f, .04f);
            k.Paint(acc, .6f, 0, p.rgb ? 1.2f : 0).Box(.34f, -.72f, -.35f, .012f, 1f, .03f, 0);
            // VRM soğutucular
            var cpu = RigLayout.CpuLocal(p.formFactor);
            for (int i = 0; i < 7; i++) k.Paint(sink, .55f, .4f).Box(cpu.x - .42f + i * .13f, cpu.y + .5f, -.16f, .09f, .22f, .2f, .015f);
            for (int i = 0; i < 6; i++) k.Paint(sink, .55f, .4f).Box(cpu.x - .47f, cpu.y + .3f - i * .13f, -.14f, .16f, .09f, .16f, .015f);
            // Soket
            k.Paint(Hex("DAD7CF"), .4f).Box(cpu.x, cpu.y, -.07f, .58f, .58f, .05f, .02f);
            k.Paint(Steel, .7f, .8f).Box(cpu.x, cpu.y + .27f, -.1f, .56f, .05f, .03f).Box(cpu.x, cpu.y - .27f, -.1f, .56f, .05f, .03f).Box(cpu.x + .27f, cpu.y, -.1f, .05f, .5f, .03f).Box(cpu.x - .27f, cpu.y, -.1f, .05f, .5f, .03f);
            k.Paint(Gold, .6f, .8f).Box(cpu.x, cpu.y, -.097f, .4f, .4f, .006f, 0);
            k.Paint(Steel, .7f, .8f).Cyl(new Vector3(cpu.x + .34f, cpu.y + .24f, -.11f), new Vector3(cpu.x + .34f, cpu.y - .3f, -.11f), .012f);
            foreach (var h in new[] { new Vector2(.4f, .4f), new Vector2(-.4f, .4f), new Vector2(.4f, -.4f), new Vector2(-.4f, -.4f) })
                k.Paint(Gold, .6f, .8f).Torus(new Vector3(cpu.x + h.x, cpu.y + h.y, -.06f), Vector3.forward, .04f, .012f, 12, 6);
            // RAM yuvaları
            for (int i = 0; i < 4; i++)
            {
                if (p.ramSlots < 4 && i % 2 == 0) continue;
                var r = RigLayout.RamLocal(p, i);
                k.Paint(i % 2 == 1 ? Color.Lerp(Dark, acc, .45f) : Hex("2A2D34"), .45f).Box(r.x, r.y, -.1f, .075f, 1.38f, .1f, .012f);
                k.Paint(Color.black, .2f).Box(r.x, r.y, -.151f, .025f, 1.3f, .004f, 0);
                k.Paint(Hex("D8DBE0"), .4f).Box(r.x, r.y + .72f, -.13f, .07f, .07f, .14f, .015f).Box(r.x, r.y - .72f, -.13f, .07f, .07f, .14f, .015f);
            }
            // PCIe
            var g = RigLayout.GpuLocal(p.formFactor);
            k.Paint(Steel, .65f, .7f).Box(g.x + .95f, g.y, -.1f, .92f, .09f, .1f, .015f); k.Paint(Color.black, .2f).Box(g.x + .95f, g.y, -.152f, .86f, .025f, .004f, 0);
            for (float y = g.y - .68f; y > -s.y + .25f; y -= .3f) { k.Paint(Hex("2A2D34"), .4f).Box(g.x + .95f, y, -.09f, .9f, .08f, .08f, .012f); }
            // M.2 yatağı ve yonga seti soğutucusu
            var m2 = RigLayout.SsdLocal(p.formFactor);
            k.Paint(Hex("2A2D34"), .4f).Box(m2.x - .46f, m2.y, -.09f, .06f, .24f, .08f, .01f); k.Paint(Gold, .6f, .8f).Cyl(new Vector3(m2.x + .42f, m2.y, -.05f), new Vector3(m2.x + .42f, m2.y, -.085f), .03f);
            if (p.formFactor != FormFactor.ITX)
            {
                k.Paint(sink, .55f, .4f).Box(s.x - .5f, -s.y + .52f, -.11f, .56f, .56f, .1f, .03f);
                k.Paint(acc, .5f, 0, p.rgb ? 1.4f : .15f).Push(new Vector3(s.x - .5f, -s.y + .52f, -.163f), 0, 0, 45).Box(0, 0, 0, .2f, .05f, .006f, 0).Box(0, .1f, 0, .2f, .02f, .006f, 0).Pop();
            }
            // 24 pin, CPU güç, SATA, pil, kondansatörler
            var a24 = RigLayout.Atx24Local(p.formFactor);
            k.Paint(Hex("E7E4DA"), .4f).Box(a24.x, a24.y, -.13f, .11f, .52f, .18f, .01f);
            k.Paint(Color.black, .3f); for (int i = 0; i < 12; i++) k.Box(a24.x, a24.y + .22f - i * .04f, -.221f, .06f, .022f, .003f, 0);
            k.Paint(Hex("2A2D34"), .4f).Box(.62f, -.08f, -.12f, .36f, .1f, .16f, .01f);
            for (int i = 0; i < 2; i++) k.Paint(Hex("2A2D34"), .4f).Box(s.x - .08f, -s.y + .75f + i * .2f, -.1f, .15f, .15f, .12f, .01f);
            k.Paint(Steel, .8f, .9f).Cyl(new Vector3(1.2f, -1.6f, -.05f), new Vector3(1.2f, -1.6f, -.09f), .1f);
            for (int i = 0; i < 7; i++) { var c0 = new Vector3(.5f + i * .13f, -s.y + .1f, -.05f); k.Paint(Hex("2B2E35"), .5f, .3f).Cyl(c0, c0 + Vector3.back * .1f, .035f, -1, 10); k.Paint(acc, .5f).Cyl(c0 + Vector3.back * .1f, c0 + Vector3.back * .104f, .03f, -1, 10, 0); }
            return b;
        }

        static ModelBuilder Ram(PcPartDef p)
        {
            // Uzun kenar Y, derinlik -Z
            var b = new ModelBuilder("ram"); var k = b.body; Color sh = Shell(p);
            k.Paint(Pcb, .5f).Box(0, 0, -.19f, .02f, 1.33f, .32f, .004f);
            k.Paint(Gold, .7f, .8f).Box(0, .22f, -.045f, .024f, .78f, .04f, 0).Box(0, -.44f, -.045f, .024f, .4f, .04f, 0);
            k.Paint(sh, .6f, .35f).Box(0, 0, -.25f, .062f, 1.3f, .28f, .012f);
            for (int i = 0; i < 5; i++) k.Paint(sh.Mul(1.25f), .6f, .4f).Box(0, -.5f + i * .25f, -.26f, .068f, .05f, .2f, .006f);
            if (p.rgb) for (int i = 0; i < 6; i++) k.Paint(Color.HSVToRGB((.5f + i * .09f) % 1, .75f, 1), .6f, 0, 2f).Box(0, -.535f + i * .214f, -.41f, .05f, .205f, .06f, .012f);
            else k.Paint(p.accentColor, .5f).Box(0, 0, -.395f, .05f, .9f, .02f, .004f);
            return b;
        }

        static ModelBuilder Ssd(PcPartDef p)
        {
            var b = new ModelBuilder("ssd"); var k = b.body;
            k.Paint(Hex("14181F"), .5f).Box(0, 0, -.08f, .8f, .22f, .02f, .004f); k.Paint(Gold, .7f, .8f).Box(-.41f, 0, -.08f, .04f, .18f, .022f, 0);
            k.Paint(p.mainColor, .5f, .2f).Box(.02f, 0, -.105f, .7f, .2f, .035f, .008f);
            k.Paint(p.accentColor, .5f).Box(-.12f, .02f, -.124f, .3f, .05f, .003f, 0); k.Paint(Hex("E9ECEF"), .3f).Box(.2f, -.03f, -.124f, .16f, .08f, .003f, 0);
            return b;
        }
        static ModelBuilder Hdd(PcPartDef p)
        {
            var b = new ModelBuilder("hdd"); var k = b.body;
            k.Paint(Hex("AEB4BC"), .65f, .7f).Box(0, 0, 0, 1.45f, .26f, 1f, .03f); k.Paint(Hex("D7DADF"), .75f, .7f).Cyl(new Vector3(-.2f, .13f, 0), new Vector3(-.2f, .145f, 0), .4f, -1, 28);
            k.Paint(Hex("F2F3F5"), .3f).Box(.42f, .133f, 0, .5f, .006f, .7f, 0); k.Paint(p.accentColor, .3f).Box(.42f, .138f, .22f, .5f, .004f, .16f, 0);
            k.Paint(Pcb, .4f).Box(0, -.135f, 0, 1.2f, .02f, .8f, 0);
            return b;
        }

        static ModelBuilder Psu(PcPartDef p)
        {
            var b = new ModelBuilder("psu"); var k = b.body; Color sh = Shell(p);
            k.Paint(sh, .4f, .3f).Box(0, 0, 0, 1.5f, .86f, 1.5f, .03f);
            k.Paint(Hex("0E1014"), .3f).Cyl(new Vector3(0, .425f, 0), new Vector3(0, .434f, 0), .62f, -1, 32, 0);
            k.Paint(Steel, .6f, .7f); for (int i = 1; i <= 4; i++) k.Torus(new Vector3(0, .437f, 0), Vector3.up, .15f * i, .009f, 32, 5);
            k.Box(0, .437f, 0, 1.24f, .012f, .02f, 0).Box(0, .437f, 0, .02f, .012f, 1.24f, 0);
            k.Paint(Hex("F1F2F4"), .35f).Box(0, .02f, -.753f, 1.1f, .5f, .006f, 0); k.Paint(p.accentColor, .4f).Box(-.32f, .02f, -.757f, .4f, .5f, .004f, 0);
            k.Paint(Dark, .3f); for (int i = 0; i < 3; i++) k.Box(.25f, .15f - i * .12f, -.757f, .4f - i * .06f, .04f, .004f, 0);
            for (int r = 0; r < 2; r++) for (int i = 0; i < 4; i++) k.Paint(Dark, .3f).Box(.752f, -.12f + r * .28f, -.48f + i * .32f, .02f, .16f, .24f, 0);
            for (int i = 0; i < 8; i++) for (int j = 0; j < 4; j++) k.Paint(Dark, .3f).Box(-.752f, -.24f + j * .14f, -.55f + i * .1f, .008f, .08f, .06f, 0);
            k.Paint(Dark, .4f).Box(-.76f, 0, .5f, .03f, .34f, .26f, .01f); k.Paint(Hex("C93A3A"), .5f).Box(-.77f, 0, .27f, .03f, .16f, .1f, .01f);
            return b;
        }

        static ModelBuilder Gpu(PcPartDef p)
        {
            // Orijin: PCIe yuvasının sol ucu (kasa arkası). Kart +X'e uzanır, kalınlık -Y, derinlik -Z.
            var b = new ModelBuilder("ekran_karti"); var k = b.body; float len = p.sizeMm / 100f, th = p.score > 80 ? .56f : .42f, dz = 1.22f; Color sh = Shell(p);
            float cz = -.12f - dz / 2;
            k.Paint(Pcb, .5f).Box(len / 2, .02f, cz, len, .03f, dz, .006f);
            k.Paint(Gold, .7f, .8f).Box(.95f, .02f, -.09f, .82f, .02f, .08f, 0);
            k.Paint(sh.Mul(.8f), .6f, .5f).Box(len / 2, .055f, cz, len * .985f, .03f, dz * .97f, .01f);
            k.Paint(p.accentColor, .5f, 0, p.rgb ? 1.2f : .1f).Push(new Vector3(len * .62f, .073f, cz), 0, 0, 0).Box(0, 0, .2f, len * .3f, .004f, .05f, 0).Box(.1f, 0, .08f, len * .2f, .004f, .05f, 0).Pop();
            // Kanatçıklar + gövde
            k.Paint(Hex("AAB0B8"), .6f, .7f); int fins = (int)(len / .09f); for (int i = 0; i < fins; i++) k.Box(.12f + i * .09f, -th * .42f, cz, .025f, th * .72f, dz * .88f, 0);
            k.Paint(sh, .55f, .2f).Box(len / 2, -th * .5f, cz + dz * .46f, len * .97f, th * .82f, .07f, .025f).Box(len / 2, -th * .5f, cz - dz * .46f, len * .97f, th * .62f, .09f, .03f);
            k.Box(.05f, -th * .5f, cz, .08f, th * .82f, dz * .95f, .02f).Box(len - .06f, -th * .5f, cz, .1f, th * .82f, dz * .95f, .03f);
            k.Paint(sh.Mul(1.2f), .6f, .3f).Box(len / 2, -th * .92f, cz, len * .97f, .05f, dz * .97f, .02f);
            // Yan yazı / RGB çubuk
            k.Paint(p.accentColor, .5f, 0, p.rgb ? 2.2f : .25f).Box(len * .36f, -th * .45f, cz - dz * .5f - .003f, len * .4f, .07f, .02f, .008f);
            k.Paint(Hex("E9ECEF"), .4f, 0, .2f).Box(len * .72f, -th * .45f, cz - dz * .5f - .003f, len * .14f, .09f, .012f, .004f);
            // Fanlar (alta bakar)
            int n = p.sizeMm >= 280 ? 3 : p.sizeMm >= 215 ? 2 : 1; float fr = Mathf.Min(.5f, len / n * .46f);
            for (int i = 0; i < n; i++)
            {
                var pos = new Vector3(len * (i + .5f) / n, -th * .95f, cz);
                k.Paint(Hex("0B0D10"), .3f).Cyl(pos + Vector3.up * .01f, pos + Vector3.down * .006f, fr, -1, 28, 0);
                k.Paint(p.rgb ? p.accentColor : Steel, .6f, p.rgb ? 0 : .5f, p.rgb ? 1.6f : 0).Torus(pos + Vector3.down * .01f, Vector3.up, fr, .018f, 32, 6);
                var f = b.Child("pervane", pos + Vector3.down * .025f, Quaternion.Euler(-90, 0, 0)); Blades(f.body, fr * .93f, 9, Hex("2C3038"), p.accentColor);
            }
            // Braket ve güç girişi
            k.Paint(Steel, .7f, .8f).Box(-.02f, -th * .42f, cz, .02f, th * 1.05f, dz * 1.02f, 0);
            for (int i = 0; i < 3; i++) k.Paint(Dark, .3f).Box(-.034f, -.12f, cz - .35f + i * .32f, .01f, .1f, .22f, 0);
            if (p.watts > 75) { k.Paint(Dark, .35f).Box(len * .86f, -.09f, cz - dz * .5f + .02f, .34f, .13f, .1f, .01f); }
            return b;
        }

        static void Blades(MeshKit k, float r, int count, Color c, Color hub)
        {
            k.Paint(c, .5f).Cyl(new Vector3(0, 0, .03f), new Vector3(0, 0, -.03f), r * .3f, -1, 18);
            k.Paint(hub, .5f, 0, .3f).Cyl(new Vector3(0, 0, -.03f), new Vector3(0, 0, -.034f), r * .2f, -1, 18, 0);
            k.Paint(c, .5f);
            for (int i = 0; i < count; i++)
                k.Push(Vector3.zero, 0, 0, i * 360f / count).Push(new Vector3(r * .62f, 0, 0), 34, 0, 10).Box(0, 0, 0, r * .72f, r * .36f, .014f, .005f).Pop().Pop();
        }

        /// <summary>1,2 dm'lik fan. Merkez orijinde, eksen Z.</summary>
        public static ModelBuilder Fan(Color frame, Color accent, bool rgb, float size = 1.2f)
        {
            var b = new ModelBuilder("fan"); var k = b.body; float h = size / 2;
            k.Paint(frame, .45f);
            foreach (var z in new[] { -.1f, .1f })
                k.Box(0, h - .04f, z, size, .08f, .05f, .015f).Box(0, -h + .04f, z, size, .08f, .05f, .015f).Box(h - .04f, 0, z, .08f, size, .05f, .015f).Box(-h + .04f, 0, z, .08f, size, .05f, .015f);
            for (int i = 0; i < 4; i++) k.Push(Vector3.zero, 0, 0, 45 + i * 90).Box(h * 1.18f, 0, 0, .2f, .26f, .24f, .02f).Pop();
            k.Paint(rgb ? accent : frame.Mul(1.3f), .5f, 0, rgb ? 2f : 0).Torus(new Vector3(0, 0, -.1f), Vector3.forward, h * .92f, .03f, 36, 8);
            k.Paint(frame.Mul(.9f), .4f).Torus(Vector3.zero, Vector3.forward, h * .94f, .045f, 36, 8);
            for (int i = 0; i < 3; i++) k.Push(new Vector3(0, 0, .1f), 0, 0, i * 120).Box(h * .5f, 0, 0, h, .05f, .03f, .008f).Pop();
            foreach (var x in new[] { -1, 1 }) foreach (var y in new[] { -1, 1 }) k.Paint(Steel, .7f, .8f).Cyl(new Vector3(x * h * .86f, y * h * .86f, -.12f), new Vector3(x * h * .86f, y * h * .86f, -.145f), .035f, -1, 10);
            var f = b.Child("pervane", new Vector3(0, 0, -.03f)); Blades(f.body, h * .88f, 9, rgb ? Hex("DDE3EA") : Hex("30343C"), accent);
            return b;
        }

        static ModelBuilder Cooler(PcPartDef p)
        {
            // Orijin: işlemci yüzeyi. Kule -Z yönünde uzar, fan +X tarafında.
            var b = new ModelBuilder("sogutucu"); var k = b.body; float H = p.sizeMm / 100f; Color sh = Shell(p);
            k.Paint(Copper, .75f, .85f).Box(0, 0, -.05f, .42f, .42f, .08f, .015f);
            k.Paint(Steel, .7f, .8f).Box(0, .36f, -.06f, .24f, .34f, .04f, .01f).Box(0, -.36f, -.06f, .24f, .34f, .04f, .01f).Box(0, .4f, -.07f, .92f, .1f, .04f, .01f).Box(0, -.4f, -.07f, .92f, .1f, .04f, .01f);
            if (H < .9f)
            {   // alçak profilli stok soğutucu
                k.Paint(Hex("AEB4BC"), .65f, .7f); for (int i = 0; i < 22; i++) k.Push(new Vector3(0, 0, -.25f), 0, 0, i * 360f / 22).Box(.32f, 0, 0, .34f, .018f, .3f, 0).Pop();
                k.Paint(Steel, .7f, .8f).Cyl(new Vector3(0, 0, -.08f), new Vector3(0, 0, -.42f), .17f);
                k.Paint(sh, .4f).Torus(new Vector3(0, 0, -.5f), Vector3.forward, .47f, .05f, 32, 8);
                var f0 = b.Child("pervane", new Vector3(0, 0, -.5f)); Blades(f0.body, .44f, 7, Hex("2C3038"), p.accentColor); return b;
            }
            bool dual = p.watts >= 200; float w = .5f; float[] xs = dual ? new[] { -.42f, .42f } : new[] { -.12f };
            foreach (var x in xs)
            {
                k.Paint(sh.Mul(p.tone == Tone.White ? 1 : 1.3f), .65f, p.tone == Tone.White ? .1f : .6f); int fins = 17; float z0 = -.42f, z1 = -H + .06f;
                for (int i = 0; i < fins; i++) k.Box(x, 0, Mathf.Lerp(z0, z1, i / (fins - 1f)), w, 1.18f, .022f, .004f);
                k.Paint(sh, .6f, .3f).Box(x, 0, -H, w * 1.05f, 1.22f, .07f, .03f); k.Paint(p.accentColor, .6f, 0, p.rgb ? 1.8f : .2f).Box(x, 0, -H - .037f, w * .5f, .5f, .008f, .003f);
                k.Paint(Copper, .75f, .85f); foreach (var y in new[] { -.42f, -.2f, .2f, .42f }) k.Tube(new[] { new Vector3(0, y * .5f, -.07f), new Vector3(x * .6f, y * .8f, -.2f), new Vector3(x, y, -.42f), new Vector3(x, y, -H) }, .032f, 7, 4);
            }
            var c = b.Child("fan", new Vector3(dual ? 0 : .27f, 0, -H * .57f), Quaternion.Euler(0, 90, 0)); CoolerFan(c, 1.15f, sh, p); return b;
        }
        static void CoolerFan(ModelBuilder target, float size, Color frame, PcPartDef p)
        {
            float h = size / 2; var k = target.body; k.Paint(frame, .45f);
            foreach (var z in new[] { -.09f, .09f }) k.Box(0, h - .04f, z, size, .08f, .04f, .012f).Box(0, -h + .04f, z, size, .08f, .04f, .012f).Box(h - .04f, 0, z, .08f, size, .04f, .012f).Box(-h + .04f, 0, z, .08f, size, .04f, .012f);
            for (int i = 0; i < 4; i++) k.Push(Vector3.zero, 0, 0, 45 + i * 90).Box(h * 1.18f, 0, 0, .18f, .24f, .2f, .02f).Pop();
            k.Paint(p.rgb ? p.accentColor : frame.Mul(1.2f), .5f, 0, p.rgb ? 2f : 0).Torus(Vector3.zero, Vector3.forward, h * .93f, .05f, 32, 8);
            var f = target.Child("pervane", Vector3.zero); Blades(f.body, h * .88f, 9, p.rgb ? Hex("DDE3EA") : Hex("30343C"), p.accentColor);
        }

        // ---------------- Kasa ----------------
        public static readonly Vector3 CaseSize = new(4.4f, 4.5f, 2.1f);

        /// <summary>Yan kapağı olmayan kasa gövdesi. Orijin: tabanın ortası.</summary>
        public static ModelBuilder CaseShell(PcPartDef p)
        {
            var b = new ModelBuilder("kasa"); var k = b.body; Vector3 s = CaseSize; Color c = Shell(p), inner = p.tone == Tone.White ? Hex("D9DDE2") : Hex("2A2E36");
            float hx = s.x / 2, hz = s.z / 2, t = .06f;
            k.Paint(c, .45f, .15f).Box(0, .06f, 0, s.x, .1f, s.z, .03f).Box(0, s.y - .05f, 0, s.x, .1f, s.z, .03f);
            k.Paint(inner, .4f, .2f).Box(0, s.y / 2, hz - .03f, s.x - .04f, s.y - .1f, t, .01f);
            // anakart tablası ve kablo geçişleri
            k.Paint(inner.Mul(1.15f), .4f, .2f).Box(-.55f, 2.72f, hz - .1f, 3.1f, 3.3f, .06f, .01f);
            for (int i = 0; i < 3; i++) { k.Paint(Hex("0D0F12"), .3f).Box(.78f, 3.7f - i * .8f, hz - .135f, .2f, .5f, .02f, .008f); }
            // arka yüz (I/O tarafı) çerçevesi
            k.Paint(inner, .4f, .2f).Box(-hx + .03f, 1.05f, 0, t, .1f, s.z - .1f, .01f).Box(-hx + .03f, s.y / 2, -hz + .07f, t, s.y - .1f, .1f, .01f).Box(-hx + .03f, 2.75f, 0, t, .08f, s.z - .1f, .01f);
            for (int i = 0; i < 5; i++) k.Paint(Steel, .6f, .6f).Box(-hx + .03f, 2.42f - i * .26f, .1f, .03f, .05f, 1.4f, .005f);
            // PSU rafı
            k.Paint(inner.Mul(1.15f), .4f, .2f).Box(-.4f, 1.06f, .05f, 3.4f, .05f, s.z - .2f, .01f);
            // ön panel
            k.Paint(c, .5f, .1f).Box(hx - .04f, s.y / 2, 0, .1f, s.y, s.z, .04f);
            k.Paint(Hex("0D0F12"), .3f); for (int i = 0; i < 16; i++) k.Box(hx + .012f, .55f + i * .23f, 0, .012f, .09f, s.z * .72f, .003f);
            k.Paint(p.accentColor, .5f, 0, p.rgb ? 2.4f : .1f).Box(hx + .015f, s.y / 2, -hz + .16f, .02f, s.y * .86f, .05f, .01f).Box(hx + .015f, s.y / 2, hz - .16f, .02f, s.y * .86f, .05f, .01f);
            // üst: düğme + usb + ızgara
            k.Paint(p.accentColor, .6f, 0, .8f).Cyl(new Vector3(hx - .35f, s.y, -.5f), new Vector3(hx - .35f, s.y + .03f, -.5f), .1f, -1, 20);
            k.Paint(Hex("0D0F12"), .3f).Box(hx - .35f, s.y + .002f, -.1f, .1f, .012f, .2f, .003f).Box(hx - .35f, s.y + .002f, .2f, .1f, .012f, .2f, .003f);
            for (int i = 0; i < 12; i++) k.Box(-1.6f + i * .22f, s.y + .002f, 0, .1f, .012f, 1.3f, .003f);
            // ayaklar
            foreach (var x in new[] { -1, 1 }) foreach (var z in new[] { -1, 1 }) k.Paint(Hex("15171B"), .3f).Cyl(new Vector3(x * hx * .78f, .02f, z * hz * .7f), new Vector3(x * hx * .78f, -.1f, z * hz * .7f), .17f, .14f, 16);
            return b;
        }

        public static ModelBuilder CasePanel(PcPartDef p)
        {
            var b = new ModelBuilder("yan_kapak"); Vector3 s = CaseSize; Color c = Shell(p); var k = b.body; float w = s.x - .1f, h = s.y - .12f;
            bool glass = p.score > 0;
            if (glass)
            {
                k.Paint(c, .5f, .15f).Box(0, h / 2 - .06f, 0, w, .12f, .05f, .015f).Box(0, -h / 2 + .06f, 0, w, .12f, .05f, .015f).Box(w / 2 - .06f, 0, 0, .12f, h, .05f, .015f).Box(-w / 2 + .06f, 0, 0, .12f, h, .05f, .015f);
                b.glass.Paint(Color.white).Box(0, 0, 0, w - .2f, h - .2f, .025f, 0);
            }
            else
            {
                k.Paint(c, .45f, .15f).Box(0, 0, 0, w, h, .05f, .02f); k.Paint(Hex("0D0F12"), .3f);
                for (int i = 0; i < 10; i++) for (int j = 0; j < 6; j++) k.Box(-.9f + i * .16f, .3f + j * .2f, -.026f, .09f, .1f, .004f, 0);
            }
            return b;
        }

        /// <summary>Rafta duran kapalı kasa.</summary>
        static ModelBuilder CaseClosed(PcPartDef p)
        {
            var b = CaseShell(p); var pan = b.Child("kapak", new Vector3(0, CaseSize.y / 2, -CaseSize.z / 2 - .02f));
            CopyPanel(pan, p); return b;
        }
        static void CopyPanel(ModelBuilder t, PcPartDef p)
        {
            Color c = Shell(p); float w = CaseSize.x - .1f, h = CaseSize.y - .12f;
            t.body.Paint(c, .5f, .15f).Box(0, h / 2 - .06f, 0, w, .12f, .05f, .015f).Box(0, -h / 2 + .06f, 0, w, .12f, .05f, .015f).Box(w / 2 - .06f, 0, 0, .12f, h, .05f, .015f).Box(-w / 2 + .06f, 0, 0, .12f, h, .05f, .015f);
            if (p.score > 0) t.glass.Paint(Color.white).Box(0, 0, 0, w - .2f, h - .2f, .025f, 0); else t.body.Box(0, 0, 0, w - .2f, h - .2f, .03f, .01f);
        }

        /// <summary>Hazır bilgisayar: camlı kasa içinde ışıklı bileşenler.</summary>
        public static ModelBuilder FinishedPc(ProductDef p)
        {
            var fake = ScriptableObject.CreateInstance<PcPartDef>();
            fake.tone = p.tone; fake.mainColor = p.mainColor; fake.accentColor = p.accentColor; fake.rgb = p.rgb; fake.score = p.quality >= 3 ? 1 : 0;
            var b = CaseClosed(fake); var k = b.body;
            if (fake.score > 0)
            {
                k.Paint(Hex("20242C"), .5f).Box(-.8f, 3f, .75f, 2.4f, 2.4f, .08f); k.Paint(Hex("3A3F49"), .6f, .4f).Box(-1.05f, 3.45f, .1f, .5f, 1.2f, 1.1f, .05f);
                k.Paint(p.mainColor.Mul(1.3f), .6f, .3f).Box(-.5f, 2.2f, .15f, 2.7f, .45f, 1.2f, .05f); k.Paint(p.accentColor, .5f, 0, 2.4f).Box(-.5f, 2.2f, -.46f, 1.4f, .08f, .02f);
                for (int i = 0; i < 2; i++) k.Paint(p.accentColor, .5f, 0, 2.2f).Box(-.3f + i * .16f, 3.35f, .3f, .06f, 1.3f, .1f);
                for (int i = 0; i < 3; i++) k.Paint(p.accentColor, .5f, 0, 2.4f).Torus(new Vector3(1.75f, .95f + i * 1.25f, 0), Vector3.right, .52f, .05f, 28, 8);
                k.Paint(p.accentColor, .5f, 0, 2.4f).Torus(new Vector3(-1.95f, 3.45f, -.2f), Vector3.right, .52f, .05f, 28, 8);
            }
            Object.DestroyImmediate(fake); return b;
        }
    }

    /// <summary>Kasa içindeki yuvaların konumları (dm, kasa tabanının ortası orijin).</summary>
    public static class RigLayout
    {
        public static readonly Vector3 Board = new(-2.02f, 4.22f, .86f);
        public static Vector2 BoardSize(FormFactor f) => f switch { FormFactor.ITX => new(1.7f, 1.7f), FormFactor.MATX => new(2.44f, 2.44f), _ => new(2.44f, 3.05f) };
        public static Vector3 CpuLocal(FormFactor f) => f == FormFactor.ITX ? new(.88f, -.72f, 0) : new(.97f, -.78f, 0);
        public static Vector3 RamLocal(PcPartDef mb, int i) => mb.formFactor == FormFactor.ITX ? new(1.4f + (i / 2) * .14f, -.82f, 0) : new(1.62f + i * .14f, -.87f, 0);
        public static Vector3 GpuLocal(FormFactor f) => f == FormFactor.ITX ? new(.06f, -1.62f, 0) : new(.06f, -1.88f, 0);
        public static Vector3 SsdLocal(FormFactor f) => f == FormFactor.ITX ? new(.95f, -1.4f, 0) : new(.95f, -2.13f, 0); // büyük kartlarda M.2 yuvası ekran kartının altındadır
        public static Vector3 Atx24Local(FormFactor f) => f == FormFactor.ITX ? new(1.63f, -.9f, 0) : new(2.36f, -1.1f, 0);

        /// <summary>mb null ise ATX düzeni varsayılır.</summary>
        public static Vector3 Position(Slot s, PcPartDef mb, bool hdd = false)
        {
            var f = mb ? mb.formFactor : FormFactor.ATX;
            switch (s)
            {
                case Slot.Motherboard: return Board;
                case Slot.Cpu: return Board + CpuLocal(f) + Vector3.back * .1f;
                case Slot.Cooler: return Board + CpuLocal(f) + Vector3.back * .19f;
                case Slot.Ssd: return hdd ? new Vector3(1.15f, .34f, .1f) : Board + SsdLocal(f) + Vector3.back * .04f;
                case Slot.Gpu: return Board + GpuLocal(f) + Vector3.back * .06f;
                case Slot.Psu: return new Vector3(-1.38f, .56f, .1f);
                case Slot.FanFront: return new Vector3(1.88f, 2.75f, 0);
                case Slot.FanRear: return new Vector3(-1.98f, 3.45f, -.3f);
            }
            if (!mb) return Board + new Vector3(1.62f + (s - Slot.RamA1) * .14f, -.87f, -.12f);
            return Board + RamLocal(mb, s - Slot.RamA1) + Vector3.back * .12f;
        }
        public static Quaternion Rotation(Slot s) => s is Slot.FanFront or Slot.FanRear ? Quaternion.Euler(0, 90, 0) : Quaternion.identity;

        public static Vector3[] Screws(Slot s, PcPartDef mb, PcPartDef part)
        {
            var o = Position(s, mb);
            if (s == Slot.Motherboard) { var z = BoardSize(part.formFactor); return new[] { part.formFactor == FormFactor.ITX ? o + new Vector3(1.24f, -.34f, -.08f) : o + new Vector3(.2f, -1.45f, -.08f), o + new Vector3(z.x - .08f, part.formFactor == FormFactor.ITX ? -.42f : -.5f, -.08f), o + new Vector3(.2f, -z.y + .12f, -.08f), o + new Vector3(z.x - .12f, -z.y + .12f, -.08f) }; }
            if (s == Slot.Cooler) { float h = part ? part.sizeMm / 100f + .04f : .6f; return new[] { o + new Vector3(.42f, .4f, -h), o + new Vector3(-.42f, .4f, -h), o + new Vector3(.42f, -.4f, -h), o + new Vector3(-.42f, -.4f, -h) }; }
            if (s == Slot.Ssd) return part && part.category == Category.Hdd ? new[] { o + new Vector3(.5f, 0, -.52f) } : new[] { o + new Vector3(.43f, 0, -.11f) };
            if (s == Slot.Psu) return new[] { o + new Vector3(-.62f, .36f, -.78f), o + new Vector3(-.62f, -.36f, -.78f) };
            if (s == Slot.Gpu) return new[] { o + new Vector3(-.06f, .16f, -1.05f) };
            return new Vector3[0];
        }
        /// <summary>Kablonun parçaya girdiği nokta.</summary>
        public static Vector3 Plug(Slot s, PcPartDef mb, PcPartDef part)
        {
            var f = mb ? mb.formFactor : FormFactor.ATX;
            return s switch
            {
                Slot.Motherboard => Board + Atx24Local(f) + Vector3.back * .25f,
                Slot.Gpu => Position(s, mb) + new Vector3((part ? part.sizeMm / 100f : 2.4f) * .86f, -.09f, -1.36f),
                Slot.Cooler => Board + CpuLocal(f) + new Vector3(.55f, .4f, -.14f),
                Slot.FanFront => new Vector3(1.62f, 2.2f, -.35f),
                Slot.FanRear => new Vector3(-1.75f, 2.95f, -.6f),
                _ => Position(s, mb)
            };
        }
    }
}
