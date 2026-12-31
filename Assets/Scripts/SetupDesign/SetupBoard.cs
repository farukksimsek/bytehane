using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RigRepair
{
    /// <summary>Setup odasında nesneleri zemine, masaya ve duvara sürükleyip yerleştirme.</summary>
    public class SetupBoard : MonoBehaviour
    {
        class Item { public SetupItemState s; public ProductDef p; public GameObject go; public Vector2 half; }
        public Action Changed; public string Problem { get; private set; }
        public ProductDef SelectedProduct => sel?.p;
        const float WallZ = 1.5f, RoomX = 2.1f, RoomFront = -1.6f;
        StationRoot st; JobData job; readonly List<Item> items = new(); Item drag, sel; Vector3 grab; bool isNew, valid; Vector4 lastGood; readonly List<Vector4> lastChildren = new(); Transform cables; Material okMat, badMat;

        public static SetupBoard Create(StationRoot root, JobData j)
        {
            var g = new GameObject("setup"); g.transform.SetParent(root.anchor, false); var b = g.AddComponent<SetupBoard>(); b.st = root; b.job = j; b.okMat = new Material(Game.Art.ghost) { color = new Color(.35f, 1, .5f, .5f) }; b.badMat = new Material(Game.Art.ghost) { color = new Color(1, .3f, .28f, .55f) }; foreach (var s in j.items.ToList()) if (Game.Db.Product(s.id)) b.Spawn(s); else j.items.Remove(s); b.Cables(); return b;
        }

        static bool OnWall(ProductDef p) => p.category == Category.LedStrip || p.category == Category.RgbLight && p.variant == 1;
        static bool OnFloor(ProductDef p) => p.category is Category.Desk or Category.Chair;
        static bool Flat(ProductDef p) => p.category is Category.Mousepad;
        Item Desk => items.Find(i => i.p.category == Category.Desk);

        Item Spawn(SetupItemState s)
        {
            var p = Game.Db.Product(s.id); var go = ShelfDisplay.Make(p, transform); ModelUtil.SetLayer(go, Layers.Bench); var b = ModelUtil.LocalBounds(go); 
            // Masa ve koltuk boşluklu: kutu yerine gerçek biçimleri kullanılır ki arkalarındaki eşyalar da tutulabilsin.
            if (p.category is Category.Desk or Category.Chair) foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            else { var c = go.AddComponent<BoxCollider>(); c.center = b.center; c.size = Vector3.Max(b.size, Vector3.one * .03f); }
            var it = new Item { s = s, p = p, go = go, half = p.category == Category.Desk ? new Vector2(b.size.x / 2, b.size.z / 2) : new Vector2(b.size.x, b.size.z) * .47f }; items.Add(it); Apply(it); return it;
        }
        void Apply(Item i) { i.go.transform.localPosition = new Vector3(i.s.x, i.s.y, i.s.z); i.go.transform.localRotation = Quaternion.Euler(0, i.s.rot, 0); }

        /// <summary>Katalogdan sürüklemeye başlar.</summary>
        public void StartNew(ProductDef p)
        {
            CancelDrag(); if (p.category == Category.Desk && Desk != null) { Problem = Loc.T("Odada zaten bir masa var; önce onu kaldır."); GameEvents.Play("hata"); Changed?.Invoke(); return; }
            if (!OnFloor(p) && !OnWall(p) && Desk == null) { Problem = Loc.T("Önce bir masa yerleştir."); GameEvents.Play("hata"); Changed?.Invoke(); return; }
            var s = new SetupItemState { id = p.id, rot = p.category == Category.Chair ? 180 : 0 }; drag = Spawn(s); isNew = true; grab = Vector3.zero; sel = drag; GameEvents.Play("cikar");
        }
        /// <summary>Ürünü kendi türüne uygun varsayılan konuma koyar (çift tıklama ve otomatik test).</summary>
        public bool QuickAdd(ProductDef p)
        {
            StartNew(p); if (drag == null) return false; var d = Desk; Vector2 dh = d?.half ?? new Vector2(.7f, .35f); float dx = d?.s.x ?? 0, dz = d?.s.z ?? .9f; int n = items.Count(i => i.p.category == p.category) - 1;
            var tries = new List<Vector2>(); Vector2 pr = p.category switch { Category.Desk => new(0, WallZ - drag.half.y - .06f), Category.Chair => new(dx, dz - dh.y - .3f), Category.Monitor => new(dx + (n == 0 ? 0 : .6f), dz + dh.y * .45f), Category.Keyboard => new(dx - .06f, dz - dh.y * .42f), Category.Mouse => new(dx + .28f, dz - dh.y * .42f), Category.Mousepad => new(dx, dz - dh.y * .4f), Category.Headset => new(dx + dh.x - .16f, dz), Category.Microphone or Category.MicArm => new(dx - .38f, dz + .02f), Category.Speaker => new(dx - dh.x + .2f, dz + dh.y * .4f), Category.Webcam => new(dx, dz + dh.y * .45f), Category.LedStrip => new(dx, 1.05f), Category.RgbLight => p.variant == 1 ? new(dx + .75f, 1.35f) : new(dx + dh.x - .1f, dz + dh.y * .6f), _ => new(dx - dh.x + .14f, dz - .02f) }; tries.Add(pr);
            for (float r = .08f; r < 1.2f; r += .08f) for (int a = 0; a < 10; a++) tries.Add(pr + new Vector2(Mathf.Cos(a * .628f), Mathf.Sin(a * .628f)) * r);
            // İkinci monitör sığsın diye ilki yana kayar
            if (p.category == Category.Monitor && n == 1) { var first = items.First(i => i.p.category == Category.Monitor); float w = first.half.x + drag.half.x + .02f; if (w < dh.x * 2 - drag.half.x) { first.s.x = dx - w / 2; Apply(first); tries.Insert(0, new Vector2(dx + w / 2, first.s.z)); } }
            foreach (var t in tries) { Place(drag, t); if (Check(drag) == null) { Commit(); return true; } } Discard(); return false;
        }
        void Place(Item i, Vector2 t)
        {
            if (OnWall(i.p)) { i.s.x = Mathf.Clamp(t.x, -RoomX + i.half.x, RoomX - i.half.x); i.s.y = Mathf.Clamp(t.y, .8f, 2f); i.s.z = WallZ - .03f; } else if (OnFloor(i.p)) { i.s.x = t.x; i.s.y = 0; i.s.z = t.y; } else { i.s.x = t.x; i.s.z = t.y; i.s.y = DeskTop + (Flat(i.p) ? 0 : .001f); var m = i.p.category == Category.Webcam ? items.Where(x => x.p.category == Category.Monitor).OrderBy(x => new Vector2(x.s.x - t.x, x.s.z - t.y).sqrMagnitude).FirstOrDefault() : null; if (m != null && new Vector2(m.s.x - t.x, m.s.z - t.y).magnitude < .4f) { i.s.x = m.s.x; i.s.z = m.s.z + .01f; i.s.y = DeskTop + ModelUtil.LocalBounds(m.go).max.y - .012f; } } Apply(i);
        }
        float DeskTop => Desk == null ? .75f : ProductModels.DeskSizes[Mathf.Clamp(Desk.p.variant, 0, 3)].y;

        static Vector2 Half(Item i) { float r = i.s.rot * Mathf.Deg2Rad, c = Mathf.Abs(Mathf.Cos(r)), s = Mathf.Abs(Mathf.Sin(r)); return new Vector2(i.half.x * c + i.half.y * s, i.half.x * s + i.half.y * c); }
        string Check(Item i)
        {
            var h = Half(i); if (OnWall(i.p)) { foreach (var o in items) if (o != i && OnWall(o.p) && Mathf.Abs(o.s.x - i.s.x) < o.half.x + i.half.x && Mathf.Abs(o.s.y - i.s.y) < .3f) return Loc.T("Duvardaki başka bir ürünle çakışıyor."); return null; }
            if (OnFloor(i.p)) { if (Mathf.Abs(i.s.x) + h.x > RoomX || i.s.z + h.y > WallZ || i.s.z - h.y < RoomFront) return Loc.T("Odanın dışına taşıyor."); }
            else { var d = Desk; if (d == null) return Loc.T("Masa yok."); var dh = Half(d); if (Mathf.Abs(i.s.x - d.s.x) + h.x * .8f > dh.x || Mathf.Abs(i.s.z - d.s.z) + h.y * .8f > dh.y) return Loc.T("Masanın kenarından taşıyor."); }
            if (i.p.category == Category.Webcam && i.s.y > DeskTop + .1f) return null; foreach (var o in items)
            { if (o == i || OnWall(o.p) || OnFloor(o.p) != OnFloor(i.p) || Flat(o.p) != Flat(i.p) || o.p.category == Category.Webcam && o.s.y > DeskTop + .1f) continue; var oh = Half(o); float slack = OnFloor(i.p) ? .75f : 1; if (Mathf.Abs(o.s.x - i.s.x) < (oh.x + h.x) * slack && Mathf.Abs(o.s.z - i.s.z) < (oh.y + h.y) * slack) return Loc.F($"{o.p.Title} ile çakışıyor."); } return null;
        }

        void Commit() { Problem = null; if (isNew) job.items.Add(drag.s); Paint(drag, null); drag = null; isNew = false; GameEvents.Play("yerlestir"); Cables(); Changed?.Invoke(); }
        void Discard() { if (drag == null) return; items.Remove(drag); job.items.Remove(drag.s); Destroy(drag.go); drag = sel = null; isNew = false; Cables(); Changed?.Invoke(); }
        void CancelDrag() { if (drag == null) return; if (isNew) Discard(); else { Restore(); Paint(drag, null); drag = null; } }
        void Restore() { drag.s.x = lastGood.x; drag.s.y = lastGood.y; drag.s.z = lastGood.z; drag.s.rot = lastGood.w; Apply(drag); if (drag.p.category == Category.Desk) MoveChildren(); }
        public void RemoveSelected() { if (sel == null) return; if (sel.p.category == Category.Desk && items.Any(i => !OnFloor(i.p) && !OnWall(i.p))) { Problem = Loc.T("Önce masanın üzerindekileri kaldır."); GameEvents.Play("hata"); Changed?.Invoke(); return; } drag = sel; isNew = false; GameEvents.Play("birak"); Discard(); }
        public void RotateSelected() { var i = drag ?? sel; if (i == null || OnWall(i.p)) return; float old = i.s.rot; i.s.rot = (old + (OnFloor(i.p) ? 45 : 15)) % 360; if (i.p.category == Category.Desk) i.s.rot = (old + 90) % 360; Apply(i); if (drag == null && Check(i) is { } w) { i.s.rot = old; Apply(i); Problem = w; GameEvents.Play("hata"); } else GameEvents.Play("tik"); Changed?.Invoke(); }
        public void Tidy() { job.cableTidy = Mathf.Min(1, job.cableTidy + (Game.Upgrades.Has(EquipmentEffect.CableManage) ? .7f : .25f)); GameEvents.Play("fis"); Cables(); Changed?.Invoke(); }

        readonly Dictionary<Renderer, Material> orig = new();
        void Paint(Item i, Material m) { foreach (var r in i.go.GetComponentsInChildren<Renderer>()) { if (m) { if (!orig.ContainsKey(r)) orig[r] = r.sharedMaterial; r.sharedMaterial = m; } else if (orig.TryGetValue(r, out var o)) { r.sharedMaterial = o; orig.Remove(r); } } }
        readonly List<(Item i, Vector2 off)> children = new();
        void MoveChildren() { foreach (var (i, off) in children) { i.s.x = drag.s.x + off.x; i.s.z = drag.s.z + off.y; Apply(i); } }

        void Update()
        {
            if (Game.UI.Modal) return; bool ui = Game.UI.PointerOverUI; var ray = st.cam.ScreenPointToRay(GameInput.Pointer); if (GameInput.Rotate.WasPressedThisFrame()) RotateSelected(); if (GameInput.Delete.WasPressedThisFrame() && drag == null) RemoveSelected();
            if (drag == null)
            {
                if (ui || !GameInput.ClickDown) return; var it = Pick(ray); if (it == null) { sel = null; Changed?.Invoke(); return; }
                sel = drag = it; isNew = false; lastGood = new Vector4(it.s.x, it.s.y, it.s.z, it.s.rot); children.Clear(); if (it.p.category == Category.Desk) foreach (var c in items) if (!OnFloor(c.p) && !OnWall(c.p)) children.Add((c, new Vector2(c.s.x - it.s.x, c.s.z - it.s.z))); grab = Hit(ray, it, out var p0) ? new Vector3(it.s.x, it.s.y, it.s.z) - p0 : Vector3.zero; GameEvents.Play("cikar"); Changed?.Invoke(); return;
            }
            if (Hit(ray, drag, out var p)) { p += grab; Place(drag, OnWall(drag.p) ? new Vector2(p.x, p.y) : new Vector2(p.x, p.z)); if (drag.p.category == Category.Desk && !isNew) MoveChildren(); } var why = Check(drag); valid = why == null; if (Problem != why) { Problem = why; Changed?.Invoke(); } Paint(drag, valid ? okMat : badMat);
            if (GameInput.ClickHeld) return; if (valid && !ui) Commit(); else { GameEvents.Play("hata"); if (isNew) Discard(); else { Restore(); Paint(drag, null); drag = null; Cables(); } Problem = null; Changed?.Invoke(); }
        }
        Item Pick(Ray ray) => Physics.Raycast(ray, out var h, 60, 1 << Layers.Bench) ? items.Find(i => h.collider.transform.IsChildOf(i.go.transform)) : null;
        /// <summary>İmlecin altındaki eşyanın kaydı.</summary>
        public SetupItemState PickAt(Ray ray) => Pick(ray)?.s;
        bool Hit(Ray ray, Item i, out Vector3 p)
        {
            var o = transform.position; var pl = OnWall(i.p) ? new Plane(Vector3.back, o + Vector3.forward * WallZ) : new Plane(Vector3.up, o + Vector3.up * (OnFloor(i.p) ? 0 : DeskTop)); p = default; if (!pl.Raycast(ray, out float e)) return false; p = ray.GetPoint(e) - o; return true;
        }

        /// <summary>Masadaki cihazların kabloları; toplandıkça masanın arkasına çekilir.</summary>
        void Cables()
        {
            if (cables) Destroy(cables.gameObject); if (Desk == null) return; float tidy = Mathf.Clamp01(job.cableTidy + (items.Any(i => i.p.category == Category.CableKit) ? .35f : 0)); var b = new ModelBuilder("kablolar"); float back = Desk.s.z + Half(Desk).y; int k = 0;
            foreach (var i in items.Where(i => i.p.category is Category.Monitor or Category.Keyboard or Category.Mouse or Category.Speaker or Category.Microphone or Category.RgbLight && !OnWall(i.p))) { k++; if (tidy > .95f) continue; float y = DeskTop + .006f, wob = (1 - tidy) * .12f; b.body.Paint(ModelUtil.Hex("23262D"), .3f).Tube(new[] { new Vector3(i.s.x, y, i.s.z + i.half.y * .8f), new Vector3(i.s.x + wob * (k % 2 == 0 ? 1 : -1), y, Mathf.Lerp(i.s.z, back, .6f)), new Vector3(Mathf.Lerp(i.s.x, Desk.s.x + .4f, tidy), y, back - .02f), new Vector3(Mathf.Lerp(i.s.x + wob, Desk.s.x + .4f, tidy), .35f, back + .03f), new Vector3(Desk.s.x + .4f + wob * k * .5f, .01f, back - .02f - wob) }, .0045f, 6, 5); } var g = b.Create(Game.Art, transform, Layers.Bench); cables = g.transform;
        }
    }
}
