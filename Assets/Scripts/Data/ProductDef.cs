using UnityEngine;

namespace RigRepair
{
    /// <summary>Satılabilen her ürünün verisi. Donanım parçaları için bkz. <see cref="PcPartDef"/>.</summary>
    [CreateAssetMenu(menuName = "RigRepair/Ürün")]
    public class ProductDef : ScriptableObject
    {
        public string id;
        public string displayName;
        public string Title => Loc.T(displayName);
        public string Desc => Loc.T(description);
        public string brand;
        public Category category;
        [Tooltip("Tedarikçiden alış fiyatı (TL)")] public int buyPrice;
        [Tooltip("Piyasanın makul bulduğu satış fiyatı (TL)")] public int marketPrice;
        [Range(1, 5)] public int quality = 2;
        [Range(0, 1)] public float demand = 0.5f;
        public int unlockLevel = 1;
        [Tooltip("Ürünü getirebilen en düşük tedarikçi kademesi")] public int supplierTier = 1;
        [TextArea] public string description;

        [Header("Görünüm")]
        public Tone tone;
        public bool rgb;
        public Color mainColor = Color.gray;
        public Color accentColor = Color.cyan;
        [Tooltip("Baskı atlasındaki kapak sırası")] public int print;
        [Tooltip("Aynı kategorideki biçim çeşidi")] public int variant;
        public GameObject prefab;
        public Texture2D icon;
        [Tooltip("Üzerinde yazı olanların öteki dillerdeki simgeleri (Loc.Codes sırası); boşsa ilk simge kullanılır")] public Texture2D[] icons;
        public Texture2D Icon => icons != null && Loc.Index < icons.Length && icons[Loc.Index] ? icons[Loc.Index] : icon;

        [Header("Oyun ürünleri")]
        public Genre genre;
        [Tooltip("Çıkış günü. O güne kadar satışa açılmaz; ilk hafta talebi yüksektir.")] public int releaseDay;

        public virtual string SpecLine => genre != Genre.None ? CategoryInfo.GenreName(genre) : Desc;
        public bool IsPart => this is PcPartDef;
    }
}
