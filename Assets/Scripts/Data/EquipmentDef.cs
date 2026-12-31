using UnityEngine;

namespace RigRepair
{
    public enum EquipmentEffect { FastScrews, Diagnose, AntiStatic, AirCleaner, CleanBoost, PasteGuide, Benchmark, CableManage, FastPart }

    [CreateAssetMenu(menuName = "RigRepair/Ekipman")]
    public class EquipmentDef : ScriptableObject
    {
        public string id;
        public string displayName;
        public string Title => Loc.T(displayName);
        public string Desc => Loc.T(description);
        [TextArea] public string description;
        public EquipmentEffect effect;
        public int price;
        public int shopLevel = 1;
        public string iconGlyph = "wrench";
    }
}
