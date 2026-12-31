using System.Collections.Generic;

namespace RigRepair
{
    public enum Category
    {
        Cpu, Gpu, Motherboard, Ram, Ssd, Hdd, Psu, Case, Cooler, Fan,
        Prebuilt,
        Monitor, Keyboard, Mouse, Headset, Microphone, Speaker, Mousepad, Webcam, Chair,
        Game, GameCode, GameAccessory, Collectible,
        Desk, MonitorArm, MicArm, RgbLight, LedStrip, DeskDecor, CableKit
    }

    public enum CategoryGroup { Components, Computers, Peripherals, Games, SetupItems }
    public enum Tone { Black, White, Grey, Wood, Pink, Colorful }
    public enum Genre { None, Aksiyon, Macera, Yaris, Spor, Strateji, Simulasyon, Rpg, Korku }
    public enum FormFactor { ITX, MATX, ATX }
    public enum RamType { DDR4, DDR5 }
    public enum Purpose { Gaming1080, Gaming1440, Gaming4K, Stream, Office, VideoEdit, Design, Student }
    public enum FurnitureKind { Shelf, Counter, RepairBench, BuildBench, SetupBench, DepotRack, Decor, Rug, WallDecor }
    public enum EmployeeRole { Cashier, Sales, Technician, Stocker, Manager }
    public enum JobType { Repair, Build, Setup }
    public enum JobStatus { Waiting, InProgress, Ready, Delivered, Cancelled }
    public enum CustomerIntent { Shop, RepairDrop, BuildOrder, SetupOrder, Pickup }
    public enum ToastKind { Info, Good, Bad, Money, Level }
    public enum SkillId
    {
        Diagnosis, Cleaning, PartSwap, Assembly, Thermal, AdvancedRepair,
        Sales, Service, Pricing, Stock, Marketing
    }

    /// <summary>Kategorilerin Türkçe adları ve gruplandırması.</summary>
    public static class CategoryInfo
    {
        static readonly Dictionary<Category, string> Names = new()
        {
            { Category.Cpu, "İşlemci" }, { Category.Gpu, "Ekran Kartı" }, { Category.Motherboard, "Anakart" },
            { Category.Ram, "RAM" }, { Category.Ssd, "SSD" }, { Category.Hdd, "HDD" }, { Category.Psu, "Güç Kaynağı" },
            { Category.Case, "Kasa" }, { Category.Cooler, "İşlemci Soğutucu" }, { Category.Fan, "Kasa Fanı" },
            { Category.Prebuilt, "Hazır Bilgisayar" }, { Category.Monitor, "Monitör" }, { Category.Keyboard, "Klavye" },
            { Category.Mouse, "Mouse" }, { Category.Headset, "Kulaklık" }, { Category.Microphone, "Mikrofon" },
            { Category.Speaker, "Hoparlör" }, { Category.Mousepad, "Mousepad" }, { Category.Webcam, "Webcam" },
            { Category.Chair, "Gaming Koltuğu" }, { Category.Game, "PC Oyunu" }, { Category.GameCode, "Dijital Kod" },
            { Category.GameAccessory, "Oyun Aksesuarı" }, { Category.Collectible, "Koleksiyon" }, { Category.Desk, "Masa" },
            { Category.MonitorArm, "Monitör Kolu" }, { Category.MicArm, "Mikrofon Kolu" }, { Category.RgbLight, "RGB Işık" },
            { Category.LedStrip, "LED Şerit" }, { Category.DeskDecor, "Masa Dekoru" }, { Category.CableKit, "Kablo Düzeni" },
        };

        public static string Name(Category c) => Loc.T(Names[c]);

        public static CategoryGroup Group(Category c)
        {
            if (c <= Category.Fan) return CategoryGroup.Components;
            if (c == Category.Prebuilt) return CategoryGroup.Computers;
            if (c <= Category.Chair) return CategoryGroup.Peripherals;
            if (c <= Category.Collectible) return CategoryGroup.Games;
            return CategoryGroup.SetupItems;
        }

        public static string GroupName(CategoryGroup g) => g switch
        {
            CategoryGroup.Components => Loc.T("Bilgisayar Parçaları"),
            CategoryGroup.Computers => Loc.T("Hazır Bilgisayarlar"),
            CategoryGroup.Peripherals => Loc.T("Çevre Birimleri"),
            CategoryGroup.Games => Loc.T("Oyun Ürünleri"),
            _ => Loc.T("Setup Eşyaları")
        };

        /// <summary>Bir raf gözüne sığan en fazla adet.</summary>
        public static int StackSize(Category c) => c switch
        {
            Category.Prebuilt or Category.Case or Category.Monitor or Category.Chair or Category.Desk => 1,
            Category.Gpu or Category.Motherboard or Category.Psu or Category.Cooler or Category.Speaker => 3,
            Category.Game or Category.GameCode or Category.Ssd or Category.Ram => 6,
            _ => 4
        };

        /// <summary>Depoda kapladığı hacim birimi.</summary>
        public static int Volume(Category c) => c switch
        {
            Category.Chair or Category.Desk => 4,
            Category.Prebuilt or Category.Case or Category.Monitor => 3,
            Category.Gpu or Category.Motherboard or Category.Psu or Category.Cooler or Category.Speaker => 2,
            _ => 1
        };

        public static string GenreName(Genre g) => g switch
        {
            Genre.Yaris => Loc.T("Yarış"), Genre.Simulasyon => Loc.T("Simülasyon"), Genre.Rpg => Loc.T("RPG"), Genre.None => "", Genre.Aksiyon => Loc.T("Aksiyon"), Genre.Macera => Loc.T("Macera"), Genre.Spor => Loc.T("Spor"), Genre.Strateji => Loc.T("Strateji"), _ => Loc.T("Korku")
        };

        public static string PurposeName(Purpose p) => p switch
        {
            Purpose.Gaming1080 => Loc.T("1080p Oyun"), Purpose.Gaming1440 => Loc.T("1440p Oyun"), Purpose.Gaming4K => Loc.T("4K Oyun"),
            Purpose.Stream => Loc.T("Yayın"), Purpose.Office => Loc.T("Ofis"), Purpose.VideoEdit => Loc.T("Video Düzenleme"),
            Purpose.Design => Loc.T("Tasarım"), _ => Loc.T("Öğrenci")
        };

        public static string ToneName(Tone t) => t switch
        {
            Tone.Black => Loc.T("Siyah"), Tone.White => Loc.T("Beyaz"), Tone.Grey => Loc.T("Gri"), Tone.Wood => Loc.T("Ahşap"), Tone.Pink => Loc.T("Pembe"), _ => Loc.T("Renkli")
        };

        public static string RoleName(EmployeeRole r) => r switch
        {
            EmployeeRole.Cashier => Loc.T("Kasiyer"), EmployeeRole.Sales => Loc.T("Satış Danışmanı"),
            EmployeeRole.Technician => Loc.T("Teknik Servis Uzmanı"), EmployeeRole.Stocker => Loc.T("Depo Görevlisi"), _ => Loc.T("Mağaza Yöneticisi")
        };
    }
}
