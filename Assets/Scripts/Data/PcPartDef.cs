using UnityEngine;

namespace RigRepair
{
    /// <summary>PC toplama ve tamirde kullanılan parçaların teknik özellikleri.</summary>
    [CreateAssetMenu(menuName = "RigRepair/PC Parçası")]
    public class PcPartDef : ProductDef
    {
        [Header("Performans / güç")]
        [Tooltip("CPU ve GPU için performans puanı; diskler için hız puanı")] public int score;
        [Tooltip("Tükettiği (PSU için sağladığı, soğutucu için taşıyabildiği) watt")] public int watts;

        [Header("Uyumluluk")]
        public string socket = "";
        public string[] supportedSockets = new string[0];
        public RamType ramType;
        public int ramSlots;
        public int maxRamGb;
        public FormFactor formFactor;
        [Tooltip("Ekran kartı uzunluğu / soğutucu yüksekliği (mm)")] public int sizeMm;
        public int maxGpuMm;
        public int maxCoolerMm;
        public int fanSlots;
        public int capacityGb;
        public int speed;
        public bool integratedGraphics;

        public override string SpecLine => category switch
        {
            Category.Cpu => Loc.F($"{socket} · {watts}W · Güç {score}") + (integratedGraphics ? Loc.T(" · Dahili grafik") : ""),
            Category.Gpu => Loc.F($"Güç {score} · {watts}W · {sizeMm} mm"),
            Category.Motherboard => Loc.F($"{socket} · {ramType} · {FormName(formFactor)} · {ramSlots} RAM yuvası"),
            Category.Ram => Loc.F($"{capacityGb} GB · {ramType} · {speed} MHz"),
            Category.Ssd or Category.Hdd => Loc.F($"{CapacityText(capacityGb)} · {speed} MB/s"),
            Category.Psu => $"{watts}W",
            Category.Case => Loc.F($"{FormName(formFactor)}'e kadar · GPU {maxGpuMm} mm · Soğutucu {maxCoolerMm} mm"),
            Category.Cooler => Loc.F($"{watts}W'a kadar · {sizeMm} mm"),
            Category.Fan => Loc.F($"{speed} RPM"),
            _ => Desc
        };

        public static string FormName(FormFactor f) => f == FormFactor.MATX ? "mATX" : f == FormFactor.ITX ? "Mini-ITX" : "ATX";
        public static string CapacityText(int gb) => gb >= 1000 ? Loc.F($"{gb / 1000} TB") : Loc.F($"{gb} GB");
    }
}
