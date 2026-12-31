using System;

namespace RigRepair
{
    /// <summary>Sistemlerin birbirini doğrudan tanımadan haberleştiği olaylar.</summary>
    public static class GameEvents
    {
        public static event Action MoneyChanged, StockChanged, LayoutChanged, JobsChanged, ProgressChanged, DayStarted, DayEnded, ShopToggled;
        public static event Action<string, ToastKind> Toast;
        public static event Action<string> Sound;

        public static void RaiseMoney() => MoneyChanged?.Invoke();
        public static void RaiseStock() => StockChanged?.Invoke();
        public static void RaiseLayout() => LayoutChanged?.Invoke();
        public static void RaiseJobs() => JobsChanged?.Invoke();
        public static void RaiseProgress() => ProgressChanged?.Invoke();
        public static void RaiseDayStarted() => DayStarted?.Invoke();
        public static void RaiseDayEnded() => DayEnded?.Invoke();
        public static void RaiseShopToggled() => ShopToggled?.Invoke();
        public static void Notify(string msg, ToastKind kind = ToastKind.Info) => Toast?.Invoke(msg, kind);
        public static void Play(string sfx) => Sound?.Invoke(sfx);

        /// <summary>Sahne değişiminde eski aboneleri bırakır.</summary>
        public static void Reset()
        {
            MoneyChanged = StockChanged = LayoutChanged = JobsChanged = ProgressChanged = DayStarted = DayEnded = ShopToggled = null;
            Toast = null; Sound = null;
        }
    }
}
