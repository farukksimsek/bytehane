using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace RigRepair
{
    /// <summary>
    /// Oyunu sanal fare ve klavyeyle baştan sona oynayan duman testi. Yalnızca
    /// "RigRepair.exe -rigrepair-test KLASÖR [-rigrepair-part gez,satis,tamir1,tamir2,topla,setup,kayit]" ile çalışır; kayıtları ve ekran görüntülerini o klasöre yazar, oyuncunun kayıtlarına dokunmaz.
    /// </summary>
    public class AutoPlay : MonoBehaviour
    {
        string dir, only = ""; Mouse mouse; Keyboard keys; readonly List<string> log = new(); int fails, shot; Vector2 pos;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-rigrepair-test"); if (i < 0 || i + 1 >= a.Length) return;
            var g = new GameObject("OtomatikOyun"); DontDestroyOnLoad(g); var p = g.AddComponent<AutoPlay>(); p.dir = a[i + 1]; int k = Array.IndexOf(a, "-rigrepair-part"); if (k > 0 && k + 1 < a.Length) p.only = a[k + 1]; int l = Array.IndexOf(a, "-rigrepair-lang"); if (l > 0 && l + 1 < a.Length) Loc.Set(Array.IndexOf(Loc.Codes, a[l + 1]), false); Loc.Mark = a.Contains("-rigrepair-mark"); if (a.Contains("-rigrepair-video")) p.StartCoroutine(p.Film()); Directory.CreateDirectory(p.dir); SaveManager.Folder = Path.Combine(p.dir, "saves"); Application.runInBackground = true;
        }

        // ---------------- Araçlar ----------------
        void Note(string s) { log.Add($"[{Time.realtimeSinceStartup:000.0}] {s}"); File.WriteAllLines(Path.Combine(dir, "sonuc.txt"), log); }
        void Check(string name, bool ok, string extra = "") { if (!ok) fails++; Note((ok ? "GEÇTİ  " : "KALDI  ") + name + (extra == "" ? "" : "  → " + extra)); }
        /// <summary>Tanıtım videosu için saniyede 30 kare kaydeder; kareler.txt ffmpeg'in concat listesidir.</summary>
        IEnumerator Film()
        {
            yield return null; var d = Path.Combine(dir, "kare"); Directory.CreateDirectory(d); float last = -1; int n = 0; using var w = new StreamWriter(Path.Combine(d, "kareler.txt")) { AutoFlush = true };
            while (true)
            {
                yield return new WaitForEndOfFrame(); float now = Time.realtimeSinceStartup; if (last >= 0 && now - last < .031f) continue; if (n > 0) w.WriteLine(FormattableString.Invariant($"duration {now - last:0.0000}")); last = now;
                var t = ScreenCapture.CaptureScreenshotAsTexture(); var name = $"{n++:00000}.jpg"; var raw = t.EncodeToJPG(92); Destroy(t); _ = System.Threading.Tasks.Task.Run(() => File.WriteAllBytes(Path.Combine(d, name), raw)); w.WriteLine($"file '{name}'");
            }
        }
        IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); Audit(n); ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"{++shot:00}_{n}.png")); yield return null; yield return null; }
        // ---- Yazı denetimi: her görünen yazı ölçülür, harfleri yazı tipinde aranır ve ekrandaki pikselleri denetlenir ----
        int texts; readonly HashSet<string> told = new();
        static bool Vis(VisualElement e) { if (e.panel == null) return false; for (var v = e; v != null; v = v.parent) if (v.resolvedStyle.display == DisplayStyle.None || v.resolvedStyle.visibility == Visibility.Hidden || v.resolvedStyle.opacity < .2f) return false; return true; }
        void Audit(string where)
        {
            var doc = FindAnyObjectByType<UIDocument>(); if (!doc) return; var root = doc.rootVisualElement; VisualElement scope = Game.UI && Game.UI.Top != null ? Game.UI.Top : root; var tex = ScreenCapture.CaptureScreenshotAsTexture(); var pr = root.panel.visualTree.worldBound; float kx = tex.width / pr.width, ky = tex.height / pr.height;
            void Bad(string why, string text) { if (told.Add(why + text)) Check($"Yazı ({where})", false, $"{why}: “{text}”"); }
            foreach (var e in scope.Query<TextElement>().ToList())
            {
                string s = e.text; if (string.IsNullOrWhiteSpace(s) || !Vis(e)) continue; texts++; var r = e.worldBound; if (r.width < 3 || r.height < 6 || !Ui.Measures(e)) { Bad("boyutsuz", s); continue; }
                if (Loc.Mark && !s.Contains(Loc.Marker) && s.Count(char.IsLetter) > 2) Bad("çevrilmemiş", s); foreach (char c in s) if (c > ' ' && c != Loc.Marker && !Ui.Font.HasCharacter(c, true, true)) { Bad("harf yok " + c, s); break; }
                for (var p = e.parent; p != null; p = p.parent) if (p.ClassListContains("pcard") || p.ClassListContains("fcard")) { var q = p.worldBound; if (r.xMax > q.xMax - 4 || r.yMax > q.yMax) Bad("karttan taşıyor", s); break; }
                if (e.parent.ClassListContains("row")) foreach (var o in e.parent.Children()) if (o != e && o is TextElement ot && !string.IsNullOrEmpty(ot.text) && Vis(o) && o.worldBound.Overlaps(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2))) Bad("yan yazıyla çakışıyor", s);
                var cr = e.contentRect; bool nowrap = e.resolvedStyle.whiteSpace is WhiteSpace.NoWrap or WhiteSpace.Pre; var m = nowrap ? e.MeasureTextSize(s, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined) : e.MeasureTextSize(s, cr.width + .6f, VisualElement.MeasureMode.AtMost, 0, VisualElement.MeasureMode.Undefined); if (m.x > cr.width + 3 || m.y > cr.height + 6) Bad($"sığmıyor {m.x:0}x{m.y:0} > {cr.width:0}x{cr.height:0}", s);
                var clip = r; for (var p = e.parent; p != null; p = p.parent) if (p is ScrollView view) { var q = view.contentViewport.worldBound; clip = Rect.MinMaxRect(Mathf.Max(clip.xMin, q.xMin), Mathf.Max(clip.yMin, q.yMin), Mathf.Min(clip.xMax, q.xMax), Mathf.Min(clip.yMax, q.yMax)); } if (clip.width < r.width - 2 || clip.height < r.height - 2 || r.xMin < 0 || r.yMin < 0 || r.xMax > pr.width || r.yMax > pr.height) continue;
                float lo = 9, hi = -9; int x0 = (int)(r.xMin * kx), x1 = (int)(r.xMax * kx), y0 = (int)(tex.height - r.yMax * ky), y1 = (int)(tex.height - r.yMin * ky); for (int y = y0; y < y1; y += 1) for (int x = x0; x < x1; x += 1) { float g = tex.GetPixel(x, y).grayscale; if (g < lo) lo = g; if (g > hi) hi = g; } if (hi - lo < .1f) Bad($"görünmüyor (kontrast {hi - lo:0.00}, {r.xMin:0},{r.yMin:0} {r.width:0}x{r.height:0}, pencere altı {scope.worldBound.yMax:0}, kap {e.parent.worldBound.yMin:0}-{e.parent.worldBound.yMax:0})", s);
            }
            foreach (var b in scope.Query<Button>().ToList()) if (Vis(b) && b.worldBound.width > 4 && string.IsNullOrWhiteSpace(b.text) && !b.Query<Label>().ToList().Any(l => !string.IsNullOrWhiteSpace(l.text)) && b.childCount == 0) Bad("boş düğme", b.name + string.Join(".", b.GetClasses()));
            Destroy(tex);
        }
        /// <summary>Bir penceredeki sekmelerin hepsini tek tek açıp yazılarını denetler.</summary>
        IEnumerator Tabs(string name)
        {
            var seen = new HashSet<string>(); for (int guard = 0; guard < 40; guard++) { var top = Game.UI.Top; if (top == null) yield break; var t = top.Query<Button>().ToList().FirstOrDefault(b => Vis(b) && b.enabledInHierarchy && (b.ClassListContains("tab") || b.ClassListContains("pill")) && seen.Add(string.Join("|", b.Query<Label>().ToList().Select(l => l.text)) + b.text)); if (t == null) yield break; var sv = t.GetFirstAncestorOfType<ScrollView>(); if (sv != null) { sv.ScrollTo(t); yield return null; } yield return UiClick(t); yield return W(.12f); yield return new WaitForEndOfFrame(); Audit(name + "/" + seen.Last()); yield return Bottom(name + "/" + seen.Last()); }
        }
        /// <summary>Kaydırılan listeleri en alta indirir; son satır tam görünmeli ve yazıları çizilmeli.</summary>
        IEnumerator Bottom(string name)
        {
            VisualElement scope = Game.UI && Game.UI.Top != null ? Game.UI.Top : Root; bool any = false; foreach (var sv in scope.Query<ScrollView>().ToList()) { if (!Vis(sv) || sv.mode == ScrollViewMode.Horizontal || sv.contentContainer.worldBound.height <= sv.contentViewport.worldBound.height + 2) continue; sv.scrollOffset = new Vector2(0, 99999); any = true; }
            if (!any) yield break; yield return null; yield return null; yield return new WaitForEndOfFrame(); foreach (var sv in scope.Query<ScrollView>().ToList()) if (Vis(sv) && sv.mode != ScrollViewMode.Horizontal && sv.contentContainer.worldBound.yMax > sv.contentViewport.worldBound.yMax + 3) if (told.Add("alt" + name)) Check($"Liste sonuna kadar iniyor ({name})", false, $"{sv.contentContainer.worldBound.yMax:0} > {sv.contentViewport.worldBound.yMax:0}"); if (scope != Root) foreach (var sv in scope.Query<ScrollView>().ToList()) if (Vis(sv) && sv.contentViewport.worldBound.yMax > scope.worldBound.yMax + 1 && told.Add("taş" + name)) Check($"Liste pencerenin içinde ({name})", false); Audit(name + " (alt)");
        }
        IEnumerator TextTest()
        {
            var s = Game.State; Game.UI.Show(new PauseWindow()); yield return W(.25f); yield return Shot("mola"); CloseWindows(); Game.UI.Show(new HelpWindow()); yield return W(.25f); yield return Shot("kontroller"); CloseWindows(); Game.UI.Show(new SettingsWindow()); yield return W(.25f); yield return Shot("oyun_ayarlari"); yield return Bottom("ayarlar"); yield return Shot("ayarlar_alt"); CloseWindows();
            for (int pass = 0; pass < 2; pass++)
            {
                if (pass == 1) { s.shopLevel = 9; s.reputation = 85; s.money += 3000000; s.day = 30; GameEvents.RaiseProgress(); foreach (var e in Game.Db.expansions.OrderBy(e => e.order)) Game.Upgrades.Buy(e); foreach (var t in new[] { JobType.Repair, JobType.Build, JobType.Setup }) NewJob(t); var c0 = s.candidates.FirstOrDefault(); if (c0 != null) Game.Employees.Hire(c0); yield return W(.5f); }
                foreach (var t in new[] { "ozet", "urunler", "stok", "tedarik", "isler", "gelisim", "finans", "personel", "magaza" }) { Game.UI.OpenManagement(t); yield return W(.25f); yield return Shot($"{t}_{pass}"); yield return Bottom(t); yield return Tabs(t); } CloseWindows();
            }
            foreach (var shelf in Game.Store.Shelves.ToList()) { Game.UI.Show(new ShelfWindow(shelf)); yield return W(.2f); yield return new WaitForEndOfFrame(); Audit("raf"); CloseWindows(); }
            Game.UI.BeginDecor(); yield return W(.4f); foreach (var g in new[] { "Raf ve vitrin", "Tezgâh ve masa", "Dekor", "Halı", "Duvar" }) { yield return Btn(g, true); yield return Shot("dekor"); } Game.UI.EndDecor(); Check("Yazı denetimi çalıştı", texts > 500, texts + " yazı");
        }
        /// <summary>Oyunun gerçek (test dışı) kayıt klasörü: yaz, oku, sil. Oyuncunun yuvalarına dokunmaz.</summary>
        void LocalSave()
        {
            var keep = SaveManager.Folder; int last = PlayerPrefs.GetInt("lastSlot", -1); try { SaveManager.Folder = null; string p = SaveManager.PathOf(97); bool local = p.Replace('\\', '/').StartsWith(Application.persistentDataPath) && p.Contains("LocalLow"); bool ok = SaveManager.Save(97, Game.State) && File.Exists(p) && SaveManager.Load(97, out _) is { } g && g.money == Game.State.money; SaveManager.Delete(97); Check("Gerçek kayıt klasörü bu bilgisayarda ve yazılabiliyor", ok && local, SaveManager.Dir); } finally { SaveManager.Folder = keep; PlayerPrefs.SetInt("lastSlot", last); }
        }
        static WaitForSecondsRealtime W(float s) => new(s);
        IEnumerator Until(Func<bool> f, float max) { float t = 0; while (!f() && t < max) { t += Time.unscaledDeltaTime; yield return null; } }

        void Send(bool left = false, bool right = false, float scroll = 0) { var s = new MouseState { position = pos, scroll = new Vector2(0, scroll) }; if (left) s = s.WithButton(MouseButton.Left); if (right) s = s.WithButton(MouseButton.Right); InputSystem.QueueStateEvent(mouse, s); }
        IEnumerator Move(Vector2 p) { pos = p; Send(); yield return null; yield return null; }
        IEnumerator Click(Vector2 p) { yield return Move(p); Send(true); yield return null; yield return null; Send(); yield return null; yield return null; }
        IEnumerator Drag(Vector2 a, Vector2 b, float time = .35f) { yield return Move(a); Send(true); yield return null; yield return null; for (float t = 0; t < 1; t += Time.unscaledDeltaTime / time) { pos = Vector2.Lerp(a, b, t); Send(true); yield return null; } pos = b; Send(true); yield return W(.12f); Send(); yield return null; yield return null; }
        IEnumerator Hold(Vector2 p, Func<bool> until, float max) { yield return Move(p); Send(true); yield return null; yield return Until(until, max); Send(); yield return null; yield return null; }
        IEnumerator Press(Key k, float s = .06f) { InputSystem.QueueStateEvent(keys, new KeyboardState(k)); yield return W(s); InputSystem.QueueStateEvent(keys, new KeyboardState()); yield return null; yield return null; }
        IEnumerator Scroll(float dir1, int n) { for (int i = 0; i < n; i++) { Send(false, false, dir1); yield return null; Send(); yield return null; } }

        static VisualElement Root => FindAnyObjectByType<UIDocument>().rootVisualElement;
        static Vector2 ScreenOf(VisualElement e) { var c = e.worldBound.center; var pr = e.panel.visualTree.worldBound; return new Vector2(c.x / pr.width * Screen.width, Screen.height - c.y / pr.height * Screen.height); }
        static bool Shown(VisualElement e) { if (e.panel == null || !e.enabledInHierarchy || e.worldBound.width < 2) return false; for (var v = e; v != null; v = v.parent) if (v.resolvedStyle.display == DisplayStyle.None) return false; return true; }
        static Button FindButton(string text, bool exact = false) { text = Loc.T(text); var l = Root.Query<Button>().ToList(); l.Reverse(); bool M(string s) => exact ? s == text : s.Contains(text); return l.FirstOrDefault(b => Shown(b) && (M(b.text ?? "") || b.Query<Label>().ToList().Any(x => M(x.text ?? "")))); }
        /// <summary>Pencere odaktayken gerçek fare girdisi; değilse (UI Toolkit odaksız pencerede girdiyi yok sayar) aynı noktaya panel olayı. İkisi de üstünü örten bir öğe varsa ıskalar.</summary>
        IEnumerator UiClick(VisualElement e)
        {
            if (Application.isFocused) { yield return Click(ScreenOf(e)); yield break; }
            yield return Move(ScreenOf(e)); if (e.panel == null) yield break; var at = e.worldBound.center; var hit = e.panel.Pick(at); if (hit == null || hit != e && !e.Contains(hit)) { Check("Düğmenin üstü açık", false, hit?.ToString() ?? "boş"); yield break; }
            void Fire(EventType t) { var ie = new Event { type = t, mousePosition = at, button = 0, clickCount = 1 }; if (t == EventType.MouseDown) { using var d = PointerDownEvent.GetPooled(ie); d.target = hit; hit.SendEvent(d); } else { using var u = PointerUpEvent.GetPooled(ie); u.target = hit; hit.SendEvent(u); } }
            Fire(EventType.MouseDown); yield return null; if (hit.panel != null) Fire(EventType.MouseUp); yield return null;
        }
        IEnumerator Btn(string text, bool exact = false)
        {
            Button b = null; yield return Until(() => (b = FindButton(text, exact)) != null, 3); if (b == null) { Check($"“{text}” düğmesi bulundu", false); yield break; }
            var sv = b.GetFirstAncestorOfType<ScrollView>(); if (sv != null) { sv.ScrollTo(b); yield return null; yield return null; } yield return W(.05f); if (b.panel == null) b = FindButton(text, exact); if (b != null) yield return UiClick(b); yield return W(.25f);
        }
        static void CloseWindows() => Game.UI.CloseAll();

        // ---------------- Senaryo ----------------
        IEnumerator Start()
        {
            Application.logMessageReceived += (m, st, t) => { if (t is LogType.Exception or LogType.Error or LogType.Assert) { fails++; Note("HATA  " + m + " | " + (st ?? "").Split('\n').FirstOrDefault(x => x.Contains("RigRepair"))); } };
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; foreach (var d in InputSystem.devices.ToArray()) if (d is Pointer or Keyboard) InputSystem.DisableDevice(d); mouse = InputSystem.AddDevice<Mouse>("TestFare"); keys = InputSystem.AddDevice<Keyboard>("TestKlavye"); mouse.MakeCurrent(); keys.MakeCurrent(); pos = new Vector2(Screen.width / 2f, 40); Send(); AudioListener.volume = 0;
            yield return W(1.5f); Note($"Ekran {Screen.width}x{Screen.height}, {SystemInfo.graphicsDeviceName}, kalite {QualitySettings.names[QualitySettings.GetQualityLevel()]}"); yield return Shot("ana_menu");
            yield return Btn("Ayarlar"); yield return Shot("ayarlar"); yield return Press(Key.Escape); yield return Btn("Yeni Oyun"); yield return Shot("kayit_yuvasi"); yield return Btn("Yeni oyun"); yield return Until(() => Game.Manager && Game.Manager.Ready, 20); Check("Yeni oyun mağazayı açtı", Game.Manager && Game.Manager.Ready); if (!Game.Manager) { Finish(); yield break; } yield return W(1.2f); yield return Shot("magaza");

            var want = only.Split(','); bool On(string p) => only == "" || want.Contains(p);
            if (On("gez")) { yield return Part("Yürüyüş ve kamera", WalkTest()); yield return Part("Raf ve stok", ShelfTest()); yield return Part("Tedarik ve yönetim", ManageTest()); }
            if (On("raflar")) yield return Part("Raf sergisi", DisplayTest());
            if (On("satis")) { if (only != "") foreach (var f in Game.Store.Shelves.ToList()) Game.Inventory.AutoFill(f); yield return Part("Müşteri ve satış", CustomerTest()); }
            if (On("tamir1")) yield return Part("Tamir 1", RepairTest("badram", "badgpu", "dust")); if (On("tamir2")) yield return Part("Tamir 2", RepairTest("drypaste", "badssd", "deadpsu", "badfan")); if (On("tamir3")) yield return Part("Tamir 3", RepairTest2("malware", "loosegpu", "singleram", "slowdisk", "weakpsu"));
            if (On("topla")) yield return Part("PC toplama", BuildTest()); if (On("setup")) yield return Part("Setup", SetupTest()); if (On("yazi")) yield return Part("Yazılar", TextTest()); if (On("dekor")) yield return Part("Fareyle dekorasyon", DecorTest()); if (On("personel")) { yield return Part("Personel", StaffTest()); yield return Part("Ardışık günler", DaysTest()); } if (On("kayit")) { yield return Part("Genişletme ve dekor", GrowthTest()); yield return Part("Gün sonu ve kayıt", SaveTest()); } Finish();
        }
        IEnumerator Part(string n, IEnumerator e)
        {
            Note("=== " + n); var st = new Stack<IEnumerator>(); st.Push(e);
            while (st.Count > 0) { object cur = null; bool more; try { more = st.Peek().MoveNext(); if (more) cur = st.Peek().Current; } catch (Exception ex) { Check(n + " bölümü tamamlandı", false, ex.GetType().Name + ": " + ex.Message + " " + ex.StackTrace?.Split('\n').FirstOrDefault()); break; } if (!more) { st.Pop(); continue; } if (cur is IEnumerator inner and not CustomYieldInstruction) { st.Push(inner); continue; } yield return cur; }
            Send(); Time.timeScale = 1; if (Game.UI) { CloseWindows(); } if (Game.Manager && Game.Manager.InStation) { Game.Manager.ExitStation(); yield return Until(() => !Game.Manager.InStation, 6); } yield return W(.3f);
        }
        void Finish() { Check("Bütün metinlerin çevirisi var (" + Loc.Code + ")", Loc.Missing.Count == 0, string.Join(" | ", Loc.Missing)); Note($"Denetlenen yazı: {texts}"); Note(fails == 0 ? "SONUÇ: HEPSİ GEÇTİ" : $"SONUÇ: {fails} SORUN"); Application.Quit(fails == 0 ? 0 : 1); }

        IEnumerator WalkTest()
        {
            var pl = Game.Player.transform; var a = pl.position; yield return Press(Key.W, .7f); float d = Vector3.Distance(a, pl.position); Check("WASD ile yürüyor", d > .8f, $"{d:0.00} m"); foreach (var k in new[] { Key.A, Key.S, Key.D, Key.W }) { yield return Press(k, 1.8f); var p = pl.position; Check($"{k} yönünde sınırda duruyor", p.x > -10 && p.x < 30 && p.z > -3.4f && p.z < 8.1f && p.y > -.1f && (p.z < .3f || p.x > -.1f && p.x < 10.1f), p.ToString("0.0")); }
            pl.GetComponent<CharacterController>().enabled = false; pl.position = new Vector3(14, .05f, -1.5f); pl.GetComponent<CharacterController>().enabled = true; yield return Press(Key.W, 2); yield return Press(Key.A, 1.5f); Check("Mağaza dışında arsaya girilemiyor, düşülmüyor", pl.position.z < .3f && pl.position.y > -.1f, pl.position.ToString("0.0")); pl.GetComponent<CharacterController>().enabled = false; pl.position = new Vector3(5, .05f, 3); pl.GetComponent<CharacterController>().enabled = true;
            var c = Game.Camera; yield return Move(new Vector2(Screen.width * .5f, Screen.height * .5f)); float z0 = c.Distance; yield return Scroll(1, 12); yield return W(.8f); float z1 = c.Distance; yield return Shot("yakin"); yield return Scroll(-1, 3); float mid = c.Distance; yield return W(.8f); float settle = c.Distance; yield return Scroll(-1, 30); yield return W(1.2f); float z2 = c.Distance; yield return Shot("uzak"); Check("Tekerlek yakınlaştırıyor", z1 < z0 - 2, $"{z0:0.0} → {z1:0.0}"); Check("Tekerlek uzaklaştırıyor", z2 > z0 + 2, $"{z2:0.0}"); Check("Zoom yumuşak", mid > z1 && mid < settle - .1f, $"{z1:0.0} → ara {mid:0.0} → {settle:0.0}"); c.SetZoom(Game.Cfg.startDistance); yield return W(.8f);
        }

        IEnumerator ShelfTest()
        {
            var shelf = Game.Store.Items.First(i => i.Def.id == "raf_oyun"); yield return WalkClick(shelf); Check("Rafa tıklayınca raf ekranı açıldı", Game.UI.Top is ShelfWindow, Game.UI.Top?.GetType().Name); int before = Game.Inventory.OnShelves("game_01"); yield return Btn("Otomatik doldur"); yield return Shot("raf"); Check("Depodan rafa ürün geçti", Game.Inventory.OnShelves("game_01") > before, Game.Inventory.OnShelves("game_01") + " adet"); yield return Press(Key.Escape); foreach (var f in Game.Store.Items.Where(i => i.Def.kind == FurnitureKind.Shelf)) Game.Inventory.AutoFill(f); yield return W(.3f); Check("Raf doluyken ürünler görünüyor", shelf.HasStock);
        }
        /// <summary>Her rafı kabul ettiği bütün ürünlerle doldurur; ürünler gözünün dışına, rafın tahtasına ya da birbirine girmemeli. Yakından görüntü alır.</summary>
        IEnumerator DisplayTest()
        {
            var cc = Game.Camera; var cam = cc.Cam; int n = 0, bad = 0; foreach (var id in new[] { "ada_raf", "vitrin", "platform" }) { var d = Game.Db.Furniture(id); if (Spot(d, true, out int sx, out int sz)) Game.Placement.Place(d, sx, sz, 0); else Note("  yer yok: " + id); } cc.enabled = false; yield return null;
            foreach (var f in Game.Store.Shelves.ToList())
            {
                var all = Game.Db.products.Where(p => f.Def.Accepts(p.category) && (f.Def.id == "platform" || f.Def.id == "vitrin" || p.category != Category.Prebuilt)).OrderBy(p => p.category).ToList(); int per = f.Data.slots.Count; cam.transform.position = f.transform.TransformPoint(new Vector3(-.5f, 2.3f, -3f)); cam.transform.LookAt(f.transform.position + Vector3.up * .95f);
                for (int page = 0; page * per < all.Count; page++)
                {
                    for (int i = 0; i < per; i++) { var sl = f.Data.slots[i]; int k = page * per + i; sl.id = k < all.Count ? all[k].id : ""; sl.count = k < all.Count ? (i % 3 == 2 ? 2 : 3) : 0; } f.RefreshShelf(); yield return null; yield return null; var fit = FurnitureModels.SlotBox(f.Def.id);
                    for (int i = 0; i < per; i++)
                    {
                        if (f.Data.slots[i].count == 0) continue; n++; var root = f.transform.Find(f.Data.slots[i].id); if (!root) { Check("Ürün rafta görünüyor", false, f.Data.slots[i].id); continue; } var b = ModelUtil.LocalBounds(root.gameObject); string why = b.size.x > fit.x + .02f ? $"en {b.size.x:0.00}" : b.max.y > fit.y + .02f || b.min.y < -.01f ? $"boy {b.min.y:0.00}..{b.max.y:0.00}" : b.extents.z + Mathf.Abs(b.center.z) > fit.z / 2 + .015f ? $"derinlik {b.min.z:0.00}..{b.max.z:0.00}" : null;
                        var cs = root.Cast<Transform>().ToList(); Bounds In(Transform t) { var q = ModelUtil.LocalBounds(t.gameObject); return new Bounds(t.localPosition + q.center * t.localScale.x, q.size * t.localScale.x); } for (int a = 1; a < cs.Count; a++) for (int c = 0; c < a && why == null; c++) { var p = In(cs[c]); var q = In(cs[a]); float deep = Mathf.Min(p.max.x - q.min.x, q.max.x - p.min.x, Mathf.Min(p.max.z - q.min.z, q.max.z - p.min.z)); if (deep > .002f) why = $"iç içe {deep:0.000}"; }
                        if (why != null) { bad++; Note($"  {f.Def.id}: {f.Data.slots[i].id} {why}"); }
                    }
                    yield return Shot($"{f.Def.id}_{page}");
                }
            }
            Check("Raftaki ürünler gözüne sığıyor, birbirine girmiyor", bad == 0, $"{bad}/{n}"); cc.enabled = true;
        }
        IEnumerator WalkClick(FurnitureInstance f)
        {
            Game.Camera.SnapToPlayer(); yield return W(.3f); var b = f.GetComponentInChildren<Renderer>().bounds; var sp = (Vector2)Game.Camera.Cam.WorldToScreenPoint(b.center + Vector3.up * .25f); yield return Click(sp); yield return Until(() => Game.UI.Modal, 7); yield return W(.35f);
        }

        IEnumerator ManageTest()
        {
            yield return Press(Key.Tab); Check("TAB yönetimi açtı", Game.UI.Top is ManagementWindow); foreach (var t in new[] { "ozet", "urunler", "stok", "tedarik", "isler", "gelisim", "finans", "personel", "magaza" }) { Game.UI.OpenManagement(t); yield return W(.35f); yield return Shot("yonetim_" + t); } CloseWindows();
            int money = Game.State.money, on = Game.Inventory.OnOrder("cpu_a4_5"); bool ok = Game.Inventory.Order(Game.Db.Supplier("hizli"), new List<DeliveryLine> { new() { id = "cpu_a4_5", count = 2 }, new() { id = "game_05", count = 4 } }); Check("Tedarikçiye sipariş verildi", ok && Game.State.money < money && Game.Inventory.OnOrder("cpu_a4_5") == on + 2, $"{money} → {Game.State.money}"); var p = Game.Db.Product("game_01"); int old = Game.Products.Price(p); Game.Products.SetPrice(p, old + 100); Check("Fiyat değişti", Game.Products.Price(p) == old + 100); Game.Products.SetPrice(p, p.marketPrice);
        }

        IEnumerator CustomerTest()
        {
            yield return Btn("Mağazayı aç"); Check("Mağaza açıldı", Game.State.open); int sold = Game.State.today.itemsSold, money = Game.State.money, offers = 0, sales = 0; float t = 0; bool s1 = false, s2 = false, s3 = false; Time.timeScale = 4;
            while (t < 95 && (sales < 3 || offers < 2))
            {
                t += Time.unscaledDeltaTime; if (!s1 && Game.Customers.Active.Count >= 3) { s1 = true; Time.timeScale = 1; yield return Shot("musteriler"); Time.timeScale = 4; }
                if (Game.UI.Top is CheckoutWindow) { if (!s2) { s2 = true; yield return W(.3f); yield return Shot("kasa"); } yield return Btn("Hepsini okut"); yield return Btn("Ödemeyi al"); yield return W(.4f); if (!(Game.UI.Top is CheckoutWindow)) sales++; else { Check("Satış tamamlandı", false); CloseWindows(); } }
                else if (Game.UI.Top is OfferWindow) { if (!s3) { s3 = true; yield return W(.3f); yield return Shot("is_teklifi"); } int n = Game.State.jobs.Count; yield return Btn(FindButton("Teslim al") != null ? "Teslim al" : "Siparişi al"); yield return W(.3f); if (Game.State.jobs.Count > n) offers++; else CloseWindows(); }
                else if (Game.UI.Modal) CloseWindows(); else if (Game.Customers.WaitingAtCounter) Game.Customers.ServeNext(); yield return null;
            }
            Time.timeScale = 1; Check("Müşteri geldi", Game.State.today.customers > 0 || sales > 0, Game.State.today.customers + " müşteri"); Check("Ürün satıldı ve para kazanıldı", sales > 0 && Game.State.today.itemsSold > sold && Game.State.money > money, $"{sales} satış, {money} → {Game.State.money}"); Check("Servis veya sipariş alındı", offers > 0, offers + " iş"); foreach (var c in Game.Customers.Active) if (Game.Store.Items.Any(i => i.Def.Blocks && i.GetComponent<BoxCollider>() is { } bc && Inside(bc, c.transform.position))) Check("Müşteri mobilyanın içinde değil", false, c.DisplayName);
        }
        static bool Inside(BoxCollider b, Vector3 p) { var l = b.transform.InverseTransformPoint(p + Vector3.up * .3f) - b.center; return Mathf.Abs(l.x) < b.size.x / 2 - .12f && Mathf.Abs(l.z) < b.size.z / 2 - .12f; }

        // ---- Tezgâh: gerçek tıklama ve sürükleme ----
        static PcBench B => Game.Repairs.Bench ? Game.Repairs.Bench : Game.Builder.Bench;
        Vector2 At(Vector3 w) => StationRoot.Current.cam.WorldToScreenPoint(w);
        RigTarget Target(RigKind k, Slot s, int i = 0) => FindObjectsByType<RigTarget>().FirstOrDefault(t => t.kind == k && (k is RigKind.Panel or RigKind.PanelScrew || t.slot == s) && (k is not (RigKind.PanelScrew or RigKind.Screw) || t.index == i));
        /// <summary>Hedefin gerçekten tıklanabilen (önü ve üstü açık) bir noktasını arar.</summary>
        bool Free(RigTarget t, out Vector2 best)
        {
            var cam = StationRoot.Current.cam; var b = t.GetComponent<Collider>().bounds; best = At(b.center); float bd = 1e9f; bool ok = false; Vector2 mid = best; Physics.SyncTransforms();
            for (int x = -4; x <= 4; x++) for (int y = -4; y <= 4; y++) for (int z = -1; z <= 1; z++)
            {
                Vector2 p = At(b.center + Vector3.Scale(b.extents, new Vector3(x / 4.4f, y / 4.4f, z * .9f))); if (p.x < 0 || p.y < 0 || p.x > Screen.width || p.y > Screen.height || Root.panel.Pick(Game.UI.ToPanel(p)) != null) continue;
                if (B.PickAt(cam.ScreenPointToRay(p)) == t && (p - mid).sqrMagnitude < bd) { bd = (p - mid).sqrMagnitude; best = p; ok = true; }
            }
            return ok;
        }
        IEnumerator Idle() { yield return Until(() => B && !B.Busy, 4); yield return null; }
        IEnumerator Tap(RigTarget t) { if (!t) { Check("Tezgâh hedefi bulundu", false); yield break; } bool ok = Free(t, out var p); if (!ok) { Check($"{t.kind} {t.slot} {t.index} tıklanabiliyor", false); yield return Shot("kapali_" + t.kind); } yield return Click(p); yield return Idle(); }
        IEnumerator Open(bool open)
        {
            var s = B.State; if (open) { B.SetTool(Tool.Screwdriver); for (int i = 0; i < 2; i++) if ((s.panelScrews & 1 << i) != 0) yield return Tap(Target(RigKind.PanelScrew, 0, i)); B.SetTool(Tool.Hand); yield return Tap(Target(RigKind.Panel, 0)); }
            else { B.SetTool(Tool.Hand); if (!s.panelOn) yield return Tap(Target(RigKind.Panel, 0)); B.SetTool(Tool.Screwdriver); for (int i = 0; i < 2; i++) if ((s.panelScrews & 1 << i) == 0) yield return Tap(Target(RigKind.PanelScrew, 0, i)); }
        }
        IEnumerator Screws(Slot s, bool tight) { B.SetTool(Tool.Screwdriver); for (int i = 0; i < PcState.ScrewCount(s); i++) if (((B.State[s].screws & 1 << i) != 0) != tight) yield return Tap(Target(RigKind.Screw, s, i)); }
        IEnumerator Cable(Slot s, bool on) { if (!B.State.NeedsCable(s, Game.Db) || B.State[s].cable == on || on && s is Slot.Motherboard or Slot.Gpu && on && !B.State.Has(Slot.Psu)) yield break; B.SetTool(Tool.Hand); yield return Tap(Target(RigKind.Cable, s)); }
        IEnumerator TakeOut(Slot s) { yield return Cable(s, false); yield return Screws(s, false); B.SetTool(Tool.Hand); var g = B.View.PartObject(s); if (!g) yield break; if (!Free(g.GetComponent<RigTarget>(), out var p)) Check(s + " parçası tutulabiliyor", false); yield return Drag(p, At(B.transform.TransformPoint(PcRigView.TrayPos(1)))); yield return Idle(); if (B.State.Has(s)) Check(s + " söküldü", false, B.State.CanRemove(s, Game.Db) ?? "bırakma tutmadı"); }
        IEnumerator PutIn(Slot s, string part)
        {
            int i = B.State.tray.FindIndex(t => t.part == part && !t.faulty); if (i < 0) { Check("Tepside " + part, false); yield break; } B.SetTool(Tool.Hand); var g = B.View.TrayObject(i); if (!Free(g.GetComponent<RigTarget>(), out var p)) { Check($"Tezgâhtaki {part} tutulabiliyor", false); yield return Shot("tepsi_" + part); } yield return Drag(p, At(B.View.SlotWorld(s, Game.Db.Part(part)))); yield return Idle(); yield return W(.35f);
            if (!B.State.Has(s)) { yield return Shot("takilamadi_" + s); Check($"{part} → {s} yuvasına takıldı", false); yield break; } yield return Screws(s, true); yield return Cable(s, true);
        }
        JobData NewJob(JobType t, string fault = null) { var c = Game.Db.customers[0]; var j = t == JobType.Repair ? Game.Jobs.CreateRepair(c, "Emma Carter", 1) : t == JobType.Build ? Game.Jobs.CreateBuild(c, "Emma Carter", 1) : Game.Jobs.CreateSetup(c, "Emma Carter", 1); if (fault != null) { var f = Game.Db.Fault(fault); j.faultId = f.id; j.title = f.complaintTitle; j.request = f.complaints[0]; j.pc = PcFactory.Random(Game.Db, 1); PcFactory.Apply(j.pc, f.kind, Game.Db); j.secondFaultId = ""; } Game.Jobs.Accept(j); return j; }

        IEnumerator RepairTest(params string[] ids)
        {
            foreach (var id in ids)
            {
                var j = NewJob(JobType.Repair, id); Game.State.money += 20000; Game.Repairs.Open(j); yield return Until(() => Game.Repairs.Bench && Game.UI.Station != null, 8); yield return W(.6f); if (!B) { Check("Tamir tezgâhı açıldı", false); yield break; } if (id == "badram") { Check("Tamir sahnesi açıldı", StationRoot.Current); yield return Shot("tamir_kapali"); }
                Game.Repairs.Test(); yield return W(.6f); if (id == "badram") yield return Shot("tamir_test"); B.PowerOff(); CloseWindows(); yield return Open(true); Check($"{id}: kapak vidaları söküldü, kapak açıldı", !B.State.panelOn); yield return W(.4f); yield return Shot("tamir_" + id); bool right = Game.Repairs.Diagnose(Game.Db.Fault(id)); Check(id + ": doğru teşhis kabul edildi", right); int raw = Game.Repairs.Preview(out _); Check(id + ": onarılmadan teslim düşük puan alıyor", raw <= 35, "puan " + raw);
                Slot? sw = id switch { "badram" => B.State.RamSlots().First(r => B.State[r].faulty), "badgpu" => Slot.Gpu, "badssd" => Slot.Ssd, "deadpsu" => Slot.Psu, "badfan" => Slot.FanRear, _ => null };
                string gpu = id == "badssd" ? B.State[Slot.Gpu].part : ""; if (gpu != "" && B.State.Part(Slot.Motherboard, Game.Db).formFactor != FormFactor.ITX) Check("SSD için önce ekran kartı isteniyor", B.State.CanScrew(Slot.Ssd, Game.Db) != null); if (gpu != "") yield return TakeOut(Slot.Gpu); if (id == "deadpsu") { yield return Cable(Slot.Motherboard, false); yield return Cable(Slot.Gpu, false); }
                if (sw is { } sl) { var old = B.State[sl].part; yield return TakeOut(sl); Check($"{id}: eski parça çıkarıldı", !B.State.Has(sl)); Game.Repairs.BuyPart(Game.Db.Product(old)); yield return null; yield return PutIn(sl, old); }
                if (gpu != "") yield return PutIn(Slot.Gpu, gpu); if (id == "deadpsu") { yield return Cable(Slot.Motherboard, true); yield return Cable(Slot.Gpu, true); }
                if (id == "drypaste")
                {
                    yield return TakeOut(Slot.Cooler); B.SetTool(Tool.Cloth); var cpu = Target(RigKind.Cpu, Slot.Cpu); yield return Hold(At(cpu.GetComponent<Collider>().bounds.center), () => B.State.oldPaste <= 0, 5); Check("Eski macun silindi", B.State.oldPaste <= .01f); B.SetTool(Tool.Paste); yield return Hold(pos, () => B.State.paste >= .5f, 5); Check("Yeni macun sürüldü", B.State.paste is > .3f and < .7f, B.State.paste.ToString("0.00")); yield return Shot("macun"); yield return PutIn(Slot.Cooler, B.State.tray.Last().part);
                }
                if (id == "dust")
                {
                    float d0 = B.State.dustBoard + B.State.dustCooler; foreach (var tool in new[] { Tool.Brush, Tool.Air }) { B.SetTool(tool); foreach (var z in B.View.dust.ToList()) foreach (var q in z.quads.ToList()) { var bd = q.GetComponent<Collider>().bounds; for (int pass = 0; pass < 2 && z.Amount > .02f; pass++) { var a = At(bd.min); var c = At(bd.max); for (int r = 0; r <= 5 && z.Amount > .02f; r++) { float y = Mathf.Lerp(a.y, c.y, r / 5f); yield return Drag(new Vector2(a.x, y), new Vector2(c.x, y), .3f); } } } if (tool == Tool.Brush) yield return Shot("toz_yarim"); }
                    var s = B.State; Check("Tozlar fareyle temizlendi", Mathf.Max(s.dustBoard, s.dustCooler, s.dustFan, s.dustGpu) <= .3f, $"{d0:0.0} → kart {s.dustBoard:0.00} soğutucu {s.dustCooler:0.00} fan {s.dustFan:0.00} gpu {s.dustGpu:0.00}");
                }
                yield return Open(false); Check(id + ": kapak kapatılıp vidalandı", B.State.PanelFastened); var rep = Game.Repairs.Test(); yield return W(.5f); if (id == "drypaste") yield return Shot("tamir_basarili"); if (id == "drypaste" || id == "badssd") yield return Shot("kapali_kasa_" + id); Check(id + ": son testte bilgisayar sağlam", rep.Healthy, string.Join(" / ", rep.issues.Select(x => x.cause))); B.PowerOff(); CloseWindows(); int score = Game.Repairs.Preview(out _); Game.Repairs.Finish(); yield return Until(() => !Game.Manager.InStation, 6); Check(id + ": iş teslime hazır", j.status == JobStatus.Ready && score >= 70, "puan " + score); int m = Game.State.money; Game.Jobs.Deliver(j); Check(id + ": ödeme alındı", Game.State.money > m, "+" + (Game.State.money - m));
            }
        }

        IEnumerator BuildTest()
        {
            var j = NewJob(JobType.Build); Game.State.money += 80000; Game.Builder.Open(j); yield return W(.6f); yield return Shot("parca_secimi"); var best = BuildAdvisor.Best(j.purpose, j.budget, Game.Products.Available); Check("Parça seçme ekranı açıldı", Game.UI.Top is PartSelectWindow); bool ok = Game.Builder.Confirm(j, best.parts); Check("Parçalar onaylandı", ok); CloseWindows(); yield return Until(() => Game.Builder.Bench, 8); yield return W(.7f); if (!B) yield break; yield return Shot("montaj_bos");
            string Id(Category c) => best.parts.First(p => p.category == c).id; if (B.State.panelOn) yield return Open(true); int cards = Root.Query(className: "pick").ToList().Count(Shown); Check("Parça listesi görünüyor", cards >= 8, cards + " kart"); yield return PutIn(Slot.Motherboard, Id(Category.Motherboard)); yield return PutIn(Slot.Cpu, Id(Category.Cpu)); yield return TakeOut(Slot.Cpu); Check("İşlemci elle geri çıkarılabiliyor", !B.State.Has(Slot.Cpu)); yield return PutIn(Slot.Cpu, Id(Category.Cpu)); B.SetTool(Tool.Paste); yield return Hold(At(Target(RigKind.Cpu, Slot.Cpu).GetComponent<Collider>().bounds.center), () => B.State.paste >= .5f, 5); yield return PutIn(Slot.Cooler, Id(Category.Cooler)); yield return PutIn(Slot.RamA2, Id(Category.Ram)); yield return PutIn(Slot.RamB2, Id(Category.Ram)); yield return PutIn(Slot.Ssd, Id(Category.Ssd)); yield return Shot("montaj_yari"); yield return PutIn(Slot.Psu, Id(Category.Psu)); { int n = B.State.tray.Count; if (n > 0) { var row = Root.Query(className: "pick").ToList().Where(Shown).Last(); var a = ScreenOf(row); var z = At(B.transform.TransformPoint(PcRigView.TrayPos(0))); yield return Move(a); Send(true); if (!Application.isFocused) { using var d = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = row.worldBound.center, button = 0, clickCount = 1 }); d.target = row; row.SendEvent(d); } yield return null; yield return null; Check("Parça listeden sürüklenmeye başlıyor", B.State.tray.Count == n - 1); for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .3f) { pos = Vector2.Lerp(a, z, t); Send(true); yield return null; } Send(); yield return null; yield return null; yield return Idle(); Check("Karttan alınan parça tezgâha bırakıldı", B.State.tray.Count == n, B.State.tray.Count + "/" + n); } } if (best.parts.Any(p => p.category == Category.Gpu)) yield return PutIn(Slot.Gpu, Id(Category.Gpu));
            foreach (Slot s in Enum.GetValues(typeof(Slot))) if (B.State.Has(s)) yield return Cable(s, true); for (int i = 0; i < 3; i++) B.TidyCables(); yield return W(.3f); yield return Shot("montaj_dolu"); yield return Open(false); Check("Toplanan kasa kapandı", B.State.PanelFastened); var r = Game.Builder.Test(); yield return W(1); Check("Toplanan bilgisayar açıldı", r.Healthy, string.Join(" / ", r.issues.Select(x => x.cause))); yield return Shot("montaj_acik"); B.PowerOff(); Game.UI.Show(new TestWindow(r, true, B.State, j)); yield return W(4.5f); yield return Shot("benchmark"); CloseWindows();
            int sc = Game.Builder.Score(r, out float perf); Check("Performans hedefi tuttu", perf >= j.targetScore, $"{perf:0} / {j.targetScore}, puan {sc}"); Game.Builder.Finish(); yield return Until(() => !Game.Manager.InStation, 6); int m = Game.State.money; Game.Jobs.Deliver(j); Check("Toplama ücreti alındı", Game.State.money > m && sc >= 70, "+" + (Game.State.money - m));
        }

        IEnumerator SetupTest()
        {
            Game.State.shopLevel = Mathf.Max(Game.State.shopLevel, 3); GameEvents.RaiseProgress(); var j = NewJob(JobType.Setup); Game.State.money += 60000; Game.Setups.Open(j); yield return Until(() => Game.Setups.Board && Game.UI.Station != null, 8); yield return W(.6f); var b = Game.Setups.Board; if (!b) { Check("Setup sahnesi açıldı", false); yield break; } yield return Shot("setup_bos");
            var cats = j.brief.required.ToList(); if (j.brief.dualMonitor) cats.Add(Category.Monitor); if (!cats.Contains(Category.CableKit)) cats.Add(Category.CableKit); foreach (var c in cats) { var p = Game.Products.Available.Where(x => x.category == c).OrderBy(x => x.tone != j.brief.tone).ThenBy(x => x.marketPrice).First(); bool ok = b.QuickAdd(p); Check("Yerleştirildi: " + p.displayName, ok, b.Problem ?? ""); yield return null; }
            for (int i = 0; i < 4; i++) b.Tidy(); yield return W(.4f); yield return Shot("setup_dolu"); var o = b.transform.position; SetupItemState mv = null; Vector2 from = default; int total = 0, reach = 0; Physics.SyncTransforms(); foreach (var it in j.items) { var pr = Game.Db.Product(it.id); if (pr.category is Category.Desk or Category.Chair or Category.LedStrip) continue; total++; bool got = false; for (int y = 0; y < Screen.height && !got; y += 6) for (int x = 0; x < Screen.width; x += 6) { var sp = new Vector2(x, y); if (b.PickAt(StationRoot.Current.cam.ScreenPointToRay(sp)) != it || Root.panel.Pick(Game.UI.ToPanel(sp)) != null) continue; got = true; reach++; if (mv == null || pr.category == Category.Monitor) { mv = it; from = sp + new Vector2(6, 6); if (b.PickAt(StationRoot.Current.cam.ScreenPointToRay(from)) != it) from = sp; } break; } if (!got) Note("  tutulamayan: " + pr.displayName); } Check("Masadaki eşyaların hepsi tutulabiliyor", reach == total, $"{reach}/{total}");
            if (mv == null) Check("Masada tutulabilen eşya var", false); else { float x0 = mv.x, moved = 0; foreach (float dx in new[] { -160f, 160f, -80f, 80f, -40f, 40f }) { yield return Drag(from, from + new Vector2(dx, 0)); moved = Mathf.Abs(mv.x - x0); if (moved > .02f) break; } Check("Eşya sürüklenerek taşındı", moved > .02f, $"{mv.id}: {x0:0.00} → {mv.x:0.00}"); }
            var s = SetupScorer.Score(j.brief, j.items, j.budget, j.cableTidy, Game.Db); Check("Setup puanı yeterli", s.total >= 60, $"{s.total}: " + string.Join(", ", s.rows.Select(r => $"{r.name} {r.got}/{r.max}")));
        }

        IEnumerator GrowthTest()
        {
            Game.State.shopLevel = 9; Game.State.reputation = 90; Game.State.money += 2000000; GameEvents.RaiseProgress(); var before = Game.Store.WorldBounds.size; int n = 0; foreach (var e in Game.Db.expansions.OrderBy(e => e.order).Where(e => !Game.State.expansions.Contains(e.id)).ToList()) { if (Game.Upgrades.Buy(e)) n++; yield return null; if (e.id == "satis") { Game.Camera.SetZoom(26); yield return W(1); yield return Shot("genisleme_satis"); } }
            Check("Bütün alanlar satın alınıp dünya büyüdü", n == 9 && Game.Store.WorldBounds.size.x > before.x + 10, $"{before.x:0}x{before.z:0} → {Game.Store.WorldBounds.size.x:0}x{Game.Store.WorldBounds.size.z:0} m"); int eq = 0; foreach (var e in Game.Db.equipment) if (Game.Upgrades.Buy(e)) eq++; Check("Ekipmanlar alındı", eq == Game.Db.equipment.Count);
            int placed = 0, x = 21; foreach (var d in Game.Db.furniture.Where(d => d.Blocks && d.kind != FurnitureKind.Counter)) { bool ok = false; for (int z = 2; z < 38 && !ok; z++) for (int cx = 1; cx < 50 && !ok; cx++) if (Game.Placement.CanPlace(d, cx, z, 0, -1, out _)) { Game.Placement.Place(d, cx, z, 0); ok = true; } if (ok) placed++; } Check("Mobilyalar uygun yer buldu", placed >= 15, placed + " eşya"); Check("Dolu yere yerleştirme reddediliyor", !Game.Placement.CanPlace(Game.Db.Furniture("raf_parca"), 1, 15, 0, -1, out var why), why); _ = x; foreach (var f in Game.Store.Items.Where(i => i.Def.kind == FurnitureKind.Shelf)) foreach (var p in Game.Db.products) if (f.Def.Accepts(p.category) && Game.Inventory.OnShelves(p.id) == 0) { int slot = f.Data.slots.FindIndex(sl => sl.count == 0); if (slot < 0) break; Game.State.Stock(p.id).depot += 3; Game.Inventory.PutOnShelf(f, slot, p.id, 3); }
            Game.Camera.SetZoom(38); yield return W(1.5f); yield return Shot("buyuk_magaza"); Game.Camera.SetZoom(16); yield return W(1.2f); yield return Shot("dolu_raflar"); Game.Camera.SetZoom(Game.Cfg.startDistance); int look = 0; float fps = 0; for (float t = 0; t < 2; t += Time.unscaledDeltaTime) { fps += 1; look++; yield return null; } Note($"Kare hızı (büyük mağaza): {fps / 2:0} FPS"); Check("Kare hızı oynanabilir", fps / 2 >= 30);
            Game.UI.BeginDecor(); yield return W(.6f); yield return Shot("dekorasyon"); Check("Dekorasyon modu açıldı", Game.Placement.Active); yield return Press(Key.Escape); yield return W(.3f); if (Game.Placement.Active) { yield return Btn("Bitti"); } Check("Dekorasyon modu kapandı", !Game.Placement.Active);
        }

        /// <summary>Kalan beş arıza: yazılım temizliği, gevşek kart, tek RAM, eski disk ve yetersiz PSU.</summary>
        IEnumerator RepairTest2(params string[] ids)
        {
            Game.State.shopLevel = 9; Game.State.day = Mathf.Max(Game.State.day, 20); GameEvents.RaiseProgress();
            foreach (var id in ids)
            {
                var j = NewJob(JobType.Repair, id); Game.State.money += 40000; Game.Repairs.Open(j); yield return Until(() => Game.Repairs.Bench && Game.UI.Station != null, 8); yield return W(.6f); if (!B) { Check("Tamir tezgâhı açıldı", false); yield break; }
                var first = Game.Repairs.Test(); Check(id + ": ilk testte arıza görünüyor", !first.Healthy); B.PowerOff(); CloseWindows(); Check(id + ": doğru teşhis kabul edildi", Game.Repairs.Diagnose(Game.Db.Fault(id))); Check(id + ": onarılmadan teslim düşük puan alıyor", Game.Repairs.Preview(out _) <= 35);
                if (id == "malware")
                {
                    yield return Btn("Çalıştır ve test et"); yield return W(4.5f); if (Game.UI.Modal) CloseWindows(); yield return Btn("Test", true); yield return Btn("Yazılım servisi"); yield return W(.3f); Check("Yazılım servisi açıldı", Game.UI.Top is SoftwareWindow); yield return Shot("yazilim");
                    foreach (var app in j.pc.malware.ToList()) { var card = Root.Query(className: "app").ToList().FirstOrDefault(c => Shown(c) && c.Query<Label>().ToList().Any(l => l.text == Loc.T(app))); if (card == null) { Check(app + " listede", false); continue; } var sv = card.GetFirstAncestorOfType<ScrollView>(); sv?.ScrollTo(card); yield return null; yield return null; yield return UiClick(card.Q<Button>()); yield return W(.2f); }
                    Check("Zararlı uygulamalar kaldırıldı", j.pc.malware.Count == 0, j.pc.malware.Count + " kaldı"); yield return Btn("Sürücüleri güncelle"); yield return Until(() => !j.pc.driversOld, 5); Check("Sürücüler güncellendi", !j.pc.driversOld); yield return Btn("Bitti", true); yield return W(.4f); if (Game.UI.Modal) CloseWindows();
                }
                else
                {
                    yield return Open(true); bool itx = B.State.Part(Slot.Motherboard, Game.Db).formFactor == FormFactor.ITX;
                    if (id == "loosegpu") { string g = B.State[Slot.Gpu].part; yield return TakeOut(Slot.Gpu); yield return PutIn(Slot.Gpu, g); }
                    if (id == "singleram") { string m = B.State[Slot.RamA2].part; var p = Game.Repairs.Replacements(Category.Ram).OrderBy(x => x.capacityGb < 8).ThenBy(x => x.marketPrice).First(); Game.Repairs.BuyPart(p); yield return null; yield return PutIn(Slot.RamB2, p.id); }
                    if (id == "slowdisk") { string g = !itx && B.State.Has(Slot.Gpu) ? B.State[Slot.Gpu].part : ""; if (g != "") yield return TakeOut(Slot.Gpu); yield return TakeOut(Slot.Ssd); var p = Game.Repairs.Replacements(Category.Ssd).OrderBy(x => x.marketPrice).First(); Game.Repairs.BuyPart(p); yield return null; yield return PutIn(Slot.Ssd, p.id); if (g != "") yield return PutIn(Slot.Gpu, g); }
                    if (id == "weakpsu") { yield return Cable(Slot.Motherboard, false); yield return Cable(Slot.Gpu, false); yield return TakeOut(Slot.Psu); var p = Game.Repairs.Replacements(Category.Psu).OrderByDescending(x => x.watts).First(); Game.Repairs.BuyPart(p); yield return null; yield return PutIn(Slot.Psu, p.id); yield return Cable(Slot.Motherboard, true); yield return Cable(Slot.Gpu, true); }
                    yield return Shot("tamir_" + id); yield return Open(false);
                }
                var rep = Game.Repairs.Test(); yield return W(.4f); Check(id + ": son testte bilgisayar sağlam", rep.Healthy, string.Join(" / ", rep.issues.Select(x => x.cause))); B.PowerOff(); CloseWindows(); int score = Game.Repairs.Preview(out _); Game.Repairs.Finish(); yield return Until(() => !Game.Manager.InStation, 6); Check(id + ": iş teslime hazır", j.status == JobStatus.Ready && score >= 70, "puan " + score); int before = Game.State.money; Game.Jobs.Deliver(j); Check(id + ": ödeme alındı", Game.State.money > before);
            }
        }

        // ---- Dekorasyon: karttan seç, yere tıkla, taşı, kaldır ----
        Vector2 Floor(FurnitureDef d, int cx, int cz, int r) => Game.Camera.Cam.WorldToScreenPoint(FurnitureInstance.WorldPos(d, cx, cz, r));
        bool Spot(FurnitureDef d, bool free, out int cx, out int cz, Vector2 far = default)
        {
            for (cz = 2; cz < 14; cz++) for (cx = 1; cx < 20; cx++) { var p = Floor(d, cx, cz, 0); if (p.x < 40 || p.y < 40 || p.x > Screen.width - 40 || p.y > Screen.height - 40 || Root.panel.Pick(Game.UI.ToPanel(p)) != null || (p - far).magnitude < 120) continue; if (Game.Placement.CanPlace(d, cx, cz, 0, -1, out _) == free) return true; } cx = cz = 0; return false;
        }
        IEnumerator DecorTest()
        {
            var d = Game.Db.Furniture("bitki_buyuk"); Game.State.money += 20000; int count = Game.State.furniture.Count, money = Game.State.money, prestige = Game.Store.Prestige; yield return Btn("Dekorasyon"); yield return W(.6f); Check("Dekorasyon düğmesi modu açtı", Game.Placement.Active); yield return Btn("Dekor", true);
            VisualElement card = null; yield return Until(() => (card = Root.Query(className: "fcard").ToList().FirstOrDefault(c => Shown(c) && c.Query<Label>().ToList().Any(l => l.text == d.Title))) != null, 3); if (card == null) { Check("Bitki kartı bulundu", false); yield break; } yield return UiClick(card); yield return W(.2f); Check("Karttan eşya ele alındı", Game.Placement.Held == d); if (!Game.Placement.Held) yield break;
            if (Spot(d, false, out int bx, out int bz)) { yield return Move(Floor(d, bx, bz, 0)); yield return W(.2f); Check("Dolu yerde uyarı var", Game.Placement.Problem != null, Game.Placement.Problem ?? ""); yield return Shot("yer_dolu"); yield return Click(pos); Check("Dolu yere yerleşmedi", Game.State.furniture.Count == count); } else Check("Dolu hücre bulundu", false);
            if (!Spot(d, true, out int x, out int z)) { Check("Boş hücre bulundu", false); yield break; } yield return Move(Floor(d, x, z, 0)); yield return W(.3f); Check("Boş yerde uyarı yok", Game.Placement.Problem == null, Game.Placement.Problem ?? ""); yield return Shot("yer_bos"); yield return Click(pos); Check("Eşya satın alınıp yerleşti", Game.State.furniture.Count == count + 1 && Game.State.money == money - d.price && Game.Store.Prestige > prestige, $"{money} → {Game.State.money}, prestij {prestige} → {Game.Store.Prestige}"); Game.Placement.Drop(); yield return null;
            var put = Game.State.furniture.Last(); var from = pos; if (!Spot(d, true, out int x2, out int z2, from)) { Check("Taşıma için boş hücre", false); yield break; } var inst = Game.Store.Items.First(i => i.Data == put); var grab = (Vector2)Game.Camera.Cam.WorldToScreenPoint(inst.GetComponentInChildren<Renderer>().bounds.center); yield return Move(grab); Send(true); yield return null; yield return null; yield return W(.35f); yield return Move2(Floor(d, x2, z2, 0)); Send(); yield return null; yield return null; yield return W(.2f); Check("Eşya sürüklenerek taşındı", put.x != x || put.z != z, $"{x},{z} → {put.x},{put.z}"); Check("Taşırken para gitmedi", Game.State.money == money - d.price);
            int rot = put.rot; if (Game.Placement.Held) Game.Placement.Drop(); if (Game.Placement.Selected) { yield return Press(Key.R); yield return W(.2f); yield return Click(Floor(d, put.x, put.z, 0)); yield return W(.2f); Check("R ile döndü", put.rot != rot, $"{rot} → {put.rot}"); } else Check("Taşınan eşya seçili", false);
            Game.Placement.Drop(); if (Game.Placement.Selected) { yield return Btn("Depoya kaldır"); Check("Eşya depoya kalktı", Game.State.furniture.Count == count && Game.State.ownedFurniture.Contains(d.id)); } else Check("Kaldırmak için eşya seçili", false);
            yield return Btn("Bitti", true); Check("Bitti ile moddan çıkıldı", !Game.Placement.Active); int wall = Game.State.wallStyle; Game.Upgrades.SetWall(wall + 1); bool fl = Game.Upgrades.SetFloor(1); yield return W(.4f); Check("Duvar ve zemin değişti", Game.State.wallStyle != wall && fl && Game.State.floorStyle == 1); yield return Shot("yeni_duvar_zemin");
        }
        IEnumerator Move2(Vector2 b) { var a = pos; for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .4f) { pos = Vector2.Lerp(a, b, t); Send(true); yield return null; } pos = b; Send(true); yield return W(.12f); }

        // ---- Personel: oyuncu hiçbir şeye dokunmadan mağaza dönüyor mu ----
        IEnumerator StaffTest()
        {
            var s = Game.State; s.shopLevel = 9; s.reputation = 80; s.money += 1500000; GameEvents.RaiseProgress(); foreach (var e in Game.Db.expansions.OrderBy(e => e.order)) Game.Upgrades.Buy(e); yield return W(.5f);
            foreach (EmployeeRole role in Enum.GetValues(typeof(EmployeeRole))) { var e = new EmployeeData { uid = s.NewId(), name = "Test " + role, role = role, skill = 4, salary = EmployeeManager.Salary(role, 4), look = 7 + (int)role }; s.candidates.Add(e); Check($"İşe alındı: {role}", Game.Employees.Hire(e), Game.Employees.WhyNot(e) ?? ""); }
            foreach (var f in Game.Store.Shelves.ToList()) Game.Inventory.AutoFill(f); foreach (var p in Game.State.furniture.SelectMany(f => f.slots).Where(q => !string.IsNullOrEmpty(q.id)).Select(q => q.id).Distinct().ToList()) s.Stock(p).depot += 5;
            var shelf = Game.Store.Shelves.First(f => f.Data.slots.Any(q => q.count > 0)); var sl = shelf.Data.slots.First(q => q.count > 0); s.Stock(sl.id).depot += sl.count; sl.count = 0; GameEvents.RaiseStock(); var jb = NewJob(JobType.Repair, "badram"); int sold = s.today.itemsSold; yield return Btn("Mağazayı aç"); Time.timeScale = 5;
            float t = 0; bool snap = false; while (t < 45 && !(s.today.itemsSold > sold + 1 && sl.count > 0 && jb.status is JobStatus.Ready or JobStatus.Delivered)) { t += Time.unscaledDeltaTime; if (!snap && t > 5) { snap = true; Time.timeScale = 1; yield return Shot("personel"); Time.timeScale = 5; } if (Game.UI.Modal) CloseWindows(); yield return null; } Time.timeScale = 1;
            Check("Kasiyer satış yaptı", s.today.itemsSold > sold, (s.today.itemsSold - sold) + " ürün"); Check("Depo görevlisi rafı doldurdu", sl.count > 0); Check("Teknisyen tamiri bitirdi", jb.status is JobStatus.Ready or JobStatus.Delivered, $"{jb.status}, %{jb.autoProgress * 100:0}");
        }

        IEnumerator DaysTest()
        {
            var s = Game.State; s.autoRestock = true; int start = s.day, events = 0, bad = 0; if (Game.Day.BeforeOpening) Game.Day.Open();
            for (int d = 0; d < 14; d++)
            {
                if (Game.Day.BeforeOpening) Game.Day.Open(); Time.timeScale = 8; yield return W(.7f); Time.timeScale = 1; if (Game.UI.Modal) CloseWindows(); Game.Day.Close(); int m = s.money; var r = Game.Day.EndDay(); if (r.Expense <= 0) bad++; CloseWindows(); Game.Day.StartNextDay(); yield return null; if (Game.Events.Current.Any()) events++; if (s.money < -200000) bad++;
            }
            Check("14 gün arka arkaya geçti", s.day == start + 14 && s.reports.Count >= 14, $"gün {s.day}, {s.reports.Count} rapor"); Check("Raporlar giderleri içeriyor", bad == 0); Check("Etkinlik başladı", events > 0, events + " gün"); Game.UI.OpenManagement("finans"); yield return W(.4f); yield return Shot("finans_14_gun"); CloseWindows();
        }

        IEnumerator SaveTest()
        {
            if (Game.Day.BeforeOpening) { Game.Day.Open(); Time.timeScale = 6; yield return W(4); } Game.Day.Close(); Time.timeScale = 8; yield return Until(() => Game.Day.CanEndDay, 25); Time.timeScale = 1; if (!Game.Day.CanEndDay) { Check("Müşteriler kapanışta çıktı", false, string.Join(", ", Game.Customers.Active.Select(c => $"{c.DisplayName} {c.Mode} {c.Intent} {c.transform.position}"))); Game.Customers.ClearAll(); } Game.UI.EndDay(); yield return W(.6f); yield return Shot("gun_sonu"); var rep = Game.State.reports.Last(); Check("Gün sonu raporu oluştu", rep.Expense > 0 && (only != "" || rep.Income > 0), $"gelir {rep.Income}, gider {rep.Expense}"); yield return Btn("Yeni güne başla"); yield return W(.5f); Check("Yeni gün başladı", Game.State.day == 2);
            LocalSave(); Game.Manager.Autosave(); int money = Game.State.money, furn = Game.State.furniture.Count, exp = Game.State.expansions.Count, lv = Game.State.shopLevel; Game.Manager.ToMainMenu(); yield return Until(() => FindAnyObjectByType<MainMenu>(), 10); yield return W(1); yield return Shot("menu_devam"); yield return Btn("Devam Et"); yield return Until(() => Game.Manager && Game.Manager.Ready, 20); yield return W(.8f); var s = Game.State; Check("Kayıttan devam edildi", s != null && s.money == money && s.furniture.Count == furn && s.expansions.Count == exp && s.shopLevel == lv && s.day == 2); yield return Shot("devam"); yield return Press(Key.Escape); yield return W(.3f); yield return Shot("duraklat"); Check("ESC menüsü açıldı", Game.UI.Modal);
        }
    }
}
