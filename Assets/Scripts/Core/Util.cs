using System;
using System.Collections.Generic;

namespace RigRepair
{
    public static class Fmt
    {
        public static string Num(int v) => v.ToString("#,0", Loc.Culture);
        public static string Money(int v) => Num(v) + " TL";
        public static string Signed(int v) => (v > 0 ? "+" : "") + Money(v);
        public static string Clock(float minutes) { int m = (int)minutes; return $"{m / 60:00}:{m % 60:00}"; }
        public static string Pct(float v01) => Pc((int)Math.Round(v01 * 100));
        /// <summary>Yüzde işareti Türkçede sayının önüne, diğer dillerde arkasına gelir.</summary>
        public static string Pc(int v) => Loc.Code == "tr" ? "%" + v : v + "%";
        public static string Hour(int h) => Loc.Code == "tr" ? $"{h:00}.00" : $"{h:00}:00";
        public static string Dec(float v) => v.ToString("0.0", Loc.Culture);
        public static readonly string[] Days = { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi", "Pazar" };
        public static string DayName(int day) => Loc.T(Days[(day - 1) % 7]);
    }

    /// <summary>Oyun mantığının rastgeleliği tek yerden akar; testlerde tohumlanabilir.</summary>
    public static class Rng
    {
        static Random r = new();
        public static void Seed(int s) => r = new Random(s);
        public static float Value => (float)r.NextDouble();
        public static int Range(int a, int bExclusive) => bExclusive <= a ? a : r.Next(a, bExclusive);
        public static float Range(float a, float b) => a + (b - a) * Value;
        public static bool Chance(float p) => Value < p;
        public static T Pick<T>(IList<T> l) => l == null || l.Count == 0 ? default : l[r.Next(l.Count)];
        public static T Weighted<T>(IList<T> l, Func<T, float> w)
        {
            float sum = 0; foreach (var i in l) sum += Math.Max(0, w(i));
            if (sum <= 0) return default;
            float x = Value * sum;
            foreach (var i in l) { x -= Math.Max(0, w(i)); if (x <= 0) return i; }
            return l[l.Count - 1];
        }
    }

    /// <summary>Müşteri, çalışan ve şirket adları oyunun diline göre seçilir.</summary>
    public static class Names
    {
        static readonly string[][] First =
        {
            new[] { "James", "Emma", "Oliver", "Sophie", "Ryan", "Chloe", "Daniel", "Grace", "Lucas", "Mia", "Ethan", "Hannah", "Noah", "Ruby", "Jack", "Alice", "Leo", "Zoe", "Adam", "Lily", "Owen", "Nora", "Max", "Ella", "Sam", "Holly", "Ben", "Ivy", "Theo", "Kate" },
            new[] { "Ahmet", "Elif", "Mert", "Zeynep", "Can", "Defne", "Emre", "Selin", "Burak", "Ece", "Kerem", "Aslı", "Onur", "İrem", "Tolga", "Derya", "Barış", "Melis", "Kaan", "Ceren", "Ozan", "Nehir", "Umut", "Pınar", "Arda", "Gizem", "Yiğit", "Sude", "Deniz", "Bora" },
            new[] { "Hugo", "Lucía", "Mateo", "Sofía", "Pablo", "Carmen", "Diego", "Elena", "Álvaro", "Marta", "Javier", "Paula", "Sergio", "Inés", "Adrián", "Laura", "Marcos", "Clara", "Iván", "Nuria", "Rubén", "Alba", "Andrés", "Julia", "Tomás", "Irene", "Bruno", "Noelia", "Raúl", "Vera" }
        };
        static readonly string[][] Last =
        {
            new[] { "Smith", "Carter", "Bennett", "Hughes", "Parker", "Reed", "Foster", "Walsh", "Turner", "Brooks", "Hayes", "Morgan", "Price", "Coleman", "Ellis", "Shaw", "Barnes", "Wells", "Fisher", "Grant" },
            new[] { "Yılmaz", "Kaya", "Demir", "Şahin", "Çelik", "Yıldız", "Aydın", "Öztürk", "Arslan", "Doğan", "Koç", "Kurt", "Özkan", "Polat", "Erdem", "Aksoy", "Güneş", "Tekin", "Bulut", "Sezer" },
            new[] { "García", "López", "Martín", "Ruiz", "Moreno", "Navarro", "Torres", "Vega", "Ramos", "Castro", "Ortega", "Molina", "Serrano", "Iglesias", "Núñez", "Medina", "Cortés", "Herrera", "Peña", "Soto" }
        };
        public static string Person() => Rng.Pick(First[Loc.Index]) + " " + Rng.Pick(Last[Loc.Index]);
        static readonly string[] Pcs = { "Meridian X200", "Atlas Home 5", "Nova Tower G3", "Polar GX-7", "Opera Office S", "Vega Station 4", "Taurus Gamer R", "Marina Pro 11" };
        public static string PcModel() => Rng.Pick(Pcs);
        static readonly string[][] Firms =
        {
            new[] { "Southwind Architects", "Compass Software", "Olive Couriers", "Blue Line Travel", "Oakleaf Accounting", "Spark Agency" },
            new[] { "Lodos Mimarlık", "Pusula Yazılım", "Zeytin Kargo", "Mavi Hat Turizm", "Çınar Muhasebe", "Kıvılcım Ajans" },
            new[] { "Arquitectos del Sur", "Brújula Software", "Mensajería Olivo", "Viajes Línea Azul", "Gestoría Roble", "Agencia Chispa" }
        };
        public static string Firm() => Rng.Pick(Firms[Loc.Index]);
    }
}
