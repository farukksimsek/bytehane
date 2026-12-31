using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RigRepair
{
    /// <summary>Mağazaya yerleştirilmiş bir mobilya: model, çarpışma, raf içeriği ve etkileşim.</summary>
    public class FurnitureInstance : MonoBehaviour
    {
        public PlacedFurniture Data { get; private set; }
        public FurnitureDef Def { get; private set; }
        readonly List<GameObject> visuals = new(); readonly List<string> shown = new(); GameObject model; Interactable interact; BoxCollider box;

        public static Vector2Int Footprint(FurnitureDef d, int rot) => rot % 2 == 0 ? d.size : new Vector2Int(d.size.y, d.size.x);
        public static Vector3 WorldPos(FurnitureDef d, int x, int z, int rot) { var f = Footprint(d, rot); var p = new Vector3((x + f.x / 2f) * StoreManager.Cell, 0, (z + f.y / 2f) * StoreManager.Cell); p.y = Game.Store.FloorY(p); return p; }

        public void Setup(PlacedFurniture data, FurnitureDef def)
        {
            Data = data; Def = def; model = def.prefab ? Instantiate(def.prefab, transform) : FurnitureModels.Build(def.id, Game.Art).Create(Game.Art, transform); model.transform.localPosition = Vector3.zero; ModelUtil.SetLayer(gameObject, Layers.Furniture);
            if (def.kind != FurnitureKind.Rug && def.kind != FurnitureKind.WallDecor) { box = gameObject.AddComponent<BoxCollider>(); box.size = new Vector3(def.size.x * .5f - .04f, def.height, def.size.y * .5f - .04f); box.center = Vector3.up * def.height / 2; }
            while (data.slots.Count < def.slots) data.slots.Add(new ShelfSlot());
            if (def.Interactive) { interact = gameObject.AddComponent<Interactable>(); interact.labelHeight = Mathf.Max(1.2f, def.height + .15f); interact.StandPoint = () => FrontPoint; interact.radius = 1.25f; StationActions.Bind(this, interact); }
            ApplyTransform(); RefreshShelf();
        }

        public void ApplyTransform() { transform.SetPositionAndRotation(WorldPos(Def, Data.x, Data.z, Data.rot), Quaternion.Euler(0, Data.rot * 90, 0)); }

        /// <summary>Kullanıcının/müşterinin duracağı ön nokta. Kasada çalışan arkada durur.</summary>
        public Vector3 FrontPoint => transform.TransformPoint(new Vector3(0, 0, Def.kind == FurnitureKind.Counter ? Def.size.y * .25f + .42f : -(Def.size.y * .25f + .42f)));
        public Vector3 CustomerPoint => transform.TransformPoint(new Vector3(0, 0, -(Def.size.y * .25f + .45f)));
        public Vector3 SlotPoint(int i) { var p = i < Def.slotPositions.Length ? Def.slotPositions[i] : Vector3.zero; return transform.TransformPoint(new Vector3(p.x, 0, -(Def.size.y * .25f + .45f))); }

        public bool HasStock => Data.slots.Any(s => s.count > 0);
        public int EmptySlots => Data.slots.Count(s => s.count == 0);

        /// <summary>Raftaki ürün modellerini adetlere göre günceller; biten göz boş görünür.</summary>
        public void RefreshShelf()
        {
            if (Def.kind == FurnitureKind.DepotRack) { RefreshDepot(); return; }
            if (Def.kind != FurnitureKind.Shelf) return; var fit = FurnitureModels.SlotBox(Def.id);
            for (int i = 0; i < Data.slots.Count; i++)
            {
                while (visuals.Count <= i) { visuals.Add(null); shown.Add(""); }
                var s = Data.slots[i]; string key = s.count > 0 ? s.id + ":" + Mathf.Min(s.count, 3) : ""; if (shown[i] == key) continue;
                if (visuals[i]) Destroy(visuals[i]); visuals[i] = null; shown[i] = key; if (key == "" || i >= Def.slotPositions.Length) continue;
                var p = Game.Db.Product(s.id); if (!p) continue; var root = new GameObject(s.id); root.transform.SetParent(transform, false); root.transform.localPosition = Def.slotPositions[i]; ShelfDisplay.Fill(p, root.transform, fit, Mathf.Min(s.count, 3));
                ModelUtil.SetLayer(root, Layers.Furniture); visuals[i] = root;
            }
        }

        void RefreshDepot()
        {
            foreach (var v in visuals) if (v) Destroy(v); visuals.Clear(); shown.Clear(); if (Game.Inventory == null) return;
            int racks = Mathf.Max(1, Game.Store.Items.Count(i => i.Def.kind == FurnitureKind.DepotRack)); float fill = Mathf.Clamp01(Game.Inventory.DepotUsed / (float)Game.Inventory.DepotCapacity); int n = Mathf.CeilToInt(fill * 12);
            for (int i = 0; i < n; i++) { var g = WorldModels.CardboardBox(i * 7 + Data.uid).Create(Game.Art, transform, Layers.Furniture); g.transform.localPosition = new Vector3(-.68f + (i % 4) * .45f, .17f + (i / 4) * .57f, 0); g.transform.localRotation = Quaternion.Euler(0, (i * 37 % 14) - 7, 0); visuals.Add(g); }
        }
    }

    /// <summary>Bir ürünü verilen kutuya sığacak ölçekte sergiler.</summary>
    public static class ShelfDisplay
    {
        public static GameObject Create(ProductDef p, Transform parent, Vector3 box)
        {
            var root = new GameObject("sergi"); root.transform.SetParent(parent, false); bool small = p.category is Category.Cpu or Category.Ram or Category.Ssd or Category.Hdd;
            if (small) { var rb = ProductModels.RetailBox(p).Create(Game.Art, root.transform); Fit(rb, new Vector3(box.x, box.y, box.z - .03f), Vector3.zero, Quaternion.identity); var bb = ModelUtil.LocalBounds(root); var it = Make(p, root.transform); Fit(it, new Vector3(box.x * .36f, box.y * .42f, .03f), new Vector3(.01f, box.y * .34f, -.075f * rb.transform.localScale.z), p.category == Category.Ram ? Quaternion.Euler(0, 90, 90) : p.category == Category.Hdd ? Quaternion.Euler(-90, 0, 0) : Quaternion.identity, true); var h = it.transform.parent; float back = float.MinValue; foreach (var r in it.GetComponentsInChildren<Renderer>()) { var rbn = LocalZMax(r, root.transform); if (rbn > back) back = rbn; } h.localPosition += Vector3.back * (back - bb.min.z); /* kutunun camının önünde durur */ }
            else Fit(Make(p, root.transform), box, Vector3.zero, Rot(p.category));
            return root;
        }
        static float LocalZMax(Renderer r, Transform root) { var b = r.localBounds; float z = float.MinValue; for (int i = 0; i < 8; i++) z = Mathf.Max(z, root.InverseTransformPoint(r.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)))).z); return z; }
        /// <summary>
        /// Bir göze en çok n kopya dizer. Kopyalar yan yana, sığmazsa arka arkaya durur; birbirine ya da rafa girmez.
        /// Yer açmak için ürün biraz küçülebilir, yine sığmayan kopya gösterilmez.
        /// </summary>
        public static void Fill(ProductDef p, Transform root, Vector3 box, int n)
        {
            const float gap = .012f; var first = Create(p, root, box); var b = ModelUtil.LocalBounds(first); float fit = Mathf.Min(1, box.x / b.size.x, box.y / b.size.y, box.z / b.size.z), scale = fit; int cols = 1, show = 1;
            for (int want = n; want > 1 && show == 1; want--) for (float f = fit; f >= fit * .66f; f -= fit * .04f)
            {
                int c = Mathf.FloorToInt((box.x + gap) / (b.size.x * f + gap)), r = Mathf.FloorToInt((box.z + gap) / (b.size.z * f + gap)); if (c * r < want) continue; show = want; scale = f; cols = Mathf.Min(c, want); break;
            }
            int rows = Mathf.CeilToInt(show / (float)cols); float sx = b.size.x * scale + gap, sz = b.size.z * scale + gap;
            for (int k = 0; k < show; k++)
            {
                var g = k == 0 ? first : Object.Instantiate(first, root); int row = k / cols, inRow = Mathf.Min(cols, show - row * cols); g.transform.localScale = Vector3.one * scale;
                g.transform.localPosition = new Vector3((k % cols - (inRow - 1) / 2f) * sx, 0, (row - (rows - 1) / 2f) * sz) - new Vector3(b.center.x, b.min.y, b.center.z) * scale;
            }
        }
        public static GameObject Make(ProductDef p, Transform parent) => p.prefab ? Object.Instantiate(p.prefab, parent) : ProductModels.Create(p, Game.Art, parent);
        /// <summary>Ürünün en tanınır yüzünü öne çeviren duruş.</summary>
        public static Quaternion Rot(Category c) => c switch
        {
            Category.Gpu => Quaternion.Euler(90, 0, 0), Category.Case or Category.Prebuilt => Quaternion.Euler(0, 28, 0), Category.Keyboard or Category.Mousepad => Quaternion.Euler(-62, 0, 0), Category.Psu => Quaternion.Euler(-35, 25, 0),
            Category.Cooler => Quaternion.Euler(-70, 35, 0), Category.Mouse => Quaternion.Euler(-40, 25, 0), Category.Chair => Quaternion.Euler(0, 25, 0), Category.LedStrip => Quaternion.Euler(0, 0, 25), Category.Desk => Quaternion.Euler(0, 20, 0), Category.Headset => Quaternion.Euler(0, 28, 0), _ => Quaternion.identity
        };
        public static void Fit(GameObject g, Vector3 box, Vector3 baseCenter, Quaternion rot, bool centerY = false)
        {
            var wrap = g.transform; wrap.localPosition = Vector3.zero; wrap.localRotation = rot; wrap.localScale = Vector3.one; var holder = new GameObject("olcek"); holder.transform.SetParent(wrap.parent, false); wrap.SetParent(holder.transform, false);
            var b = ModelUtil.LocalBounds(holder); float s = Mathf.Min(box.x / Mathf.Max(.001f, b.size.x), Mathf.Min(box.y / Mathf.Max(.001f, b.size.y), box.z / Mathf.Max(.001f, b.size.z))); s = Mathf.Min(s, 4.5f);
            holder.transform.localScale = Vector3.one * s; holder.transform.localPosition = baseCenter - new Vector3(b.center.x, centerY ? b.center.y : b.min.y, b.center.z) * s;
        }
    }
}
