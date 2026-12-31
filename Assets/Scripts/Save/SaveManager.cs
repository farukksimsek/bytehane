using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace RigRepair
{
    /// <summary>
    /// Yerel JSON kaydı. Önce geçici dosyaya yazar, eski kaydı .bak olarak saklar,
    /// yüklerken özet (hash) denetler ve bozuk dosyada yedeğe döner.
    /// </summary>
    public static class SaveManager
    {
        [Serializable] class Envelope { public int version; public string hash; public string payload; }
        public class SlotInfo { public int slot; public bool exists, corrupt; public GameState state; }

        public const int SlotCount = 3;
        public static string Folder = null;
        /// <summary>Kayıtlar her bilgisayarda o Windows hesabının kendi klasöründe durur; internete ya da oyun klasörüne yazılmaz.</summary>
        public static string Dir => Folder ?? Own();
        static string own;
        /// <summary>İlk açılışta, oyunun eski adıyla (Bytehane) yapılmış kayıtlar yeni klasöre kopyalanır; eskileri silinmez.</summary>
        static string Own()
        {
            if (own != null) return own; own = Path.Combine(Application.persistentDataPath, "saves");
            try
            {
                string old = Path.Combine(Directory.GetParent(Application.persistentDataPath)!.Parent!.FullName, "Bytehane", "Bytehane", "saves"); if (Directory.Exists(own) || !Directory.Exists(old)) return own;
                Directory.CreateDirectory(own); foreach (var f in Directory.GetFiles(old, "kayit*")) if (!f.EndsWith(".tmp")) File.Copy(f, Path.Combine(own, Path.GetFileName(f)), false); Debug.Log("Eski kayıtlar kopyalandı: " + old);
            }
            catch (Exception e) { Debug.LogWarning("Eski kayıtlar kopyalanamadı: " + e.Message); }
            return own;
        }
        public static void OpenFolder() { Directory.CreateDirectory(Dir); Application.OpenURL(new Uri(Dir).AbsoluteUri); }
        public static string PathOf(int slot) => Path.Combine(Dir, $"kayit{slot}.json");

        public static bool Save(int slot, GameState s)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                s.version = GameState.CurrentVersion;
                s.savedAt = DateTime.Now.ToString("dd.MM.yyyy HH:mm");
                string payload = JsonUtility.ToJson(s);
                string json = JsonUtility.ToJson(new Envelope { version = s.version, hash = Hash(payload), payload = payload });
                string path = PathOf(slot), tmp = path + ".tmp";
                File.WriteAllText(tmp, json, Encoding.UTF8);
                if (File.Exists(path)) File.Replace(tmp, path, path + ".bak"); else File.Move(tmp, path);
                if (Folder == null) { PlayerPrefs.SetInt("lastSlot", slot); PlayerPrefs.Save(); }
                return true;
            }
            catch (Exception e) { Debug.LogError("Kayıt yazılamadı: " + e); return false; }
        }

        public static GameState Load(int slot, out bool usedBackup)
        {
            usedBackup = false;
            var s = Read(PathOf(slot));
            if (s != null) return s;
            s = Read(PathOf(slot) + ".bak");
            usedBackup = s != null;
            return s;
        }

        static GameState Read(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var env = JsonUtility.FromJson<Envelope>(File.ReadAllText(path, Encoding.UTF8));
                if (env == null || string.IsNullOrEmpty(env.payload) || env.hash != Hash(env.payload)) return null;
                if (env.version > GameState.CurrentVersion) return null;
                var s = JsonUtility.FromJson<GameState>(env.payload);
                return s == null ? null : Repair(s);
            }
            catch (Exception e) { Debug.LogWarning($"Kayıt okunamadı ({Path.GetFileName(path)}): {e.Message}"); return null; }
        }

        /// <summary>Eksik alanları güvenli değerlere tamamlar.</summary>
        static GameState Repair(GameState s)
        {
            if (s.skills == null || s.skills.Length != 11) Array.Resize(ref s.skills, 11);
            if (s.skillXp == null || s.skillXp.Length != 11) Array.Resize(ref s.skillXp, 11);
            s.today ??= new DayReport { day = s.day };
            if (s.today.ledger == null || s.today.ledger.Length != 16) Array.Resize(ref s.today.ledger, 16);
            if (s.ownedFloors == null || s.ownedFloors.Count == 0) s.ownedFloors = new() { 0 };
            if (s.shopName == "Bytehane") s.shopName = "Rig & Repair";
            s.day = Math.Max(1, s.day); s.shopLevel = Math.Max(1, s.shopLevel); s.playerLevel = Math.Max(1, s.playerLevel);
            s.reputation = Mathf.Clamp(s.reputation, 0, 100);
            return s;
        }

        public static SlotInfo Info(int slot)
        {
            bool any = File.Exists(PathOf(slot)) || File.Exists(PathOf(slot) + ".bak");
            var s = any ? Load(slot, out _) : null;
            return new SlotInfo { slot = slot, exists = any, corrupt = any && s == null, state = s };
        }

        public static int LastSlot()
        {
            int l = PlayerPrefs.GetInt("lastSlot", -1);
            if (l >= 0 && Info(l).state != null) return l;
            for (int i = 0; i < SlotCount; i++) if (Info(i).state != null) return i;
            return -1;
        }

        public static void Delete(int slot)
        {
            foreach (var p in new[] { PathOf(slot), PathOf(slot) + ".bak", PathOf(slot) + ".tmp" }) if (File.Exists(p)) File.Delete(p);
        }

        static string Hash(string s)
        {
            using var sha = SHA256.Create();
            return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(s)));
        }
    }
}
