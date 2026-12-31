using UnityEngine;

namespace RigRepair
{
    /// <summary>Sistemlere tek noktadan erişim. Mağaza sahnesi açılırken GameManager doldurur.</summary>
    public static class Game
    {
        public static GameState State;
        public static int Slot;
        public static GameDatabase Db => GameDatabase.Load();
        public static GameConfig Cfg => Db.config;
        public static ArtLibrary Art => Db.art;

        public static GameManager Manager;
        public static DayManager Day;
        public static StoreManager Store;
        public static PlacementManager Placement;
        public static InventoryManager Inventory;
        public static ProductManager Products;
        public static EconomyManager Economy;
        public static ProgressionManager Progress;
        public static UpgradeManager Upgrades;
        public static EmployeeManager Employees;
        public static CustomerManager Customers;
        public static JobManager Jobs;
        public static RepairManager Repairs;
        public static PCBuilderManager Builder;
        public static SetupDesignerManager Setups;
        public static EventManager Events;
        public static AudioManager Audio;
        public static UIManager UI;
        public static CameraController Camera;
        public static PlayerController Player;
        public static InteractionManager Interaction;
    }

    /// <summary>GameManager'ın sırayla başlattığı oyun sistemi.</summary>
    public abstract class GameSystem : MonoBehaviour
    {
        public virtual void Init() { }
    }
}
