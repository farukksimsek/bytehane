using System;
using System.Collections.Generic;
using System.Globalization;

namespace Bytehane
{
    public static class Fmt
    {
        static readonly NumberFormatInfo Nfi = new() { NumberGroupSeparator = ".", NumberDecimalSeparator = ",", NumberGroupSizes = new[] { 3 } };
        public static string Num(int v) => v.ToString("#,0", Nfi);
        public static string Money(int v) => Num(v) + " TL";
        public static string Signed(int v) => (v > 0 ? "+" : "") + Money(v);
        public static string Clock(float minutes) { int m = (int)minutes; return $"{m / 60:00}:{m % 60:00}"; }
        public static string Pct(float v01) => "%" + (int)Math.Round(v01 * 100);
        public static readonly string[] Days = { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi", "Pazar" };
        public static string DayName(int day) => Days[(day - 1) % 7];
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

    public static class Names
    {
        static readonly string[] First = { "Ahmet", "Elif", "Mert", "Zeynep", "Can", "Defne", "Emre", "Selin", "Burak", "Ece", "Kerem", "Aslı", "Onur", "İrem", "Tolga", "Derya", "Barış", "Melis", "Kaan", "Ceren", "Ozan", "Nehir", "Umut", "Pınar", "Arda", "Gizem", "Yiğit", "Sude", "Deniz", "Bora" };
        static readonly string[] Last = { "Yılmaz", "Kaya", "Demir", "Şahin", "Çelik", "Yıldız", "Aydın", "Öztürk", "Arslan", "Doğan", "Koç", "Kurt", "Özkan", "Polat", "Erdem", "Aksoy", "Güneş", "Tekin", "Bulut", "Sezer" };
        public static string Person() => Rng.Pick(First) + " " + Rng.Pick(Last);
        static readonly string[] Pcs = { "Meridyen X200", "Atlas Home 5", "Nova Tower G3", "Kuzey GX-7", "Pera Office S", "Vega Station 4", "Toros Gamer R", "Marmara Pro 11" };
        public static string PcModel() => Rng.Pick(Pcs);
        static readonly string[] Firms = { "Lodos Mimarlık", "Pusula Yazılım", "Zeytin Kargo", "Mavi Hat Turizm", "Çınar Muhasebe", "Kıvılcım Ajans" };
        public static string Firm() => Rng.Pick(Firms);
    }
}
