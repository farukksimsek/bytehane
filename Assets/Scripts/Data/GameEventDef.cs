using UnityEngine;

namespace RigRepair
{
    public enum EventSpecial { None, StreamerOrder, CorporateOrder, Contest, NewGpu }

    [CreateAssetMenu(menuName = "RigRepair/Etkinlik")]
    public class GameEventDef : ScriptableObject
    {
        public string id;
        public string displayName;
        public string Title => Loc.T(displayName);
        public string Desc => Loc.T(description);
        [TextArea] public string description;
        public int minDay = 3;
        public int minLevel = 1;
        public int durationDays = 2;
        public float customerMultiplier = 1;
        public Category[] boosted = new Category[0];
        public float demandMultiplier = 1.5f;
        public EventSpecial special;
        public int rewardMoney;
        [Tooltip("Etkinlik sonunda depoya gelen ödül ürünü")] public ProductDef rewardProduct;
    }
}
