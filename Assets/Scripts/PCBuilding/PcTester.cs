using System;
using System.Collections.Generic;
using System.Linq;

namespace Bytehane
{
    public class TestIssue { public string symptom; public string cause; public bool fatal; }

    public class TestReport
    {
        public bool boots; public string post = "";
        public List<TestIssue> issues = new();
        public int cpuTemp, gpuTemp, loadWatts, psuWatts, ramGb; public bool dualChannel;
        public int gaming, work; public int fps1080, fps1440, fps4k;
        public bool Healthy => boots && issues.Count == 0;
    }

    /// <summary>
    /// Bilgisayarı "açar": sonuç senaryodan değil, parçaların o anki gerçek durumundan hesaplanır.
    /// </summary>
    public static class PcTester
    {
        public static TestReport Run(PcState s, GameDatabase db)
        {
            var r = new TestReport();
            void Issue(string symptom, string cause, bool fatal = false) => r.issues.Add(new TestIssue { symptom = symptom, cause = cause, fatal = fatal });
            var mb = s.Part(Slot.Motherboard, db); var cpu = s.Part(Slot.Cpu, db); var psu = s.Part(Slot.Psu, db);
            var gpu = s.Part(Slot.Gpu, db); var cooler = s.Part(Slot.Cooler, db); var disk = s.Part(Slot.Ssd, db);

            // Güç
            if (psu == null || s[Slot.Psu].faulty) Issue("Güç düğmesine basınca hiçbir tepki yok.", psu == null ? "Güç kaynağı takılı değil." : "Güç kaynağı arızalı.", true);
            if (mb == null) Issue("Hiçbir tepki yok.", "Anakart takılı değil.", true);
            else if (!s[Slot.Motherboard].cable) Issue("Hiçbir tepki yok.", "Anakart güç kablosu bağlı değil.", true);
            if (r.issues.Count > 0) { r.post = "GÜÇ YOK"; return r; }

            var parts = s.slots.Where(x => x.Filled).Select(x => db.Part(x.part)).ToList();
            r.loadWatts = Compatibility.LoadWatts(parts); r.psuWatts = psu.watts;

            // POST
            if (cpu == null) Issue("Fanlar dönüyor, görüntü yok. Hata kodu 00.", "İşlemci takılı değil.", true);
            var rams = s.RamSlots().Where(s.Has).ToList();
            if (rams.Count == 0) Issue("Üç uzun bip sesi. Hata kodu 55.", "RAM takılı değil.", true);
            else if (rams.Any(x => s[x].faulty)) Issue("Aralıklı bip sesi, rastgele mavi ekran. Hata kodu 53.", "RAM modülü arızalı.", true);
            if (gpu != null)
            {
                if (s[Slot.Gpu].loose) Issue("Bir uzun iki kısa bip. Görüntü yok.", "Ekran kartı yuvasına tam oturmamış.", true);
                else if (s.NeedsCable(Slot.Gpu, db) && !s[Slot.Gpu].cable) Issue("Ekranda uyarı: ekran kartı güç kablosunu bağlayın.", "Ekran kartının güç kablosu takılı değil.", true);
                else if (s[Slot.Gpu].faulty) Issue("Ekranda renkli bozulmalar, ardından görüntü kayboluyor.", "Ekran kartı arızalı.", true);
            }
            else if (cpu != null && !cpu.integratedGraphics) Issue("Sistem açılıyor ama görüntü yok.", "Ekran kartı takılı değil.", true);
            if (cooler == null && cpu != null) Issue("Birkaç saniye sonra ısı korumasıyla kapanıyor.", "İşlemci soğutucusu takılı değil.", true);
            if (r.issues.Any(i => i.fatal)) { r.post = "POST HATASI"; return r; }

            // Disk
            if (disk == null) Issue("\"Önyüklenebilir aygıt bulunamadı.\"", "Disk takılı değil.", true);
            else if (s[Slot.Ssd].faulty) Issue("\"Önyükleme aygıtı okunamıyor\", diskten hata geliyor.", "SSD arızalı.", true);
            if (r.issues.Count > 0) { r.post = "ÖNYÜKLEME HATASI"; return r; }

            r.boots = true; r.post = "SİSTEM AÇILDI";
            r.ramGb = rams.Sum(x => db.Part(s[x].part).capacityGb);
            r.dualChannel = s.Has(Slot.RamA2) && s.Has(Slot.RamB2);

            // Isı
            float temp = 26 + 42f * cpu.watts / Math.Max(1, cooler.watts);
            if (s.oldPaste > .15f) temp += 30 * s.oldPaste;
            else if (s.paste < .1f) temp += 38;
            else if (s.paste < .3f) temp += 14;
            else if (s.paste > .8f) temp += 8;
            temp += s.dustCooler * 22 + s.dustFan * 10 + s.dustBoard * 4;
            if (!s[Slot.Cooler].cable) temp += 35;
            if (!s.Screwed(Slot.Cooler)) temp += 18;
            int fans = 0; bool deadFan = false;
            foreach (var f in new[] { Slot.FanFront, Slot.FanRear })
                if (s.Has(f)) { if (s[f].faulty) deadFan = true; else if (s[f].cable) fans++; }
            temp -= fans * 2; if (deadFan) temp += 12;
            r.cpuTemp = (int)Math.Round(Math.Min(104, temp));
            if (gpu != null) r.gpuTemp = (int)Math.Round(Math.Min(98, 42 + gpu.watts * .07f + s.dustGpu * 22 - fans * 2 + (deadFan ? 6 : 0)));

            if (r.cpuTemp >= 88)
                Issue($"İşlemci {r.cpuTemp}°C'ye çıkıyor, hız düşürüyor.", s.oldPaste > .15f ? "Termal macun kurumuş." : s.paste < .3f ? "Termal macun yok ya da çok az."
                    : !s[Slot.Cooler].cable ? "Soğutucu fanının kablosu bağlı değil." : !s.Screwed(Slot.Cooler) ? "Soğutucu vidaları gevşek." : "Soğutma yetersiz ya da tozlu.");
            else if (s.oldPaste > .15f) Issue("Boşta bile sıcaklık yüksek.", "Termal macun kurumuş.");
            if (Math.Max(Math.Max(s.dustBoard, s.dustCooler), Math.Max(s.dustFan, s.dustGpu)) > .3f) Issue("Fanlar uğulduyor, içeriden toz kokusu geliyor.", "Kasa içi çok tozlu.");
            if (deadFan) Issue("Kasa fanından tıkırtı geliyor, sonra duruyor.", "Kasa fanı arızalı.");
            foreach (var f in new[] { Slot.FanFront, Slot.FanRear }) if (s.Has(f) && !s[f].faulty && !s[f].cable) Issue("Kasa fanlarından biri dönmüyor.", $"{PcState.SlotName(f)} kablosu bağlı değil.");
            if (psu.watts < r.loadWatts * 1.1f) Issue("Yük altında aniden yeniden başlıyor.", "Güç kaynağı bu sisteme yetmiyor.");
            if (disk.category == Category.Hdd) Issue("Açılış iki dakika sürüyor, disk kullanımı %100.", "Eski HDD sistemi yavaşlatıyor.");
            if (r.ramGb < 16 || !r.dualChannel) if (r.ramGb < 16) Issue($"Bellek kullanımı %97 ({r.ramGb} GB), takılmalar var.", "RAM kapasitesi yetersiz.");
            if (s.malware.Count > 0) Issue("Tarayıcı kendi kendine açılıyor, işlemci boşta %80.", "Zararlı yazılım var.");
            if (s.driversOld) Issue("Sürücü uyarıları çıkıyor.", "Sürücüler güncel değil.");
            foreach (var st in s.slots) if (st.Filled && st.slot is not Slot.Cooler && !s.Screwed(st.slot)) Issue($"{PcState.SlotName(st.slot)} yerinde oynuyor.", $"{PcState.SlotName(st.slot)} vidaları eksik.");

            Benchmark(r, cpu, gpu, disk);
            return r;
        }

