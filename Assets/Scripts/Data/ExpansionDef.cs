using UnityEngine;

namespace RigRepair
{
    [CreateAssetMenu(menuName = "RigRepair/Genişletme")]
    public class ExpansionDef : ScriptableObject
    {
        public string id;
        public string displayName;
        public string Title => Loc.T(displayName);
        public string Desc => Loc.T(description);
        [TextArea] public string description;
        public int order;
        public int price;
        public int shopLevel;
        public int reputation;
        [Tooltip("Metre cinsinden alan (x, z, genişlik, derinlik)")] public RectInt area;
        [Tooltip("Asma kat gibi yükseltilmiş alanların yüksekliği")] public float elevation;
        [Tooltip("Komşu alana tam açık mı (satış alanı) yoksa alçak duvarla mı ayrılır")] public bool openPlan = true;
        public Color floorTint = Color.white;
        public int depotCapacity;
        public int prestige;
        public int dailyRent;
        public float customerBonus;
    }
}
