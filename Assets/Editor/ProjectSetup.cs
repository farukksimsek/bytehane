using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RigRepair.EditorTools
{
    /// <summary>Proje ayarları, URP kalite seviyeleri, tek tuşla kurulum ve Windows build.</summary>
    public static class ProjectSetup
    {
        const string Dir = "Assets/Settings/"; public const string BuildPath = "Build/RigRepair/RigRepair.exe";

        [MenuItem("RigRepair/0. Her Şeyi Kur (ayar + içerik + sahneler)")] public static void All() { Settings(); ContentBuilder.BuildContent(); SceneBuilder.BuildScenes(); }

        [MenuItem("RigRepair/Sahneleri Yenile ve Build Al")] public static void Rebuild() { ContentBuilder.BuildContent(); SceneBuilder.BuildScenes(); Build(); }
        [MenuItem("RigRepair/Proje Ayarlarını Uygula")]
        public static void Settings()
        {
            PlayerSettings.companyName = "farukksimsek"; PlayerSettings.productName = "Rig & Repair"; PlayerSettings.bundleVersion = "1.1.0"; PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.resizableWindow = true; PlayerSettings.runInBackground = true; PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); var ih = ps.FindProperty("activeInputHandler"); if (ih != null) ih.intValue = 1; ps.ApplyModifiedPropertiesWithoutUndo();
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]); var ly = tm.FindProperty("layers"); foreach (var (i, n) in new[] { (Layers.Floor, "Zemin"), (Layers.Furniture, "Mobilya"), (Layers.Character, "Karakter"), (Layers.Wall, "Duvar"), (Layers.Bench, "Tezgah"), (Layers.Thumb, "Yardimci") }) ly.GetArrayElementAtIndex(i).stringValue = n; tm.ApplyModifiedPropertiesWithoutUndo();
            Pipelines(); AssetDatabase.SaveAssets(); Debug.Log("[RigRepair] Proje ayarları uygulandı.");
        }

        static void Pipelines()
        {
            ContentBuilder.Folder(Dir); var low = Pipeline("Dusuk", .8f, 1, 1024, 1, 22, false, false); var mid = Pipeline("Orta", 1, 2, 2048, 2, 32, true, true); var high = Pipeline("Yuksek", 1, 4, 4096, 4, 45, true, true); GraphicsSettings.defaultRenderPipeline = high;
            var qs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]); var arr = qs.FindProperty("m_QualitySettings"); arr.arraySize = 3; var names = new[] { "Düşük", "Orta", "Yüksek" }; var rps = new[] { low, mid, high };
            for (int i = 0; i < 3; i++) { var q = arr.GetArrayElementAtIndex(i); q.FindPropertyRelative("name").stringValue = names[i]; q.FindPropertyRelative("customRenderPipeline").objectReferenceValue = rps[i]; Set(q, "vSyncCount", 1); Set(q, "anisotropicTextures", i == 0 ? 0 : 1); Set(q, "globalTextureMipmapLimit", 0); Set(q, "textureQuality", 0); }
            qs.FindProperty("m_CurrentQuality").intValue = 2; var per = qs.FindProperty("m_PerPlatformDefaultQuality"); if (per != null) for (int i = 0; i < per.arraySize; i++) per.GetArrayElementAtIndex(i).FindPropertyRelative("second").intValue = 2; qs.ApplyModifiedPropertiesWithoutUndo();
            static void Set(SerializedProperty q, string n, int v) { var p = q.FindPropertyRelative(n); if (p != null) p.intValue = v; }
        }

        static UniversalRenderPipelineAsset Pipeline(string name, float scale, int msaa, int shadow, int cascades, float dist, bool soft, bool ao)
        {
            string rp = Dir + "URP_" + name + "_Renderer.asset", ap = Dir + "URP_" + name + ".asset"; var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rp);
            if (!rd)
            {
                rd = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(rd, rp); rd.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                if (ao)
                {
                    var f = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>(); f.name = "Ortam Gölgesi"; AssetDatabase.AddObjectToAsset(f, rd); rd.rendererFeatures.Add(f); var fs = new SerializedObject(f); void F(string n, float v) { var p = fs.FindProperty("m_Settings." + n); if (p == null) return; if (p.propertyType == SerializedPropertyType.Float) p.floatValue = v; else if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v > 0; else p.intValue = (int)v; }
                    F("Intensity", 1.6f); F("Radius", .22f); F("DirectLightingStrength", .3f); F("Falloff", 60); F("Downsample", name == "Orta" ? 1 : 0); fs.ApplyModifiedPropertiesWithoutUndo(); var so = new SerializedObject(rd); so.Update(); AssetDatabase.TryGetGUIDAndLocalFileIdentifier(f, out _, out long id); var map = so.FindProperty("m_RendererFeatureMap"); map.arraySize = 1; map.GetArrayElementAtIndex(0).longValue = id; so.ApplyModifiedPropertiesWithoutUndo();
                }
                rd.renderingMode = RenderingMode.ForwardPlus; EditorUtility.SetDirty(rd);
            }
            var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(ap); if (!a) { a = UniversalRenderPipelineAsset.Create(rd); AssetDatabase.CreateAsset(a, ap); }
            var s = new SerializedObject(a); void I(string n, int v) { var p = s.FindProperty(n); if (p == null) { Debug.LogWarning("URP alanı yok: " + n); return; } if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v > 0; else p.intValue = v; }
            I("m_SupportsHDR", 1); I("m_MSAA", msaa); s.FindProperty("m_RenderScale").floatValue = scale; I("m_MainLightShadowmapResolution", shadow); s.FindProperty("m_ShadowDistance").floatValue = dist; I("m_ShadowCascadeCount", cascades); I("m_SoftShadowsSupported", soft ? 1 : 0); I("m_SoftShadowQuality", name == "Yuksek" ? 3 : 2); I("m_AdditionalLightShadowsSupported", 0); s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(a); return a;
        }

        public static void FontAndBuild() { FontBuilder.Build(); Build(); }
        [MenuItem("RigRepair/3. Windows Build Al")]
        public static void Build()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(BuildPath)); var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = SceneBuilder.Scenes, locationPathName = BuildPath, target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
            Debug.Log($"[RigRepair] Build: {r.summary.result}, {r.summary.totalErrors} hata, {r.summary.totalSize / 1048576} MB, {r.summary.totalTime.TotalSeconds:0} sn"); if (r.summary.result != BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(3);
        }
    }
}
