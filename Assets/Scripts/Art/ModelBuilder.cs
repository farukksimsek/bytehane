using System.Collections.Generic;
using UnityEngine;

namespace RigRepair
{
    /// <summary>Gövde + cam + dokulu yüzeyler + hareketli alt parçalardan oluşan bir model kurar.</summary>
    public class ModelBuilder
    {
        public readonly string name;
        public readonly MeshKit body = new(), glass = new();
        readonly List<(MeshKit kit, Material mat, string name)> extra = new();
        readonly List<(ModelBuilder b, Vector3 pos, Quaternion rot)> children = new();
        readonly List<(string name, Vector3 pos, Color color, float range, float intensity)> lights = new();

        public ModelBuilder(string name) { this.name = name; }
        public MeshKit Textured(Material mat, string childName = "yuzey") { var k = new MeshKit(); extra.Add((k, mat, childName)); return k; }
        public ModelBuilder Child(string childName, Vector3 pos, Quaternion? rot = null)
        {
            var b = new ModelBuilder(childName); children.Add((b, pos, rot ?? Quaternion.identity)); return b;
        }
        public void Light(Vector3 pos, Color color, float range, float intensity) => lights.Add(("isik", pos, color, range, intensity));

        public GameObject Create(ArtLibrary art, Transform parent = null, int layer = 0)
        {
            var go = new GameObject(name) { layer = layer };
            if (parent) go.transform.SetParent(parent, false);
            if (!body.IsEmpty) Attach(go, body, art.main, name);
            if (!glass.IsEmpty) Attach(Sub(go, "cam"), glass, art.glass, name + "_cam").shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var e in extra) if (!e.kit.IsEmpty) Attach(Sub(go, e.name), e.kit, e.mat, name + "_" + e.name);
            foreach (var ch in children)
            {
                var g = ch.b.Create(art, go.transform, layer); g.transform.localPosition = ch.pos; g.transform.localRotation = ch.rot;
            }
            foreach (var l in lights)
            {
                var g = Sub(go, l.name); g.transform.localPosition = l.pos;
                var li = g.AddComponent<Light>(); li.type = LightType.Point; li.color = l.color; li.range = l.range; li.intensity = l.intensity; li.shadows = LightShadows.None;
            }
            return go;
        }

        static GameObject Sub(GameObject p, string n) { var g = new GameObject(n) { layer = p.layer }; g.transform.SetParent(p.transform, false); return g; }
        static MeshRenderer Attach(GameObject go, MeshKit kit, Material mat, string meshName)
        {
            go.AddComponent<MeshFilter>().sharedMesh = kit.Build(meshName);
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; return r;
        }
    }

    public static class ModelUtil
    {
        public static Color Hex(string h) => ColorUtility.TryParseHtmlString("#" + h, out var c) ? c : Color.magenta;
        public static Color Mul(this Color c, float k) => new(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), c.a);

        public static Bounds LocalBounds(GameObject go)
        {
            var root = go.transform; bool any = false; Bounds b = default;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh) continue;
                var mb = mf.sharedMesh.bounds; var mt = root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var p = mt.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            return b;
        }

        public static void SetLayer(GameObject go, int layer) { foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer; }
        public static void Tint(GameObject go, Material m)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { var a = r.sharedMaterials; for (int i = 0; i < a.Length; i++) a[i] = m; r.sharedMaterials = a; }
        }
    }

    public static class Layers
    {
        public const int Floor = 8, Furniture = 9, Character = 11, Wall = 12, Bench = 13, Thumb = 14;
        public const int NavMask = (1 << Floor) | (1 << Furniture) | (1 << Wall);
    }
}
