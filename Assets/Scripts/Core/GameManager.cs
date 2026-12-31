using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RigRepair
{
    /// <summary>Mağaza sahnesinin giriş noktası: durumu yükler, sistemleri başlatır, sahne geçişlerini yönetir.</summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public bool InStation { get; private set; }
        public bool Ready { get; private set; }
        float autosave; string station; bool quitting;

        void Awake()
        {
            GameEvents.Reset(); InteractionManager.All.Clear(); GameInput.Enable(); Time.timeScale = 1; Application.runInBackground = true;
            if (Game.State == null) { int l = SaveManager.LastSlot(); Game.Slot = Mathf.Max(0, l); Game.State = l >= 0 ? SaveManager.Load(l, out _) : NewGame.Create(Game.Db); }
            Game.Manager = this; T Get<T>() where T : Component { var c = FindAnyObjectByType<T>(FindObjectsInactive.Include); if (!c) c = gameObject.AddComponent<T>(); return c; }
            Game.Audio = Get<AudioManager>(); Game.Day = Get<DayManager>(); Game.Store = Get<StoreManager>(); Game.Placement = Get<PlacementManager>(); Game.Inventory = Get<InventoryManager>(); Game.Products = Get<ProductManager>(); Game.Economy = Get<EconomyManager>(); Game.Progress = Get<ProgressionManager>(); Game.Upgrades = Get<UpgradeManager>(); Game.Employees = Get<EmployeeManager>(); Game.Customers = Get<CustomerManager>(); Game.Jobs = Get<JobManager>(); Game.Repairs = Get<RepairManager>(); Game.Builder = Get<PCBuilderManager>(); Game.Setups = Get<SetupDesignerManager>(); Game.Events = Get<EventManager>(); Game.UI = Get<UIManager>(); Game.Interaction = Get<InteractionManager>(); Game.Camera = FindAnyObjectByType<CameraController>(); Game.Player = FindAnyObjectByType<PlayerController>();
        }

        void Start()
        {
            foreach (var s in new GameSystem[] { Game.Audio, Game.Store, Game.Placement, Game.Inventory, Game.Products, Game.Economy, Game.Progress, Game.Upgrades, Game.Events, Game.Jobs, Game.Player, Game.Camera, Game.UI, Game.Interaction, Game.Customers, Game.Employees, Game.Repairs, Game.Builder, Game.Setups, Game.Day }) s.Init();
            if (Game.State.goals.Count == 0) Game.Progress.NewDailyGoals(); Ready = true; Game.UI.RefreshAll();
        }

        void Update() { if (!Ready || Game.Day.Paused) return; autosave += Time.deltaTime; if (autosave > 120) Autosave(); }
        public void Autosave() { autosave = 0; if (SaveManager.Save(Game.Slot, Game.State)) Game.UI.ShowSaved(); else GameEvents.Notify(Loc.T("Kayıt yazılamadı! Diskte boş yer olduğunu denetle."), ToastKind.Bad); }

        // ---------------- İş istasyonu sahneleri ----------------
        public void EnterStation(string scene, Action<StationRoot> ready) { if (!InStation) StartCoroutine(Enter(scene, ready)); }
        IEnumerator Enter(string scene, Action<StationRoot> ready)
        {
            InStation = true; station = scene; Game.Player.Locked = true; yield return Game.UI.Fade(true); yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Additive); Game.Camera.Cam.enabled = false; Game.Store.gameObject.SetActive(false); yield return null; ready(StationRoot.Current); yield return Game.UI.Fade(false);
        }
        public void ExitStation() { if (InStation) StartCoroutine(Exit()); }
        IEnumerator Exit()
        {
            Game.UI.CloseStationHud(); yield return Game.UI.Fade(true); Game.Store.gameObject.SetActive(true); Game.Camera.Cam.enabled = true; yield return SceneManager.UnloadSceneAsync(station); InStation = false; Game.Player.Locked = false; yield return Game.UI.Fade(false);
        }

        public void ToMainMenu() { SaveManager.Save(Game.Slot, Game.State); Game.State = null; Time.timeScale = 1; SceneManager.LoadScene("MainMenu"); }
        public void Quit() { SaveManager.Save(Game.Slot, Game.State); quitting = true; Application.Quit(); }
        void OnApplicationQuit() { if (!quitting && Game.State != null && Ready) SaveManager.Save(Game.Slot, Game.State); }
    }
}
