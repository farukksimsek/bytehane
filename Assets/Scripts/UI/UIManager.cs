using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace RigRepair
{
    /// <summary>Arayüzün tek giriş noktası: HUD, pencere yığını, istasyon panelleri, bildirimler ve karartma.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class UIManager : GameSystem
    {
        VisualElement root, hudLayer, stationLayer, windowLayer, toastLayer, shade, saved; readonly List<UiWindow> windows = new(); Hud hud; StationPanel station; DecorPanel decor; bool fading; int savedToken;
        public VisualElement Root => root;
        public bool Modal => windows.Count > 0;
        public bool Blocking => Modal || fading;
        public UiWindow Top => windows.Count > 0 ? windows[^1] : null;
        public StationPanel Station => station;

        public override void Init()
        {
            root = GetComponent<UIDocument>().rootVisualElement; root.Clear(); root.Cls("root"); root.pickingMode = PickingMode.Ignore; Ui.ApplyFont(root); VisualElement Layer(string n) { var v = Ui.Box("layer").Ghost(); v.name = n; root.Add(v); return v; }
            hudLayer = Layer("hud"); stationLayer = Layer("istasyon"); windowLayer = Layer("pencere"); toastLayer = Ui.Box("toasts").Ghost(); root.Add(toastLayer); saved = Ui.Box("saved", Ui.Icon("save", Ui.White, 20), Ui.Text(Loc.T("Kaydedildi"))).Ghost(); root.Add(saved); shade = Ui.Box("shade").Ghost(); root.Add(shade);
            hud = new Hud(); hudLayer.Add(hud); Loc.Changed += LanguageChanged; GameEvents.Toast += Toast; foreach (var sub in new Action<Action>[] { a => GameEvents.MoneyChanged += a, a => GameEvents.StockChanged += a, a => GameEvents.JobsChanged += a, a => GameEvents.ProgressChanged += a, a => GameEvents.LayoutChanged += a, a => GameEvents.DayStarted += a, a => GameEvents.ShopToggled += a }) sub(RefreshAll);
        }
        void OnDestroy() => Loc.Changed -= LanguageChanged;
        /// <summary>Yazıları kurulurken alan bölümleri yeni dilde baştan kurar.</summary>
        void LanguageChanged()
        {
            var show = hud.style.display; hud.RemoveFromHierarchy(); hud = new Hud(); hud.style.display = show; hudLayer.Add(hud); saved.Q<Label>().text = Loc.T("Kaydedildi"); bool settings = Top is SettingsWindow, pause = windows.Any(w => w is PauseWindow);
            CloseAll(); if (pause) Show(new PauseWindow()); if (settings) Show(new SettingsWindow()); RefreshAll();
        }
        public void RefreshAll() { hud?.MarkDirty(); foreach (var w in windows) w.MarkDirty(); station?.MarkDirty(); decor?.MarkDirty(); }

        // ---------------- İmleç ----------------
        public Vector2 ToPanel(Vector2 screen) => RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y));
        public bool PointerOverUI { get { if (root?.panel == null) return false; if (Modal || fading) return true; return root.panel.Pick(ToPanel(GameInput.Pointer)) != null; } }

        // ---------------- Pencereler ----------------
        public T Show<T>(T w) where T : UiWindow
        {
            var back = Ui.Box("backdrop"); back.Add(w); windowLayer.Add(back); windows.Add(w); w.Rebuild(); w.AddToClassList("closed"); w.schedule.Execute(() => w.RemoveFromClassList("closed")).ExecuteLater(10); GameEvents.Play("pencere"); return w;
        }
        public void Remove(UiWindow w) { if (!windows.Remove(w)) return; w.parent?.RemoveFromHierarchy(); if (Game.Camera) Game.Camera.Focus(null); }
        public void CloseAll() { foreach (var w in windows.ToList()) w.Close(); }
        public void Confirm(string title, string text, string yes, Action ok, bool danger = false) => Show(new ConfirmWindow(title, text, yes, ok, danger));

        public void OpenManagement(string tab = null) { if (Top is ManagementWindow m) { if (tab != null) m.Go(tab); } else Show(new ManagementWindow(tab)); }
        public void OpenShelf(FurnitureInstance f) { Focus(f); Show(new ShelfWindow(f)); }
        public void OpenJobs(JobType t) => Show(new JobsWindow(t));
        public void OpenQuestion(CustomerAI c) { c.Serving = true; Game.Camera.Focus(c.transform.position + Vector3.up, 9); Show(new QuestionWindow(c)); }
        public void OpenCheckout(CustomerAI c) { Focus(Game.Store.First(FurnitureKind.Counter)); Show(new CheckoutWindow(c)); }
        public void OpenOffer(CustomerAI c) { Focus(Game.Store.First(FurnitureKind.Counter)); Show(new OfferWindow(c)); }
        public void OpenPickup(CustomerAI c) { Focus(Game.Store.First(FurnitureKind.Counter)); Show(new PickupWindow(c)); }
        public void OpenPartSelect(JobData j) { CloseAll(); Show(new PartSelectWindow(j)); }
        void Focus(FurnitureInstance f) { if (f) Game.Camera.Focus(f.transform.position + Vector3.up * .9f, 10); }

        public void EndDay()
        {
            if (!Game.Day.CanEndDay) return; var r = Game.Day.EndDay(); Show(new DayReportWindow(r));
        }

        // ---------------- İstasyon ----------------
        public void OpenRepair() => SetStation(new RepairPanel());
        public void OpenAssembly() => SetStation(new AssemblyPanel());
        public void OpenSetup() => SetStation(new SetupPanel());
        void SetStation(StationPanel p) { station?.RemoveFromHierarchy(); station = p; stationLayer.Add(p); p.Rebuild(); hudLayer.style.display = DisplayStyle.None; }
        public void CloseStationHud() { CloseAll(); station?.RemoveFromHierarchy(); station = null; hudLayer.style.display = DisplayStyle.Flex; RefreshAll(); }

        public void BeginDecor() { CloseAll(); if (Game.Placement.Active) return; Game.Placement.Begin(); decor = new DecorPanel(); stationLayer.Add(decor); decor.Rebuild(); hud.style.display = DisplayStyle.None; }
        public void EndDecor() { if (decor == null) return; Game.Placement.End(); decor.RemoveFromHierarchy(); decor = null; hud.style.display = DisplayStyle.Flex; Game.Manager.Autosave(); }

        // ---------------- Bildirim ----------------
        void Toast(string msg, ToastKind k)
        {
            string icon = k switch { ToastKind.Good => "check", ToastKind.Bad => "warn", ToastKind.Money => "money", ToastKind.Level => "star", _ => "bell" }; var t = Ui.Box("toast t-" + k.ToString().ToLowerInvariant() + " out", Ui.Box("toast-icon", Ui.Icon(icon, Ui.White, 22)), Ui.Text(msg, "toast-text")).Ghost(); toastLayer.Add(t); while (toastLayer.childCount > 4) toastLayer.RemoveAt(0);
            t.schedule.Execute(() => t.RemoveFromClassList("out")).ExecuteLater(20); t.schedule.Execute(() => t.AddToClassList("out")).ExecuteLater(4300); t.schedule.Execute(() => t.RemoveFromHierarchy()).ExecuteLater(4700);
        }
        public void ShowSaved() { int k = ++savedToken; saved.AddToClassList("on"); saved.schedule.Execute(() => { if (k == savedToken) saved.RemoveFromClassList("on"); }).ExecuteLater(1600); }

        public IEnumerator Fade(bool dark) { fading = true; shade.EnableInClassList("on", dark); yield return new WaitForSecondsRealtime(.28f); if (!dark) fading = false; }

        void Update()
        {
            if (root == null || Game.State == null || !Game.Manager.Ready) return; for (int i = windows.Count - 1; i >= 0 && i < windows.Count; i--) windows[i].Tick(); station?.Tick(); decor?.Tick(); if (station == null) hud.Tick(); if (fading) return;
            if (GameInput.Cancel.WasPressedThisFrame()) Back(); if (Modal || station != null || decor != null) return;
            if (GameInput.Menu.WasPressedThisFrame()) OpenManagement(); else if (GameInput.Orders.WasPressedThisFrame()) OpenManagement("isler");
        }
        void Back()
        {
            if (Modal) { Top.RequestClose(); return; } if (station != null) { station.AskLeave(); return; } if (decor != null) { if (Game.Placement.Held) Game.Placement.Drop(); else EndDecor(); return; } Show(new PauseWindow());
        }
    }

    public class ConfirmWindow : UiWindow
    {
        readonly string text, yes; readonly Action ok; readonly bool danger;
        public ConfirmWindow(string t, string x, string y, Action a, bool d) : base(t, d ? "warn" : "chat", "w-s") { text = x; yes = y; ok = a; danger = d; }
        protected override void Build() { body.Add(Ui.Text(text, "p")); foot.With(Ui.Grow(), Ui.Btn(Loc.T("Vazgeç"), Close), Ui.Btn(yes, () => { Close(); ok(); }, danger ? "danger" : "primary")); }
    }
}