        static void Benchmark(TestReport r, PcPartDef cpu, PcPartDef gpu, PcPartDef disk)
        {
            var (g, w) = Score(cpu, gpu, r.ramGb, r.dualChannel, disk);
            float throttle = r.cpuTemp >= 88 ? .72f : r.cpuTemp >= 80 ? .93f : 1;
            r.gaming = (int)Math.Round(g * throttle); r.work = (int)Math.Round(w * throttle);
            r.fps1080 = (int)(r.gaming * 2.35f); r.fps1440 = (int)(r.gaming * 1.65f); r.fps4k = (int)(r.gaming * .92f);
        }

        /// <summary>Parça listesinden beklenen puan (0-130). Katalog ekranı da bunu kullanır.</summary>
        public static (float gaming, float work) Score(PcPartDef cpu, PcPartDef gpu, int ramGb, bool dual, PcPartDef disk)
        {
            if (cpu == null) return (0, 0);
            float gs = gpu != null ? gpu.score : cpu.integratedGraphics ? 9 : 0;
            if (gs <= 0) return (0, 0);
            float ram = ramGb >= 32 ? 1.03f : ramGb >= 16 ? 1 : ramGb >= 8 ? .86f : .7f;
            float gaming = 1f / (.32f / cpu.score + .68f / gs) * ram * (dual ? 1.03f : .97f);
            float ramW = ramGb >= 64 ? 1.12f : ramGb >= 32 ? 1.05f : ramGb >= 16 ? .95f : .78f;
            float dsk = disk == null ? 1 : disk.category == Category.Hdd ? .75f : disk.speed >= 5000 ? 1.05f : 1;
            float work = (cpu.score * .72f + Math.Min(gs, 110) * .28f) * ramW * dsk;
            return (gaming, work);
        }

        public static float PurposeScore(Purpose p, float gaming, float work) => p switch
        {
            Purpose.Gaming1080 or Purpose.Gaming1440 or Purpose.Gaming4K => gaming,
            Purpose.Stream => gaming * .55f + work * .45f,
            Purpose.Student => gaming * .3f + work * .7f,
            Purpose.Design => gaming * .35f + work * .65f,
            _ => work
        };
    }
}
