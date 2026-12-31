using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RigRepair
{
    /// <summary>Gaming setup tasarım oturumu.</summary>
    public class SetupDesignerManager : GameSystem
    {
        public JobData Job { get; private set; }
        public SetupBoard Board { get; private set; }
        public static readonly Category[] Categories = { Category.Desk, Category.Chair, Category.Monitor, Category.MonitorArm, Category.Keyboard, Category.Mouse, Category.Mousepad, Category.Headset, Category.Microphone, Category.MicArm, Category.Speaker, Category.Webcam, Category.RgbLight, Category.LedStrip, Category.DeskDecor, Category.Collectible, Category.CableKit };

        public void Open(JobData j) { Job = j; j.status = JobStatus.InProgress; Game.Manager.EnterStation("SetupDesign", root => { Board = SetupBoard.Create(root, j); Game.UI.OpenSetup(); }); }
        public SetupScore Score() => SetupScorer.Score(Job.brief, Job.items, Job.budget, Job.cableTidy, Game.Db);
        public int Price => SetupScorer.Price(Job.items, Game.Db);
        public int Fee => Mathf.RoundToInt((900 + Price * .09f) / 50) * 50;
        public int BuyCost => Job.items.GroupBy(i => i.id).Sum(g => { var p = Game.Db.Product(g.Key); return Mathf.Max(0, g.Count() - Game.Inventory.Depot(p.id)) * Mathf.RoundToInt(p.buyPrice * (1 + Game.Cfg.expressMarkup)); });

        public bool Finish()
        {
            if (Job.items.Count == 0 || BuyCost > Game.State.money) { GameEvents.Notify(Job.items.Count == 0 ? Loc.T("Önce setup'ı kur.") : Loc.F($"Ürünler için {Fmt.Money(BuyCost)} gerekiyor."), ToastKind.Bad); GameEvents.Play("hata"); return false; }
            var j = Job; j.fee = Fee; j.partsCharge = Price; j.partsCost = 0; foreach (var i in j.items) j.partsCost += Mathf.Max(0, Game.Inventory.TakeForJob(Game.Db.Product(i.id))); int s = Score().total; if (Game.Jobs.Late(j)) s = Mathf.Max(0, s - 15); Close(); Game.Jobs.MarkReady(j, s); Game.Manager.Autosave(); return true;
        }
        public void Close() { Board = null; Job = null; Game.Manager.ExitStation(); }
    }
}
