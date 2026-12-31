using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RigRepair.EditorTools
{
    /// <summary>Kataloğu, materyalleri, modelleri, ikonları ve ses kütüphanesini proje dosyalarına yazar.</summary>
    public static class ContentBuilder
    {
        public const string Tex = "Assets/Art/Materials/Textures/", Mats = "Assets/Art/Materials/", Data = "Assets/ScriptableObjects/", Icons = "Assets/Art/UI/Icons/";

        [MenuItem("RigRepair/1. İçeriği Üret")]
        public static void BuildContent()
        {
            ImportSettings(); FontBuilder.Build(); var art = BuildArt(); var audio = BuildAudio(); var db = BuildData(art, audio); BuildPrefabs(db); BuildIcons(db); AssetDatabase.SaveAssets(); Debug.Log($"[RigRepair] İçerik hazır: {db.products.Count} ürün, {db.furniture.Count} mobilya, {db.faults.Count} arıza.");
        }

        public static void Folder(string path) { path = path.TrimEnd('/'); if (AssetDatabase.IsValidFolder(path)) return; Directory.CreateDirectory(path); AssetDatabase.Refresh(); }

        /// <summary>Varsa üzerine yazar; böylece GUID ve sahne bağlantıları korunur.</summary>
        public static T Save<T>(T obj, string path) where T : Object
        {
            Folder(Path.GetDirectoryName(path).Replace('\\', '/')); var old = AssetDatabase.LoadAssetAtPath<T>(path);
            if (old && old.GetType() == obj.GetType()) { string n = obj.name; EditorUtility.CopySerialized(obj, old); old.name = string.IsNullOrEmpty(n) ? Path.GetFileNameWithoutExtension(path) : n; EditorUtility.SetDirty(old); if (old != obj) Object.DestroyImmediate(obj); return old; }
            if (old) AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(obj, path); return obj;
        }

        // ---------------- İçe aktarma ----------------
        static void ImportSettings()
        {
            AssetDatabase.Refresh();
            foreach (var f in Directory.GetFiles(Tex, "*.png")) { var ti = (TextureImporter)AssetImporter.GetAtPath(f.Replace('\\', '/')); bool atlas = f.Contains("baskilar"); ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ti.mipmapEnabled = true; ti.wrapMode = f.Contains("zemin") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; ti.anisoLevel = 8; ti.filterMode = FilterMode.Trilinear; ti.maxTextureSize = atlas ? 4096 : 1024; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.npotScale = atlas ? TextureImporterNPOTScale.None : TextureImporterNPOTScale.ToNearest; ti.SaveAndReimport(); }
            foreach (var f in Directory.GetFiles("Assets/Audio", "*.wav", SearchOption.AllDirectories)) { var p = f.Replace('\\', '/'); var ai = (AudioImporter)AssetImporter.GetAtPath(p); bool music = p.Contains("/Music/"); ai.forceToMono = true; var s = ai.defaultSampleSettings; s.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = music || new FileInfo(f).Length > 300000 ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM; s.quality = .7f; ai.defaultSampleSettings = s; ai.SaveAndReimport(); }
        }

        // ---------------- Materyaller ----------------
        static ArtLibrary BuildArt()
        {
            Shader lit = Shader.Find("RigRepair/Lit"), tr = Shader.Find("RigRepair/Transparent"); if (!lit || !tr) throw new Exception("RigRepair gölgelendiricileri bulunamadı.");
            Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + n + ".png"); Material M(string n, Shader s, Action<Material> set) { var m = new Material(s) { name = n, enableInstancing = true }; set(m); return Save(m, Mats + n + ".mat"); }
            var a = ScriptableObject.CreateInstance<ArtLibrary>(); a.name = "ArtLibrary"; a.main = M("Ana", lit, m => { }); a.wall = M("Duvar", lit, m => m.SetFloat("_Smoothness", -.1f)); a.prints = M("Baskilar", lit, m => m.SetTexture("_BaseMap", T("baskilar_en"))); a.printsByLang = Loc.Codes.Select(c => T("baskilar_" + c)).ToArray(); a.screen = M("Ekran", lit, m => { m.SetTexture("_BaseMap", T("ekran")); m.SetFloat("_EmissionBoost", .9f); });
            a.floorWood = Floor("ZeminParke", "zemin_parke", .5f, .05f); a.floorTile = Floor("ZeminSeramik", "zemin_seramik", .5f, .25f); a.floorCarpet = Floor("ZeminHali", "zemin_hali", .5f, -.4f); a.floorConcrete = Floor("ZeminBeton", "zemin_beton", .25f, .3f); Material Floor(string n, string t, float uv, float sm) => M(n, lit, m => { m.SetTexture("_BaseMap", T(t)); m.SetFloat("_WorldUV", uv); m.SetFloat("_Smoothness", sm); });
            a.glass = M("Cam", tr, m => { m.SetColor("_BaseColor", new Color(.72f, .88f, .95f, .13f)); m.SetFloat("_Fresnel", .55f); }); a.ghost = M("Onizleme", tr, m => { m.SetColor("_BaseColor", new Color(.35f, 1, .5f, .45f)); m.SetFloat("_Fresnel", .3f); }); a.dust = M("Toz", tr, m => { m.SetColor("_BaseColor", new Color(.62f, .58f, .52f, .9f)); m.SetFloat("_VertexTint", 1); }); return Save(a, Data + "Settings/ArtLibrary.asset");
        }

        static AudioLibrary BuildAudio()
        {
            var a = ScriptableObject.CreateInstance<AudioLibrary>(); a.name = "AudioLibrary"; foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" })) { var c = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g)); a.entries.Add(new AudioLibrary.Entry { id = c.name, clip = c, volume = c.name == "ambiyans" ? .5f : c.name == "fan_dongu" ? .35f : 1 }); }
            a.entries.Sort((x, y) => string.CompareOrdinal(x.id, y.id)); return Save(a, Data + "Settings/AudioLibrary.asset");
        }

        // ---------------- Veri ----------------
        static GameDatabase BuildData(ArtLibrary art, AudioLibrary audio)
        {
            var db = ScriptableObject.CreateInstance<GameDatabase>(); db.name = "GameDatabase"; db.art = art; db.audio = audio; var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(Data + "Settings/GameConfig.asset"); db.config = cfg ? cfg : Save(ScriptableObject.CreateInstance<GameConfig>(), Data + "Settings/GameConfig.asset");
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var p in Catalog.Products()) { string path = Data + (p.IsPart ? "PCComponents/" : "Products/") + p.id + ".asset"; var old = AssetDatabase.LoadAssetAtPath<ProductDef>(path); if (old) { p.prefab = old.prefab; p.icon = old.icon; p.icons = old.icons; } db.products.Add(Save(p, path)); }
                foreach (var c in Catalog.Customers()) db.customers.Add(Save(c, Data + "Customers/" + c.id + ".asset")); foreach (var f in Catalog.Faults()) db.faults.Add(Save(f, Data + "Jobs/" + f.id + ".asset")); foreach (var e in Catalog.Expansions()) db.expansions.Add(Save(e, Data + "Upgrades/genisletme_" + e.id + ".asset")); foreach (var e in Catalog.Equipment()) db.equipment.Add(Save(e, Data + "Upgrades/" + e.id + ".asset")); foreach (var s in Catalog.Suppliers()) db.suppliers.Add(Save(s, Data + "Suppliers/" + s.id + ".asset"));
                foreach (var f in Catalog.Furniture()) { string path = Data + "Furniture/" + f.id + ".asset"; var old = AssetDatabase.LoadAssetAtPath<FurnitureDef>(path); if (old) { f.prefab = old.prefab; f.icon = old.icon; f.icons = old.icons; } db.furniture.Add(Save(f, path)); }
                foreach (var e in Catalog.Events(id => db.products.Find(p => p.id == id))) db.events.Add(Save(e, Data + "Events/" + e.id + ".asset"));
            }
            finally { AssetDatabase.StopAssetEditing(); }
            return Save(db, "Assets/Resources/GameDatabase.asset");
        }

        // ---------------- Modeller ve prefablar ----------------
        static void BuildPrefabs(GameDatabase db)
        {
            foreach (var p in db.products) { string sub = p.IsPart ? "Components" : CategoryInfo.Group(p.category) switch { CategoryGroup.Computers => "Computers", CategoryGroup.Games => "Products", _ => "Accessories" }; p.prefab = Prefab(ProductModels.Create(p, db.art), $"Assets/Art/{sub}/{p.id}_mesh.asset", $"Assets/Prefabs/Products/{p.id}.prefab"); EditorUtility.SetDirty(p); }
            foreach (var f in db.furniture) { f.prefab = Prefab(FurnitureModels.Build(f.id, db.art).Create(db.art), $"Assets/Art/Furniture/{f.id}_mesh.asset", $"Assets/Prefabs/{(f.Interactive && f.kind != FurnitureKind.Shelf ? "Machines" : "Furniture")}/{f.id}.prefab"); EditorUtility.SetDirty(f); }
        }

        public static GameObject Prefab(GameObject go, string meshPath, string prefabPath)
        {
            Folder(Path.GetDirectoryName(meshPath).Replace('\\', '/')); Folder(Path.GetDirectoryName(prefabPath).Replace('\\', '/')); StoreMeshes(go, meshPath); var pf = PrefabUtility.SaveAsPrefabAsset(go, prefabPath); Object.DestroyImmediate(go); return pf;
        }
        public static void StoreMeshes(GameObject go, string path)
        { Folder(path.Substring(0, path.LastIndexOf('/') + 1));
            AssetDatabase.DeleteAsset(path); var bag = ScriptableObject.CreateInstance<MeshBag>(); bag.name = Path.GetFileNameWithoutExtension(path); AssetDatabase.CreateAsset(bag, path);
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh && !AssetDatabase.Contains(mf.sharedMesh)) { AssetDatabase.AddObjectToAsset(mf.sharedMesh, bag); bag.meshes.Add(mf.sharedMesh); }
            EditorUtility.SetDirty(bag); AssetDatabase.SaveAssetIfDirty(bag);
        }

        // ---------------- İkonlar ----------------
        [MenuItem("RigRepair/İkonları Yeniden Çiz")] public static void IconsOnly() { BuildIcons(AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/Resources/GameDatabase.asset")); AssetDatabase.SaveAssets(); }
        static void BuildIcons(GameDatabase db)
        {
            Folder(Icons); const int N = 256; RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.72f, .76f, .84f); RenderSettings.ambientEquatorColor = new Color(.62f, .6f, .58f); RenderSettings.ambientGroundColor = new Color(.42f, .4f, .38f);
            var rt = new RenderTexture(N * 2, N * 2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; var cg = new GameObject("ikon_kamera"); var cam = cg.AddComponent<Camera>(); cam.enabled = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear; cam.fieldOfView = 22; cam.targetTexture = rt; cam.cullingMask = 1 << Layers.Thumb; cam.allowHDR = false; cam.nearClipPlane = .01f; cam.farClipPlane = 60;
            var lg = new GameObject("ikon_isik"); var li = lg.AddComponent<Light>(); li.type = LightType.Directional; li.intensity = 1.35f; li.color = new Color(1, .96f, .9f); li.transform.rotation = Quaternion.Euler(42, 34, 0); li.cullingMask = 1 << Layers.Thumb; var paths = new List<(Object o, string p)>();
            void Shot(Object def, string id, GameObject prefab, Vector3 view, float zoom)
            {   // Üzerinde baskı (yazı) olan ürünlerin simgesi her dilde ayrı çizilir.
                if (!prefab.GetComponentsInChildren<Renderer>(true).Any(r => r.sharedMaterials.Contains(db.art.prints))) { Draw(def, id, prefab, view, zoom); return; }
                for (int l = 0; l < Loc.Codes.Length; l++) { db.art.prints.SetTexture("_BaseMap", db.art.printsByLang[l]); Draw(def, l == 0 ? id : id + "_" + Loc.Codes[l], prefab, view, zoom); } db.art.prints.SetTexture("_BaseMap", db.art.printsByLang[0]);
            }
            void Draw(Object def, string id, GameObject prefab, Vector3 view, float zoom)
            {
                var g = Object.Instantiate(prefab); g.transform.position = new Vector3(0, 500, 0); ModelUtil.SetLayer(g, Layers.Thumb); foreach (var l in g.GetComponentsInChildren<Light>()) l.enabled = false; var b = ModelUtil.LocalBounds(g); var rot = Quaternion.Euler(view.x, view.y, 0); float ex = 0, ey = 0;
                for (int i = 0; i < 8; i++) { var c = Quaternion.Inverse(rot) * Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)); ex = Mathf.Max(ex, Mathf.Abs(c.x)); ey = Mathf.Max(ey, Mathf.Abs(c.y)); }
                float dist = Mathf.Max(ex, ey) / Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) * 1.08f / zoom + b.extents.magnitude * .55f; cam.transform.SetPositionAndRotation(g.transform.position + b.center - rot * Vector3.forward * dist, rot); cam.Render();
                var old = RenderTexture.active; var small = RenderTexture.GetTemporary(N, N, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(rt, small); RenderTexture.active = small; var t = new Texture2D(N, N, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, N, N), 0, 0); t.Apply(); RenderTexture.active = old; RenderTexture.ReleaseTemporary(small);
                File.WriteAllBytes(Icons + id + ".png", t.EncodeToPNG()); Object.DestroyImmediate(t); Object.DestroyImmediate(g); paths.Add((def, Icons + id + ".png"));
            }
            foreach (var p in db.products) { bool flat = p.category is Category.Motherboard or Category.Cpu or Category.Ssd or Category.Hdd or Category.Fan or Category.Ram or Category.Game or Category.GameCode; Shot(p, p.id, p.prefab, p.category switch { Category.Ram => new Vector3(12, 62, 0), Category.Keyboard or Category.Mousepad or Category.Mouse => new Vector3(52, 24, 0), Category.Gpu => new Vector3(-32, 28, 0), _ when flat => new Vector3(14, 24, 0), _ => new Vector3(20, 32, 0) }, 1); }
            foreach (var f in db.furniture) Shot(f, f.id, f.prefab, f.kind == FurnitureKind.Rug ? new Vector3(58, 25, 0) : f.kind == FurnitureKind.WallDecor ? new Vector3(8, 18, 0) : new Vector3(24, 32, 0), 1);
            Object.DestroyImmediate(cg); Object.DestroyImmediate(lg); rt.Release(); AssetDatabase.Refresh();
            foreach (var (o, p) in paths) { var ti = (TextureImporter)AssetImporter.GetAtPath(p); if (!ti.alphaIsTransparency || ti.wrapMode != TextureWrapMode.Clamp) { ti.alphaIsTransparency = true; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = 256; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.SaveAndReimport(); } var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p); int li2 = Array.FindIndex(Loc.Codes, c => p.EndsWith("_" + c + ".png")); if (o is ProductDef pd) { if (li2 < 0) { pd.icon = t; pd.icons = null; } else (pd.icons ??= new Texture2D[Loc.Codes.Length])[li2] = t; } else if (o is FurnitureDef fd) { if (li2 < 0) { fd.icon = t; fd.icons = null; } else (fd.icons ??= new Texture2D[Loc.Codes.Length])[li2] = t; } EditorUtility.SetDirty(o); }
        }
    }
}
