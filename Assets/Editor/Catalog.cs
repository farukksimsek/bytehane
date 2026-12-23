using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Bytehane.EditorTools
{
    /// <summary>
    /// Oyunun başlangıç içeriği. Menüden "Bytehane > İçeriği Üret" bu tabloyu ScriptableObject dosyalarına yazar;
    /// sonrasında değerler Inspector'dan değiştirilebilir. Bütün marka ve oyun adları hayalîdir.
    /// </summary>
    public static class Catalog
    {
        static Color C(string h) => ModelUtil.Hex(h);
        static Color ToneColor(Tone t) => t switch { Tone.White => C("EEF0F3"), Tone.Grey => C("8E949D"), Tone.Wood => C("A9754B"), Tone.Pink => C("F2A9C4"), Tone.Colorful => C("4C78C0"), _ => C("23262D") };
        static int Round(float v) => v >= 1000 ? Mathf.RoundToInt(v / 50) * 50 - 1 : Mathf.RoundToInt(v / 10) * 10 - 1;

        static T Base<T>(string id, string name, string brand, Category cat, int buy, float margin, int quality, float demand, int level, Tone tone, string accent, bool rgb = false) where T : ProductDef
        {
            var p = ScriptableObject.CreateInstance<T>(); p.name = p.id = id; p.displayName = name; p.brand = brand; p.category = cat; p.buyPrice = buy; p.marketPrice = Round(buy * margin); p.quality = quality; p.demand = demand; p.unlockLevel = level;
            p.supplierTier = level >= 7 && quality >= 5 ? 3 : level >= 3 && quality >= 4 ? 2 : 1; p.tone = tone; p.mainColor = ToneColor(tone); p.accentColor = C(accent); p.rgb = rgb; return p;
        }

        public static List<ProductDef> Products()
        {
            var l = new List<ProductDef>();
            PcPartDef Part(string id, string name, string brand, Category cat, int buy, int q, float d, int lv, Tone t, string acc, bool rgb = false, string desc = "") { var p = Base<PcPartDef>(id, name, brand, cat, buy, 1.32f, q, d, lv, t, acc, rgb); p.description = desc; l.Add(p); return p; }

            // İşlemciler: Volta (VX1, DDR5) ve Astra (AS4 DDR4, AS5 DDR5)
            void Cpu(string id, string name, string brand, string sock, int buy, int score, int w, bool igpu, int q, float d, int lv, string desc) { var p = Part(id, name, brand, Category.Cpu, buy, q, d, lv, Tone.Grey, brand == "Volta" ? "3D8BFF" : "FF7A3D", false, desc); p.socket = sock; p.score = score; p.watts = w; p.integratedGraphics = igpu; }
            Cpu("cpu_a4_3", "Astra Core A3", "Astra", "AS4", 2300, 32, 60, true, 2, .5f, 1, "Günlük işler ve okul için yeterli.");
            Cpu("cpu_a4_5", "Astra Core A5", "Astra", "AS4", 3700, 46, 65, false, 3, .65f, 1, "1080p oyunun fiyat performans kralı.");
            Cpu("cpu_v_3", "Volta V3", "Volta", "VX1", 3300, 42, 60, true, 3, .45f, 1, "Sessiz, serin ve dahili grafikli.");
            Cpu("cpu_v_5", "Volta V5", "Volta", "VX1", 5600, 60, 95, true, 3, .6f, 2, "Oyun ve iş arasında dengeli.");
            Cpu("cpu_a5_5", "Astra Core A5 Neo", "Astra", "AS5", 6100, 66, 90, true, 4, .6f, 3, "Yeni nesil altı çekirdek.");
            Cpu("cpu_a4_7", "Astra Core A7", "Astra", "AS4", 5200, 57, 95, false, 3, .4f, 2, "Eski anakartlara güçlü yükseltme.");
            Cpu("cpu_v_7", "Volta V7", "Volta", "VX1", 9400, 80, 125, true, 4, .5f, 4, "Yayın ve render için çok çekirdek.");
            Cpu("cpu_a5_7", "Astra Core A7 Neo 3D", "Astra", "AS5", 11200, 90, 120, true, 5, .6f, 5, "Oyuncuların gözdesi, dev önbellek.");
            Cpu("cpu_v_9", "Volta V9 Titan", "Volta", "VX1", 16500, 101, 180, true, 5, .35f, 7, "İş istasyonu sınıfı güç.");
            Cpu("cpu_a5_9", "Astra Core A9 Neo", "Astra", "AS5", 18500, 105, 170, true, 5, .35f, 8, "En iyisini isteyenlere.");

            // Ekran kartları
            void Gpu(string id, string name, string brand, int buy, int score, int w, int mm, int q, float d, int lv, Tone t = Tone.Black, bool rgb = false, int release = 0) { var p = Part(id, name, brand, Category.Gpu, buy, q, d, lv, t, brand == "Pixelon" ? "76D13C" : "E8374A", rgb, "Bellek ve soğutması sınıfına göre dengeli."); p.score = score; p.watts = w; p.sizeMm = mm; p.releaseDay = release; }
            Gpu("gpu_p_10", "Pixelon P10", "Pixelon", 4300, 28, 75, 175, 2, .45f, 1); Gpu("gpu_r_30", "Radiant R30", "Radiant", 6200, 42, 115, 205, 3, .6f, 1); Gpu("gpu_p_20", "Pixelon P20", "Pixelon", 8200, 54, 130, 230, 3, .75f, 1);
            Gpu("gpu_r_50", "Radiant R50", "Radiant", 10400, 63, 170, 245, 3, .6f, 2); Gpu("gpu_p_30", "Pixelon P30", "Pixelon", 13200, 74, 200, 265, 4, .7f, 3, Tone.Black, true); Gpu("gpu_p_30w", "Pixelon P30 Kar", "Pixelon", 14200, 75, 200, 265, 4, .5f, 3, Tone.White, true);
            Gpu("gpu_r_70", "Radiant R70", "Radiant", 17500, 86, 240, 290, 4, .55f, 4); Gpu("gpu_p_40", "Pixelon P40 Pro", "Pixelon", 25500, 101, 285, 310, 5, .5f, 5, Tone.Black, true); Gpu("gpu_r_90", "Radiant R90 XT", "Radiant", 31000, 110, 330, 325, 5, .4f, 7, Tone.Grey, true);
            Gpu("gpu_p_50", "Pixelon P50 Zirve", "Pixelon", 52000, 130, 420, 340, 5, .35f, 8, Tone.Black, true); Gpu("gpu_p_35", "Pixelon P35 Yeni Nesil", "Pixelon", 18800, 92, 220, 270, 5, .8f, 4, Tone.Black, true, 12);

            // Anakartlar
            void Mb(string id, string name, string brand, string sock, RamType rt, FormFactor ff, int buy, int slots, int q, int lv, Tone t, string pcb, string acc, bool rgb = false) { var p = Part(id, name, brand, Category.Motherboard, buy, q, .35f, lv, t, acc, rgb); p.socket = sock; p.ramType = rt; p.formFactor = ff; p.ramSlots = slots; p.maxRamGb = slots * 48; if (t != Tone.White) p.mainColor = C(pcb); }
            Mb("mb_a4_m", "Temel A420M", "Devrel", "AS4", RamType.DDR4, FormFactor.MATX, 1850, 2, 2, 1, Tone.Black, "1F4D3A", "F2C14E"); Mb("mb_v_m", "Temel V610M", "Devrel", "VX1", RamType.DDR5, FormFactor.MATX, 2700, 2, 2, 1, Tone.Black, "20405E", "3D8BFF"); Mb("mb_a4_atx", "Kale A550 ATX", "Kale", "AS4", RamType.DDR4, FormFactor.ATX, 3100, 4, 3, 2, Tone.Black, "22262E", "E8833A");
            Mb("mb_a5_m", "Devrel A650M", "Devrel", "AS5", RamType.DDR5, FormFactor.MATX, 4100, 4, 3, 3, Tone.Black, "22262E", "2BB3A3"); Mb("mb_v_atx", "Kale V790 Gaming", "Kale", "VX1", RamType.DDR5, FormFactor.ATX, 6100, 4, 4, 4, Tone.Black, "1C1F26", "E8374A", true); Mb("mb_a5_atx", "Kale A870 Kar", "Kale", "AS5", RamType.DDR5, FormFactor.ATX, 7400, 4, 5, 5, Tone.White, "", "7FC7D9", true); Mb("mb_a5_itx", "Mikro A650I", "Mikro", "AS5", RamType.DDR5, FormFactor.ITX, 6300, 2, 4, 4, Tone.Black, "1C1F26", "B58CFF");

            // RAM
            void Ram(string id, string name, string brand, RamType rt, int gb, int mhz, int buy, int q, float d, int lv, Tone t, string acc, bool rgb = false) { var p = Part(id, name, brand, Category.Ram, buy, q, d, lv, t, acc, rgb); p.ramType = rt; p.capacityGb = gb; p.speed = mhz; }
            Ram("ram_d4_8", "Çevik 8 GB DDR4", "Çevik", RamType.DDR4, 8, 3200, 620, 2, .7f, 1, Tone.Black, "2BB3A3"); Ram("ram_d5_8", "Çevik 8 GB DDR5", "Çevik", RamType.DDR5, 8, 5200, 880, 2, .5f, 1, Tone.Black, "3D8BFF"); Ram("ram_d4_16", "Çevik 16 GB DDR4", "Çevik", RamType.DDR4, 16, 3600, 1250, 3, .7f, 1, Tone.Grey, "F2C14E");
            Ram("ram_d5_16", "Hızar 16 GB DDR5", "Hızar", RamType.DDR5, 16, 6000, 1900, 4, .65f, 2, Tone.Black, "E8374A"); Ram("ram_d4_16r", "Hızar RGB 16 GB DDR4", "Hızar", RamType.DDR4, 16, 3600, 1550, 3, .6f, 2, Tone.Black, "B58CFF", true); Ram("ram_d5_16w", "Hızar RGB Kar 16 GB", "Hızar", RamType.DDR5, 16, 6400, 2350, 4, .55f, 4, Tone.White, "7FF2FF", true); Ram("ram_d5_32", "Hızar RGB 32 GB DDR5", "Hızar", RamType.DDR5, 32, 6400, 4200, 5, .4f, 5, Tone.Black, "FF4FA0", true);

            // Depolama
            void Disk(string id, string name, string brand, Category c, int gb, int mbs, int buy, int q, float d, int lv, string acc) { var p = Part(id, name, brand, c, buy, q, d, lv, Tone.Black, acc); p.capacityGb = gb; p.speed = mbs; p.score = mbs / 70; }
            Disk("ssd_500", "Kıvılcım 500 GB", "Kıvılcım", Category.Ssd, 500, 3200, 950, 2, .7f, 1, "F28C4B"); Disk("ssd_1000", "Kıvılcım 1 TB", "Kıvılcım", Category.Ssd, 1000, 3500, 1650, 3, .75f, 1, "F28C4B"); Disk("ssd_1000p", "Şimşek Pro 1 TB", "Şimşek", Category.Ssd, 1000, 7200, 2700, 4, .6f, 3, "3D8BFF"); Disk("ssd_2000p", "Şimşek Pro 2 TB", "Şimşek", Category.Ssd, 2000, 7300, 4600, 5, .45f, 5, "3D8BFF"); Disk("ssd_4000", "Şimşek Arşiv 4 TB", "Şimşek", Category.Ssd, 4000, 7000, 8900, 5, .2f, 7, "F2C14E");
            Disk("hdd_1000", "Ambar 1 TB HDD", "Ambar", Category.Hdd, 1000, 180, 900, 2, .3f, 1, "8E949D"); Disk("hdd_4000", "Ambar 4 TB HDD", "Ambar", Category.Hdd, 4000, 210, 2300, 3, .3f, 2, "8E949D");

            // Güç kaynakları
            void Psu(string id, string name, string brand, int w, int buy, int q, float d, int lv, Tone t, string acc) { var p = Part(id, name, brand, Category.Psu, buy, q, d, lv, t, acc); p.watts = w; }
            Psu("psu_350", "Eko 350W", "Eko", 350, 780, 1, .2f, 1, Tone.Grey, "8E949D"); Psu("psu_550", "Direnç 550W Bronz", "Direnç", 550, 1450, 3, .55f, 1, Tone.Black, "E8833A"); Psu("psu_650", "Direnç 650W Bronz", "Direnç", 650, 1950, 3, .5f, 2, Tone.Black, "E8833A"); Psu("psu_750", "Direnç 750W Altın", "Direnç", 750, 2900, 4, .5f, 3, Tone.Black, "F2C14E"); Psu("psu_850w", "Direnç 850W Altın Kar", "Direnç", 850, 3700, 4, .4f, 4, Tone.White, "F2C14E"); Psu("psu_1200", "Direnç 1200W Platin", "Direnç", 1200, 6800, 5, .2f, 6, Tone.Black, "D8E3EE");

            // Kasalar (score = cam panel)
            void Case(string id, string name, string brand, FormFactor ff, int gpu, int cool, int fans, int buy, int q, float d, int lv, Tone t, string acc, bool glass, bool rgb = false) { var p = Part(id, name, brand, Category.Case, buy, q, d, lv, t, acc, rgb); p.formFactor = ff; p.maxGpuMm = gpu; p.maxCoolerMm = cool; p.fanSlots = fans; p.score = glass ? 1 : 0; }
            Case("case_ofis", "Sade Ofis Kasası", "Kutu", FormFactor.MATX, 260, 150, 1, 950, 2, .35f, 1, Tone.Black, "8E949D", false); Case("case_mesh", "Meltem Mesh", "Kutu", FormFactor.ATX, 330, 165, 2, 1700, 3, .55f, 1, Tone.Black, "2BB3A3", true); Case("case_mini", "Mini Küp", "Kutu", FormFactor.MATX, 285, 158, 2, 1900, 3, .4f, 2, Tone.White, "F2A9C4", true);
            Case("case_rgb", "Işıltı RGB", "Fener", FormFactor.ATX, 340, 170, 2, 2500, 3, .6f, 2, Tone.Black, "42D6F5", true, true); Case("case_kar", "Kar Tanesi RGB", "Fener", FormFactor.ATX, 350, 172, 2, 3400, 4, .55f, 4, Tone.White, "7FF2FF", true, true); Case("case_zirve", "Zirve Akvaryum", "Fener", FormFactor.ATX, 400, 185, 2, 5600, 5, .35f, 6, Tone.Black, "FF4FA0", true, true);

            // Soğutucular
            void Cool(string id, string name, string brand, int w, int mm, int buy, int q, float d, int lv, Tone t, string acc, bool rgb, params string[] socks) { var p = Part(id, name, brand, Category.Cooler, buy, q, d, lv, t, acc, rgb); p.watts = w; p.sizeMm = mm; p.supportedSockets = socks; }
            Cool("cool_temel", "Esinti 80", "Esinti", 75, 70, 420, 2, .3f, 1, Tone.Grey, "8E949D", false, "AS4", "VX1", "AS5"); Cool("cool_kule", "Esinti Kule 120", "Esinti", 140, 150, 950, 3, .5f, 1, Tone.Black, "2BB3A3", false, "AS4", "VX1", "AS5"); Cool("cool_rgb", "Esinti Kule RGB", "Esinti", 155, 154, 1350, 3, .5f, 2, Tone.Black, "FF4FA0", true, "AS4", "VX1", "AS5"); Cool("cool_beyaz", "Buzul Kar RGB", "Buzul", 190, 158, 2300, 4, .4f, 4, Tone.White, "7FF2FF", true, "AS4", "VX1", "AS5"); Cool("cool_dev", "Buzul İkiz Kule", "Buzul", 260, 165, 3600, 5, .3f, 6, Tone.Black, "D8E3EE", false, "VX1", "AS5");
            void Fan(string id, string name, int rpm, int buy, int q, float d, int lv, Tone t, string acc, bool rgb) { var p = Part(id, name, "Esinti", Category.Fan, buy, q, d, lv, t, acc, rgb); p.speed = rpm; }
            Fan("fan_basic", "Esinti 120 mm Fan", 1200, 210, 2, .5f, 1, Tone.Black, "8E949D", false); Fan("fan_rgb", "Esinti RGB Fan", 1400, 390, 3, .6f, 1, Tone.Black, "42D6F5", true); Fan("fan_kar", "Buzul Kar RGB Fan", 1600, 560, 4, .45f, 4, Tone.White, "7FF2FF", true);

            ProductDef P(string id, string name, string brand, Category cat, int buy, int q, float d, int lv, Tone t, string acc, int variant = 0, bool rgb = false, string desc = "") { var p = Base<ProductDef>(id, name, brand, cat, buy, cat == Category.Prebuilt ? 1.24f : 1.5f, q, d, lv, t, acc, rgb); p.variant = variant; p.description = desc; l.Add(p); return p; }

            // Hazır bilgisayarlar
            P("pc_ofis", "Bytehane Ofis", "Bytehane", Category.Prebuilt, 12800, 2, .35f, 2, Tone.Black, "8E949D", 0, false, "A3 işlemci, 16 GB RAM, 500 GB SSD"); P("pc_oyun1", "Bytehane Çırak", "Bytehane", Category.Prebuilt, 23500, 3, .45f, 2, Tone.Black, "2BB3A3", 0, true, "A5 işlemci, P20 ekran kartı, 16 GB RAM"); P("pc_oyun2", "Bytehane Kalfa", "Bytehane", Category.Prebuilt, 36500, 4, .45f, 4, Tone.White, "7FF2FF", 0, true, "V5 işlemci, P30 ekran kartı, 32 GB RAM");
            P("pc_oyun3", "Bytehane Usta", "Bytehane", Category.Prebuilt, 68000, 5, .3f, 6, Tone.Black, "FF4FA0", 0, true, "A7 Neo 3D, P40 Pro, 32 GB RAM"); P("pc_is", "Bytehane İstasyon", "Bytehane", Category.Prebuilt, 79000, 5, .25f, 7, Tone.Grey, "3D8BFF", 0, false, "V9 Titan, 64 GB RAM, 4 TB SSD");

            // Monitörler (0 = 24", 1 = 27", 2 = ultra geniş)
            P("mon_24", "Berrak 24\" 75 Hz", "Berrak", Category.Monitor, 2900, 2, .5f, 1, Tone.Black, "2BB3A3", 0, false, "24 inç, Full HD"); P("mon_24w", "Berrak 24\" Beyaz", "Berrak", Category.Monitor, 3300, 3, .4f, 2, Tone.White, "7FC7D9", 0, false, "24 inç, Full HD, 100 Hz"); P("mon_24g", "Berrak Ofis 24\"", "Berrak", Category.Monitor, 3500, 3, .35f, 2, Tone.Grey, "8E949D", 0, false, "24 inç, göz koruma"); P("mon_27", "Berrak 27\" 165 Hz", "Berrak", Category.Monitor, 5400, 4, .6f, 3, Tone.Black, "E8374A", 1, true, "27 inç, 1440p, 165 Hz"); P("mon_27w", "Berrak 27\" Kar", "Berrak", Category.Monitor, 5900, 4, .45f, 4, Tone.White, "7FF2FF", 1, true, "27 inç, 1440p, 180 Hz"); P("mon_uw", "Ufuk Ultra Geniş 34\"", "Ufuk", Category.Monitor, 11800, 5, .35f, 6, Tone.Black, "B58CFF", 2, true, "34 inç, 3440x1440");
            // Klavyeler (0 = tam boy, 1 = kompakt)
            P("kb_basic", "Tıkır Temel", "Tıkır", Category.Keyboard, 280, 2, .6f, 1, Tone.Black, "8E949D"); P("kb_white", "Tıkır Beyaz", "Tıkır", Category.Keyboard, 520, 3, .5f, 1, Tone.White, "7FC7D9", 1); P("kb_wood", "Tıkır Ceviz", "Tıkır", Category.Keyboard, 900, 4, .35f, 2, Tone.Wood, "E8D3B0", 1); P("kb_grey", "Tıkır Sessiz Pro", "Tıkır", Category.Keyboard, 780, 3, .4f, 2, Tone.Grey, "2BB3A3"); P("kb_rgb", "Tıkır Mekanik RGB", "Tıkır", Category.Keyboard, 1150, 4, .75f, 2, Tone.Black, "42D6F5", 0, true); P("kb_pink", "Tıkır Şeker", "Tıkır", Category.Keyboard, 990, 3, .45f, 3, Tone.Pink, "FFFFFF", 1); P("kb_pro", "Tıkır Şampiyon", "Tıkır", Category.Keyboard, 2300, 5, .45f, 5, Tone.Black, "FF4FA0", 1, true);
            // Mouse
            P("ms_basic", "Sürgü Temel", "Sürgü", Category.Mouse, 170, 2, .65f, 1, Tone.Black, "8E949D"); P("ms_white", "Sürgü Beyaz", "Sürgü", Category.Mouse, 360, 3, .5f, 1, Tone.White, "7FC7D9"); P("ms_wood", "Sürgü Doğal", "Sürgü", Category.Mouse, 520, 3, .25f, 2, Tone.Wood, "E8D3B0"); P("ms_grey", "Sürgü Ergo", "Sürgü", Category.Mouse, 560, 3, .4f, 2, Tone.Grey, "2BB3A3"); P("ms_rgb", "Sürgü Atak RGB", "Sürgü", Category.Mouse, 690, 4, .75f, 2, Tone.Black, "42D6F5", 1, true); P("ms_pink", "Sürgü Şeker", "Sürgü", Category.Mouse, 580, 3, .4f, 3, Tone.Pink, "FFFFFF"); P("ms_pro", "Sürgü Tüy 49 g", "Sürgü", Category.Mouse, 1650, 5, .5f, 5, Tone.Black, "FF4FA0", 1, true);
            // Kulaklık (0 = mikrofonlu)
            P("hs_basic", "Yankı Temel", "Yankı", Category.Headset, 390, 2, .6f, 1, Tone.Black, "8E949D"); P("hs_white", "Yankı Beyaz", "Yankı", Category.Headset, 890, 3, .5f, 2, Tone.White, "7FC7D9"); P("hs_rgb", "Yankı Savaş RGB", "Yankı", Category.Headset, 1150, 4, .7f, 2, Tone.Black, "E8374A", 0, true); P("hs_pink", "Yankı Kedi Kulak", "Yankı", Category.Headset, 1080, 3, .45f, 3, Tone.Pink, "FFFFFF", 1, true); P("hs_pro", "Yankı Stüdyo", "Yankı", Category.Headset, 2700, 5, .35f, 5, Tone.Grey, "F2C14E", 1);
            // Mikrofon, hoparlör, mousepad, webcam, koltuk
            P("mic_basic", "Fısıltı USB", "Fısıltı", Category.Microphone, 850, 3, .35f, 2, Tone.Black, "E8374A"); P("mic_white", "Fısıltı Beyaz", "Fısıltı", Category.Microphone, 1050, 3, .3f, 3, Tone.White, "7FF2FF", 0, true); P("mic_pro", "Fısıltı Stüdyo", "Fısıltı", Category.Microphone, 2600, 5, .35f, 4, Tone.Black, "F2C14E", 1);
            P("sp_basic", "Gümbür 2.0", "Gümbür", Category.Speaker, 480, 2, .4f, 1, Tone.Black, "8E949D"); P("sp_rgb", "Gümbür RGB", "Gümbür", Category.Speaker, 1100, 3, .45f, 3, Tone.Black, "42D6F5", 0, true); P("sp_white", "Gümbür Kar", "Gümbür", Category.Speaker, 1250, 4, .3f, 4, Tone.White, "7FC7D9"); P("sp_wood", "Gümbür Meşe", "Gümbür", Category.Speaker, 1900, 4, .3f, 4, Tone.Wood, "E8D3B0");
            P("mp_basic", "Kayar Pad", "Kayar", Category.Mousepad, 120, 2, .5f, 1, Tone.Black, "2BB3A3"); P("mp_white", "Kayar Pad Beyaz", "Kayar", Category.Mousepad, 210, 3, .4f, 1, Tone.White, "7FC7D9"); P("mp_rgb", "Kayar Pad RGB", "Kayar", Category.Mousepad, 480, 4, .6f, 2, Tone.Black, "42D6F5", 0, true); P("mp_grey", "Kayar Keçe Pad", "Kayar", Category.Mousepad, 290, 3, .3f, 2, Tone.Grey, "E8833A");
            P("cam_basic", "Göz 720p", "Göz", Category.Webcam, 520, 2, .35f, 1, Tone.Black, "3E9B4F"); P("cam_pro", "Göz 4K Pro", "Göz", Category.Webcam, 1900, 5, .35f, 4, Tone.Grey, "3D8BFF"); P("cam_white", "Göz 1080p Beyaz", "Göz", Category.Webcam, 980, 3, .3f, 3, Tone.White, "7FF2FF");
            P("ch_black", "Taht Klasik", "Taht", Category.Chair, 2900, 3, .4f, 2, Tone.Black, "D6493F"); P("ch_white", "Taht Kar", "Taht", Category.Chair, 3500, 3, .35f, 2, Tone.White, "7FC7D9"); P("ch_wood", "Taht Kahve", "Taht", Category.Chair, 3300, 3, .25f, 2, Tone.Wood, "3B2A20"); P("ch_grey", "Taht Ofis Ergo", "Taht", Category.Chair, 3900, 4, .35f, 3, Tone.Grey, "2BB3A3"); P("ch_pink", "Taht Şeker", "Taht", Category.Chair, 3700, 3, .3f, 3, Tone.Pink, "FFFFFF"); P("ch_pro", "Taht Şampiyon", "Taht", Category.Chair, 6900, 5, .3f, 6, Tone.Black, "F2C14E");

            // Oyunlar (kutulu)
            var games = new (string n, Genre g, int buy, float d, int lv, int rel)[] { ("Neon Avcısı", Genre.Aksiyon, 420, .8f, 1, 0), ("Kayıp Vadi", Genre.Macera, 360, .6f, 1, 0), ("Asfalt Rüzgârı", Genre.Yaris, 390, .7f, 1, 0), ("Saha 27", Genre.Spor, 520, .9f, 1, 0), ("Kale ve Taç", Genre.Strateji, 330, .5f, 1, 0), ("Çiftlik Günleri", Genre.Simulasyon, 240, .75f, 1, 0), ("Ejder Yemini", Genre.Rpg, 560, .8f, 2, 0), ("Sessiz Köşk", Genre.Korku, 310, .5f, 1, 0),
                ("Gök Filosu", Genre.Aksiyon, 480, .7f, 1, 4), ("Mavi Pusula", Genre.Macera, 450, .65f, 1, 7), ("Toz Rallisi", Genre.Yaris, 430, .65f, 1, 10), ("Pota Kralları", Genre.Spor, 540, .75f, 2, 14), ("Yıldız Kolonisi", Genre.Strateji, 510, .7f, 2, 18), ("Tatlı Dükkân", Genre.Simulasyon, 290, .7f, 2, 22), ("Orman Büyücüsü", Genre.Rpg, 610, .85f, 3, 27), ("13. Kapı", Genre.Korku, 470, .75f, 2, 32) };
            var accents = new[] { "FF7A3D", "1E6F7A", "7A4FB0", "2FA35B", "A8642A", "7CBF5A", "7A4FB0", "2F4A46", "1E6FB0", "0E7490", "F2994A", "B0368A", "2B5C8C", "E2685C", "1F6B52", "D6493F" };
            for (int i = 0; i < games.Length; i++) { var g = games[i]; var p = P($"game_{i + 1:00}", g.n, "PC Oyunu", Category.Game, g.buy, 3 + i % 3, g.d, g.lv, Tone.Colorful, accents[i]); p.genre = g.g; p.print = i; p.releaseDay = g.rel; p.supplierTier = 1; }
            var code = P("code_01", "Dijital Kod: Neon Avcısı", "ByteStore", Category.GameCode, 340, 3, .5f, 1, Tone.Black, "FF7A3D"); code.print = 0; code.genre = Genre.Aksiyon; code = P("code_02", "Dijital Kod: Ejder Yemini", "ByteStore", Category.GameCode, 460, 3, .5f, 2, Tone.Black, "7A4FB0"); code.print = 6; code.genre = Genre.Rpg; code = P("code_03", "Dijital Kod: Saha 27", "ByteStore", Category.GameCode, 430, 3, .6f, 1, Tone.Black, "2FA35B"); code.print = 3; code.genre = Genre.Spor;
            P("acc_pad", "Kavrama Oyun Kolu", "Kavrama", Category.GameAccessory, 780, 3, .6f, 1, Tone.Black, "2BB3A3"); P("acc_padw", "Kavrama Oyun Kolu Kar", "Kavrama", Category.GameAccessory, 890, 4, .5f, 2, Tone.White, "7FF2FF", 0, true); P("acc_wheel", "Viraj Direksiyon Seti", "Viraj", Category.GameAccessory, 3900, 4, .3f, 4, Tone.Black, "E8374A", 1); P("acc_vr", "Ufuk VR Başlığı", "Ufuk", Category.GameAccessory, 8900, 5, .3f, 6, Tone.White, "42D6F5", 2, true);
            P("fig_robot", "Neon Avcısı Robot Figürü", "Raf Dostu", Category.Collectible, 420, 3, .4f, 2, Tone.Colorful, "FF7A3D"); P("fig_ejder", "Ejder Yemini Heykelciği", "Raf Dostu", Category.Collectible, 690, 4, .4f, 3, Tone.Grey, "D6493F", 1); P("fig_kupa", "Altın Kupa (Sınırlı)", "Raf Dostu", Category.Collectible, 1500, 5, .25f, 5, Tone.Black, "F2C14E", 2);

            // Setup eşyaları
            P("desk_wood", "Meşe Masa 140", "Marangoz", Category.Desk, 2600, 3, .3f, 2, Tone.Wood, "E8D3B0", 1); P("desk_white", "Beyaz Masa 140", "Marangoz", Category.Desk, 2700, 3, .3f, 2, Tone.White, "7FC7D9", 1); P("desk_black", "Siyah Masa 160 RGB", "Marangoz", Category.Desk, 3600, 4, .35f, 2, Tone.Black, "42D6F5", 2, true); P("desk_grey", "Gri Ofis Masası 160", "Marangoz", Category.Desk, 3400, 3, .3f, 3, Tone.Grey, "2BB3A3", 2); P("desk_mini", "Öğrenci Masası 120", "Marangoz", Category.Desk, 1600, 2, .35f, 2, Tone.Wood, "E8D3B0"); P("desk_dev", "Komuta Masası 180", "Marangoz", Category.Desk, 6200, 5, .2f, 5, Tone.Black, "FF4FA0", 3, true);
            P("arm_mon", "Monitör Kolu", "Kolay", Category.MonitorArm, 950, 3, .3f, 2, Tone.Black, "2BB3A3"); P("arm_monw", "Monitör Kolu Beyaz", "Kolay", Category.MonitorArm, 1050, 3, .25f, 3, Tone.White, "7FC7D9"); P("arm_mic", "Mikrofon Kolu", "Kolay", Category.MicArm, 520, 3, .3f, 2, Tone.Black, "E8833A");
            P("rgb_bar", "Işık Çubuğu", "Fener", Category.RgbLight, 480, 3, .45f, 1, Tone.Black, "42D6F5", 0, true); P("rgb_hex", "Altıgen Duvar Işığı", "Fener", Category.RgbLight, 1500, 4, .4f, 2, Tone.Black, "FF4FA0", 1, true); P("led_rgb", "RGB LED Şerit", "Fener", Category.LedStrip, 260, 3, .5f, 1, Tone.White, "42D6F5", 0, true); P("led_warm", "Sıcak LED Şerit", "Fener", Category.LedStrip, 220, 3, .3f, 1, Tone.White, "FFC56B");
            P("dec_bitki", "Masa Bitkisi", "Yeşil", Category.DeskDecor, 160, 3, .4f, 1, Tone.White, "3F8F54"); P("dec_lamba", "Masa Lambası", "Fener", Category.DeskDecor, 540, 3, .35f, 2, Tone.Wood, "FFC56B", 1); P("dec_kupa", "Kupa ve Kitaplar", "Raf Dostu", Category.DeskDecor, 190, 2, .3f, 1, Tone.White, "5C7FB8", 2); P("dec_robot", "Mini Robot", "Raf Dostu", Category.DeskDecor, 260, 3, .35f, 2, Tone.Colorful, "42D6F5", 3); P("cable_kit", "Kablo Düzenleme Seti", "Kolay", Category.CableKit, 190, 3, .4f, 1, Tone.Black, "E8833A");
            foreach (var p in l) if (p.IsPart && string.IsNullOrEmpty(p.description)) p.description = p.SpecLine;
            return l;
        }

        static CategoryWeight[] W(params (Category c, float w)[] a) => a.Select(x => new CategoryWeight { category = x.c, weight = x.w }).ToArray();

        public static List<CustomerTypeDef> Customers()
        {
            var l = new List<CustomerTypeDef>();
            void Add(string id, string name, int min, int max, float sens, float qual, float spawn, int lv, float rep, float build, float setup, Purpose[] purposes, CategoryWeight[] likes, string[] colors, string[] hello, string[] ask)
            {
                var c = ScriptableObject.CreateInstance<CustomerTypeDef>(); c.name = c.id = id; c.displayName = name; c.minBudget = min; c.maxBudget = max; c.priceSensitivity = sens; c.qualityFocus = qual; c.spawnWeight = spawn; c.unlockLevel = lv; c.repairChance = rep; c.buildChance = build; c.setupChance = setup; c.patienceSeconds = 100; c.buildPurposes = purposes; c.interests = likes; c.outfitColors = colors.Select(C).ToArray(); c.greetings = hello; c.shelfQuestions = ask; l.Add(c);
            }
            Add("ogrenci", "Öğrenci", 600, 5000, 1.35f, .2f, 1.3f, 1, .24f, .13f, .04f, new[] { Purpose.Student, Purpose.Gaming1080 }, W((Category.Game, 2), (Category.Mouse, 1.6f), (Category.Keyboard, 1.4f), (Category.Headset, 1.4f), (Category.Ssd, 1), (Category.Ram, 1), (Category.Mousepad, 1), (Category.GameCode, 1.2f), (Category.DeskDecor, .8f), (Category.Webcam, .5f), (Category.Monitor, .5f)), new[] { "4C8DD9", "F2C14E", "6BBF7A" },
                new[] { "Merhaba! Uygun fiyatlı bir şeyler bakıyorum.", "Selam, öğrenciye indirim var mı?", "Harçlığımla ne alabilirim acaba?" }, new[] { "Bunun daha uygunu var mı?", "Şu kulaklığın başka rengi var mı?", "Bu ödev yaparken de işime yarar mı?" });
            Add("oyuncu", "Oyuncu", 1200, 22000, .95f, .55f, 1.35f, 1, .18f, .18f, .12f, new[] { Purpose.Gaming1080, Purpose.Gaming1440, Purpose.Gaming4K }, W((Category.Game, 2.4f), (Category.Gpu, 1.3f), (Category.Mouse, 1.6f), (Category.Keyboard, 1.6f), (Category.Headset, 1.5f), (Category.Monitor, 1), (Category.Chair, .7f), (Category.GameAccessory, 1.3f), (Category.Mousepad, 1), (Category.RgbLight, .8f), (Category.Ram, .7f), (Category.Prebuilt, .6f), (Category.Fan, .6f), (Category.GameCode, 1)), new[] { "2B2E36", "E8374A", "7A4FB0" },
                new[] { "Selam! Yeni oyun var mı?", "Merhaba, FPS arttırmaya geldim.", "Akşam turnuva var, eksiklerimi tamamlayayım." }, new[] { "Bu oyun yeni çıktı mı?", "Bu ekran kartı oyunları akıcı oynatır mı?", "Bunun RGB'lisi var mı?" });
            Add("ofis", "Ofis çalışanı", 800, 14000, 1.05f, .45f, 1, 1, .26f, .13f, .06f, new[] { Purpose.Office }, W((Category.Keyboard, 1.4f), (Category.Mouse, 1.4f), (Category.Monitor, 1.2f), (Category.Webcam, 1.2f), (Category.Ssd, 1.1f), (Category.Hdd, .8f), (Category.Speaker, .6f), (Category.CableKit, .7f), (Category.Prebuilt, .7f), (Category.Headset, .8f), (Category.Psu, .4f)), new[] { "3B4A63", "8E949D", "EDE6DA" },
                new[] { "İyi günler, ofis için bir şeyler lazım.", "Merhaba, sessiz çalışan bir şey arıyorum.", "Kolay gelsin, hızlıca bakıp çıkacağım." }, new[] { "Bu gerçekten sessiz çalışır mı?", "Garantisi kaç yıl?", "Bunun kurulumu kolay mı?" });
            Add("yayinci", "Yayıncı", 2500, 32000, .8f, .75f, .7f, 2, .14f, .22f, .26f, new[] { Purpose.Stream, Purpose.Gaming1440 }, W((Category.Microphone, 2), (Category.Webcam, 2), (Category.MicArm, 1.3f), (Category.RgbLight, 1.6f), (Category.LedStrip, 1.3f), (Category.Monitor, 1.2f), (Category.Headset, 1), (Category.Chair, .8f), (Category.Gpu, .8f), (Category.Collectible, .8f), (Category.MonitorArm, .8f)), new[] { "B0368A", "2BB3A3", "2B2E36" },
                new[] { "Selam! Yayın köşemi yeniliyorum.", "Merhaba, ses kalitem için geldim.", "Takipçilere yeni ekipman sözüm var!" }, new[] { "Bu mikrofon arka plan sesini keser mi?", "Bu kamera karanlıkta iyi mi?", "Bu ışık yayında güzel görünür mü?" });
            Add("merakli", "Teknoloji meraklısı", 2000, 38000, .85f, .8f, .8f, 2, .1f, .18f, .08f, new[] { Purpose.Gaming1440, Purpose.Gaming4K, Purpose.VideoEdit }, W((Category.Gpu, 1.8f), (Category.Cpu, 1.5f), (Category.Ssd, 1.4f), (Category.Motherboard, 1), (Category.Ram, 1.2f), (Category.Cooler, 1.1f), (Category.Case, .9f), (Category.GameAccessory, 1.1f), (Category.Collectible, 1.2f), (Category.Fan, .8f), (Category.Psu, .7f), (Category.Monitor, .8f)), new[] { "2BB3A3", "E8833A", "3B4A63" },
                new[] { "Merhaba! Yeni neler geldi?", "Şu yeni nesil parçaları görmeye geldim.", "Vitrine bakmadan geçemedim." }, new[] { "Bu yeni nesil mi?", "Bunun saat hızı kaç?", "Eskisine göre farkı ne?" });
            Add("profesyonel", "Profesyonel", 6000, 60000, .65f, .95f, .6f, 3, .16f, .3f, .12f, new[] { Purpose.VideoEdit, Purpose.Design, Purpose.Gaming4K }, W((Category.Cpu, 1.4f), (Category.Gpu, 1.4f), (Category.Ram, 1.4f), (Category.Ssd, 1.5f), (Category.Monitor, 1.5f), (Category.Prebuilt, 1.2f), (Category.Psu, .7f), (Category.Keyboard, .7f), (Category.Webcam, .6f), (Category.Hdd, .8f), (Category.Desk, .7f)), new[] { "23262D", "6E2F3C", "EDE6DA" },
                new[] { "İyi günler, iş istasyonum için geldim.", "Merhaba. Kalite önceliğim.", "Projeye yetişmem lazım, güçlü bir şey arıyorum." }, new[] { "Bu uzun süre tam yükte çalışır mı?", "Bu render süremi kısaltır mı?", "Bunun daha üst modeli var mı?" });
            return l;
        }

        public static List<FaultDef> Faults()
        {
            var l = new List<FaultDef>();
            void Add(FaultKind k, string diag, string title, int fee, Category? part, int lv, int diff, string hint, params string[] complaints) { var f = ScriptableObject.CreateInstance<FaultDef>(); f.name = f.id = k.ToString().ToLowerInvariant(); f.kind = k; f.diagnosisName = diag; f.complaintTitle = title; f.laborFee = fee; f.needsPart = part.HasValue; f.partCategory = part ?? Category.Fan; f.unlockLevel = lv; f.difficulty = diff; f.hint = hint; f.complaints = complaints; l.Add(f); }
            Add(FaultKind.Dust, "Aşırı tozlanma", "Bilgisayar çok tozlanmış", 650, null, 1, 1, "Kapağı aç; tozu fırça ve havayla temizle. Soğutucu, fan, anakart ve ekran kartına ayrı ayrı bak.", "Bilgisayarım uçak gibi ses çıkarıyor, galiba tozdan.", "Yıllardır içini açmadım, çok ısınıyor.");
            Add(FaultKind.BadRam, "Arızalı RAM", "RAM kaynaklı sorun", 700, Category.Ram, 1, 1, "Bip sesini dinle. RAM'i mandalları açarak çıkar, sağlam modülü aynı yuvaya tak.", "Bilgisayar bip bip ötüyor, sürekli mavi ekran veriyor.", "Açılıyor ama hep mavi ekran, ne yapsam düzelmedi.");
            Add(FaultKind.BadSsd, "Bozuk SSD", "Sistem diski görmüyor", 800, Category.Ssd, 1, 2, "M.2 yuvası ekran kartının altında: önce kartı çıkar. SSD'nin tek vidasını sök, yenisini tak, kartı geri tak.", "\"Aygıt bulunamadı\" yazıyor, dosyalarım gitti mi acaba?", "Bilgisayar açılırken takılıp kalıyor, disk hatası veriyor.");
            Add(FaultKind.DryPaste, "Kurumuş termal macun", "Bilgisayar aşırı ısınıyor", 850, null, 1, 2, "Soğutucuyu sök, eski macunu bezle sil, bezelye kadar yeni macun sık ve soğutucuyu geri tak.", "Bilgisayarım çok ısınıyor, yardımcı olabilir misiniz?", "Oyuna girince sıcaklık 95 dereceyi görüyor.");
            Add(FaultKind.BadFan, "Arızalı kasa fanı", "Fan tıkırdıyor", 550, Category.Fan, 1, 1, "Arka fanın kablosunu çek, dört vidasını sök ve yenisiyle değiştir.", "İçinden tıkır tıkır ses geliyor.", "Fan bazen dönüyor bazen dönmüyor.");
            Add(FaultKind.DeadPsu, "Arızalı güç kaynağı", "Bilgisayar açılmıyor", 900, Category.Psu, 1, 2, "Hiç tepki yoksa önce güç kaynağını ölç. Eski PSU'nun kablolarını söküp yenisini bağla.", "Güç düğmesine basıyorum, hiçbir şey olmuyor.", "Dün akşam pat diye kapandı, bir daha açılmadı.");
            Add(FaultKind.Malware, "Zararlı yazılım ve eski sürücü", "Yazılımsal sorun", 600, null, 1, 1, "Bilgisayarı aç, test ekranındaki yazılım bölümünden zararlıları kaldır ve sürücüleri güncelle.", "Kendi kendine reklam açıyor, kafayı yiyeceğim.", "Kuzenim bir şeyler yükledi, o günden beri tuhaf.");
            Add(FaultKind.SingleRam, "Yetersiz RAM", "Bilgisayar çok yavaş", 600, Category.Ram, 1, 2, "Toplam RAM 16 GB altındaysa boş yuvaya bir modül daha ekle.", "İki sekme açınca donuyor.", "Bilgisayar çok yavaş, sabrım kalmadı.");
            Add(FaultKind.LooseGpu, "Yerinden çıkmış ekran kartı", "Ekrana görüntü gelmiyor", 550, null, 2, 1, "Ekran kartını çıkarıp yuvasına tam oturt, vidasını ve güç kablosunu tak.", "Taşındıktan sonra ekrana görüntü gelmiyor.", "Fanlar dönüyor ama ekran simsiyah.");
            Add(FaultKind.SlowDisk, "Eski HDD yavaşlatıyor", "Bilgisayar açılana kadar çay demleniyor", 750, Category.Ssd, 2, 2, "Alt bölmedeki eski diski çıkar. SSD yuvası ekran kartının altında: kartı çıkar, SSD'yi tak, kartı geri tak.", "Açılması beş dakika sürüyor.", "Oyunların yüklenmesi bitmek bilmiyor.");
            Add(FaultKind.BadGpu, "Arızalı ekran kartı", "Ekranda renkli çizgiler var", 1200, Category.Gpu, 3, 3, "Önce güç kablosunu çıkar, vidayı sök, kartı mandaldan kurtar. Yeni kartı tak ve kabloyu bağla.", "Ekranda yeşil kareler çıkıyor, sonra kararıyor.", "Oyun açınca ekran bozuluyor.");
            Add(FaultKind.WeakPsu, "Yetersiz güç kaynağı", "Oyunda aniden kapanıyor", 950, Category.Psu, 3, 3, "Sistemin yük değerini PSU gücüyle karşılaştır; en az yüzde 15 pay bırak.", "Yeni ekran kartı taktım, oyuna girince kapanıyor.", "Ağır oyunlarda pat diye yeniden başlıyor.");
            return l;
        }

        public static List<FurnitureDef> Furniture()
        {
            var l = new List<FurnitureDef>(); var comp = new[] { CategoryGroup.Components, CategoryGroup.Computers }; var acc = new[] { CategoryGroup.Peripherals, CategoryGroup.Components }; var game = new[] { CategoryGroup.Games };
            void Add(string id, string name, FurnitureKind k, int w, int d, float h, int price, int pres, int lv, CategoryGroup[] accepts = null, int depot = 0, bool essential = false)
            {
                var f = ScriptableObject.CreateInstance<FurnitureDef>(); f.name = f.id = id; f.displayName = name; f.kind = k; f.size = new Vector2Int(w, d); f.height = h; f.price = price; f.prestige = pres; f.unlockLevel = lv; f.slotPositions = FurnitureModels.Slots(id); f.slots = f.slotPositions.Length; f.accepts = accepts ?? new CategoryGroup[0]; f.depotCapacity = depot; f.essential = essential; f.needsFront = f.Interactive; l.Add(f);
            }
            Add("raf_parca", "Parça Rafı", FurnitureKind.Shelf, 4, 1, 1.78f, 2400, 2, 1, comp); Add("raf_aksesuar", "Aksesuar Rafı", FurnitureKind.Shelf, 4, 1, 1.78f, 2600, 2, 1, acc); Add("raf_oyun", "Oyun Rafı", FurnitureKind.Shelf, 4, 1, 1.74f, 2800, 3, 1, game); Add("ada_raf", "Ada Rafı", FurnitureKind.Shelf, 3, 2, 1.05f, 3200, 3, 2); Add("vitrin", "Işıklı Vitrin", FurnitureKind.Shelf, 2, 1, 1.65f, 4200, 6, 2); Add("platform", "Teşhir Platformu", FurnitureKind.Shelf, 4, 2, .4f, 3800, 5, 2);
            Add("kasa", "Satış Tezgâhı", FurnitureKind.Counter, 5, 2, 1.3f, 5200, 2, 1, essential: true); Add("tamir_masasi", "Tamir Masası", FurnitureKind.RepairBench, 4, 2, 1.7f, 5500, 2, 1, essential: true); Add("toplama_masasi", "PC Toplama Masası", FurnitureKind.BuildBench, 4, 2, 1.7f, 5500, 2, 1, essential: true); Add("setup_masasi", "Setup Tasarım Masası", FurnitureKind.SetupBench, 4, 2, 1.4f, 6500, 6, 2); Add("depo_rafi", "Depo Rafı", FurnitureKind.DepotRack, 4, 1, 1.9f, 1900, 0, 1, depot: 40);
            Add("bitki_buyuk", "Salon Bitkisi", FurnitureKind.Decor, 1, 1, 1.4f, 700, 3, 1); Add("bitki_kucuk", "Sehpalı Bitki", FurnitureKind.Decor, 1, 1, 1f, 450, 2, 1); Add("koltuk", "Bekleme Koltuğu", FurnitureKind.Decor, 3, 2, .9f, 2600, 5, 2); Add("sehpa", "Yuvarlak Sehpa", FurnitureKind.Decor, 2, 2, .5f, 900, 2, 1); Add("lambader", "Lambader", FurnitureKind.Decor, 1, 1, 1.75f, 1100, 4, 1); Add("tabela_ayakli", "Ayaklı Tabela", FurnitureKind.Decor, 1, 1, 1.5f, 600, 2, 1); Add("sandalye", "Sandalye", FurnitureKind.Decor, 1, 1, .9f, 400, 1, 1); Add("atari", "Atari Makinesi", FurnitureKind.Decor, 2, 2, 1.8f, 9500, 14, 4); Add("kahve", "Kahve Köşesi", FurnitureKind.Decor, 1, 1, 1.2f, 3200, 7, 3); Add("vitrin_pc", "Vitrin Bilgisayarı", FurnitureKind.Decor, 2, 2, 1.2f, 7800, 12, 3);
            Add("hali_dikdortgen", "Lacivert Halı", FurnitureKind.Rug, 4, 3, .02f, 1200, 3, 1); Add("hali_yuvarlak", "Yuvarlak Halı", FurnitureKind.Rug, 4, 4, .02f, 1400, 4, 1);
            Add("poster_1", "Poster: Topla", FurnitureKind.WallDecor, 2, 1, 2, 350, 2, 1); Add("poster_2", "Poster: Oyun Gecesi", FurnitureKind.WallDecor, 2, 1, 2, 350, 2, 1); Add("poster_3", "Poster: Daha Hızlı", FurnitureKind.WallDecor, 2, 1, 2, 350, 2, 1); Add("poster_4", "Poster: Byte Arcade", FurnitureKind.WallDecor, 2, 1, 2, 450, 3, 2); Add("neon", "Neon Tabela", FurnitureKind.WallDecor, 2, 1, 2, 2200, 7, 2); Add("rgb_panel", "RGB Duvar Paneli", FurnitureKind.WallDecor, 2, 1, 2, 2900, 8, 3); Add("saat", "Duvar Saati", FurnitureKind.WallDecor, 1, 1, 2, 300, 1, 1);
            return l;
        }

        public static List<ExpansionDef> Expansions()
        {
            var l = new List<ExpansionDef>();
            void Add(string id, string name, int price, int lv, int rep, RectInt r, string tint, int depot, int pres, int rent, float cust, string desc, float elev = 0, bool open = true) { var e = ScriptableObject.CreateInstance<ExpansionDef>(); e.name = e.id = id; e.displayName = name; e.order = l.Count; e.price = price; e.shopLevel = lv; e.reputation = rep; e.area = r; e.floorTint = C(tint); e.depotCapacity = depot; e.prestige = pres; e.dailyRent = rent; e.customerBonus = cust; e.description = desc; e.elevation = elev; e.openPlan = open; l.Add(e); }
            Add("baslangic", "Küçük Bilgisayar Mağazası", 0, 1, 0, new RectInt(0, 0, 10, 8), "FFFFFF", 0, 0, 0, 0, "Her şeyin başladığı yer.");
            Add("satis", "Büyük Satış Alanı", 28000, 2, 8, new RectInt(10, 0, 8, 8), "FFFFFF", 0, 6, 120, .2f, "Yeni raflar ve vitrinler için geniş, aydınlık bir alan.");
            Add("servis", "Gelişmiş Teknik Servis Odası", 42000, 3, 14, new RectInt(0, 8, 8, 6), "D8E6E4", 0, 5, 140, .08f, "Tamir masaları için ayrı oda. Mağaza vitrini rahatlar.", 0, false);
            Add("toplama", "Özel PC Toplama Bölümü", 55000, 4, 20, new RectInt(8, 8, 6, 6), "D9E0F0", 0, 6, 150, .08f, "Sipariş bilgisayarları burada hayat bulur.", 0, false);
            Add("showroom", "Gaming Showroom", 80000, 5, 28, new RectInt(18, 0, 8, 8), "E6DDF2", 0, 14, 220, .22f, "Setup'ların sergilendiği ışıltılı salon.");
            Add("depo", "Büyük Ürün Deposu", 65000, 5, 24, new RectInt(14, 8, 6, 6), "E4DED2", 180, 0, 130, 0, "Depo kapasiteni ciddi biçimde büyütür.", 0, false);
            Add("premium", "Premium Bilgisayar Bölümü", 130000, 6, 40, new RectInt(20, 8, 6, 6), "EFE3CF", 0, 18, 260, .15f, "Üst düzey müşterileri ağırlayan şık bölüm.");
            Add("asma", "İkinci Kat (Asma Kat)", 190000, 7, 50, new RectInt(0, 14, 14, 6), "F2E6D6", 0, 20, 320, .2f, "Merdivenle çıkılan asma kat. Mağaza yukarı doğru büyür.", 1.2f);
            Add("vip", "Özel Müşteri Odası", 160000, 8, 60, new RectInt(-7, 8, 7, 6), "E2D3C6", 0, 24, 280, .12f, "Özel müşterilerle rahatça görüşebileceğin oda.", 0, false);
            Add("dev", "Büyük Teknoloji Mağazası", 280000, 9, 72, new RectInt(-7, 0, 7, 8), "FFFFFF", 60, 32, 420, .35f, "Şehrin en büyük teknoloji mağazasının son parçası.");
            return l;
        }

        public static List<EquipmentDef> Equipment()
        {
            var l = new List<EquipmentDef>();
            void Add(string id, string name, EquipmentEffect e, int price, int lv, string icon, string desc) { var d = ScriptableObject.CreateInstance<EquipmentDef>(); d.name = d.id = id; d.displayName = name; d.effect = e; d.price = price; d.shopLevel = lv; d.iconGlyph = icon; d.description = desc; l.Add(d); }
            Add("eq_tornavida", "Profesyonel Tornavida Seti", EquipmentEffect.FastScrews, 2200, 1, "screwdriver", "Vidaları iki kat hızlı söker ve takar."); Add("eq_test", "Elektronik Test Cihazı", EquipmentEffect.Diagnose, 5200, 2, "tester", "Her parçayı ölçüp arızalı olanı kesin gösterir."); Add("eq_antistatik", "Antistatik Çalışma Seti", EquipmentEffect.AntiStatic, 3400, 2, "power", "Yanlış takma denemeleri puan düşürmez, her işin kalitesine +4 ekler.");
            Add("eq_hava", "Basınçlı Hava Makinesi", EquipmentEffect.AirCleaner, 4600, 2, "air", "Hava aracı daha geniş alanı, daha hızlı temizler."); Add("eq_temizlik", "Profesyonel Temizlik Seti", EquipmentEffect.CleanBoost, 3800, 3, "brush", "Fırça ve bez daha az hareketle temizler."); Add("eq_macun", "Termal Macun Araçları", EquipmentEffect.PasteGuide, 2900, 2, "paste", "Macun göstergesinde ideal aralığı gösterir."); Add("eq_bench", "Gelişmiş Benchmark Sistemi", EquipmentEffect.Benchmark, 9800, 4, "chart", "Test ekranında sıcaklık, güç ve kare hızını ayrıntılı gösterir."); Add("eq_kablo", "Kablo Yönetim Ekipmanı", EquipmentEffect.CableManage, 3100, 3, "cable", "Kabloları tek seferde toplar."); Add("eq_kol", "Hassas Montaj Kolu", EquipmentEffect.FastPart, 7200, 5, "hand", "Taktığın parçanın vidalarını kendiliğinden sıkar.");
            return l;
        }

        public static List<SupplierDef> Suppliers()
        {
            var l = new List<SupplierDef>();
            void Add(string id, string name, int tier, int lv, float mul, int min, int ship, float defect, string desc) { var d = ScriptableObject.CreateInstance<SupplierDef>(); d.name = d.id = id; d.displayName = name; d.tier = tier; d.shopLevel = lv; d.priceMultiplier = mul; d.deliveryMinutes = min; d.shippingFee = ship; d.defectRate = defect; d.description = desc; l.Add(d); }
            Add("ekonomik", "Ucuzcu Toptan", 1, 1, .95f, 0, 120, .03f, "Ucuz ama ertesi sabah gelir, arada bozuk çıkar (bedeli iade edilir)."); Add("hizli", "Kapıda Kurye", 1, 1, 1.08f, 45, 220, .01f, "Biraz pahalı, bir saate kalmadan kapında."); Add("tekno", "TeknoDepo", 2, 3, 1f, 120, 180, .008f, "Kaliteli ürünler, aynı gün teslim."); Add("premium", "Zirve İthalat", 3, 6, 1.03f, 90, 350, 0, "Üst seviye ve sınırlı ürünler, kusursuz teslimat.");
            return l;
        }

        public static List<GameEventDef> Events(Func<string, ProductDef> product)
        {
            var l = new List<GameEventDef>();
            void Add(string id, string name, int day, int lv, int len, float cust, float demand, EventSpecial sp, int money, string reward, string desc, params Category[] boost) { var d = ScriptableObject.CreateInstance<GameEventDef>(); d.name = d.id = id; d.displayName = name; d.minDay = day; d.minLevel = lv; d.durationDays = len; d.customerMultiplier = cust; d.demandMultiplier = demand; d.special = sp; d.rewardMoney = money; d.rewardProduct = reward == null ? null : product(reward); d.description = desc; d.boosted = boost; l.Add(d); }
            Add("yeni_gpu", "Yeni Ekran Kartı Günleri", 5, 2, 2, 1.25f, 1.9f, EventSpecial.NewGpu, 0, null, "Herkes yeni nesil ekran kartlarını konuşuyor.", Category.Gpu, Category.Psu); Add("festival", "Gaming Festivali", 4, 1, 2, 1.5f, 1.6f, EventSpecial.None, 1500, "fig_robot", "Şehirde oyun festivali var; oyuncular mağazaları dolaşıyor.", Category.Game, Category.Headset, Category.GameAccessory, Category.Collectible); Add("indirim", "Büyük İndirim Haftası", 8, 2, 4, 1.4f, 1.35f, EventSpecial.None, 0, null, "Herkes fırsat peşinde. Kampanya yapmanın tam zamanı.", Category.Monitor, Category.Keyboard, Category.Mouse, Category.Ssd);
            Add("okul", "Okula Dönüş", 6, 1, 3, 1.3f, 1.5f, EventSpecial.None, 0, null, "Öğrenciler yeni döneme hazırlanıyor.", Category.Ram, Category.Ssd, Category.Mouse, Category.Webcam, Category.Prebuilt); Add("yayinci", "Yayıncıdan Özel Sipariş", 7, 2, 2, 1.1f, 1.4f, EventSpecial.StreamerOrder, 0, null, "Tanınmış bir yayıncı köşesini sana emanet ediyor.", Category.Microphone, Category.Webcam, Category.RgbLight); Add("kurumsal", "Kurumsal Toplu Sipariş", 9, 3, 2, 1, 1.2f, EventSpecial.CorporateOrder, 0, null, "Bir şirket ofisini yeniliyor.", Category.Monitor, Category.Keyboard); Add("yarisma", "Bölgenin En İyi Mağazası", 14, 4, 5, 1.3f, 1.2f, EventSpecial.Contest, 15000, "fig_kupa", "Jüri gizlice mağazaları geziyor. İtibarını ve müşterilerini mutlu tut.");
            return l;
        }
    }
}
