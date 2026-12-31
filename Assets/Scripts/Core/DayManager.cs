using UnityEngine;

namespace RigRepair
{
    /// <summary>Gün saati, mağazanın açılıp kapanması ve gün geçişi.</summary>
    public class DayManager : GameSystem
    {
        Light sun; public bool Paused => Game.UI.Blocking || Game.Placement.Active || Game.Manager.InStation;
        public bool CanEndDay => Game.State.closedToday && Game.Customers.Active.Count == 0;
        public bool BeforeOpening => !Game.State.open && !Game.State.closedToday;

        public override void Init() { foreach (var l in FindObjectsByType<Light>()) if (l.type == LightType.Directional) sun = l; ApplySun(); }

        void Update()
        {
            var s = Game.State; if (s == null || Paused) return; s.playTime += Time.deltaTime;
            if (s.open) { s.minute += Time.deltaTime * Game.Cfg.minutesPerSecond; if (s.minute >= s.closeHour * 60) Close(); } ApplySun();
        }

        public void Open()
        {
            var s = Game.State; if (s.open || s.closedToday) return; s.open = true; s.minute = Mathf.Max(s.minute, s.openHour * 60); GameEvents.Notify(Loc.T("Mağaza açıldı. İyi satışlar!"), ToastKind.Good); GameEvents.Play("zil"); GameEvents.RaiseShopToggled();
        }
        public void Close()
        {
            var s = Game.State; if (!s.open) return; s.open = false; s.closedToday = true; GameEvents.Notify(Loc.T("Mağaza kapandı. Hazır olunca günü bitirebilirsin."), ToastKind.Info); GameEvents.Play("zil"); GameEvents.RaiseShopToggled();
        }

        /// <summary>Faturaları işler, raporu kapatır ve ekrana verir.</summary>
        public DayReport EndDay()
        {
            var s = Game.State; Game.Customers.ClearAll(); s.open = false; s.closedToday = true; Game.Employees.EndOfDay(); Game.Economy.ChargeDailyBills(); Game.Jobs.CheckOverdue(); s.today.reputationEnd = s.reputation; var r = s.today; s.reports.Add(r); if (s.reports.Count > 60) s.reports.RemoveAt(0); GameEvents.RaiseDayEnded(); return r;
        }

        public void StartNextDay()
        {
            var s = Game.State; s.day++; s.minute = (s.openHour - .5f) * 60; s.open = s.closedToday = false; s.today = new DayReport { day = s.day, reputationStart = s.reputation }; s.campaigns.RemoveAll(c => c.endDay < s.day);
            Game.Inventory.ReceiveDeliveries(); Game.Events.OnNewDay(); Game.Progress.NewDailyGoals(); Game.Employees.NewDay(); Game.Jobs.NewDay(); ApplySun(); GameEvents.RaiseDayStarted(); Game.Manager.Autosave();
            foreach (var p in Game.Db.products) if (p.releaseDay == s.day && p.releaseDay > 1 && p.unlockLevel <= s.shopLevel) GameEvents.Notify(Loc.F($"Yeni çıktı: {p.Title}! İlk hafta talep yüksek."), ToastKind.Level);
        }

        void ApplySun()
        {
            if (!sun) return; float t = Mathf.InverseLerp(8, 20, Game.State.minute / 60f), noon = 1 - Mathf.Abs(t - .45f) * 1.7f;
            sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(34, 56, noon), Mathf.Lerp(-12, 62, t), 0); sun.intensity = Mathf.Lerp(.75f, 1.55f, noon); sun.color = Color.Lerp(ModelUtil.Hex(t < .45f ? "FFE0B0" : "FFB27A"), ModelUtil.Hex("FFF4E2"), Mathf.Clamp01(noon * 1.25f));
            RenderSettings.ambientSkyColor = Color.Lerp(ModelUtil.Hex("8C93B8"), ModelUtil.Hex("B9CBE0"), noon); RenderSettings.ambientEquatorColor = Color.Lerp(ModelUtil.Hex("A88F8C"), ModelUtil.Hex("B9B4AC"), noon); RenderSettings.ambientGroundColor = ModelUtil.Hex("7A7068");
        }
    }
}
