using UnityEngine;
using static RigRepair.ModelUtil;

namespace RigRepair
{
    public struct CharacterLook
    {
        public Color skin, hair, shirt, pants, shoes, apron; public int hairStyle; public bool hasApron, glasses, backpack, cap; public float scale;

        static readonly Color[] Skins = { Hex("F3C9A5"), Hex("E8B48C"), Hex("C98E63"), Hex("9B6A45"), Hex("F7D7BC") };
        static readonly Color[] Hairs = { Hex("2A1F1B"), Hex("5B3A25"), Hex("A8682F"), Hex("D9B063"), Hex("3B3B45"), Hex("8C3B3B") };
        static readonly Color[] Pants = { Hex("33405C"), Hex("4A4A52"), Hex("6B5844"), Hex("2B2E36"), Hex("556B5D") };

        public static CharacterLook FromSeed(int seed, Color[] outfits = null)
        {
            var r = new System.Random(seed * 7919 + 13); Color P(Color[] a) => a[r.Next(a.Length)];
            return new CharacterLook
            {
                skin = P(Skins), hair = P(Hairs), pants = P(Pants), shoes = Hex(r.Next(2) == 0 ? "ECECEC" : "2A2C33"),
                shirt = outfits != null && outfits.Length > 0 ? P(outfits) : Color.HSVToRGB((float)r.NextDouble(), .5f, .8f),
                hairStyle = r.Next(5), glasses = r.Next(4) == 0, backpack = r.Next(4) == 0, cap = r.Next(6) == 0, scale = .94f + (float)r.NextDouble() * .12f
            };
        }
        public static CharacterLook Player => new() { skin = Hex("E8B48C"), hair = Hex("3A2A22"), shirt = Hex("F2F0EA"), pants = Hex("33405C"), shoes = Hex("F28C4B"), apron = Hex("2BB3A3"), hasApron = true, hairStyle = 1, scale = 1 };
        public static CharacterLook Staff(int seed, EmployeeRole role)
        {
            var l = FromSeed(seed); l.hasApron = true; l.backpack = l.cap = false; l.shirt = Hex("F2F0EA");
            l.apron = role switch { EmployeeRole.Cashier => Hex("E2685C"), EmployeeRole.Sales => Hex("F2C14E"), EmployeeRole.Technician => Hex("4C78C0"), EmployeeRole.Stocker => Hex("8A6BC9"), _ => Hex("2B2E36") }; return l;
        }
    }

    /// <summary>Eklemli karakter modeli ve kodla üretilen animasyonları.</summary>
    public class CharacterRig : MonoBehaviour
    {
        public enum Pose { Normal, Interact, Work, Carry, Browse, Wave }
        public Pose pose;
        [HideInInspector] public float speed;

        Transform hips, torso, head, armL, armR, foreL, foreR, legL, legR, shinL, shinR; Transform carry;
        float phase, poseTimer; Vector3 torsoBase; Pose timed;

