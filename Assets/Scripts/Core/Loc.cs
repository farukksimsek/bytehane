using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace RigRepair
{
    /// <summary>
    /// Oyunun dili. Kodda ve kataloglarda duran Türkçe metin aynı zamanda çeviri anahtarıdır;
    /// karşılıkları Resources/Lang/en.json ve es.json dosyalarındadır. Ana dil İngilizcedir.
    /// </summary>
    public static class Loc
    {
        public static readonly string[] Codes = { "en", "tr", "es" };
        public static readonly string[] LangNames = { "English", "Türkçe", "Español" };
        public static event Action Changed;
        /// <summary>Test: açıkken her çeviri görünmez bir işaret taşır; işaretsiz kalan yazı çevrilmemiş demektir.</summary>
        public static bool Mark; public const char Marker = '\u2060';
        public static readonly HashSet<string> Missing = new();

        [Serializable] class Table { public List<Item> items; }
        [Serializable] class Item { public string k, v; }

        static int lang = -1; static Dictionary<string, string> map; static CultureInfo culture;

        public static int Index { get { Ensure(); return lang; } }
        public static string Code => Codes[Index];
        public static CultureInfo Culture { get { Ensure(); return culture; } }

        static void Ensure() { if (lang < 0) Use(Mathf.Max(0, Array.IndexOf(Codes, PlayerPrefs.GetString("dil", "en")))); }
        static void Use(int i)
        {
            lang = i; culture = (CultureInfo)CultureInfo.InvariantCulture.Clone(); if (i != 0) { culture.NumberFormat.NumberDecimalSeparator = ","; culture.NumberFormat.NumberGroupSeparator = "."; }
            map = null; if (Codes[i] == "tr") return; map = new Dictionary<string, string>(); var file = Resources.Load<TextAsset>("Lang/" + Codes[i]); if (!file) { Debug.LogError("Dil dosyası yok: " + Codes[i]); return; }
            foreach (var it in JsonUtility.FromJson<Table>(file.text).items) map[it.k] = it.v;
        }
        public static void Set(int i, bool save = true)
        {
            i = Mathf.Clamp(i, 0, Codes.Length - 1); if (save) { PlayerPrefs.SetString("dil", Codes[i]); PlayerPrefs.Save(); } if (i == Index) return; Use(i); Changed?.Invoke();
        }

        static string Find(string key)
        {
            if (map == null) return key; if (map.TryGetValue(key, out var v)) return v;
            if (Missing.Add(key)) Debug.LogWarning($"Çeviri yok ({Codes[lang]}): {key}"); return key;
        }
        /// <summary>Düz metni seçili dile çevirir.</summary>
        public static string T(string key) { if (string.IsNullOrEmpty(key)) return key; Ensure(); return Mark ? Marker + Find(key) : Find(key); }
        /// <summary>Metni çevirmeden saklar; yalnız çeviri tablosuna girmesi için işaretler.</summary>
        public static string Key(string key) => key;
        /// <summary>İçinde değer taşıyan metni çevirir: Loc.F($"Stok: {n}") → anahtar "Stok: {0}".</summary>
        public static string F(FormattableString s) { Ensure(); var t = string.Format(Plural.I, Find(s.Format), s.GetArguments()); return Mark ? Marker + t : t; }
        /// <summary>Çevirilerde "{0:|day|days}" yazılır; sayı 1 ise ilki, değilse ikincisi basılır.</summary>
        class Plural : IFormatProvider, ICustomFormatter
        {
            public static readonly Plural I = new();
            public object GetFormat(Type t) => t == typeof(ICustomFormatter) ? this : culture.GetFormat(t);
            public string Format(string f, object a, IFormatProvider p)
            {
                if (!string.IsNullOrEmpty(f) && f[0] == '|') { var o = f.Split('|'); return a is int n && n == 1 ? o[1] : o[2]; }
                return a is IFormattable x ? x.ToString(f, culture) : a?.ToString() ?? "";
            }
        }
    }
}
