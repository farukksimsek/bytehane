using UnityEngine;
using static Bytehane.ModelUtil;

namespace Bytehane
{
    /// <summary>Sokak ve çevre modelleri.</summary>
    public static class WorldModels
    {
        public static ModelBuilder Tree(int seed)
        {
            var b = new ModelBuilder("agac"); var k = b.body; var r = new System.Random(seed); float R() => (float)r.NextDouble();
            k.Paint(Hex("7A553B"), .15f).Capsule(Vector3.zero, new Vector3(.05f, 1.3f, 0), .1f, .07f).Capsule(new Vector3(.04f, 1f, 0), new Vector3(.4f, 1.6f, .1f), .05f, .03f).Capsule(new Vector3(.04f, 1.1f, 0), new Vector3(-.32f, 1.65f, -.1f), .05f, .03f);
            for (int i = 0; i < 9; i++) { float a = i * 2.4f; k.Paint(Color.Lerp(Hex("5FA35B"), Hex("A3CC6E"), R()), .1f).Ball(new Vector3(Mathf.Cos(a) * .55f * R(), 1.75f + R() * .8f, Mathf.Sin(a) * .55f * R()), Vector3.one * (.42f + R() * .2f), 12); }
            k.Paint(Hex("8D8479"), .2f).Torus(new Vector3(0, .02f, 0), Vector3.up, .42f, .06f, 24, 6); return b;
        }
        public static ModelBuilder StreetLamp()
        {
            var b = new ModelBuilder("sokak_lambasi"); var k = b.body; k.Paint(Hex("2D3440"), .5f, .3f).Cyl(Vector3.zero, new Vector3(0, .3f, 0), .1f, .06f).Cyl(new Vector3(0, .3f, 0), new Vector3(0, 3.1f, 0), .035f).Tube(new[] { new Vector3(0, 3.05f, 0), new Vector3(0, 3.35f, .15f), new Vector3(0, 3.35f, .5f) }, .03f);
            k.Push(new Vector3(0, 3.28f, .55f)).Lathe(new[] { new Vector2(.17f, -.04f), new Vector2(.05f, .07f), new Vector2(0, .08f) }, 20); k.Paint(Hex("FFE9BF"), .5f, 0, 2f).Ball(new Vector3(0, -.04f, 0), new Vector3(.1f, .06f, .1f)); k.Pop(); return b;
        }
        public static ModelBuilder Bench()
        {
            var b = new ModelBuilder("bank"); var k = b.body; for (int i = 0; i < 4; i++) k.Paint(Hex("B07B4F"), .3f).Box(0, .45f, -.17f + i * .115f, 1.5f, .035f, .095f, .01f); for (int i = 0; i < 3; i++) k.Box(0, .6f + i * .12f, .25f + i * .02f, 1.5f, .095f, .03f, .01f);
            foreach (var x in new[] { -.6f, .6f }) k.Paint(Hex("2D3440"), .5f, .3f).Box(x, .22f, 0, .05f, .44f, .4f, .012f).Box(x, .68f, .28f, .05f, .5f, .04f, .01f); return b;
        }
        public static ModelBuilder Car(Color c)
        {
            var b = new ModelBuilder("araba"); var k = b.body; k.Paint(c, .75f, .1f).Box(new Vector3(0, .5f, 0), new Vector3(3.4f, .5f, 1.5f), .16f, 3).Box(new Vector3(-.15f, .95f, 0), new Vector3(1.9f, .55f, 1.3f), .22f, 3);
            k.Paint(Hex("27303D"), .9f).Box(new Vector3(-.15f, .97f, 0), new Vector3(1.7f, .38f, 1.33f), .1f, 2).Box(new Vector3(-.15f, .97f, 0), new Vector3(1.94f, .34f, 1.1f), .1f, 2);
            foreach (var x in new[] { -1.05f, 1.05f }) foreach (var z in new[] { -.68f, .68f }) { k.Paint(Hex("1C1E23"), .3f).Cyl(new Vector3(x, .3f, z - .1f), new Vector3(x, .3f, z + .1f), .3f, -1, 24); k.Paint(Hex("C9CED6"), .7f, .7f).Cyl(new Vector3(x, .3f, z - .11f), new Vector3(x, .3f, z + .11f), .16f, -1, 18); }
            foreach (var z in new[] { -.5f, .5f }) { k.Paint(Hex("FFF2CF"), .7f, 0, 1.2f).Ball(new Vector3(1.68f, .56f, z), new Vector3(.05f, .09f, .15f)); k.Paint(Hex("E0453A"), .7f, 0, .8f).Ball(new Vector3(-1.68f, .56f, z), new Vector3(.05f, .08f, .15f)); } return b;
        }
        public static ModelBuilder Building(int seed)
        {
            var b = new ModelBuilder("bina"); var k = b.body; var r = new System.Random(seed); Color[] cs = { Hex("E8B49A"), Hex("B7CFC4"), Hex("E9D7A6"), Hex("B9BFD9"), Hex("D99C8F") }; Color c = cs[seed % cs.Length]; float w = 5.4f, h = 4.4f + (seed % 3) * 1.4f, d = 3.5f;
            k.Paint(c, .15f).Box(0, h / 2, 0, w, h, d, .04f); k.Paint(c.Mul(.8f), .15f).Box(0, h + .06f, 0, w + .2f, .16f, d + .2f, .03f).Box(0, .25f, 0, w + .06f, .5f, d + .06f, .03f);
            for (float y = 1.5f; y < h - .7f; y += 1.4f) for (int i = 0; i < 4; i++) { float x = -1.95f + i * 1.3f; k.Paint(Hex("F6F1E7"), .3f).Box(x, y + .35f, -d / 2 - .01f, .8f, .95f, .06f, .015f); bool lit = r.NextDouble() < .3; k.Paint(lit ? Hex("FFE3A3") : Hex("5F7D95"), .85f, 0, lit ? .8f : 0).Box(x, y + .35f, -d / 2 - .035f, .66f, .8f, .02f, .004f); k.Paint(Hex("F6F1E7"), .3f).Box(x, y + .35f, -d / 2 - .048f, .03f, .8f, .01f, 0).Box(x, y - .12f, -d / 2 - .08f, .9f, .05f, .16f, .01f); }
            return b;
        }
        public static ModelBuilder ForSale(ArtLibrary art)
        {
            var b = new ModelBuilder("satilik"); foreach (var x in new[] { -.5f, .5f }) b.body.Paint(Hex("B07B4F"), .3f).Box(x, .6f, 0, .07f, 1.2f, .07f, .01f); b.body.Paint(Hex("F6F1E7"), .4f).Box(0, 1.1f, -.04f, 1.3f, .7f, .04f, .012f); var t = b.Textured(art.prints, "baski"); t.UvRect = ArtLibrary.PrintRect(21); t.Paint(Color.white, .3f).Face(new Vector3(0, 1.1f, -.062f), Vector3.right * 1.24f, Vector3.up * .64f); return b;
        }
        public static ModelBuilder CardboardBox(int seed)
        {
            var b = new ModelBuilder("koli"); float s = .3f + (seed % 3) * .05f; Color c = Color.Lerp(Hex("C99A66"), Hex("B98855"), (seed % 5) / 5f); b.body.Paint(c, .15f).Box(0, s * .4f, 0, s * 1.2f, s * .8f, s, .008f); b.body.Paint(Hex("E3C79C"), .3f).Box(0, s * .8f, 0, .05f, .003f, s, 0).Box(0, s * .4f, -s / 2 - .001f, .05f, s * .8f, .002f, 0); b.body.Paint(Color.white, .3f).Box(s * .35f, s * .5f, -s / 2 - .002f, .08f, .06f, .002f, 0); return b;
        }
    }
}
