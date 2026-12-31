using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using static RigRepair.ModelUtil;

namespace RigRepair.EditorTools
{
    /// <summary>Beş sahneyi kurar: ana menü, mağaza ve üç iş istasyonu.</summary>
    public static class SceneBuilder
    {
        const string Dir = "Assets/Scenes/";
        public static readonly string[] Scenes = { Dir + "MainMenu/MainMenu.unity", Dir + "Shop/Shop.unity", Dir + "Workshop/Workshop.unity", Dir + "PCAssembly/PCAssembly.unity", Dir + "SetupDesign/SetupDesign.unity" };
        static GameDatabase db; static ArtLibrary art; static PanelSettings panel; static VolumeProfile volume;

        [MenuItem("RigRepair/2. Sahneleri Kur")]
        public static void BuildScenes()
        {
            db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/Resources/GameDatabase.asset"); art = db.art; panel = Panel(); volume = Volumes(); MainMenu(); Shop(); Workshop("Workshop", Hex("2F6F6A"), Hex("DCE9E6"), true); Workshop("PCAssembly", Hex("35507E"), Hex("DCE3F0"), false); Setup();
            var l = new List<EditorBuildSettingsScene>(); foreach (var s in Scenes) l.Add(new EditorBuildSettingsScene(s, true)); EditorBuildSettings.scenes = l.ToArray(); AssetDatabase.SaveAssets(); Debug.Log("[RigRepair] Sahneler hazır.");
        }

        static PanelSettings Panel()
        {
            const string path = "Assets/UI/RigRepairPanel.asset"; var p = AssetDatabase.LoadAssetAtPath<PanelSettings>(path); if (!p) { p = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(p, path); }
            p.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/UI/RigRepairTheme.tss"); p.scaleMode = PanelScaleMode.ScaleWithScreenSize; p.referenceResolution = new Vector2Int(1920, 1080); p.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight; p.match = .5f; p.clearColor = false; EditorUtility.SetDirty(p); if (!p.themeStyleSheet) throw new System.Exception("Arayüz teması yüklenemedi."); return p;
        }

        static VolumeProfile Volumes()
        {
            const string path = "Assets/Settings/Gorunum.asset"; ContentBuilder.Folder("Assets/Settings"); AssetDatabase.DeleteAsset(path); var v = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(v, path);
            T Add<T>() where T : VolumeComponent { var c = v.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, v); return c; }
            var t = Add<Tonemapping>(); t.mode.value = TonemappingMode.Neutral; var b = Add<Bloom>(); b.intensity.value = .45f; b.threshold.value = 1.05f; b.scatter.value = .62f; var c = Add<ColorAdjustments>(); c.postExposure.value = .12f; c.contrast.value = 8; c.saturation.value = 10; var g = Add<Vignette>(); g.intensity.value = .18f; g.smoothness.value = .5f; EditorUtility.SetDirty(v); return v;
        }

        static Camera Cam(string name, Color bg, float fov)
        {
            var g = new GameObject(name); var c = g.AddComponent<Camera>(); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = bg; c.fieldOfView = fov; c.nearClipPlane = .1f; c.farClipPlane = 160; var d = g.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; return c;
        }
        static Light Sun(float intensity, Vector3 euler) { var g = new GameObject("Gunes"); var l = g.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = intensity; l.color = Hex("FFF0D8"); l.shadows = LightShadows.Soft; l.shadowStrength = .72f; g.transform.rotation = Quaternion.Euler(euler); return l; }
        static void Ambient() { RenderSettings.skybox = null; RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = Hex("B9CBE0"); RenderSettings.ambientEquatorColor = Hex("B9B4AC"); RenderSettings.ambientGroundColor = Hex("7A7068"); RenderSettings.fog = false; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; }
        static void GlobalVolume() { var g = new GameObject("Gorunum"); var v = g.AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = volume; }
        static T System_<T>(Transform parent) where T : Component { var g = new GameObject(typeof(T).Name); if (parent) g.transform.SetParent(parent); return g.AddComponent<T>(); }

