using UnityEngine;

namespace Bytehane
{
    public enum EventSpecial { None, StreamerOrder, CorporateOrder, Contest, NewGpu }

    [CreateAssetMenu(menuName = "Bytehane/Etkinlik")]
    public class GameEventDef : ScriptableObject
    {
        public string id;
        public string displayName;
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
