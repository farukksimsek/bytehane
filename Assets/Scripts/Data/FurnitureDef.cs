using UnityEngine;

namespace RigRepair
{
    [CreateAssetMenu(menuName = "RigRepair/Mobilya")]
    public class FurnitureDef : ScriptableObject
    {
        public string id;
        public string displayName;
        public string Title => Loc.T(displayName);
        public FurnitureKind kind;
        [Tooltip("Izgara hücresi (0,5 m) cinsinden taban")] public Vector2Int size = Vector2Int.one;
        public float height = 1;
        public int price;
        public int prestige;
        public int unlockLevel = 1;
        [Tooltip("Raf gözü sayısı")] public int slots;
        public Vector3[] slotPositions = new Vector3[0];
        [Tooltip("Rafın kabul ettiği gruplar; boşsa hepsi")] public CategoryGroup[] accepts = new CategoryGroup[0];
        [Tooltip("Depo rafının eklediği hacim")] public int depotCapacity;
        [Tooltip("Etkileşim için ön tarafında boşluk ister")] public bool needsFront;
        [Tooltip("Mağazada en az bir tane kalmalı")] public bool essential;
        public Color mainColor = Color.white;
        public GameObject prefab;
        public Texture2D icon;
        [Tooltip("Üzerinde yazı olanların öteki dillerdeki simgeleri (Loc.Codes sırası); boşsa ilk simge kullanılır")] public Texture2D[] icons;
        public Texture2D Icon => icons != null && Loc.Index < icons.Length && icons[Loc.Index] ? icons[Loc.Index] : icon;

        public bool Blocks => kind != FurnitureKind.Rug && kind != FurnitureKind.WallDecor;
        public bool Interactive => kind is FurnitureKind.Shelf or FurnitureKind.Counter or FurnitureKind.RepairBench
            or FurnitureKind.BuildBench or FurnitureKind.SetupBench or FurnitureKind.DepotRack;

        public bool Accepts(Category c)
        {
            if (kind != FurnitureKind.Shelf) return false;
            var g = CategoryInfo.Group(c);
            if (g == CategoryGroup.SetupItems) g = CategoryGroup.Peripherals;
            if (accepts == null || accepts.Length == 0) return true;
            foreach (var a in accepts) if (a == g) return true;
            return false;
        }
    }
}
