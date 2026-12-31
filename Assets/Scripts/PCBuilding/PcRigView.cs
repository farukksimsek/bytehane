using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RigRepair
{
    /// <summary>PcState'in 3B karşılığı. Durumu değiştirmez, yalnızca gösterir ve animasyonları oynatır.</summary>
    public class PcRigView : MonoBehaviour
    {
        public PcState State { get; private set; }
        GameDatabase db; ArtLibrary art; Transform caseRoot, dyn; GameObject panel; readonly Dictionary<Slot, GameObject> parts = new(); readonly List<GameObject> trayGos = new(); readonly List<GameObject> dynamicGos = new(); MaterialPropertyBlock mpb; bool powered; float power;
        public readonly List<DustZone> dust = new(); GameObject pasteOld, pasteNew;
        static readonly Vector3 PanelOpen = new(4.3f, 2.2f, 3.3f); static readonly Quaternion PanelLean = Quaternion.Euler(9, 0, 0);
        /// <summary>Tezgâhtaki parçaların yeri: önce kasanın sağında iki sütun, sonra kasanın önü. Panellerin arkasına hiçbiri düşmez.</summary>
        public static Vector3 TrayPos(int i) => i < 6 ? new(3.3f + (i % 2) * 1.7f, .05f, 1.2f - (i / 2) * 1.75f) : i < 9 ? new(1.75f - (i - 6) * 1.65f, .05f, -2.9f) : new(3.3f - (i - 9) * 1.7f, .05f, -4.4f);

        public void Build(PcState s, GameDatabase database, ArtLibrary a)
        {
            State = s; db = database; art = a; mpb = new MaterialPropertyBlock(); foreach (Transform t in transform) Destroy(t.gameObject); parts.Clear(); dust.Clear(); trayGos.Clear(); dynamicGos.Clear();
            var cs = db.Part(s.caseId); caseRoot = PartModels.CaseShell(cs).Create(art, transform, Layers.Bench).transform; caseRoot.localPosition = Vector3.up * .1f; dyn = new GameObject("dinamik").transform; dyn.SetParent(caseRoot, false);
            panel = PartModels.CasePanel(cs).Create(art, caseRoot, Layers.Bench); Collide(panel, RigKind.Panel, 0, 0); panel.transform.localPosition = s.panelOn ? PanelClosed : PanelOpen; panel.transform.localRotation = s.panelOn ? Quaternion.identity : PanelLean;
            foreach (var st in s.slots) if (st.Filled) SpawnPart(st.slot); MakeDust(); Refresh();
        }
        static Vector3 PanelClosed => new(0, PartModels.CaseSize.y / 2, -PartModels.CaseSize.z / 2 - .04f);
        PcPartDef Board => db.Part(State[Slot.Motherboard].part);
        public Vector3 SlotPos(Slot s, PcPartDef part = null) => RigLayout.Position(s, Board, part && part.category == Category.Hdd);
        public Vector3 SlotWorld(Slot s, PcPartDef part = null) => caseRoot.TransformPoint(SlotPos(s, part) + Center(s, part));
        static Vector3 Center(Slot s, PcPartDef p) => s switch { Slot.Gpu => new((p ? p.sizeMm : 240) / 200f, -.2f, -.7f), Slot.Motherboard => new(1.2f, -1.3f, -.1f), Slot.Cooler => new(0, 0, -.8f), _ => PcState.IsRam(s) ? new(0, 0, -.3f) : Vector3.zero };

        void SpawnPart(Slot s)
        {
            var p = db.Part(State[s].part); if (!p) return; var g = PartModels.Build(p).Create(art, caseRoot, Layers.Bench); g.transform.localPosition = SlotPos(s, p); g.transform.localRotation = RigLayout.Rotation(s); if (State[s].loose) { g.transform.localPosition += new Vector3(.03f, -.05f, -.16f); g.transform.localRotation = Quaternion.Euler(0, 0, -3.5f); } Collide(g, s == Slot.Cpu ? RigKind.Cpu : RigKind.Part, s, 0); parts[s] = g;
        }

        RigTarget Collide(GameObject g, RigKind k, Slot s, int i, float pad = 0)
        {
            var b = ModelUtil.LocalBounds(g); var c = g.AddComponent<BoxCollider>(); c.center = b.center; c.size = b.size + Vector3.one * pad; var t = g.AddComponent<RigTarget>(); t.kind = k; t.slot = s; t.index = i; return t;
        }

        // ---------------- Durumdan görünüm ----------------
        /// <summary>Vida, kablo, tepsi ve macunu günceller. Takılı parçalar da eşitlenir.</summary>
        public void Refresh()
        {
            foreach (var st in State.slots) { bool has = parts.TryGetValue(st.slot, out var g) && g; if (st.Filled && !has) SpawnPart(st.slot); else if (!st.Filled && has) { Destroy(g); parts.Remove(st.slot); } }
            foreach (var g in dynamicGos) if (g) Destroy(g); dynamicGos.Clear(); foreach (var g in trayGos) if (g) Destroy(g); trayGos.Clear();
            if (State.panelOn) for (int i = 0; i < PcState.PanelScrewCount; i++) Screw(new Vector3(-PartModels.CaseSize.x / 2 + .16f, i == 0 ? 4.1f : .42f, -PartModels.CaseSize.z / 2 - .1f), RigKind.PanelScrew, 0, i, (State.panelScrews & 1 << i) != 0);
            foreach (var st in State.slots) if (st.Filled) { var p = db.Part(st.part); var pts = RigLayout.Screws(st.slot, Board, p); for (int i = 0; i < pts.Length; i++) Screw(pts[i], RigKind.Screw, st.slot, i, (st.screws & 1 << i) != 0); if (State.NeedsCable(st.slot, db)) Cable(st.slot, p, st.cable); }
            // Büyük parçalar arkaya dizilir ki küçükler görünsün.
            var place = new int[State.tray.Count]; int next = 0; foreach (int i in System.Linq.Enumerable.OrderBy(System.Linq.Enumerable.Range(0, place.Length), i => Bulk(db.Part(State.tray[i].part)))) place[i] = next++;
            for (int i = 0; i < State.tray.Count; i++) SpawnTray(i, place[i]); Paste(); foreach (var d in dust) d.Sync(parts); ApplyPower();
        }

        void Screw(Vector3 pos, RigKind k, Slot s, int i, bool on)
        {
            var b = new ModelBuilder("vida"); if (on) { b.body.Paint(ModelUtil.Hex("D5DAE1"), .8f, .85f).Cyl(Vector3.zero, new Vector3(0, 0, -.05f), .075f, -1, 16); b.body.Paint(ModelUtil.Hex("2A2D34"), .4f).Box(0, 0, -.052f, .09f, .018f, .006f, 0).Box(0, 0, -.052f, .018f, .09f, .006f, 0); }
            else { b.body.Paint(ModelUtil.Hex("FFC94D"), .4f, 0, 1.1f).Torus(Vector3.zero, Vector3.forward, .075f, .014f, 20, 6); b.body.Paint(ModelUtil.Hex("0D0F12"), .3f).Cyl(new Vector3(0, 0, .01f), new Vector3(0, 0, -.004f), .055f, -1, 14, 0); }
            var g = b.Create(art, dyn, Layers.Bench); g.transform.localPosition = pos; var c = g.AddComponent<SphereCollider>(); c.radius = .15f; c.center = Vector3.back * .08f; var t = g.AddComponent<RigTarget>(); t.kind = k; t.slot = s; t.index = i; dynamicGos.Add(g);
        }

        void Cable(Slot s, PcPartDef p, bool on)
        {
            bool fromPsu = s is Slot.Motherboard or Slot.Gpu; if (fromPsu && !State.Has(Slot.Psu)) return; if (!fromPsu && !State.Has(Slot.Motherboard)) return; var plug = RigLayout.Plug(s, Board, p); var end = on ? plug : plug + (fromPsu ? new Vector3(.45f, -.55f, -.45f) : new Vector3(.16f, -.3f, -.4f)); var b = new ModelBuilder("kablo"); float r = fromPsu ? .045f : .02f; Color c = fromPsu ? ModelUtil.Hex("1C1F26") : ModelUtil.Hex("3A3F4A");
            var a0 = fromPsu ? new Vector3(-.6f, .7f, .35f) : s == Slot.FanRear ? new Vector3(-1.75f, 2.95f, .35f) : s == Slot.FanFront ? new Vector3(1.75f, 2.2f, .2f) : plug + new Vector3(.25f, -.35f, -.35f); float tidy = State.cableTidy; var mid1 = fromPsu ? Vector3.Lerp(new Vector3(.35f, 1.1f, -.55f), new Vector3(.8f, 1.25f, .72f), tidy) : Vector3.Lerp(a0, end, .4f) + new Vector3(.05f, -.12f, -.2f * (1 - tidy)); var mid2 = fromPsu ? Vector3.Lerp(Vector3.Lerp(mid1, end, .6f) + new Vector3(.3f, 0, -.45f), new Vector3(.8f, Mathf.Lerp(1.4f, end.y, .7f), .5f), tidy) : Vector3.Lerp(a0, end, .75f) + new Vector3(0, -.05f, -.12f);
            int strands = fromPsu ? 4 : 1; for (int i = 0; i < strands; i++) { var o = new Vector3(0, (i - (strands - 1) / 2f) * .075f, 0); b.body.Paint(i % 2 == 0 || !fromPsu ? c : c.Mul(1.7f), .35f).Tube(new[] { a0 + o * .6f, mid1 + o, mid2 + o, end + o + Vector3.back * .12f, end + o * .8f }, r, 7, 6); }
            var g = b.Create(art, dyn, Layers.Bench); dynamicGos.Add(g); var pb = new ModelBuilder("fis"); pb.body.Paint(on ? ModelUtil.Hex("2BB3A3") : ModelUtil.Hex("F28C4B"), .5f, 0, on ? .15f : .8f).Box(Vector3.zero, fromPsu ? new Vector3(.17f, .4f, .2f) : new Vector3(.13f, .13f, .14f), .02f); var pg = pb.Create(art, dyn, Layers.Bench); pg.transform.localPosition = end; Collide(pg, RigKind.Cable, s, 0, .1f); dynamicGos.Add(pg);
        }

        static int Bulk(PcPartDef p) => p == null ? 9 : p.category switch { Category.Psu => 0, Category.Cooler => 1, Category.Gpu => 2, Category.Motherboard => 3, Category.Hdd => 4, Category.Fan => 5, Category.Ram => 6, Category.Ssd => 7, _ => 8 };
        void SpawnTray(int i, int place)
        {
            var p = db.Part(State.tray[i].part); if (!p) { trayGos.Add(null); return; } var wrap = new GameObject("tepsi_" + p.id) { layer = Layers.Bench }; wrap.transform.SetParent(transform, false); var g = PartModels.Build(p).Create(art, wrap.transform, Layers.Bench); g.transform.localRotation = Quaternion.Euler(-90, 0, 0) * TrayTurn(p.category); var b = ModelUtil.LocalBounds(wrap); g.transform.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z); float big = Mathf.Max(b.size.x, b.size.z); wrap.transform.localScale = Vector3.one * Mathf.Min(1.5f, 1.45f / Mathf.Max(.3f, big)); wrap.transform.localPosition = TrayPos(place); Collide(wrap, RigKind.Tray, State.tray[i].slot, i, .1f); trayGos.Add(wrap);
        }
        static Quaternion TrayTurn(Category c) => c switch { Category.Ram => Quaternion.Euler(0, 90, 0), Category.Gpu => Quaternion.Euler(90, 0, 0), Category.Psu => Quaternion.Euler(90, 0, 0), Category.Hdd => Quaternion.Euler(90, 0, 0), _ => Quaternion.identity };

        void Paste()
        {
            if (pasteOld) Destroy(pasteOld); if (pasteNew) Destroy(pasteNew); if (!State.Has(Slot.Cpu) || State.Has(Slot.Cooler)) return; var pos = SlotPos(Slot.Cpu) + Vector3.back * .085f;
            if (State.oldPaste > .02f) { var b = new ModelBuilder("eski_macun"); var c = Color.Lerp(ModelUtil.Hex("C9CDD3"), ModelUtil.Hex("7D7A70"), State.oldPaste); for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = .035f * Mathf.Sqrt(i) * 1.3f; if (i / 9f > State.oldPaste + .1f) break; b.body.Paint(c, .1f).Ball(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0), new Vector3(.055f, .05f, .008f), 10); } pasteOld = b.Create(art, dyn, Layers.Bench); pasteOld.transform.localPosition = pos; }
            if (State.paste > .01f) { var b = new ModelBuilder("macun"); float r = .035f + .15f * Mathf.Sqrt(Mathf.Min(1.2f, State.paste)); b.body.Paint(ModelUtil.Hex("E4E7EB"), .75f, .2f).Ball(Vector3.zero, new Vector3(r, r, .022f), 18); pasteNew = b.Create(art, dyn, Layers.Bench); pasteNew.transform.localPosition = pos; }
        }
        public void RefreshPaste() => Paste();

        // ---------------- Toz ----------------
        void MakeDust()
        {
            dust.Add(new DustZone(Loc.Key("Anakart ve kasa içi"), () => State.dustBoard, v => State.dustBoard = v, null).Quad(caseRoot, new Vector3(-.8f, 2.72f, .76f), Quaternion.identity, new Vector2(2.4f, 3f), art).Quad(caseRoot, new Vector3(-.3f, 1.1f, -.05f), Quaternion.Euler(90, 0, 0), new Vector2(3.2f, 1.7f), art));
            if (State.Has(Slot.Cooler)) { var p = State.Part(Slot.Cooler, db); float h = p.sizeMm / 100f; dust.Add(new DustZone(Loc.Key("Soğutucu"), () => State.dustCooler, v => State.dustCooler = v, Slot.Cooler).Quad(caseRoot, SlotPos(Slot.Cooler) + Vector3.back * (h + .05f), Quaternion.identity, new Vector2(1.1f, 1.25f), art).Quad(caseRoot, SlotPos(Slot.Cooler) + new Vector3(0, .63f, -h * .6f), Quaternion.Euler(90, 0, 0), new Vector2(.9f, h * .9f), art)); }
            var fan = State.Has(Slot.FanRear) ? Slot.FanRear : Slot.FanFront; if (State.Has(fan)) dust.Add(new DustZone(Loc.Key("Kasa fanı"), () => State.dustFan, v => State.dustFan = v, fan).Quad(caseRoot, SlotPos(fan) + new Vector3(fan == Slot.FanRear ? .15f : -.15f, 0, 0), Quaternion.Euler(0, fan == Slot.FanRear ? -90 : 90, 0), new Vector2(1.15f, 1.15f), art).Quad(caseRoot, SlotPos(fan) + new Vector3(0, 0, -.62f), Quaternion.identity, new Vector2(.3f, 1.2f), art));
            if (State.Has(Slot.Gpu)) { var p = State.Part(Slot.Gpu, db); float l = p.sizeMm / 100f; dust.Add(new DustZone(Loc.Key("Ekran kartı"), () => State.dustGpu, v => State.dustGpu = v, Slot.Gpu).Quad(caseRoot, SlotPos(Slot.Gpu) + new Vector3(l / 2, .09f, -.72f), Quaternion.Euler(90, 0, 0), new Vector2(l * .97f, 1.18f), art).Quad(caseRoot, SlotPos(Slot.Gpu) + new Vector3(l / 2, -.22f, -1.37f), Quaternion.identity, new Vector2(l * .97f, .42f), art)); }
        }

        // ---------------- Animasyon ----------------
        public IEnumerator PanelAnim(bool open)
        {
            Vector3 a = panel.transform.localPosition, b = open ? PanelOpen : PanelClosed; Quaternion ra = panel.transform.localRotation, rb = open ? PanelLean : Quaternion.identity; var via = new Vector3(2.2f, 5.6f, -2.6f);
            for (float t = 0; t < 1; t += Time.deltaTime * 1.7f) { float e = Mathf.SmoothStep(0, 1, t); panel.transform.localPosition = Vector3.Lerp(Vector3.Lerp(a, via, e), Vector3.Lerp(via, b, e), e); panel.transform.localRotation = Quaternion.Slerp(ra, rb, Mathf.Clamp01(e * 1.6f - .6f * (open ? 1 : 0))); yield return null; } panel.transform.localPosition = b; panel.transform.localRotation = rb;
        }
        public IEnumerator ScrewAnim(RigTarget t, bool remove)
        {
            if (!t) yield break; var tr = t.transform; var p = tr.localPosition; for (float k = 0; k < 1; k += Time.deltaTime * 3.4f) { if (!tr) yield break; float e = remove ? k : 1 - k; tr.localPosition = p + Vector3.back * (e * .22f); tr.localRotation = Quaternion.Euler(0, 0, (remove ? 1 : -1) * k * 720); yield return null; }
        }
        public IEnumerator SeatAnim(Slot s)
        {
            if (!parts.TryGetValue(s, out var g) || !g) yield break; var p = g.transform.localPosition; for (float k = 0; k < 1; k += Time.deltaTime * 4.5f) { if (!g) yield break; g.transform.localPosition = p + Vector3.back * ((1 - Mathf.SmoothStep(0, 1, k)) * .7f); yield return null; } if (g) g.transform.localPosition = p;
        }
        public GameObject PartObject(Slot s) => parts.TryGetValue(s, out var g) ? g : null;
        public GameObject TrayObject(int i) => i >= 0 && i < trayGos.Count ? trayGos[i] : null;

        public void SetPower(bool on) { powered = on; if (on && fans.Count == 0) CollectFans(); }
        readonly List<Transform> fans = new(); void CollectFans() { fans.Clear(); foreach (var t in GetComponentsInChildren<Transform>()) if (t.name == "pervane") fans.Add(t); }
        public bool Dead(Transform t) { for (var x = t; x; x = x.parent) foreach (var k in parts) if (k.Value && k.Value.transform == x) return State[k.Key].faulty && PcState.IsFan(k.Key); return false; }
        void Update()
        {
            float w = powered ? 1 : 0; if (Mathf.Abs(power - w) > .001f) { power = Mathf.MoveTowards(power, w, Time.deltaTime * .9f); ApplyPower(); } if (power > .01f) foreach (var f in fans) if (f && !Dead(f)) f.Rotate(0, 0, power * 900 * Time.deltaTime, Space.Self); if (!powered && power < .01f && fans.Count > 0) fans.Clear();
        }
        void ApplyPower() { mpb.Clear(); mpb.SetFloat("_EmissionBoost", Mathf.Lerp(.05f, 1.15f, power)); foreach (var r in caseRoot.GetComponentsInChildren<MeshRenderer>()) if (r.sharedMaterial == art.main) { var rt = r.GetComponentInParent<RigTarget>(); if (!rt || rt.kind is RigKind.Panel or RigKind.Part or RigKind.Cpu) r.SetPropertyBlock(mpb); } foreach (var kv in parts) if (kv.Value) foreach (var r in kv.Value.GetComponentsInChildren<MeshRenderer>()) r.SetPropertyBlock(mpb); }

        public void Highlight(RigTarget t, bool on)
        {
            if (!t) return; var m = new MaterialPropertyBlock(); if (on) { m.SetColor("_BaseColor", new Color(1.45f, 1.35f, 1.1f)); m.SetFloat("_EmissionBoost", 1.2f); } else m.SetFloat("_EmissionBoost", t.kind is RigKind.Cable or RigKind.Screw or RigKind.PanelScrew or RigKind.Tray ? 1 : Mathf.Lerp(.05f, 1.15f, power)); foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) if (r.sharedMaterial == art.main) r.SetPropertyBlock(m);
        }
    }

    /// <summary>Fareyle silinebilen toz tabakası. Kalan toz oranı PcState'e yazılır.</summary>
    public class DustZone
    {
        const int N = 64; public readonly string name; readonly System.Func<float> get; readonly System.Action<float> set; readonly Slot? owner; readonly Texture2D tex; readonly Color32[] px = new Color32[N * N]; readonly float[] a = new float[N * N]; readonly float full; float sum; readonly float scale; public readonly List<GameObject> quads = new(); Material mat;
        public DustZone(string n, System.Func<float> g, System.Action<float> s, Slot? own)
        {
            name = n; get = g; set = s; owner = own; float v0 = g(); scale = v0; tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "toz" }; float ox = n.Length * 3.1f;
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float e = Mathf.Clamp01(Mathf.Min(Mathf.Min(x, N - 1 - x), Mathf.Min(y, N - 1 - y)) / 7f), p = Mathf.PerlinNoise(x * .13f + ox, y * .13f) * .5f + Mathf.PerlinNoise(x * .4f + ox, y * .4f) * .5f; a[y * N + x] = e * Mathf.Clamp01(.35f + p * .95f); full += a[y * N + x]; } sum = full; Upload();
        }
        public DustZone Quad(Transform parent, Vector3 pos, Quaternion rot, Vector2 size, ArtLibrary art)
        {
            if (!mat) mat = new Material(art.dust) { mainTexture = tex }; var k = new MeshKit(); k.Paint(Color.white).Face(Vector3.zero, Vector3.right * size.x, Vector3.up * size.y); var g = new GameObject("toz") { layer = Layers.Thumb }; g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localRotation = rot; var m = k.Build("toz"); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; g.AddComponent<MeshCollider>().sharedMesh = m; quads.Add(g); return this;
        }
        void Upload() { for (int i = 0; i < px.Length; i++) px[i] = new Color32(152, 140, 122, (byte)(Mathf.Clamp01(a[i] * scale) * 235)); tex.SetPixels32(px); tex.Apply(false); }
        public float Amount => get();
        /// <summary>Sökülen parçanın tozu da onunla birlikte gider.</summary>
        public void Sync(Dictionary<Slot, GameObject> parts) { bool on = owner == null || parts.ContainsKey(owner.Value); foreach (var q in quads) if (q) q.SetActive(on && get() > .01f); }
        public bool Erase(Vector2 uv, float radius, float strength)
        {
            float cx = uv.x * N, cy = uv.y * N, r = radius * N, before = sum; int x0 = Mathf.Max(0, (int)(cx - r)), x1 = Mathf.Min(N - 1, (int)(cx + r)), y0 = Mathf.Max(0, (int)(cy - r)), y1 = Mathf.Min(N - 1, (int)(cy + r));
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { float d = new Vector2(x - cx, y - cy).magnitude / r; if (d > 1) continue; int i = y * N + x; float v = Mathf.Max(0, a[i] - strength * (1 - d * d)); sum -= a[i] - v; a[i] = v; } if (before - sum < .001f) return false;
            float left = sum / full; if (left < .06f) { left = 0; System.Array.Clear(a, 0, a.Length); sum = 0; } Upload(); set(scale * left); return true;
        }
    }
}