        static void MainMenu()
        {
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); Ambient(); GlobalVolume(); Sun(1.25f, new Vector3(44, 32, 0)); var cam = Cam("Kamera", Hex("E9DCC6"), 34); cam.gameObject.AddComponent<AudioListener>();
            var g = new GameObject("AnaMenu"); var ui = g.AddComponent<UIDocument>(); ui.panelSettings = panel; g.AddComponent<MainMenu>().cam = cam; EditorSceneManager.SaveScene(s, Path(0));
        }

        static void Shop()
        {
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); Ambient(); GlobalVolume(); Sun(1.4f, new Vector3(50, 25, 0));
            var cam = Cam("AnaKamera", Hex("BFD8E6"), 26); cam.tag = "MainCamera"; cam.gameObject.AddComponent<AudioListener>(); cam.gameObject.AddComponent<CameraController>(); new GameObject("GameManager").AddComponent<GameManager>(); var sys = new GameObject("Sistemler").transform;
            System_<AudioManager>(sys); System_<DayManager>(sys); System_<InventoryManager>(sys); System_<ProductManager>(sys); System_<EconomyManager>(sys); System_<ProgressionManager>(sys); System_<UpgradeManager>(sys); System_<EventManager>(sys); System_<JobManager>(sys); System_<InteractionManager>(sys); System_<RepairManager>(sys); System_<PCBuilderManager>(sys); System_<SetupDesignerManager>(sys);
            var store = System_<StoreManager>(null).transform; store.name = "Magaza"; System_<PlacementManager>(store); System_<CustomerManager>(store); System_<EmployeeManager>(store); var pl = new GameObject("Oyuncu"); pl.AddComponent<CharacterController>(); pl.AddComponent<PlayerController>();
            var g = new GameObject("Arayuz"); var ui = g.AddComponent<UIDocument>(); ui.panelSettings = panel; g.AddComponent<UIManager>(); EditorSceneManager.SaveScene(s, Path(1));
        }
        static string Path(int i) { ContentBuilder.Folder(System.IO.Path.GetDirectoryName(Scenes[i]).Replace('\\', '/')); return Scenes[i]; }

        static StationRoot Station(float x, Color bg, float fov)
        {
            var root = new GameObject("Istasyon"); root.transform.position = new Vector3(x, 0, 0); var st = root.AddComponent<StationRoot>(); var cam = Cam("Kamera", bg, fov); cam.transform.SetParent(root.transform, false); cam.depth = 1; st.cam = cam; var a = new GameObject("Nokta").transform; a.SetParent(root.transform, false); st.anchor = a; return st;
        }
        static void Glow(Transform p, Vector3 pos, string hex, float range, float power) { var g = new GameObject("Isik"); g.transform.SetParent(p, false); g.transform.localPosition = pos; var l = g.AddComponent<Light>(); l.type = LightType.Point; l.color = Hex(hex); l.range = range; l.intensity = power; l.shadows = LightShadows.None; }

        /// <summary>Tamir ve toplama tezgâhı. Birim desimetre: bilgisayar kasası orijinde durur, parça tepsisi sağdadır.</summary>
        static void Workshop(string name, Color mat, Color wall, bool repair)
        {
            int idx = repair ? 2 : 3; var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); Ambient(); var st = Station(repair ? 300 : 600, wall.Mul(.8f), 30); st.target = new Vector3(1.74f, 1.49f, .03f); st.distance = 18.4f; st.minDistance = 4; st.maxDistance = 24; st.yaw = -8; st.pitch = 15;
            var b = new ModelBuilder("ortam"); var k = b.body; Color oak = Hex("C69463"), dark = Hex("22262E"), steel = Hex("B9BEC6");
            k.Paint(oak, .35f).Box(1.5f, -.3f, .2f, 26, .6f, 11, .08f); for (int i = 0; i < 8; i++) k.Paint(oak.Mul(i % 2 == 0 ? .95f : 1.03f), .35f).Box(1.5f, .001f, -4.6f + i * 1.38f, 25.9f, .004f, 1.34f, 0);
            k.Paint(mat, .15f).Box(-.6f, .012f, -.2f, 6.2f, .02f, 5.6f, .008f); k.Paint(mat.Mul(1.35f), .15f); for (int i = 0; i < 11; i++) k.Box(-3.4f + i * .56f, .0235f, -.2f, .012f, .002f, 5.3f, 0); for (int i = 0; i < 10; i++) k.Box(-.6f, .0235f, -2.7f + i * .56f, 5.9f, .002f, .012f, 0);
            k.Paint(Hex("3A404C"), .3f).Box(5.95f, .012f, -1.3f, 6.7f, .02f, 7.2f, .008f); k.Paint(Hex("505868"), .3f).Box(5.95f, .06f, 2.35f, 6.7f, .12f, .1f, .03f).Box(5.95f, .06f, -4.95f, 6.7f, .12f, .1f, .03f).Box(2.6f, .06f, -1.3f, .1f, .12f, 7.4f, .03f).Box(9.3f, .06f, -1.3f, .1f, .12f, 7.4f, .03f);
            // Arka duvar: delikli pano ve aletler
            k.Paint(wall, .15f).Box(1.5f, 6, 6.2f, 44, 14, .3f, 0); k.Paint(Color.Lerp(mat, Color.white, .25f), .3f).Box(1.5f, 5.1f, 5.95f, 17, 6.4f, .16f, .05f); k.Paint(Color.Lerp(mat, Color.white, .25f).Mul(.72f), .2f); for (int x = 0; x < 32; x++) for (int y = 0; y < 12; y++) k.Box(-6.6f + x * .52f, 2.35f + y * .5f, 5.866f, .09f, .09f, .006f, 0);
            var hues = new[] { "E8833A", "D6493F", "F2C14E", "2BB3A3" }; for (int i = 0; i < 6; i++) { float x = -5.6f + i * .75f, len = 1.1f + i * .12f; k.Paint(Hex(hues[i % 4]), .5f).Capsule(new Vector3(x, 7f, 5.6f), new Vector3(x, 6.3f, 5.6f), .15f, .13f); k.Paint(steel, .8f, .8f).Cyl(new Vector3(x, 6.25f, 5.6f), new Vector3(x, 6.25f - len, 5.6f), .05f, .035f, 10); }
            k.Paint(dark, .5f).Torus(new Vector3(.3f, 6.1f, 5.7f), Vector3.forward, .55f, .12f, 36, 10); k.Paint(Hex("E8833A"), .4f).Torus(new Vector3(.3f, 6.1f, 5.62f), Vector3.forward, .38f, .07f, 36, 8); k.Paint(Hex("D6493F"), .5f).Capsule(new Vector3(2.2f, 5.2f, 5.6f), new Vector3(2.0f, 6.1f, 5.6f), .12f, .1f).Capsule(new Vector3(2.7f, 5.2f, 5.6f), new Vector3(2.9f, 6.1f, 5.6f), .12f, .1f); k.Paint(steel, .7f, .8f).Capsule(new Vector3(2.0f, 6.1f, 5.6f), new Vector3(2.55f, 7f, 5.6f), .09f, .05f).Capsule(new Vector3(2.9f, 6.1f, 5.6f), new Vector3(2.35f, 7f, 5.6f), .09f, .05f);
            for (int i = 0; i < 12; i++) { int c = i % 6, r = i / 6; k.Paint(Hex(hues[(i + r) % 4]), .4f).Box(4.6f + c * .95f, 5.2f + r * .85f, 5.55f, .86f, .72f, .7f, .07f); k.Paint(dark, .3f).Box(4.6f + c * .95f, 5.42f + r * .85f, 5.18f, .7f, .2f, .02f, .005f); }
            // Raf ve kutular
            k.Paint(oak.Mul(.85f), .3f).Box(5.5f, 3.75f, 5.2f, 7.4f, .18f, 1.6f, .04f); for (int i = 0; i < 5; i++) { k.Paint(i % 2 == 0 ? Hex("C8A27A") : Hex("B98F66"), .15f).Box(2.6f + i * 1.42f, 4.3f + (i % 3) * .05f, 5.2f, 1.2f, .95f + (i % 3) * .1f, 1.1f, .03f); k.Paint(Hex("EDE6DA"), .2f).Box(2.6f + i * 1.42f, 4.3f, 4.642f, .55f, .3f, .01f, 0); }
            // Masa lambası
            k.Paint(Hex("F2C14E"), .55f).Cyl(new Vector3(-5.6f, 0, 2.6f), new Vector3(-5.6f, .25f, 2.6f), .85f, .75f, 28).Capsule(new Vector3(-5.6f, .25f, 2.6f), new Vector3(-6.3f, 3.6f, 3), .1f).Capsule(new Vector3(-6.3f, 3.6f, 3), new Vector3(-4.1f, 5.9f, 1.4f), .1f).Push(new Vector3(-3.7f, 5.7f, 1.1f), -28, 0, 32).Lathe(new[] { new Vector2(.95f, -.45f), new Vector2(.5f, .4f), new Vector2(0, .5f) }, 28).Paint(Hex("FFE9BE"), .5f, 0, 3).Cyl(new Vector3(0, -.36f, 0), new Vector3(0, -.3f, 0), .8f, -1, 24, 0).Pop();
            if (repair) { k.Paint(Hex("2BB3A3"), .5f).Box(-5.2f, .28f, -.9f, 1.6f, .55f, 2.2f, .08f); k.Paint(Hex("B7F0C8"), .6f, 0, .9f).Box(-5.2f, .56f, -.35f, 1.2f, .02f, .7f, .01f); k.Paint(dark, .5f).Cyl(new Vector3(-5.2f, .55f, -1.35f), new Vector3(-5.2f, .66f, -1.35f), .3f, -1, 24); k.Paint(Hex("D6493F"), .4f).Tube(new[] { new Vector3(-4.9f, .3f, -2), new Vector3(-4.4f, .06f, -3), new Vector3(-3.7f, .06f, -3.5f) }, .05f); }
            else { k.Paint(Hex("EDE6DA"), .3f).Push(new Vector3(-5.4f, .03f, -1.1f), 0, 14, 0).Box(0, 0, 0, 2, .05f, 2.8f, .01f); k.Paint(Hex("35507E"), .3f); for (int i = 0; i < 8; i++) k.Box(-.1f, .03f, 1 - i * .27f, 1.4f, .006f, .05f, 0); k.Pop(); }
            k.Paint(Color.white, .7f).Lathe(new[] { new Vector2(0, 0), new Vector2(.38f, 0), new Vector2(.42f, .95f), new Vector2(.36f, .95f), new Vector2(.33f, .1f), new Vector2(0, .1f) }, 24).Paint(Hex("5A3825"), .8f);
            var env = b.Create(art, st.transform); env.name = "Ortam"; ContentBuilder.StoreMeshes(env, $"Assets/Art/Environment/{name}_mesh.asset"); Glow(st.transform, new Vector3(-2.6f, 5.6f, -1.6f), "FFE4B8", 13, 26); Glow(st.transform, new Vector3(6, 7.5f, -3.5f), "DCE8FF", 16, 30); EditorSceneManager.SaveScene(s, Path(idx));
        }

        /// <summary>Müşterinin odası; duvar z = 1,5 m.</summary>
        static void Setup()
        {
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); Ambient(); var st = Station(900, Hex("D9C7B4"), 34); st.target = new Vector3(.25f, .85f, .55f); st.distance = 4.9f; st.minDistance = 1.5f; st.maxDistance = 6.2f; st.yaw = -14; st.pitch = 24; st.maxYaw = 58; st.minPitch = 3; st.maxPitch = 65;
            var b = new ModelBuilder("oda"); var k = b.body; Color wall = Hex("D9E2E6"), trim = Hex("F4F1EA"); k.Paint(wall, .12f).Box(0, 1.35f, 1.58f, 4.7f, 2.9f, .16f, 0).Box(-2.28f, 1.35f, -.1f, .16f, 2.9f, 3.5f, 0); k.Paint(trim, .4f).Box(0, .06f, 1.485f, 4.4f, .12f, .03f, .008f).Box(-2.185f, .06f, -.1f, .03f, .12f, 3.3f, .008f);
            k.Paint(Hex("8FC3E8"), .7f, 0, .75f).Box(-2.19f, 1.5f, -.55f, .02f, 1.1f, 1.2f, 0); k.Paint(trim, .4f).Box(-2.17f, 2.08f, -.55f, .06f, .07f, 1.34f, .01f).Box(-2.17f, .92f, -.55f, .09f, .07f, 1.34f, .01f).Box(-2.17f, 1.5f, .1f, .06f, 1.2f, .07f, .01f).Box(-2.17f, 1.5f, -1.2f, .06f, 1.2f, .07f, .01f).Box(-2.17f, 1.5f, -.55f, .05f, 1.1f, .035f, .006f);
            k.Paint(Hex("E8B08A"), .08f).Cyl(new Vector3(.1f, .003f, .05f), new Vector3(.1f, .014f, .05f), 1.25f, -1, 56, .006f); k.Paint(Hex("F3D9BD"), .08f).Torus(new Vector3(.1f, .0145f, .05f), Vector3.up, 1.08f, .008f, 60, 5);
            var f = b.Textured(art.floorWood, "zemin"); f.Paint(Color.white, .45f).Box(0, -.05f, -.1f, 4.7f, .1f, 3.5f, 0); var env = b.Create(art, st.transform); env.name = "Oda"; ContentBuilder.StoreMeshes(env, "Assets/Art/Environment/SetupDesign_mesh.asset"); Glow(st.transform, new Vector3(.8f, 2.3f, -.6f), "FFE4C0", 6, 3.2f); Glow(st.transform, new Vector3(-1.5f, 1.6f, -.4f), "CFE6FF", 4, 1.1f); EditorSceneManager.SaveScene(s, Path(4));
        }
    }
}
