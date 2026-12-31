using UnityEngine;

namespace RigRepair
{
    /// <summary>Çalışma anında kurulan modellerin ortak materyalleri.</summary>
    public class ArtLibrary : ScriptableObject
    {
        [Tooltip("Köşe renkli ana materyal: renk, parlaklık, metal ve ışıma mesh içinde taşınır")] public Material main;
        public Material glass;
        public Material ghost;
        public Material dust;
        public Material screen;
        public Material floorWood, floorTile, floorCarpet, floorConcrete;
        public Material wall;
        [Tooltip("Oyun kapakları, posterler ve tabela (5x5 atlas)")] public Material prints;
        [Tooltip("Baskı atlasları, Loc.Codes sırasıyla: en, tr, es")] public Texture2D[] printsByLang;
        /// <summary>Oyun kapakları, posterler ve tabelalar seçili dilde görünür.</summary>
        public void ApplyLanguage() { if (printsByLang != null && Loc.Index < printsByLang.Length && printsByLang[Loc.Index]) prints.SetTexture("_BaseMap", printsByLang[Loc.Index]); }

        public const int PrintGrid = 5;
        public static Rect PrintRect(int i) => new((i % PrintGrid + .006f) / PrintGrid, (i / PrintGrid + .006f) / PrintGrid, .988f / PrintGrid, .988f / PrintGrid);

        public Material Floor(int i) => i switch { 1 => floorTile, 2 => floorCarpet, 3 => floorConcrete, _ => floorWood };
        public static readonly string[] FloorNames = { "Meşe Parke", "Seramik", "Halı Karo", "Parlak Beton" };
        public static readonly int[] FloorPrices = { 0, 2500, 3500, 5000 };

        public static readonly Color[] WallColors =
        {
            new(.93f,.89f,.82f), new(.62f,.77f,.76f), new(.36f,.44f,.60f), new(.90f,.70f,.60f), new(.55f,.62f,.48f), new(.27f,.27f,.33f)
        };
        public static readonly string[] WallNames = { "Krem", "Nane", "Gece Mavisi", "Şeftali", "Adaçayı", "Antrasit" };
    }
}
