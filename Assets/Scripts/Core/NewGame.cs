using System.Linq;

namespace RigRepair
{
    /// <summary>Yeni oyunun başlangıç mağazası ve stoku.</summary>
    public static class NewGame
    {
        public static GameState Create(GameDatabase db, string name = "Rig & Repair")
        {
            var s = new GameState { money = db.config.startMoney, shopName = name }; s.today.day = 1; s.today.reputationStart = s.reputation; s.expansions.Add(db.expansions.OrderBy(e => e.order).First().id);
            void F(string def, int x, int z, int rot) { var d = db.Furniture(def); var p = new PlacedFurniture { uid = s.NewId(), def = def, x = x, z = z, rot = rot }; for (int i = 0; i < d.slots; i++) p.slots.Add(new ShelfSlot()); s.furniture.Add(p); }
            F("raf_parca", 1, 15, 0); F("raf_aksesuar", 6, 15, 0); F("raf_oyun", 11, 15, 0); F("depo_rafi", 16, 15, 0); F("tamir_masasi", 18, 9, 1); F("toplama_masasi", 18, 4, 1); F("kasa", 1, 5, 0); F("bitki_buyuk", 0, 13, 0); F("bitki_kucuk", 19, 1, 0); F("hali_dikdortgen", 9, 8, 0); F("poster_1", 19, 13, 1);
            void Stock(string id, int n) { if (db.Product(id)) s.Stock(id).depot += n; } foreach (var (id, n) in Starter) Stock(id, n); return s;
        }
        static readonly (string, int)[] Starter =
        {
            ("ram_d4_8", 3), ("ssd_500", 2), ("psu_550", 1), ("fan_basic", 2), ("kb_basic", 2), ("ms_basic", 3), ("hs_basic", 2), ("mp_basic", 2), ("game_01", 3), ("game_02", 3), ("game_03", 2), ("game_04", 2)
        };
    }
}
