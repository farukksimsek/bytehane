using System.Collections.Generic;
using UnityEngine;

namespace Bytehane
{
    /// <summary>
    /// Yuvarlatılmış kutu, torna, boru ve halka gibi biçimlerden tek mesh üretir.
    /// Renk köşe renginde; parlaklık/metal/ışıma ikinci UV kanalında taşınır.
    /// </summary>
    public class MeshKit
    {
        readonly List<Vector3> v = new(), n = new();
        readonly List<Vector2> uv = new();
        readonly List<Color> c = new();
        readonly List<Vector4> m = new();
        readonly List<int> t = new();
        readonly Stack<Matrix4x4> stack = new();
        Matrix4x4 mx = Matrix4x4.identity;
        Color col = Color.white;
        Vector4 mat = new(.35f, 0, 0, 0);

        /// <summary>Face yüzeylerinin doku atlasındaki bölgesi.</summary>
        public Rect UvRect = new(0, 0, 1, 1);

        public bool IsEmpty => t.Count == 0;
        public int VertexCount => v.Count;

        public MeshKit Paint(Color color, float smooth = .35f, float metal = 0, float emit = 0)
        {
            col = color.linear; mat = new Vector4(smooth, metal, emit, 0); return this;
        }
        public MeshKit Push(Vector3 pos, Quaternion rot, Vector3 scale) { stack.Push(mx); mx *= Matrix4x4.TRS(pos, rot, scale); return this; }
        public MeshKit Push(Vector3 pos, float rx = 0, float ry = 0, float rz = 0) => Push(pos, Quaternion.Euler(rx, ry, rz), Vector3.one);
        public MeshKit Pop() { mx = stack.Pop(); return this; }

        int V(Vector3 p, Vector3 nn, Vector2 u)
        {
            v.Add(mx.MultiplyPoint3x4(p));
            n.Add(mx.inverse.transpose.MultiplyVector(nn).normalized);
            uv.Add(u); c.Add(col); m.Add(mat);
            return v.Count - 1;
        }

        void Tri(int a, int b, int d)
        {
            var fn = Vector3.Cross(v[b] - v[a], v[d] - v[a]);
            if (fn.sqrMagnitude < 1e-16f) return;
            if (Vector3.Dot(fn, n[a] + n[b] + n[d]) < 0) (b, d) = (d, b);
            t.Add(a); t.Add(b); t.Add(d);
        }
        void Quad(int a, int b, int d, int e) { Tri(a, b, d); Tri(a, d, e); }

        /// <summary>Kenarları yuvarlatılmış kutu. bevel = 0 ise keskin kenar.</summary>
        public MeshKit Box(Vector3 center, Vector3 size, float bevel = -1, int seg = 1)
        {
            Vector3 h = new(Mathf.Abs(size.x) / 2, Mathf.Abs(size.y) / 2, Mathf.Abs(size.z) / 2);
            float mn = Mathf.Min(h.x, Mathf.Min(h.y, h.z));
            float r = bevel < 0 ? mn * .18f : Mathf.Min(bevel, mn * .98f);
            for (int axis = 0; axis < 3; axis++)
                for (int side = -1; side <= 1; side += 2)
                {
                    int ua = (axis + 1) % 3, va = (axis + 2) % 3;
                    if (r < 1e-5f)
                    {
                        var nn = Vector3.zero; nn[axis] = side; int b0 = v.Count;
                        for (int i = 0; i < 4; i++)
                        {
                            var p = Vector3.zero; p[axis] = side * h[axis];
                            float a = i is 1 or 2 ? 1 : -1, b = i >= 2 ? 1 : -1; p[ua] = a * h[ua]; p[va] = b * h[va];
                            V(center + p, nn, new Vector2(a * .5f + .5f, b * .5f + .5f));
                        }
                        Quad(b0, b0 + 1, b0 + 2, b0 + 3); continue;
                    }
                    int cnt = seg * 2 + 2; int start = v.Count;
                    for (int j = 0; j < cnt; j++)
                        for (int i = 0; i < cnt; i++)
                        {
                            var p = Vector3.zero; p[axis] = side * h[axis]; p[ua] = Coord(i, seg, h[ua], r); p[va] = Coord(j, seg, h[va], r);
                            var inner = new Vector3(Mathf.Clamp(p.x, -h.x + r, h.x - r), Mathf.Clamp(p.y, -h.y + r, h.y - r), Mathf.Clamp(p.z, -h.z + r, h.z - r));
                            var nn = (p - inner).normalized;
                            V(center + inner + nn * r, nn, new Vector2(p[ua] / h[ua] * .5f + .5f, p[va] / h[va] * .5f + .5f));
                        }
                    for (int j = 0; j < cnt - 1; j++)
                        for (int i = 0; i < cnt - 1; i++)
                        { int a = start + j * cnt + i; Quad(a, a + 1, a + cnt + 1, a + cnt); }
                }
            return this;
        }
        static float Coord(int i, int seg, float h, float r) =>
            i <= seg ? -h + r * i / seg : h - r + r * (i - seg - 1) / seg;

