using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace RigRepair
{
    /// <summary>
    /// Mağaza binası: açılmış alanlardan zemin/duvar üretir, mobilyaları yerleştirir,
    /// yürüyüş alanını (NavMesh) her düzen değişiminde yeniden kurar.
    /// </summary>
    public class StoreManager : GameSystem
    {
        public const float Cell = .5f;
        public const float DoorMin = 4, DoorMax = 6;
        public readonly List<FurnitureInstance> Items = new();
        public Bounds WorldBounds { get; private set; }
        public Vector3 DoorPoint => new(5, 0, .6f);
        public Vector3 StreetPoint => new(5, 0, -1.6f);
        public IEnumerable<ExpansionDef> OwnedAreas => Game.Db.expansions.Where(e => Game.State.expansions.Contains(e.id));

        Transform shell, furnitureRoot, outside; NavMeshData navData; NavMeshDataInstance navInstance; Transform doorL, doorR; float doorOpen;

        public override void Init()
        {
            furnitureRoot = new GameObject("Mobilyalar").transform; furnitureRoot.SetParent(transform);
            foreach (var f in Game.State.furniture.ToList())
            {
                var def = Game.Db.Furniture(f.def); if (def == null) { Game.State.furniture.Remove(f); continue; }
                Spawn(f, def);
            }
            BuildOutside(); RebuildShell();
        }

        void OnDestroy() { if (navInstance.valid) navInstance.Remove(); }

        // ---------------- Alan sorguları ----------------
        public ExpansionDef AreaAt(int mx, int mz) => OwnedAreas.FirstOrDefault(a => a.area.Contains(new Vector2Int(mx, mz)));
        public ExpansionDef AreaAtCell(int cx, int cz) => AreaAt(Mathf.FloorToInt(cx * Cell), Mathf.FloorToInt(cz * Cell));
        public float FloorY(Vector3 p) => AreaAt(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.z))?.elevation ?? 0;

        /// <summary>Asma katın merdiveni: alanın ön kenarında 2 m genişlik, 2 m derinlik.</summary>
        public static RectInt StairRect(ExpansionDef a) => new(a.area.x + a.area.width / 2 - 1, a.area.y, 2, 2);

        // ---------------- Bina ----------------
        public void RebuildShell()
        {
            if (shell) { shell.gameObject.SetActive(false); Destroy(shell.gameObject); }
            shell = new GameObject("Bina").transform; shell.SetParent(transform); var art = Game.Art; var areas = OwnedAreas.OrderBy(a => a.order).ToList();
            var wall = new MeshKit(); var trim = new MeshKit(); var glass = new MeshKit(); Color wc = ArtLibrary.WallColors[Mathf.Clamp(Game.State.wallStyle, 0, 5)];
            Bounds wb = new(new Vector3(5, 0, 4), Vector3.zero);
            foreach (var a in areas)
            {
                var r = a.area; wb.Encapsulate(new Vector3(r.xMin, 0, r.yMin)); wb.Encapsulate(new Vector3(r.xMax, 0, r.yMax));
                var c = new Vector3(r.center.x, a.elevation, r.center.y); var fk = new MeshKit(); fk.Paint(a.floorTint, .45f);
                if (a.elevation > 0)
                {
                    var st = StairRect(a); // merdiven boşluğu dışındaki üç parça
                    Slab(fk, a, new Rect(r.xMin, r.yMin, st.xMin - r.xMin, 2)); Slab(fk, a, new Rect(st.xMax, r.yMin, r.xMax - st.xMax, 2)); Slab(fk, a, new Rect(r.xMin, r.yMin + 2, r.width, r.height - 2)); Stairs(trim, a, st);
                }
                else { fk.Box(c + Vector3.down * .1f, new Vector3(r.width, .2f, r.height), 0); Collider(shell, c + Vector3.down * .1f, new Vector3(r.width, .2f, r.height), Layers.Floor); }
                Mesh("zemin_" + a.id, fk, art.Floor(Game.State.floorStyle), shell, false);
            }
            WorldBounds = wb; BuildWalls(areas, wall, trim, glass, wc); BuildCurb(areas);
            BuildDoor(trim, glass); Mesh("duvar", wall, art.wall ? art.wall : art.main, shell, true); Mesh("sovelik", trim, art.main, shell, true); if (!glass.IsEmpty) Mesh("camlar", glass, art.glass, shell, false);
            BuildLights(areas); BuildSaleSign(art); RebuildNav(); GameEvents.RaiseLayout();
        }

        void Slab(MeshKit k, ExpansionDef a, Rect r)
        {
            if (r.width <= 0 || r.height <= 0) return; var c = new Vector3(r.center.x, a.elevation / 2, r.center.y); var s = new Vector3(r.width, a.elevation, r.height); k.Box(c, s, 0); Collider(shell, c, s, Layers.Floor);
        }

        void Stairs(MeshKit k, ExpansionDef a, RectInt st)
        {
            int n = 7; float cx = st.center.x; for (int i = 0; i < n; i++) { float h = a.elevation * (i + 1) / n, z = st.yMin + (i + .5f) * 2f / n; k.Paint(ModelUtil.Hex("C69463"), .4f).Box(cx, h / 2, z, 1.96f, h, 2f / n, .01f); k.Paint(ModelUtil.Hex("2BB3A3"), .5f, 0, .8f).Box(cx, h - .015f, z - 1f / n - .002f, 1.8f, .012f, .006f, 0); }
            var g = new GameObject("rampa") { layer = Layers.Floor }; g.transform.SetParent(shell); float len = Mathf.Sqrt(4 + a.elevation * a.elevation), ang = Mathf.Atan2(a.elevation, 2) * Mathf.Rad2Deg; g.transform.SetPositionAndRotation(new Vector3(cx, a.elevation / 2, st.yMin + 1), Quaternion.Euler(-ang, 0, 0)); var bc = g.AddComponent<BoxCollider>(); bc.size = new Vector3(1.96f, .1f, len); bc.center = Vector3.down * .04f;
            var r = a.area; foreach (var (x0, x1) in new[] { ((float)r.xMin, (float)st.xMin), ((float)st.xMax, (float)r.xMax) })
            {   // korkuluk
                if (x1 - x0 < .2f) continue; float y = a.elevation; k.Paint(ModelUtil.Hex("2D3440"), .5f, .3f).Box((x0 + x1) / 2, y + .9f, r.yMin + .05f, x1 - x0, .05f, .06f, .015f); for (float x = x0 + .1f; x < x1; x += .45f) k.Box(x, y + .45f, r.yMin + .05f, .03f, .9f, .03f, .006f); Collider(shell, new Vector3((x0 + x1) / 2, y + .7f, r.yMin + .05f), new Vector3(x1 - x0, 1.4f, .1f), Layers.Wall);
            }
        }

        /// <summary>Kaldırımla arsa arasındaki görünmez sınır; yalnızca satın alınmış alanların önü açıktır.</summary>
        void BuildCurb(List<ExpansionDef> areas)
        {
            for (int x = -10, start = -10; x <= 30; x++)
            {
                bool shop = x < 30 && areas.Any(a => a.area.yMin == 0 && x >= a.area.xMin && x < a.area.xMax);
                if (shop || x == 30) { if (x > start) Collider(shell, new Vector3((start + x) / 2f, 1, .1f), new Vector3(x - start, 2, .2f), 2); start = x + 1; }
            }
        }

        enum Edge { None, Full, Low, Half }
        void BuildWalls(List<ExpansionDef> areas, MeshKit wall, MeshKit trim, MeshKit glass, Color wc)
        {
            ExpansionDef At(int x, int z) => areas.FirstOrDefault(a => a.area.Contains(new Vector2Int(x, z)));
            foreach (var a in areas)
            {
                var r = a.area;
                for (int side = 0; side < 4; side++) // 0 kuzey, 1 doğu, 2 güney, 3 batı
                {
                    bool horiz = side is 0 or 2; int n = horiz ? r.width : r.height; int start = -1; Edge cur = Edge.None; ExpansionDef other = null;
                    for (int i = 0; i <= n; i++)
                    {
                        Edge e = Edge.None; ExpansionDef o = null;
                        if (i < n)
                        {
                            int x = side switch { 1 => r.xMax, 3 => r.xMin - 1, _ => r.xMin + i }, z = side switch { 0 => r.yMax, 2 => r.yMin - 1, _ => r.yMin + i }; o = At(x, z);
                            if (o == null) e = side is 0 or 1 ? Edge.Full : Edge.Low;
                            else if (side is 0 or 1 && a.elevation == 0 && o.elevation == 0 && (!a.openPlan || !o.openPlan)) e = Edge.Half;
                            else if (side is 1 or 3 && a.elevation > o.elevation) e = Edge.Half;
                            if (side == 2 && a.order == 0 && x >= DoorMin && x < DoorMax && o == null) e = Edge.None;
                        }
                        if (e != cur || o != other) { if (cur != Edge.None) Segment(a, side, start, i, cur, wall, trim, glass, wc); start = i; cur = e; other = o; }
                    }
                }
            }
        }

        void Segment(ExpansionDef a, int side, int i0, int i1, Edge e, MeshKit wall, MeshKit trim, MeshKit glass, Color wc)
        {
            if (e == Edge.Half && i1 - i0 >= 4)
            {   // ortada iki metrelik geçiş
                int m = (i0 + i1) / 2; Piece(a, side, i0, m - 1, e, wall, trim, glass, wc); Piece(a, side, m + 1, i1, e, wall, trim, glass, wc); return;
            }
            if (e == Edge.Half && a.elevation == 0) return; Piece(a, side, i0, i1, e, wall, trim, glass, wc);
        }

        void Piece(ExpansionDef a, int side, float i0, float i1, Edge e, MeshKit wall, MeshKit trim, MeshKit glass, Color wc)
        {
            var r = a.area; bool horiz = side is 0 or 2; float len = i1 - i0, mid = (i0 + i1) / 2; const float th = .14f; float outw = e == Edge.Half ? 0 : th / 2;
            Vector3 c = side switch { 0 => new(r.xMin + mid, 0, r.yMax + outw), 1 => new(r.xMax + outw, 0, r.yMin + mid), 2 => new(r.xMin + mid, 0, r.yMin - outw), _ => new(r.xMin - outw, 0, r.yMin + mid) };
            Vector3 S(float l, float h, float t) => horiz ? new Vector3(l, h, t) : new Vector3(t, h, l); float y0 = a.elevation;
            Color dark = ModelUtil.Hex("2D3440"), white = ModelUtil.Hex("F4F1EA");
            if (e == Edge.Full)
            {
                float h = 2.9f; wall.Paint(wc, .1f).Box(c + Vector3.up * (y0 + h / 2), S(len + th * 2, h, th), 0); if (y0 > 0) wall.Paint(wc.Mul(.8f), .1f).Box(c + Vector3.up * y0 / 2, S(len + th * 2, y0, th), 0);
                var inn = side == 0 ? Vector3.back : Vector3.left; trim.Paint(white, .3f).Box(c + inn * (th / 2 + .008f) + Vector3.up * (y0 + .07f), S(len, .14f, .02f), .004f); trim.Paint(dark, .4f).Box(c + Vector3.up * (y0 + h + .03f), S(len + th * 2 + .04f, .07f, th + .05f), .012f);
                trim.Paint(wc.Mul(.82f), .1f).Box(c + inn * (th / 2 + .004f) + Vector3.up * (y0 + 1.02f), S(len, .03f, .012f), .003f);
                Collider(shell, c + Vector3.up * (y0 + 1.4f), S(len + th * 2, 2.8f + 0, th), Layers.Wall);
            }
            else if (e == Edge.Low)
            {
                float h = y0 + .16f; trim.Paint(white, .3f).Box(c + Vector3.up * (h / 2), S(len + th, h, th), .012f); trim.Paint(dark, .4f).Box(c + Vector3.up * (h + .015f), S(len + th, .035f, th + .03f), .008f);
                if (side == 2 && y0 == 0 && a.order is 0 or 1 or 9) { glass.Paint(Color.white).Box(c + Vector3.up * .72f, S(len - .06f, 1.05f, .012f), 0); trim.Paint(dark, .5f, .2f).Box(c + Vector3.up * 1.26f, S(len, .035f, .04f), .008f); for (float x = -len / 2; x <= len / 2 + .01f; x += Mathf.Max(.5f, len / Mathf.Max(1, Mathf.Round(len / 2)))) trim.Box(c + (horiz ? Vector3.right : Vector3.forward) * x + Vector3.up * .72f, S(.035f, 1.1f, .04f), .008f); }
                Collider(shell, c + Vector3.up * (y0 + 1), S(len + th, 2, th), Layers.Wall);
            }
            else if (a.elevation > 0) { trim.Paint(dark, .5f, .3f).Box(c + Vector3.up * (y0 + .9f), S(len, .05f, .06f), .015f); for (float x = -len / 2 + .1f; x < len / 2; x += .45f) trim.Box(c + (horiz ? Vector3.right : Vector3.forward) * x + Vector3.up * (y0 + .45f), S(.03f, .9f, .03f), .006f); Collider(shell, c + Vector3.up * (y0 + .7f), S(len, 1.4f, .1f), Layers.Wall); }
            else { wall.Paint(wc.Mul(.92f), .1f).Box(c + Vector3.up * .42f, S(len, .84f, .1f), 0); trim.Paint(ModelUtil.Hex("C69463"), .4f).Box(c + Vector3.up * .86f, S(len + .03f, .05f, .17f), .014f); Collider(shell, c + Vector3.up * .7f, S(len, 1.4f, .1f), Layers.Wall); }
        }

        void BuildDoor(MeshKit trim, MeshKit glass)
        {
            Color dark = ModelUtil.Hex("2D3440"); foreach (var x in new[] { DoorMin + .05f, DoorMax - .05f }) trim.Paint(dark, .5f, .2f).Box(x, 1.15f, -.07f, .1f, 2.3f, .16f, .015f); trim.Box((DoorMin + DoorMax) / 2, 2.32f, -.07f, 2.1f, .1f, .18f, .015f);
            trim.Paint(ModelUtil.Hex("8E949D"), .3f, .4f).Box(5, .006f, .1f, 1.7f, .012f, .5f, .004f); var root = new GameObject("kapi").transform; root.SetParent(shell); doorL = Leaf(DoorMin + .1f, 1); doorR = Leaf(DoorMax - .1f, -1);
            var s = new ModelBuilder("tabela"); s.body.Paint(ModelUtil.Hex("1E2430"), .5f).Box(0, 0, 0, 2.5f, .52f, .1f, .03f); s.body.Paint(ModelUtil.Hex("2BB3A3"), .5f, 0, 1.6f).Box(0, -.235f, -.054f, 2.36f, .02f, .01f, .003f).Box(0, .235f, -.054f, 2.36f, .02f, .01f, .003f); var t = s.Textured(Game.Art.prints, "yazi"); t.UvRect = SignRect; t.Paint(Color.white, .4f, 0, .9f).Face(new Vector3(0, 0, -.052f), Vector3.right * 2.2f, Vector3.up * .44f);
            var g = s.Create(Game.Art, root); g.transform.position = new Vector3(5, 2.66f, -.1f);
            Transform Leaf(float hinge, int dir)
            {
                var b = new ModelBuilder("kanat"); b.body.Paint(ModelUtil.Hex("2BB3A3"), .5f, .1f).Box(dir * .43f, .05f, 0, .86f, .1f, .05f, .01f).Box(dir * .43f, 2.17f, 0, .86f, .08f, .05f, .01f).Box(dir * .03f, 1.1f, 0, .06f, 2.2f, .05f, .01f).Box(dir * .83f, 1.1f, 0, .06f, 2.2f, .05f, .01f); b.body.Paint(ModelUtil.Hex("D9DDE2"), .7f, .7f).Capsule(new Vector3(dir * .76f, .9f, -.05f), new Vector3(dir * .76f, 1.3f, -.05f), .014f); b.glass.Paint(Color.white).Box(dir * .43f, 1.1f, 0, .74f, 2.02f, .012f, 0);
                var go = b.Create(Game.Art, root); go.transform.position = new Vector3(hinge, 0, -.07f); return go.transform;
            }
        }
        /// <summary>Tabela yazısı atlasın en üst sırasının ilk hücresinin orta bandındadır.</summary>
        static Rect SignRect { get { var r = ArtLibrary.PrintRect(22); return new Rect(r.x, r.y + r.height * .4f, r.width, r.height * .2f); } }

        void BuildLights(List<ExpansionDef> areas)
        {
            foreach (var a in areas)
            {
                var r = a.area; int nx = Mathf.Max(1, Mathf.RoundToInt(r.width / 5f));
                for (int i = 0; i < nx; i++)
                {
                    var g = new GameObject("tavan_isigi"); g.transform.SetParent(shell); g.transform.position = new Vector3(r.xMin + (i + .5f) * r.width / nx, a.elevation + 2.7f, r.center.y);
                    var l = g.AddComponent<Light>(); l.type = LightType.Point; l.range = 7.5f; l.intensity = 3.2f; l.color = ModelUtil.Hex("FFE8C8"); l.shadows = LightShadows.None;
                }
            }
        }

        void BuildSaleSign(ArtLibrary art)
        {
            var next = Game.Db.expansions.Where(e => !Game.State.expansions.Contains(e.id)).OrderBy(e => e.order).FirstOrDefault(); if (next == null) return;
            var g = WorldModels.ForSale(art).Create(art, shell); g.transform.position = new Vector3(next.area.center.x, 0, next.area.yMin < 4 ? next.area.yMin + 1.2f : next.area.center.y); g.transform.rotation = Quaternion.Euler(0, 20, 0);
        }

        // ---------------- Sokak ----------------
        void BuildOutside()
        {
            outside = new GameObject("Sokak").transform; outside.SetParent(transform); var art = Game.Art; var k = new MeshKit();
            k.Paint(ModelUtil.Hex("A9C48B"), .05f).Box(10, -.16f, 17.4f, 90, .2f, 41.2f, 0).Box(10, -.16f, -16.75f, 90, .2f, 10.5f, 0); // Çimen yolun altına girmez: aynı yükseklikte iki yüzey titrer.
            k.Paint(ModelUtil.Hex("CFC7BA"), .15f).Box(10, -.06f, -1.62f, 90, .1f, 3.0f, .01f); k.Paint(ModelUtil.Hex("B7AE9F"), .15f); for (int i = 0; i < 59; i++) k.Box(-34.5f + i * 1.5f, -.009f, -1.62f, .02f, .01f, 3, 0); k.Box(10, -.009f, -1.62f, 90, .01f, .02f, 0);
            k.Paint(ModelUtil.Hex("E8E1D4"), .2f).Box(10, -.05f, -3.2f, 90, .12f, .2f, .02f); k.Paint(ModelUtil.Hex("565C68"), .1f).Box(10, -.12f, -6.3f, 90, .12f, 6.1f, 0); k.Paint(ModelUtil.Hex("F2EFE6"), .1f); for (int i = 0; i < 30; i++) if (i is not (12 or 13)) k.Box(-34 + i * 3f, -.057f, -6.3f, 1.5f, .012f, .12f, 0); for (int i = 0; i < 6; i++) k.Box(3.4f + i * .62f, -.057f, -6.3f, .34f, .012f, 5.2f, 0); k.Paint(ModelUtil.Hex("CFC7BA"), .15f).Box(10, -.06f, -10.6f, 90, .12f, 2.6f, .01f);
            Mesh("zemin", k, art.main, outside, true); Collider(outside, new Vector3(10, -.055f, -1.6f), new Vector3(40, .1f, 3.2f), Layers.Floor);
            foreach (var x in new[] { -9.9f, 29.9f }) Collider(outside, new Vector3(x, 1, -1.6f), new Vector3(.2f, 2, 3.6f), 2); Collider(outside, new Vector3(10, 1, -3.3f), new Vector3(40, 2, .2f), 2);
            void Put(ModelBuilder b, float x, float z, float ry = 0, float s = 1) { var g = b.Create(art, outside); g.transform.SetPositionAndRotation(new Vector3(x, 0, z), Quaternion.Euler(0, ry, 0)); g.transform.localScale = Vector3.one * s; }
            for (int i = 0; i < 6; i++) { Put(WorldModels.Tree(i), -11 + i * 8.4f + (i % 2), -2.7f, i * 50, .85f + (i % 3) * .1f); if (i < 5) Put(WorldModels.StreetLamp(), -7.5f + i * 8.4f, -2.95f, 0); }
            for (int i = 0; i < 9; i++) Put(WorldModels.Tree(20 + i), -13 + i * 6.3f, 25 + (i * 37 % 5), i * 70, 1.2f); for (int i = 0; i < 4; i++) Put(WorldModels.Tree(40 + i), 32 + (i % 2) * 2.5f, 3 + i * 6, i * 40, 1.15f);
            Put(WorldModels.Bench(), 9.5f, -2.5f, 180); Put(WorldModels.Bench(), -2.5f, -2.5f, 180); Put(WorldModels.Car(ModelUtil.Hex("E2685C")), -4, -4.4f); Put(WorldModels.Car(ModelUtil.Hex("5C8FD6")), 14, -4.4f, 180); Put(WorldModels.Car(ModelUtil.Hex("F2C14E")), 24, -8.2f);
        }

        // ---------------- Mobilya ----------------
        public FurnitureInstance Spawn(PlacedFurniture data, FurnitureDef def)
        {
            var go = new GameObject(def.id); go.transform.SetParent(furnitureRoot); var f = go.AddComponent<FurnitureInstance>(); f.Setup(data, def); Items.Add(f); return f;
        }
        public void Remove(FurnitureInstance f) { Items.Remove(f); f.gameObject.SetActive(false); Destroy(f.gameObject); }
        public FurnitureInstance First(FurnitureKind k) => Items.FirstOrDefault(i => i.Def.kind == k);
        public IEnumerable<FurnitureInstance> Shelves => Items.Where(i => i.Def.kind == FurnitureKind.Shelf);

        public int Prestige
        {
            get { int p = 0; foreach (var g in Items.GroupBy(i => i.Def)) { int n = 0; foreach (var _ in g) p += g.Key.prestige / (1 + n++ / 2); } foreach (var a in OwnedAreas) p += a.prestige; return p + (Game.State.floorStyle > 0 ? 4 : 0); }
        }

        // ---------------- NavMesh ----------------
        public void RebuildNav()
        {
            Physics.SyncTransforms(); var sources = new List<NavMeshBuildSource>(); var b = new Bounds(new Vector3(10, 1, 8), new Vector3(60, 8, 40));
            NavMeshBuilder.CollectSources(b, Layers.NavMask, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
            // Mobilya ve duvarların üstü yürünemez
            for (int i = 0; i < sources.Count; i++) { var s = sources[i]; if (s.component && s.component.gameObject.layer != Layers.Floor) { s.area = 1; sources[i] = s; } }
            var set = NavMesh.GetSettingsByID(0); set.agentRadius = .24f; set.agentHeight = 1.5f; set.agentSlope = 42; set.agentClimb = .25f; set.overrideVoxelSize = true; set.voxelSize = .08f;
            if (navData == null) { navData = NavMeshBuilder.BuildNavMeshData(set, sources, b, Vector3.zero, Quaternion.identity); navInstance = NavMesh.AddNavMeshData(navData); }
            else NavMeshBuilder.UpdateNavMeshData(navData, set, sources, b);
        }

        // ---------------- Yardımcılar ----------------
        static void Mesh(string n, MeshKit k, Material m, Transform p, bool shadows)
        {
            if (k.IsEmpty) return; var g = new GameObject(n) { layer = Layers.Floor }; g.transform.SetParent(p, false); g.AddComponent<MeshFilter>().sharedMesh = k.Build(n); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; if (!shadows) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        static void Collider(Transform p, Vector3 c, Vector3 s, int layer) { var g = new GameObject("carpisma") { layer = layer }; g.transform.SetParent(p, false); g.transform.position = c; g.AddComponent<BoxCollider>().size = s; }

        void Update()
        {
            if (!doorL || Game.State == null) return; bool near = false; var d = new Vector3(5, 0, 0);
            if (Game.Player && (Game.Player.transform.position - d).sqrMagnitude < 2.6f) near = true;
            if (!near && Game.Customers) foreach (var c in Game.Customers.Active) if ((c.transform.position - d).sqrMagnitude < 2.6f) { near = true; break; }
            float want = near ? 1 : 0; if (want > doorOpen && doorOpen < .02f) GameEvents.Play("kapi"); doorOpen = Mathf.MoveTowards(doorOpen, want, Time.deltaTime * 2.8f); float e = Mathf.SmoothStep(0, 1, doorOpen) * 88; doorL.localRotation = Quaternion.Euler(0, -e, 0); doorR.localRotation = Quaternion.Euler(0, e, 0);
        }
    }
}