        public static CharacterRig Create(CharacterLook l, ArtLibrary art, Transform parent)
        {
            var root = new GameObject("model"); root.transform.SetParent(parent, false); root.transform.localScale = Vector3.one * l.scale;
            var rig = root.AddComponent<CharacterRig>();
            Transform Part(string n, Transform p, Vector3 pos, System.Action<MeshKit> draw) { var b = new ModelBuilder(n); draw(b.body); var g = b.Create(art, p, Layers.Character); g.transform.localPosition = pos; return g.transform; }
            rig.hips = Part("kalca", root.transform, new Vector3(0, .66f, 0), k => k.Paint(l.pants, .15f).Box(Vector3.zero, new Vector3(.27f, .17f, .19f), .07f, 2));
            rig.torso = Part("govde", rig.hips, new Vector3(0, .07f, 0), k =>
            {
                k.Paint(l.shirt, .15f).Box(new Vector3(0, .2f, 0), new Vector3(.33f, .44f, .21f), .09f, 3); k.Paint(l.skin, .3f).Capsule(new Vector3(0, .38f, 0), new Vector3(0, .47f, 0), .055f);
                if (l.hasApron) { k.Paint(l.apron, .2f).Box(new Vector3(0, .13f, -.1f), new Vector3(.27f, .42f, .035f), .015f).Box(-.09f, .39f, -.085f, .03f, .1f, .03f, .008f).Box(.09f, .39f, -.085f, .03f, .1f, .03f, .008f); k.Paint(l.apron.Mul(.8f), .2f).Box(0, .06f, -.122f, .15f, .1f, .012f, .005f); k.Paint(Hex("F2C14E"), .5f).Box(.07f, .28f, -.121f, .06f, .025f, .008f, .003f); }
                else k.Paint(l.shirt.Mul(.75f), .2f).Box(0, .2f, -.105f, .014f, .36f, .008f, .003f).Box(0, .385f, -.03f, .16f, .04f, .16f, .018f);
                if (l.backpack) { k.Paint(Hex("E2685C"), .2f).Box(new Vector3(0, .22f, .16f), new Vector3(.26f, .34f, .14f), .05f, 2); k.Paint(Hex("B84C42"), .2f).Box(0, .15f, .235f, .19f, .14f, .03f, .012f); }
            });
            rig.torsoBase = rig.torso.localPosition;
            rig.head = Part("kafa", rig.torso, new Vector3(0, .5f, 0), k =>
            {
                k.Paint(l.skin, .3f).Ball(new Vector3(0, .12f, 0), new Vector3(.155f, .165f, .15f), 22).Ball(new Vector3(-.155f, .11f, .01f), new Vector3(.022f, .035f, .025f), 10).Ball(new Vector3(.155f, .11f, .01f), new Vector3(.022f, .035f, .025f), 10).Ball(new Vector3(0, .1f, -.152f), new Vector3(.018f, .016f, .018f), 10);
                foreach (var s in new[] { -1, 1 }) { k.Paint(Hex("25222A"), .85f).Ball(new Vector3(s * .058f, .135f, -.138f), new Vector3(.017f, .024f, .012f), 12); k.Paint(Color.white, .9f, 0, .6f).Ball(new Vector3(s * .058f + .006f, .144f, -.149f), .0045f, 6); k.Paint(l.hair, .2f).Push(new Vector3(s * .06f, .178f, -.137f), 0, 0, -s * 6).Box(0, 0, 0, .045f, .009f, .012f, .004f).Pop(); k.Paint(Color.Lerp(l.skin, Hex("F27B6B"), .35f), .2f).Ball(new Vector3(s * .095f, .085f, -.118f), new Vector3(.022f, .013f, .01f), 10); }
                k.Paint(l.skin.Mul(.62f), .3f).Push(new Vector3(0, .058f, -.142f), 0, 0, 0).Box(0, 0, 0, .04f, .008f, .008f, .003f).Pop();
                Hair(k, l); if (l.glasses) { k.Paint(Hex("2A2C33"), .6f).Torus(new Vector3(-.058f, .135f, -.153f), Vector3.forward, .034f, .004f, 20, 6).Torus(new Vector3(.058f, .135f, -.153f), Vector3.forward, .034f, .004f, 20, 6).Box(0, .138f, -.156f, .04f, .006f, .006f, .002f); }
            });
            Transform Arm(int s) => Part(s < 0 ? "kolSol" : "kolSag", rig.torso, new Vector3(s * .185f, .355f, 0), k => k.Paint(l.shirt, .15f).Capsule(Vector3.zero, new Vector3(0, -.19f, 0), .056f, .048f));
            Transform Fore(Transform p) => Part("onkol", p, new Vector3(0, -.2f, 0), k => { k.Paint(l.skin, .3f).Capsule(Vector3.zero, new Vector3(0, -.17f, 0), .04f, .034f).Ball(new Vector3(0, -.205f, 0), new Vector3(.04f, .046f, .034f), 12); });
            Transform Leg(int s) => Part("ust_bacak", rig.hips, new Vector3(s * .078f, -.05f, 0), k => k.Paint(l.pants, .15f).Capsule(Vector3.zero, new Vector3(0, -.26f, 0), .072f, .06f));
            Transform Shin(Transform p) => Part("alt_bacak", p, new Vector3(0, -.28f, 0), k => { k.Paint(l.pants, .15f).Capsule(Vector3.zero, new Vector3(0, -.2f, 0), .058f, .052f); k.Paint(l.shoes, .4f).Box(new Vector3(0, -.285f, -.03f), new Vector3(.1f, .085f, .2f), .04f, 2); k.Paint(l.shoes.Mul(.6f), .3f).Box(0, -.318f, -.03f, .104f, .02f, .204f, .008f); });
            rig.armL = Arm(-1); rig.armR = Arm(1); rig.foreL = Fore(rig.armL); rig.foreR = Fore(rig.armR); rig.legL = Leg(-1); rig.legR = Leg(1); rig.shinL = Shin(rig.legL); rig.shinR = Shin(rig.legR);
            rig.phase = Random.value * 6; return rig;
        }

