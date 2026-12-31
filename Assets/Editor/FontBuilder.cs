using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;

namespace RigRepair.EditorTools
{
    /// <summary>Oyunun yazı tipini harfleri hazır çizilmiş olarak projeye gömer; oyuncunun bilgisayarındaki yazı tiplerine ihtiyaç kalmaz.</summary>
    public static class FontBuilder
    {
        const string Source = "Assets/Art/UI/Fonts/Inter-SemiBold.ttf", Target = "Assets/Resources/" + Ui.FontResource + ".asset";

        [MenuItem("RigRepair/Yazı Tipini Göm")]
        public static void Build()
        {
            AssetDatabase.Refresh(); var ttf = AssetDatabase.LoadAssetAtPath<Font>(Source); if (!ttf) throw new System.Exception("Yazı tipi bulunamadı: " + Source);
            var fa = FontAsset.CreateFontAsset(ttf, 64, 7, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true); fa.name = Ui.FontResource;
            AssetDatabase.DeleteAsset(Target); AssetDatabase.CreateAsset(fa, Target); fa.atlasTextures[0].name = "Atlas 0"; AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa); fa.material.name = "Malzeme"; AssetDatabase.AddObjectToAsset(fa.material, fa);
            // Build sırasında hazır harfler silinmesin. Ayar, harflerden önce yazılır; sonradan yazmak tabloyu boşaltıyor.
            var so = new SerializedObject(fa); var clear = so.FindProperty("m_ClearDynamicDataOnBuild"); if (clear != null) clear.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo();
            fa.TryAddCharacters(Characters(), out string missing); string need = new((missing ?? "").Where(c => c != 'ŉ').ToArray()); if (need != "") throw new System.Exception("Oyunda kullanılan ama yazı tipinde olmayan karakterler: " + need);
            Debug.Log($"[RigRepair] Çizilen harf: {fa.characterTable.Count}");
            // Durağan kip: harfler dosyada kalır. Oyuncunun yazabileceği başka harfler için aynı yazı tipinin devingen bir eşi yedekte durur.
            fa.atlasPopulationMode = AtlasPopulationMode.Static;
            var extra = FontAsset.CreateFontAsset(ttf, 64, 7, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true); extra.name = "Yedek"; extra.atlasTextures[0].name = "Yedek Atlas"; extra.material.name = "Yedek Malzeme"; AssetDatabase.AddObjectToAsset(extra, fa); AssetDatabase.AddObjectToAsset(extra.atlasTextures[0], fa); AssetDatabase.AddObjectToAsset(extra.material, fa); fa.fallbackFontAssetTable = new List<FontAsset> { extra };
            foreach (var t in fa.atlasTextures) { if (!AssetDatabase.Contains(t)) AssetDatabase.AddObjectToAsset(t, fa); EditorUtility.SetDirty(t); } EditorUtility.SetDirty(fa); AssetDatabase.SaveAssets(); AssetDatabase.ImportAsset(Target, ImportAssetOptions.ForceUpdate); fa = AssetDatabase.LoadAssetAtPath<FontAsset>(Target);
            if (fa.characterTable.Count < 300) throw new System.Exception($"Yazı tipi boş kaydedildi: {fa.characterTable.Count} karakter");
            Debug.Log($"[RigRepair] Yazı tipi gömüldü: {fa.characterTable.Count} karakter, {fa.atlasTextures.Length} atlas, silme ayarı {(clear == null ? "yok" : "kapalı")}.");
        }

        /// <summary>Latin harfleri, Türkçe harfler ve kodda geçen bütün özel işaretler.</summary>
        public static string Characters()
        {
            var set = new HashSet<char>(); for (char c = ' '; c < 127; c++) set.Add(c); for (char c = (char)0xA0; c <= 0x17F; c++) if (c != 0xAD) set.Add(c); foreach (char c in "₺€–—‘’“”…•→←↑↓★☆✓×−≥≤²³°") set.Add(c);
            foreach (var f in Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories).Append("Assets/Editor/Catalog.cs")) foreach (Match m in Regex.Matches(File.ReadAllText(f), "\"(?:[^\"\\\\]|\\\\.)*\"")) foreach (char c in m.Value) if (c >= ' ') set.Add(c);
            return new string(set.OrderBy(c => c).ToArray());
        }
    }
}