        public MeshKit Box(float x, float y, float z, float sx, float sy, float sz, float bevel = -1) => Box(new Vector3(x, y, z), new Vector3(sx, sy, sz), bevel);

        /// <summary>Y ekseni etrafında profil döndürür. profile: (yarıçap, yükseklik)</summary>
        public MeshKit Lathe(IList<Vector2> profile, int segs = 20, bool smooth = false)
        {
            for (int k = 0; k < profile.Count - 1; k++)
            {
                Vector2 a = profile[k], b = profile[k + 1];
                if ((a - b).sqrMagnitude < 1e-12f) continue;
                Vector2 na = SegN(profile, k), nb = na;
                if (smooth)
                {
                    if (k > 0) na = (na + SegN(profile, k - 1)).normalized;
                    if (k < profile.Count - 2) nb = (nb + SegN(profile, k + 1)).normalized;
                }
                int s0 = v.Count;
                for (int i = 0; i <= segs; i++)
                {
                    float ang = i * Mathf.PI * 2 / segs, cs = Mathf.Cos(ang), sn = Mathf.Sin(ang);
                    V(new Vector3(cs * a.x, a.y, sn * a.x), new Vector3(cs * na.x, na.y, sn * na.x), new Vector2((float)i / segs, 0));
                    V(new Vector3(cs * b.x, b.y, sn * b.x), new Vector3(cs * nb.x, nb.y, sn * nb.x), new Vector2((float)i / segs, 1));
                }
                for (int i = 0; i < segs; i++) { int q = s0 + i * 2; Quad(q, q + 1, q + 3, q + 2); }
            }
            return this;
        }
        static Vector2 SegN(IList<Vector2> p, int k) { var d = (p[k + 1] - p[k]).normalized; return new Vector2(d.y, -d.x); }

        /// <summary>a'dan b'ye, uçları hafif pahlı silindir/koni.</summary>
        public MeshKit Cyl(Vector3 a, Vector3 b, float r0, float r1 = -1, int segs = 16, float bevel = -1)
        {
            if (r1 < 0) r1 = r0;
            float len = (b - a).magnitude; if (len < 1e-6f) return this;
            float bv = bevel < 0 ? Mathf.Min(Mathf.Max(r0, r1) * .15f, len * .2f) : bevel;
            Push(a, Quaternion.FromToRotation(Vector3.up, b - a), Vector3.one);
            Lathe(bv < 1e-5f
                ? new[] { new Vector2(0, 0), new Vector2(r0, 0), new Vector2(r1, len), new Vector2(0, len) }
                : new[] { new Vector2(0, 0), new Vector2(Mathf.Max(0, r0 - bv), 0), new Vector2(r0, bv), new Vector2(r1, len - bv), new Vector2(Mathf.Max(0, r1 - bv), len), new Vector2(0, len) }, segs);
            return Pop();
        }

        public MeshKit Ball(Vector3 center, Vector3 radius, int segs = 16, float from = -90, float to = 90)
        {
            int k = Mathf.Max(3, segs / 2); var p = new List<Vector2>();
            for (int i = 0; i <= k; i++) { float a = Mathf.Deg2Rad * Mathf.Lerp(from, to, (float)i / k); p.Add(new Vector2(Mathf.Max(0, Mathf.Cos(a)), Mathf.Sin(a))); }
            Push(center, Quaternion.identity, radius); Lathe(p, segs, true); return Pop();
        }
        public MeshKit Ball(Vector3 center, float r, int segs = 16) => Ball(center, Vector3.one * r, segs);

        public MeshKit Capsule(Vector3 a, Vector3 b, float r0, float r1 = -1, int segs = 14)
        {
            if (r1 < 0) r1 = r0;
            float len = (b - a).magnitude; var p = new List<Vector2>();
            for (int i = 0; i <= 5; i++) { float x = Mathf.Deg2Rad * (-90 + 18 * i); p.Add(new Vector2(Mathf.Cos(x) * r0, Mathf.Sin(x) * r0)); }
            for (int i = 0; i <= 5; i++) { float x = Mathf.Deg2Rad * (18 * i); p.Add(new Vector2(Mathf.Cos(x) * r1, len + Mathf.Sin(x) * r1)); }
            Push(a, Quaternion.FromToRotation(Vector3.up, len < 1e-5f ? Vector3.up : b - a), Vector3.one); Lathe(p, segs, true); return Pop();
        }

        public MeshKit Torus(Vector3 center, Vector3 axis, float R, float r, int segs = 28, int sides = 8)
        {
            Push(center, Quaternion.FromToRotation(Vector3.up, axis), Vector3.one);
            int s0 = v.Count;
            for (int i = 0; i <= segs; i++)
                for (int j = 0; j <= sides; j++)
                {
                    float a = i * Mathf.PI * 2 / segs, b = j * Mathf.PI * 2 / sides;
                    var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var nn = d * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                    V(d * R + nn * r, nn, new Vector2((float)i / segs, (float)j / sides));
                }
            for (int i = 0; i < segs; i++) for (int j = 0; j < sides; j++) { int q = s0 + i * (sides + 1) + j; Quad(q, q + 1, q + sides + 2, q + sides + 1); }
            return Pop();
        }