        static void Hair(MeshKit k, CharacterLook l)
        {
            k.Paint(l.hair, .3f);
            if (l.cap) { k.Paint(l.shirt.Mul(.7f), .2f).Ball(new Vector3(0, .15f, 0), new Vector3(.166f, .155f, .165f), 20, 5, 90).Box(new Vector3(0, .168f, -.18f), new Vector3(.2f, .018f, .14f), .008f); k.Paint(l.hair, .3f).Ball(new Vector3(0, .13f, .03f), new Vector3(.162f, .13f, .145f), 18, -50, 30); return; }
            k.Ball(new Vector3(0, .15f, .012f), new Vector3(.168f, .155f, .165f), 20, 12, 90).Ball(new Vector3(0, .13f, .035f), new Vector3(.163f, .14f, .145f), 18);
            switch (l.hairStyle)
            {
                case 0: for (int i = 0; i < 5; i++) k.Ball(new Vector3(-.09f + i * .045f, .235f, -.1f), new Vector3(.036f, .03f, .045f), 10); break;
                case 1: k.Push(new Vector3(.02f, .262f, -.075f), 24, 0, -8).Box(Vector3.zero, new Vector3(.25f, .07f, .16f), .033f, 2).Pop(); break;
                case 2: k.Box(new Vector3(0, .05f, .07f), new Vector3(.33f, .3f, .17f), .08f, 2).Ball(new Vector3(-.09f, .24f, -.09f), new Vector3(.08f, .04f, .06f), 12).Ball(new Vector3(.07f, .245f, -.09f), new Vector3(.09f, .04f, .06f), 12); break;
                case 3: k.Ball(new Vector3(0, .3f, .06f), .075f, 14).Ball(new Vector3(0, .24f, -.1f), new Vector3(.13f, .035f, .05f), 12); break;
                default: k.Capsule(new Vector3(0, .2f, .15f), new Vector3(0, -.03f, .21f), .06f, .025f).Ball(new Vector3(0, .24f, -.1f), new Vector3(.13f, .035f, .05f), 12); break;
            }
        }

        /// <summary>Kısa süreli hareket (ör. ürün alma) oynatır.</summary>
        public void Play(Pose p, float seconds) { timed = p; poseTimer = seconds; }

        /// <summary>Elde taşınan nesneyi değiştirir; null ise bırakır.</summary>
        public void SetCarry(GameObject go)
        {
            if (carry) Destroy(carry.gameObject); carry = null; if (!go) return;
            carry = go.transform; carry.SetParent(torso, false); carry.localPosition = new Vector3(0, .08f, -.32f); carry.localRotation = Quaternion.identity;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime; if (poseTimer > 0) poseTimer -= dt; var p = poseTimer > 0 ? timed : carry ? Pose.Carry : pose;
            float walk = Mathf.Clamp01(speed / 2.2f); phase += dt * (walk > .02f ? 3.2f + speed * 2.3f : 1.7f);
            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            float lr = -s * 34 * walk; Set(legL, lr); Set(legR, -lr); Set(shinL, -Mathf.Max(0, -c) * 48 * walk); Set(shinR, -Mathf.Max(0, c) * 48 * walk);
            float bob = walk > .02f ? Mathf.Abs(c) * .022f * walk : Mathf.Sin(phase) * .004f;
            hips.localPosition = new Vector3(0, .66f + bob, 0); float lean = walk * 5;
            float aL = -s * 30 * walk, aR = -aL, fL = -8 - 18 * walk, fR = fL, sL = -6, sR = 6, twist = s * 4 * walk, nod = 0, turn = Mathf.Sin(phase * .23f) * (walk > .1f ? 0 : 9);
            float t = Time.time;
            switch (p)
            {
                case Pose.Interact: aR = -68 + Mathf.Sin(t * 9) * 6; fR = -35; nod = 8; break;
                case Pose.Work: aL = -48 + Mathf.Sin(t * 7) * 8; aR = -48 + Mathf.Sin(t * 7 + 2) * 10; fL = -52; fR = -52 + Mathf.Sin(t * 11) * 9; lean += 9; nod = 16; turn = 0; break;
                case Pose.Carry: aL = aR = -38; fL = fR = -48; sL = 4; sR = -4; break;
                case Pose.Browse: aR = -62; fR = -78 + Mathf.Sin(t * 1.7f) * 6; sR = -10; nod = 9; turn = Mathf.Sin(t * .9f) * 14; break;
                case Pose.Wave: aR = -160; fR = -20; sR = 14 + Mathf.Sin(t * 10) * 16; break;
            }
            float k = 1 - Mathf.Exp(-14 * dt);
            Ease(torso, Quaternion.Euler(-lean, twist, 0), k); Ease(head, Quaternion.Euler(lean - nod, turn - twist, 0), k);
            Ease(armL, Quaternion.Euler(-aL, 0, sL), k); Ease(armR, Quaternion.Euler(-aR, 0, sR), k); Ease(foreL, Quaternion.Euler(-fL, 0, 0), k); Ease(foreR, Quaternion.Euler(-fR, 0, 0), k);
        }
        static void Set(Transform t, float x) => t.localRotation = Quaternion.Euler(x, 0, 0);
        static void Ease(Transform t, Quaternion q, float k) => t.localRotation = Quaternion.Slerp(t.localRotation, q, k);
    }
}
