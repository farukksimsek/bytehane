using UnityEngine;

namespace Bytehane
{
    public enum EquipmentEffect { FastScrews, Diagnose, AntiStatic, AirCleaner, CleanBoost, PasteGuide, Benchmark, CableManage, FastPart }

    [CreateAssetMenu(menuName = "Bytehane/Ekipman")]
    public class EquipmentDef : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        public EquipmentEffect effect;
        public int price;
        public int shopLevel = 1;
        public string iconGlyph = "wrench";
    }
}
