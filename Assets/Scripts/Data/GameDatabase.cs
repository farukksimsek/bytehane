using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RigRepair
{
    /// <summary>Tüm ScriptableObject verisinin merkezi dizini. Resources/GameDatabase olarak yüklenir.</summary>
    [CreateAssetMenu(menuName = "RigRepair/Veritabanı")]
    public class GameDatabase : ScriptableObject
    {
        public GameConfig config;
        public ArtLibrary art;
        public AudioLibrary audio;
        public List<ProductDef> products = new();
        public List<CustomerTypeDef> customers = new();
        public List<FaultDef> faults = new();
        public List<FurnitureDef> furniture = new();
        public List<ExpansionDef> expansions = new();
        public List<EquipmentDef> equipment = new();
        public List<SupplierDef> suppliers = new();
        public List<GameEventDef> events = new();

        Dictionary<string, ProductDef> productMap;
        Dictionary<string, FurnitureDef> furnitureMap;

        static GameDatabase cached;
        public static GameDatabase Load()
        {
            if (cached) return cached; cached = Resources.Load<GameDatabase>("GameDatabase"); if (cached && cached.art && Application.isPlaying) { cached.art.ApplyLanguage(); Loc.Changed += cached.art.ApplyLanguage; } return cached;
        }

        public ProductDef Product(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (productMap == null || productMap.Count != products.Count) productMap = products.ToDictionary(p => p.id);
            return productMap.TryGetValue(id, out var p2) ? p2 : null;
        }
        public PcPartDef Part(string id) => Product(id) as PcPartDef;

        public FurnitureDef Furniture(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (furnitureMap == null || furnitureMap.Count != furniture.Count) furnitureMap = furniture.ToDictionary(p => p.id);
            return furnitureMap.TryGetValue(id, out var f) ? f : null;
        }

        public IEnumerable<PcPartDef> Parts(Category c) => products.OfType<PcPartDef>().Where(p => p.category == c);
        public FaultDef Fault(string id) => faults.Find(f => f.id == id);
        public ExpansionDef Expansion(string id) => expansions.Find(f => f.id == id);
        public SupplierDef Supplier(string id) => suppliers.Find(f => f.id == id);
        public GameEventDef Event(string id) => events.Find(f => f.id == id);
        public CustomerTypeDef Customer(string id) => customers.Find(f => f.id == id);
    }
}
