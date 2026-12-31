using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace RigRepair
{
    /// <summary>Ana menü: yeni oyun, devam et, kayıt yuvaları, ayarlar, çıkış. Arkada küçük bir mağaza sahnesi döner.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class MainMenu : MonoBehaviour
    {
        public Camera cam; VisualElement root, panel, shade; Label version; string page = "ana", shopName = "Rig & Repair"; int overwrite = -1; float t; bool leaving; bool redraw;

        void Awake() { GameEvents.Reset(); Game.State = null; GameInput.Enable(); Time.timeScale = 1; }
        void Start()
        {
            var audio = GetComponent<AudioManager>(); if (!audio) audio = gameObject.AddComponent<AudioManager>(); audio.Init(); Diorama(); root = GetComponent<UIDocument>().rootVisualElement; root.Clear(); root.Cls("root menu"); Ui.ApplyFont(root); panel = Ui.Box("menu-panel"); shade = Ui.Box("shade").Ghost(); root.Add(panel); root.Add(version = Ui.Text("", "version")); root.Add(shade); Draw();
        }

        void Draw()
        {
            panel.Clear(); version.text = Loc.T("Sürüm ") + Application.version; int last = SaveManager.LastSlot(); panel.EnableInClassList("wide", page != "ana");
            if (page == "ana")
            {
                panel.With(Ui.Text("RIG & REPAIR", "logo"), Ui.Text(Loc.T("PC Store & Tech Simulator"), "logo-sub")); if (last >= 0) { var i = SaveManager.Info(last).state; panel.Add(Ui.Btn(Loc.T("Devam Et"), () => Load(last), "primary huge", "play")); panel.Add(Ui.Text(Loc.F($"{i.shopName} · {i.day}. gün · {Fmt.Money(i.money)}"), "muted menu-note")); }
                panel.With(Ui.Btn(Loc.T("Yeni Oyun"), () => Go("yuva"), "huge" + (last < 0 ? " primary" : ""), "plus"), Ui.Btn(Loc.T("Ayarlar"), () => { SettingsView.Reset(); Go("ayar"); }, "huge", "gear"), Ui.Btn(Loc.T("Oyundan Çık"), Application.Quit, "huge", "door")); var langs = Ui.Box("row menu-langs"); for (int i = 0; i < Loc.Codes.Length; i++) { int k = i; langs.Add(Ui.Btn(Loc.LangNames[i], () => { Loc.Set(k); redraw = true; }, "small pill" + (Loc.Index == i ? " on" : ""))); } panel.Add(langs); return;
            }
            panel.Add(Ui.Row(Ui.Btn("", () => { overwrite = -1; Go("ana"); }, "small", "back"), Ui.Text(page == "ayar" ? Loc.T("Ayarlar") : Loc.T("Kayıt yuvası seç"), "h1"))); if (page == "ayar") { panel.Add(SettingsView.Build(() => redraw = true)); return; }
            var name = new TextField { value = shopName, maxLength = 18 }.Cls("field"); name.RegisterValueChangedCallback(e => shopName = e.newValue); panel.Add(Ui.Box("setting", Ui.Text(Loc.T("Mağazanın adı"), "setting-name"), name));
            for (int i = 0; i < SaveManager.SlotCount; i++)
            {
                int k = i; var info = SaveManager.Info(i); var s = info.state; var c = Ui.Box("card slot-row", Ui.Box("num", Ui.Text((i + 1).ToString(), "h2")), Ui.Col(Ui.Text(s != null ? s.shopName : info.corrupt ? Loc.T("Kayıt okunamadı") : Loc.T("Boş yuva"), "h3"), Ui.Text(s != null ? Loc.F($"{s.day}. gün · Seviye {s.shopLevel} · {Fmt.Money(s.money)} · {s.savedAt}") : info.corrupt ? Loc.T("Dosya bozuk ve yedeği de açılamıyor.") : Loc.T("Yeni bir mağaza aç"), "muted")).Cls("grow"));
                if (overwrite == i) c.With(Ui.Text(Loc.T("Bu kayıt silinecek!"), "bad"), Ui.Btn(Loc.T("Vazgeç"), () => { overwrite = -1; Draw(); }, "small"), Ui.Btn(Loc.T("Sil ve başla"), () => New(k), "danger small")); else { if (s != null) c.Add(Ui.Btn(Loc.T("Yükle"), () => Load(k), "primary", "play")); c.Add(Ui.Btn(Loc.T("Yeni oyun"), () => { if (info.exists) { overwrite = k; Draw(); } else New(k); }, s == null ? "primary" : "", "plus")); } panel.Add(c);
            }
            panel.Add(Ui.Text(Loc.T("Kayıtlar bu bilgisayarda saklanır, internet gerekmez."), "muted"));
        }
        void Go(string p) { page = p; Draw(); }
        void New(int slot) { SaveManager.Delete(slot); Game.Slot = slot; Game.State = NewGame.Create(GameDatabase.Load(), string.IsNullOrWhiteSpace(shopName) ? "Rig & Repair" : shopName.Trim()); SaveManager.Save(slot, Game.State); StartCoroutine(Enter()); }
        void Load(int slot) { var s = SaveManager.Load(slot, out _); if (s == null) { Draw(); return; } Game.Slot = slot; Game.State = s; StartCoroutine(Enter()); }
        IEnumerator Enter() { if (leaving) yield break; leaving = true; shade.AddToClassList("on"); yield return new WaitForSecondsRealtime(.35f); SceneManager.LoadScene("Shop"); }

        void Update()
        {
            if (redraw && !GameInput.ClickHeld) { redraw = false; Draw(); } if (GameInput.Cancel.WasPressedThisFrame() && page != "ana") Go("ana"); if (!cam) return; t += Time.deltaTime; var target = new Vector3(-.75f, 1.05f, .7f); var rot = Quaternion.Euler(17 + Mathf.Sin(t * .21f) * 2, 16 + Mathf.Sin(t * .13f) * 9, 0); cam.transform.SetPositionAndRotation(target - rot * Vector3.forward * 6.6f, rot);
        }

        void Diorama()
        {
            var db = GameDatabase.Load(); var art = db.art; var rootT = new GameObject("vitrin").transform; var k = new MeshKit(); k.Paint(Color.white, .45f).Box(0, -.05f, 0, 14, .1f, 9, 0); Obj(k, art.floorWood); var w = new MeshKit(); w.Paint(ModelUtil.Hex("4E7F86"), .1f).Box(0, 2, 2.6f, 14, 4.2f, .15f, 0); Obj(w, art.wall); var tr = new MeshKit(); tr.Paint(ModelUtil.Hex("F4F1EA"), .3f).Box(0, .08f, 2.5f, 14, .16f, .04f, .006f); Obj(tr, art.main);
            void Obj(MeshKit m, Material mat) { var g = new GameObject("yuzey"); g.transform.SetParent(rootT); g.AddComponent<MeshFilter>().sharedMesh = m.Build("yuzey"); g.AddComponent<MeshRenderer>().sharedMaterial = mat; } GameObject F(string id, float x, float z, float r = 0, float y = 0) { var g = FurnitureModels.Build(id, art).Create(art, rootT); g.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0, r, 0)); return g; } void P(string id, float x, float y, float z, float r = 0) { var p = db.Product(id); if (!p) return; var g = ShelfDisplay.Make(p, rootT); g.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0, r, 0)); }
            foreach (var (id, x, z, r) in new[] { ("raf_oyun", 2.3f, 2.15f, 0f), ("bitki_buyuk", -3.6f, 1.9f, 0f), ("lambader", 3.85f, 1.7f, 0f), ("hali_yuvarlak", -.4f, .2f, 0f), ("neon", -.7f, 2.27f, 0f) }) F(id, x, z, r);
            var shelf = db.Furniture("raf_oyun"); var games = db.products.Where(p => p.category == Category.Game).ToList(); if (shelf) { var fit = FurnitureModels.SlotBox("raf_oyun"); for (int i = 0; i < shelf.slotPositions.Length && games.Count > 0; i++) { var h = new GameObject("goz").transform; h.SetParent(rootT); h.position = new Vector3(2.3f, 0, 2.15f) + shelf.slotPositions[i]; ShelfDisplay.Create(games[i % games.Count], h, fit); } }
            var desk = db.products.FirstOrDefault(p => p.category == Category.Desk && p.tone == Tone.Wood); float y = .75f; if (desk) { P(desk.id, -.9f, 0, 1.55f); y = ProductModels.DeskSizes[Mathf.Clamp(desk.variant, 0, 3)].y; } void Best(Category c, float x, float z, float r = 0) { var p = db.products.Where(q => q.category == c).OrderByDescending(q => q.rgb).ThenByDescending(q => q.quality).FirstOrDefault(); if (p) P(p.id, x, y, z, r); }
            Best(Category.Monitor, -1.0f, 1.72f); Best(Category.Keyboard, -1.05f, 1.36f); Best(Category.Mouse, -.7f, 1.36f); Best(Category.Speaker, -1.42f, 1.7f); var cs = db.Parts(Category.Case).OrderByDescending(c => c.rgb).FirstOrDefault(); if (cs) { var g = PartModels.FinishedPc(cs).Create(art, rootT); g.transform.localScale = Vector3.one * .1f; g.transform.SetPositionAndRotation(new Vector3(-.32f, y, 1.6f), Quaternion.Euler(0, 24, 0)); } var chair = db.products.FirstOrDefault(p => p.category == Category.Chair); if (chair) P(chair.id, -1.1f, 0, .55f, 205);
        }
    }
}