        /// <summary>Verilen noktalardan geçen yumuşak kablo.</summary>
        public MeshKit Tube(IList<Vector3> pts, float r, int sides = 7, int sub = 6)
        {
            var path = new List<Vector3>();
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector3 p0 = pts[Mathf.Max(0, i - 1)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(pts.Count - 1, i + 2)];
                for (int k = 0; k < sub; k++)
                {
                    float x = (float)k / sub;
                    path.Add(.5f * (2 * p1 + (p2 - p0) * x + (2 * p0 - 5 * p1 + 4 * p2 - p3) * x * x + (3 * p1 - p0 - 3 * p2 + p3) * x * x * x));
                }
            }
            path.Add(pts[pts.Count - 1]);
            Vector3 up = Vector3.up; int s0 = v.Count;
            for (int i = 0; i < path.Count; i++)
            {
                var dir = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                if (Mathf.Abs(Vector3.Dot(dir, up)) > .95f) up = Mathf.Abs(dir.x) < .8f ? Vector3.right : Vector3.forward;
                var side = Vector3.Cross(dir, up).normalized; up = Vector3.Cross(side, dir);
                for (int j = 0; j <= sides; j++)
                {
                    float a = j * Mathf.PI * 2 / sides; var nn = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                    V(path[i] + nn * r, nn, new Vector2((float)j / sides, i));
                }
            }
            for (int i = 0; i < path.Count - 1; i++) for (int j = 0; j < sides; j++) { int q = s0 + i * (sides + 1) + j; Quad(q, q + 1, q + sides + 2, q + sides + 1); }
            return this;
        }

        /// <summary>Ortası, sağ ve yukarı yön vektörleriyle tek yüzlü dikdörtgen (poster, ekran).</summary>
        public MeshKit Face(Vector3 center, Vector3 right, Vector3 up, bool doubleSided = false)
        {
            var nn = Vector3.Cross(up, right).normalized; Emit(nn); if (doubleSided) Emit(-nn); return this;
            void Emit(Vector3 k)
            {
                var q = UvRect;
                int a = V(center - right / 2 - up / 2, k, new Vector2(q.xMin, q.yMin)), b = V(center + right / 2 - up / 2, k, new Vector2(q.xMax, q.yMin));
                int d = V(center + right / 2 + up / 2, k, new Vector2(q.xMax, q.yMax)), e = V(center - right / 2 + up / 2, k, new Vector2(q.xMin, q.yMax));
                Quad(a, b, d, e);
            }
        }

        /// <summary>XZ düzleminde dışbükey çokgenden dik prizma.</summary>
        public MeshKit Prism(IList<Vector2> polygon, float y0, float y1)
        {
            int k = polygon.Count; Vector2 cen = Vector2.zero; foreach (var p in polygon) cen += p / k;
            for (int s = 0; s < 2; s++)
            {
                var nn = s == 0 ? Vector3.down : Vector3.up; float y = s == 0 ? y0 : y1;
                int cc = V(new Vector3(cen.x, y, cen.y), nn, Vector2.one * .5f), b0 = v.Count;
                foreach (var p in polygon) V(new Vector3(p.x, y, p.y), nn, p);
                for (int i = 0; i < k; i++) Tri(cc, b0 + i, b0 + (i + 1) % k);
            }
            for (int i = 0; i < k; i++)
            {
                Vector2 a = polygon[i], b = polygon[(i + 1) % k]; var mid = (a + b) / 2 - cen; var e = b - a; var nn = new Vector3(e.y, 0, -e.x).normalized;
                if (nn.x * mid.x + nn.z * mid.y < 0) nn = -nn;
                int q = V(new Vector3(a.x, y0, a.y), nn, Vector2.zero); V(new Vector3(b.x, y0, b.y), nn, Vector2.right); V(new Vector3(b.x, y1, b.y), nn, Vector2.one); V(new Vector3(a.x, y1, a.y), nn, Vector2.up);
                Quad(q, q + 1, q + 2, q + 3);
            }
            return this;
        }

        /// <summary>Başka bir kitin içeriğini dönüştürerek ekler.</summary>
        public MeshKit Append(MeshKit o, Vector3 pos, Quaternion rot, float scale)
        {
            int b0 = v.Count; var mt = mx * Matrix4x4.TRS(pos, rot, Vector3.one * scale);
            for (int i = 0; i < o.v.Count; i++) { v.Add(mt.MultiplyPoint3x4(o.v[i])); n.Add(mt.MultiplyVector(o.n[i]).normalized); uv.Add(o.uv[i]); c.Add(o.c[i]); m.Add(o.m[i]); }
            foreach (var i in o.t) t.Add(b0 + i);
            return this;
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetUVs(1, m); mesh.SetColors(c); mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
