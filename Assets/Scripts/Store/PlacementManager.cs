using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RigRepair
{
    /// <summary>Dekorasyon modu: ızgaraya hizalı sürükle-bırak, döndürme, yeşil/kırmızı önizleme.</summary>
    public class PlacementManager : GameSystem
    {
        public bool Active { get; private set; }
        public FurnitureDef Held { get; private set; }
        public FurnitureInstance Selected { get; private set; }
        public string Problem { get; private set; }
        FurnitureInstance moving; int x, z, rot; GameObject ghost; Material ghostMat; bool dirty; GameObject gridGo;

        public void Begin() { Active = true; Game.Camera.FreePan = true; Game.Player.Locked = true; ShowGrid(true); }
        public void End()
        {
            Drop(); Selected = null; Active = false; Game.Camera.FreePan = false; Game.Player.Locked = false; ShowGrid(false);
            if (dirty) { dirty = false; Game.Store.RebuildNav(); GameEvents.RaiseLayout(); }
        }

        // ---------------- Kurallar ----------------
        public bool CanPlace(FurnitureDef d, int cx, int cz, int r, int ignoreUid, out string why)
        {
            var f = FurnitureInstance.Footprint(d, r); why = null; ExpansionDef area = null;
            for (int i = 0; i < f.x; i++) for (int j = 0; j < f.y; j++)
            {
                var a = Game.Store.AreaAtCell(cx + i, cz + j); if (a == null) { why = Loc.T("Mağaza alanının dışında."); return false; }
                if (area != null && a.elevation != area.elevation) { why = Loc.T("Kat farkının üzerine konamaz."); return false; } area = a;
                if (a.elevation > 0) { var s = StoreManager.StairRect(a); if (s.Contains(new Vector2Int(Mathf.FloorToInt((cx + i) * .5f), Mathf.FloorToInt((cz + j) * .5f)))) { why = Loc.T("Merdiveni kapatıyor."); return false; } }
            }
            if (d.kind == FurnitureKind.WallDecor) { if (!OnWall(f, cx, cz, r)) { why = Loc.T("Duvara yaslanmalı (arka veya sağ duvar)."); return false; } }
            if (d.Blocks && cx < 12 && cx + f.x > 8 && cz < 3) { why = Loc.T("Kapının önü açık kalmalı."); return false; }
            var mine = new RectInt(cx, cz, f.x, f.y);
            foreach (var o in Game.State.furniture)
            {
                if (o.uid == ignoreUid) continue; var od = Game.Db.Furniture(o.def); if (!od) continue;
                bool clash = d.kind == FurnitureKind.Rug ? od.kind == FurnitureKind.Rug : d.kind == FurnitureKind.WallDecor ? od.kind == FurnitureKind.WallDecor || od.height > 1.25f && od.Blocks : od.Blocks || od.kind == FurnitureKind.WallDecor && d.height > 1.25f; if (!clash) continue;
                var of = FurnitureInstance.Footprint(od, o.rot); if (mine.Overlaps(new RectInt(o.x, o.z, of.x, of.y))) { why = Loc.F($"{od.Title} ile çakışıyor."); return false; }
            }
            if (d.Blocks && !PathsOpen(d, cx, cz, r, ignoreUid)) { why = Loc.T("Yolu kapatıyor: müşteriler ulaşamaz."); return false; }
            return true;
        }

        static bool OnWall(Vector2Int f, int cx, int cz, int r)
        {
            // Yalnızca tam boy duvarlar: kuzey (rot 0) ve doğu (rot 1)
            if (r == 0) { for (int i = 0; i < f.x; i++) if (Game.Store.AreaAtCell(cx + i, cz + f.y) != null) return false; return true; }
            if (r == 1) { for (int i = 0; i < f.y; i++) if (Game.Store.AreaAtCell(cx + f.x, cz + i) != null) return false; return true; }
            return false;
        }

        /// <summary>Kapıdan başlayan yayılma ile bütün iş istasyonlarının önüne ulaşılabildiğini denetler.</summary>
        static bool PathsOpen(FurnitureDef d, int cx, int cz, int r, int ignore)
        {
            var blocked = new HashSet<Vector2Int>(); var need = new List<Vector2Int>();
            void Add(FurnitureDef def, int x, int z, int rot)
            {
                if (!def.Blocks) return; var f = FurnitureInstance.Footprint(def, rot); for (int i = 0; i < f.x; i++) for (int j = 0; j < f.y; j++) blocked.Add(new Vector2Int(x + i, z + j));
                if (!def.Interactive) return; var c = new Vector2((x + f.x / 2f), (z + f.y / 2f)); var fwd = rot switch { 0 => new Vector2(0, -1), 1 => new Vector2(-1, 0), 2 => new Vector2(0, 1), _ => new Vector2(1, 0) }; float o = def.size.y / 2f + .5f; Need(c + fwd * o); if (def.kind == FurnitureKind.Counter) Need(c - fwd * o);
                void Need(Vector2 p) => need.Add(new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y)));
            }
            foreach (var o in Game.State.furniture) if (o.uid != ignore && Game.Db.Furniture(o.def) is { } od) Add(od, o.x, o.z, o.rot); Add(d, cx, cz, r);
            var seen = new HashSet<Vector2Int>(); var q = new Queue<Vector2Int>(); foreach (var s in new[] { new Vector2Int(9, 0), new Vector2Int(10, 0) }) if (!blocked.Contains(s)) { q.Enqueue(s); seen.Add(s); }
            while (q.Count > 0)
            {
                var p = q.Dequeue(); foreach (var n in new[] { p + Vector2Int.up, p + Vector2Int.down, p + Vector2Int.left, p + Vector2Int.right })
                { if (seen.Contains(n) || blocked.Contains(n)) continue; var a = Game.Store.AreaAtCell(n.x, n.y); if (a == null) continue; var b = Game.Store.AreaAtCell(p.x, p.y); if (b != null && a.elevation != b.elevation) { var st = StoreManager.StairRect(a.elevation > b.elevation ? a : b); var m = new Vector2Int(Mathf.FloorToInt(n.x * .5f), 0); if (m.x < st.xMin || m.x >= st.xMax) continue; } seen.Add(n); q.Enqueue(n); }
            }
            return need.All(seen.Contains);
        }

        // ---------------- Eylemler ----------------
        public void Hold(FurnitureDef d) { Drop(); Selected = null; Held = d; rot = 0; MakeGhost(d); }
        public void Drop() { if (moving) { moving.gameObject.SetActive(true); moving = null; } Held = null; if (ghost) Destroy(ghost); ghost = null; Problem = null; }

        public PlacedFurniture Place(FurnitureDef d, int cx, int cz, int r)
        {
            var data = new PlacedFurniture { uid = Game.State.NewId(), def = d.id, x = cx, z = cz, rot = r }; Game.State.furniture.Add(data); Game.Store.Spawn(data, d); return data;
        }

        /// <summary>Sahip olunan bir eşya varsa onu, yoksa satın alarak yerleştirir.</summary>
        public bool TryPlaceHeld(int cx, int cz, int r)
        {
            if (!Held || !CanPlace(Held, cx, cz, r, moving ? moving.Data.uid : -1, out _)) { GameEvents.Play("hata"); return false; }
            if (moving) { moving.Data.x = cx; moving.Data.z = cz; moving.Data.rot = r; moving.ApplyTransform(); moving.gameObject.SetActive(true); Selected = moving; moving = null; Drop(); }
            else
            {
                if (Game.State.ownedFurniture.Contains(Held.id)) Game.State.ownedFurniture.Remove(Held.id);
                else if (!Game.Economy.Spend(Held.price, LedgerType.Furniture, Held.Title)) return false;
                Place(Held, cx, cz, r); if (!Game.State.ownedFurniture.Contains(Held.id) && Game.State.money < Held.price) Drop();
            }
            dirty = true; GameEvents.Play("yerlestir"); GameEvents.RaiseLayout(); return true;
        }

        public void PickUp(FurnitureInstance f) { Drop(); moving = f; Selected = f; Held = f.Def; rot = f.Data.rot; f.gameObject.SetActive(false); MakeGhost(f.Def); }

        /// <summary>Mobilyayı envantere kaldırır; raftaki ürünler depoya döner.</summary>
        public bool Store(FurnitureInstance f)
        {
            if (f.Def.essential && Game.Store.Items.Count(i => i.Def.kind == f.Def.kind) <= 1) { GameEvents.Notify(Loc.F($"{f.Def.Title} kaldırılamaz: mağazada en az bir tane olmalı."), ToastKind.Bad); return false; }
            if (moving == f) Drop(); foreach (var s in f.Data.slots) if (s.count > 0) Game.State.Stock(s.id).depot += s.count;
            Game.State.furniture.Remove(f.Data); Game.State.ownedFurniture.Add(f.Def.id); Game.Store.Remove(f); Selected = null; dirty = true; GameEvents.RaiseStock(); GameEvents.RaiseLayout(); return true;
        }

        public void RotateHeld() { rot = (rot + 1) % 4; GameEvents.Play("tik"); }

        void MakeGhost(FurnitureDef d)
        {
            ghost = d.prefab ? Instantiate(d.prefab) : FurnitureModels.Build(d.id, Game.Art).Create(Game.Art); ghost.name = "onizleme"; foreach (var l in ghost.GetComponentsInChildren<Light>()) Destroy(l);
            if (!ghostMat) ghostMat = new Material(Game.Art.ghost); ModelUtil.Tint(ghost, ghostMat); ModelUtil.SetLayer(ghost, 2);
        }

        void Update()
        {
            if (!Active || Game.UI.Blocking) return;
            if (GameInput.Rotate.WasPressedThisFrame()) { if (Held) RotateHeld(); else if (Selected) { PickUp(Selected); RotateHeld(); } }
            if (GameInput.Delete.WasPressedThisFrame() && Selected) Store(Selected);
            if (GameInput.AltClick.WasPressedThisFrame()) { if (Held) Drop(); else Selected = null; }
            bool ui = Game.UI.PointerOverUI; var ray = Game.Camera.Cam.ScreenPointToRay(GameInput.Pointer);
            if (Held)
            {
                float y = 0; var pl = new Plane(Vector3.up, Vector3.zero); if (!pl.Raycast(ray, out float e)) return; var p = ray.GetPoint(e); y = Game.Store.FloorY(p); if (y > 0) { pl = new Plane(Vector3.up, Vector3.up * y); if (pl.Raycast(ray, out e)) p = ray.GetPoint(e); }
                var f = FurnitureInstance.Footprint(Held, rot); x = Mathf.RoundToInt(p.x / .5f - f.x / 2f); z = Mathf.RoundToInt(p.z / .5f - f.y / 2f);
                bool ok = CanPlace(Held, x, z, rot, moving ? moving.Data.uid : -1, out var why); Problem = why; var wp = FurnitureInstance.WorldPos(Held, x, z, rot); ghost.transform.SetPositionAndRotation(Vector3.Lerp(ghost.transform.position, wp + Vector3.up * .02f, 1 - Mathf.Exp(-25 * Time.unscaledDeltaTime)), Quaternion.Slerp(ghost.transform.rotation, Quaternion.Euler(0, rot * 90, 0), 1 - Mathf.Exp(-20 * Time.unscaledDeltaTime)));
                ghostMat.color = ok ? new Color(.35f, 1, .5f, .55f) : new Color(1, .3f, .28f, .55f); ghost.SetActive(!ui);
                bool dragDrop = moving && GameInput.ClickUp && Time.unscaledTime - pickTime > .25f; if (!ui && (GameInput.ClickDown || dragDrop)) TryPlaceHeld(x, z, rot);
            }
            else if (!ui && GameInput.ClickDown && Physics.Raycast(ray, out var hit, 200, (1 << Layers.Furniture) | (1 << Layers.Floor)))
            {
                var fi = hit.collider.GetComponentInParent<FurnitureInstance>(); if (!fi) fi = FlatAt(hit.point); if (fi) { PickUp(fi); pickTime = Time.unscaledTime; } else Selected = null;
            }
        }
        float pickTime;

        /// <summary>Çarpışması olmayan halı ve duvar süslerini hücresinden bulur.</summary>
        FurnitureInstance FlatAt(Vector3 p)
        {
            int cx = Mathf.FloorToInt(p.x / .5f), cz = Mathf.FloorToInt(p.z / .5f); return Game.Store.Items.FirstOrDefault(i => !i.Def.Blocks && Rect(i).Contains(new Vector2Int(cx, cz)));
            static RectInt Rect(FurnitureInstance i) { var f = FurnitureInstance.Footprint(i.Def, i.Data.rot); return new RectInt(i.Data.x, i.Data.z, f.x, f.y); }
        }

        void ShowGrid(bool on)
        {
            if (gridGo) Destroy(gridGo); if (!on) return; var k = new MeshKit(); k.Paint(new Color(.2f, .7f, .65f), .2f, 0, .35f);
            foreach (var a in Game.Store.OwnedAreas)
            {
                var r = a.area; float y = a.elevation + .012f; for (float gx = r.xMin; gx <= r.xMax; gx += .5f) k.Box(gx, y, r.center.y, .012f, .002f, r.height, 0); for (float gz = r.yMin; gz <= r.yMax; gz += .5f) k.Box(r.center.x, y, gz, r.width, .002f, .012f, 0);
            }
            gridGo = new GameObject("izgara"); gridGo.transform.SetParent(transform); gridGo.AddComponent<MeshFilter>().sharedMesh = k.Build("izgara"); var mr = gridGo.AddComponent<MeshRenderer>(); mr.sharedMaterial = Game.Art.main; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
