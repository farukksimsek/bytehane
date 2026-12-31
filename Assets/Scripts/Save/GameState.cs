using System;
using System.Collections.Generic;

namespace RigRepair
{
    public enum LedgerType
    {
        Sales, Repair, Build, Setup, Bulk, Reward,
        Stock, Parts, Rent, Power, Salary, Equipment, Expansion, Furniture, Marketing, Refund
    }

    [Serializable] public class StockEntry { public string id; public int depot; public int price; public int discount; }
    [Serializable] public class ShelfSlot { public string id = ""; public int count; }
    [Serializable] public class PlacedFurniture
    {
        public int uid; public string def; public int x, z, rot;
        public List<ShelfSlot> slots = new();
    }
    [Serializable] public class DeliveryLine { public string id; public int count; }
    [Serializable] public class Delivery
    {
        public string supplier; public int day; public float minute; public int cost;
        public List<DeliveryLine> lines = new();
    }
    [Serializable] public class DayReport
    {
        public int day; public int[] ledger = new int[16];
        public int costOfGoods, itemsSold, customers, lostCustomers, jobsDone, supportReceived;
        public float reputationStart, reputationEnd, satisfactionSum; public int satisfactionCount;
        public int Income { get { int s = 0; for (int i = 0; i <= (int)LedgerType.Reward; i++) s += ledger[i]; return s; } }
        public int Expense { get { int s = 0; for (int i = (int)LedgerType.Stock; i < ledger.Length; i++) s += ledger[i]; return s; } }
        public int Net => Income - Expense;
        public float Satisfaction => satisfactionCount == 0 ? 0 : satisfactionSum / satisfactionCount;
    }
    [Serializable] public class Review { public int day; public string name; public int stars; public string text; }
    [Serializable] public class EmployeeData
    {
        public int uid; public string name; public EmployeeRole role; public int skill = 1; public int salary; public float xp; public int look;
    }
    public enum GoalKind { SellItems, SellCategory, EarnMoney, Repairs, Builds, Setups, Satisfaction }
    [Serializable] public class GoalData
    {
        public GoalKind kind; public Category category; public int target, progress, rewardMoney, rewardXp; public bool weekly, done;
    }
    [Serializable] public class ActiveEvent { public string id; public int startDay, endDay; }
    [Serializable] public class Campaign { public CategoryGroup group; public int percent; public int endDay; }

    [Serializable] public class SetupBrief
    {
        public string style = ""; public Tone tone; public bool wantsRgb, minimal, dualMonitor;
        public List<Category> required = new();
    }
    [Serializable] public class SetupItemState { public string id; public float x, y, z, rot; }

    [Serializable] public class JobData
    {
        public int id; public JobType type; public JobStatus status;
        public string customer, customerType, title, request;
        public int dayCreated, dueDay, budget, fee, partsCharge, partsCost, partsEstimate, score, quantity = 1, look;
        public bool special; public string review = "";
        public int assignedTo; public float autoProgress;
        // Tamir
        public string pcModel, faultId, secondFaultId = "", diagnosis = ""; public int diagnosisTries;
        public PcState pc; public List<string> partsUsed = new();
        // PC toplama
        public Purpose purpose; public int targetScore, minRam; public bool wantsRgb; public List<string> chosen = new();
        // Setup
        public SetupBrief brief; public List<SetupItemState> items = new(); public float cableTidy;

        public string Title => JobText.Title(this);
        public string Request => JobText.Request(this);
        public int Total => (fee + partsCharge) * Math.Max(1, quantity);
        /// <summary>JsonUtility boş nesneyi null yerine varsayılan kurduğundan dolu olup olmadığına bakılır.</summary>
        public bool HasPc => pc != null && pc.slots != null && pc.slots.Count > 0;
        public bool Open => status is JobStatus.Waiting or JobStatus.InProgress;
    }

    /// <summary>Kayıt dosyasına yazılan oyun durumunun tamamı.</summary>
    [Serializable] public class GameState
    {
        public const int CurrentVersion = 1;
        public int version = CurrentVersion;
        public string shopName = "Rig & Repair";
        public int day = 1; public float minute = 8.5f * 60; public bool open, closedToday;
        public int openHour = 9, closeHour = 19;
        public int money; public int shopLevel = 1, playerLevel = 1, skillPoints;
        public float shopXp, playerXp, reputation = 20;
        public int[] skills = new int[11]; public float[] skillXp = new float[11];
        public List<StockEntry> stock = new();
        public List<PlacedFurniture> furniture = new();
        public List<string> expansions = new(), equipment = new(), ownedFurniture = new();
        public List<Delivery> deliveries = new();
        public List<JobData> jobs = new();
        public List<EmployeeData> employees = new(), candidates = new();
        public List<Review> reviews = new();
        public List<DayReport> reports = new(); public DayReport today = new();
        public List<GoalData> goals = new();
        public List<ActiveEvent> events = new(); public int lastEventDay;
        public List<Campaign> campaigns = new();
        public int floorStyle, wallStyle; public List<int> ownedFloors = new() { 0 };
        public bool autoRestock;
        public int nextId = 1; public float playTime; public string savedAt = "";
        public int totalSold, totalRepairs, totalBuilds, totalSetups, contestWins; public int tutorialStep;
        public float playerX = 5, playerZ = 3;

        public int NewId() => nextId++;
        public StockEntry Stock(string id)
        {
            var s = stock.Find(e => e.id == id);
            if (s == null) { s = new StockEntry { id = id }; stock.Add(s); }
            return s;
        }
    }
}
