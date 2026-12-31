using UnityEngine;

namespace RigRepair
{
    [CreateAssetMenu(menuName = "RigRepair/Tedarikçi")]
    public class SupplierDef : ScriptableObject
    {
        public string id;
        public string displayName;
        public string Title => Loc.T(displayName);
        public string Desc => Loc.T(description);
        [TextArea] public string description;
        public int tier = 1;
        public int shopLevel = 1;
        public float priceMultiplier = 1;
        [Tooltip("Oyun içi dakika; 0 ise ertesi sabah")] public int deliveryMinutes;
        public int shippingFee;
        [Tooltip("Teslimatta bozuk çıkma ihtimali (iade edilir)")] [Range(0, .3f)] public float defectRate;
    }
}
