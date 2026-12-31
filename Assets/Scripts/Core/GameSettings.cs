using System;
using System.Linq;
using UnityEngine;

namespace RigRepair
{
    /// <summary>Oyuncu tercihleri: görüntü, kalite, kare hızı ve ses. PlayerPrefs'te saklanır.</summary>
    public static class GameSettings
    {
        public static event Action Changed;
        public static float Master { get => F("ses_ana", .9f); set => Set("ses_ana", value); }
        public static float Music { get => F("ses_muzik", .45f); set => Set("ses_muzik", value); }
        public static float Sfx { get => F("ses_efekt", .85f); set => Set("ses_efekt", value); }
        public static int Quality { get => PlayerPrefs.GetInt("kalite", 2); set { PlayerPrefs.SetInt("kalite", value); ApplyQuality(); } }
        public static int FpsCap { get => PlayerPrefs.GetInt("fps", 60); set { PlayerPrefs.SetInt("fps", value); ApplyFps(); } }
        public static bool VSync { get => PlayerPrefs.GetInt("vsync", 0) == 1; set { PlayerPrefs.SetInt("vsync", value ? 1 : 0); ApplyFps(); } }
        public static readonly int[] FpsOptions = { 30, 60, 120, 144, 0 };
        public static readonly string[] QualityNames = { "Düşük", "Orta", "Yüksek" };
        public static readonly string[] ModeNames = { "Pencere", "Kenarlıksız tam ekran", "Tam ekran" };
        static readonly FullScreenMode[] Modes = { FullScreenMode.Windowed, FullScreenMode.FullScreenWindow, FullScreenMode.ExclusiveFullScreen };

        static float F(string k, float d) => PlayerPrefs.GetFloat(k, d);
        static void Set(string k, float v) { PlayerPrefs.SetFloat(k, Mathf.Clamp01(v)); Changed?.Invoke(); }

        public static Vector2Int[] Resolutions
        {
            get
            {
                var l = Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)).Append(new Vector2Int(1280, 720)).Append(new Vector2Int(1600, 900)).Append(new Vector2Int(1920, 1080)); var max = Screen.resolutions.Length > 0 ? Screen.resolutions[^1] : new Resolution { width = 1920, height = 1080 };
                return l.Where(r => r.x >= 1280 && r.y >= 720 && r.x <= max.width && r.y <= max.height).Distinct().OrderBy(r => r.x * r.y).ToArray();
            }
        }
        public static int Mode => Mathf.Max(0, Array.IndexOf(Modes, Screen.fullScreenMode));
        public static void SetDisplay(Vector2Int res, int mode) { Screen.SetResolution(res.x, res.y, Modes[Mathf.Clamp(mode, 0, 2)]); PlayerPrefs.Save(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Apply() { Changed = null; ApplyQuality(); ApplyFps(); }
        static void ApplyQuality() { int q = Mathf.Clamp(Quality, 0, Mathf.Max(0, QualitySettings.names.Length - 1)); QualitySettings.SetQualityLevel(q, true); ApplyFps(); }
        static void ApplyFps() { QualitySettings.vSyncCount = VSync ? 1 : 0; Application.targetFrameRate = FpsCap == 0 ? -1 : FpsCap; }
    }
}
