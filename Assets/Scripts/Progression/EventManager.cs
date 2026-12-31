using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RigRepair
{
    /// <summary>Özel günler. Yeni etkinlik eklemek için yalnızca bir GameEventDef oluşturmak yeterlidir.</summary>
    public class EventManager : GameSystem
    {
        public IEnumerable<GameEventDef> Current => Game.State.events.Where(e => e.startDay <= Game.State.day && e.endDay >= Game.State.day).Select(e => Game.Db.Event(e.id)).Where(e => e);
        public float CustomerMultiplier { get { float m = 1; foreach (var e in Current) m *= e.customerMultiplier; return m; } }
        public float DemandMultiplier(Category c) { float m = 1; foreach (var e in Current) if (System.Array.IndexOf(e.boosted, c) >= 0) m *= e.demandMultiplier; return m; }

        public void OnNewDay()
        {
            var s = Game.State;
            foreach (var a in s.events.Where(e => e.endDay == s.day - 1).ToList()) Finish(a);
            s.events.RemoveAll(e => e.endDay < s.day);
            if (s.events.Count > 0 || s.day - s.lastEventDay < 4) return;
            var pick = Rng.Pick(Game.Db.events.Where(e => e.minDay <= s.day && e.minLevel <= s.shopLevel).ToList()); if (!pick) return;
            s.lastEventDay = s.day; s.events.Add(new ActiveEvent { id = pick.id, startDay = s.day, endDay = s.day + pick.durationDays - 1 }); GameEvents.Notify(Loc.F($"Etkinlik: {pick.Title}. {pick.Desc}"), ToastKind.Level);
            if (pick.special == EventSpecial.StreamerOrder) Game.Jobs.CreateSetup(Game.Db.Customer("yayinci"), Names.Person(), 0, special: true); else if (pick.special == EventSpecial.CorporateOrder) Game.Jobs.CreateBulk(Names.Firm());
        }

        void Finish(ActiveEvent a)
        {
            var def = Game.Db.Event(a.id); if (!def) return; var s = Game.State;
            if (def.special == EventSpecial.Contest)
            {   // Bölgesel yarışma: itibar + prestij + seviye
                float mine = s.reputation + Game.Store.Prestige * .3f + s.shopLevel * 3, rival = Rng.Range(45f, 75f) + s.contestWins * 14; if (mine < rival) { GameEvents.Notify(Loc.F($"Bölge yarışmasında 2. olduk ({mine:0} - {rival:0}). İtibar ve dekorla puan yükselir."), ToastKind.Info); Game.Progress.AddReputation(1); return; }
                s.contestWins++; Game.Progress.AddReputation(6); GameEvents.Notify(Loc.T("Bölgenin en iyi bilgisayar mağazası seçildik!"), ToastKind.Level);
            }
            if (def.rewardMoney > 0) { s.money += def.rewardMoney; s.today.ledger[(int)LedgerType.Reward] += def.rewardMoney; GameEvents.RaiseMoney(); }
            if (def.rewardProduct) { s.Stock(def.rewardProduct.id).depot++; GameEvents.Notify(Loc.F($"Etkinlik ödülü depoda: {def.rewardProduct.Title}"), ToastKind.Good); GameEvents.RaiseStock(); }
        }
    }
}
