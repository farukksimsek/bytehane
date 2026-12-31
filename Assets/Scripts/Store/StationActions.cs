namespace RigRepair
{
    /// <summary>Her mobilya türünün hangi ekranı açtığını tanımlar.</summary>
    public static class StationActions
    {
        public static void Bind(FurnitureInstance f, Interactable i)
        {
            switch (f.Def.kind)
            {
                case FurnitureKind.Shelf: i.Prompt = () => f.HasStock ? Loc.T("Rafı düzenle") : Loc.T("Rafa ürün yerleştir"); i.OnInteract = () => Game.UI.OpenShelf(f); break;
                case FurnitureKind.Counter:
                    i.priority = 2; i.Prompt = () => Game.Customers.WaitingAtCounter ? Loc.F($"{Game.Customers.WaitingAtCounter.DisplayName} ile ilgilen") : Loc.T("Kasa: yönetim paneli");
                    i.OnInteract = () => { if (Game.Customers.WaitingAtCounter) Game.Customers.ServeNext(); else Game.UI.OpenManagement(); }; break;
                case FurnitureKind.RepairBench: i.Prompt = () => Game.Jobs.Count(JobType.Repair) > 0 ? Loc.F($"Tamir masası ({Game.Jobs.Count(JobType.Repair)} iş)") : Loc.T("Tamir masası"); i.OnInteract = () => Game.UI.OpenJobs(JobType.Repair); break;
                case FurnitureKind.BuildBench: i.Prompt = () => Game.Jobs.Count(JobType.Build) > 0 ? Loc.F($"PC toplama masası ({Game.Jobs.Count(JobType.Build)} sipariş)") : Loc.T("PC toplama masası"); i.OnInteract = () => Game.UI.OpenJobs(JobType.Build); break;
                case FurnitureKind.SetupBench: i.Prompt = () => Game.Jobs.Count(JobType.Setup) > 0 ? Loc.F($"Setup tasarım masası ({Game.Jobs.Count(JobType.Setup)} sipariş)") : Loc.T("Setup tasarım masası"); i.OnInteract = () => Game.UI.OpenJobs(JobType.Setup); break;
                case FurnitureKind.DepotRack: i.Prompt = () => Loc.T("Depo ve tedarik"); i.OnInteract = () => Game.UI.OpenManagement("tedarik"); break;
            }
        }
    }
}
