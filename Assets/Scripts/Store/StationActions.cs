namespace Bytehane
{
    /// <summary>Her mobilya türünün hangi ekranı açtığını tanımlar.</summary>
    public static class StationActions
    {
        public static void Bind(FurnitureInstance f, Interactable i)
        {
            switch (f.Def.kind)
            {
                case FurnitureKind.Shelf: i.Prompt = () => f.HasStock ? "Rafı düzenle" : "Rafa ürün yerleştir"; i.OnInteract = () => Game.UI.OpenShelf(f); break;
                case FurnitureKind.Counter:
                    i.priority = 2; i.Prompt = () => Game.Customers.WaitingAtCounter ? $"{Game.Customers.WaitingAtCounter.DisplayName} ile ilgilen" : "Kasa: yönetim paneli";
                    i.OnInteract = () => { if (Game.Customers.WaitingAtCounter) Game.Customers.ServeNext(); else Game.UI.OpenManagement(); }; break;
                case FurnitureKind.RepairBench: i.Prompt = () => Game.Jobs.Count(JobType.Repair) > 0 ? $"Tamir masası ({Game.Jobs.Count(JobType.Repair)} iş)" : "Tamir masası"; i.OnInteract = () => Game.UI.OpenJobs(JobType.Repair); break;
                case FurnitureKind.BuildBench: i.Prompt = () => Game.Jobs.Count(JobType.Build) > 0 ? $"PC toplama masası ({Game.Jobs.Count(JobType.Build)} sipariş)" : "PC toplama masası"; i.OnInteract = () => Game.UI.OpenJobs(JobType.Build); break;
                case FurnitureKind.SetupBench: i.Prompt = () => Game.Jobs.Count(JobType.Setup) > 0 ? $"Setup tasarım masası ({Game.Jobs.Count(JobType.Setup)} sipariş)" : "Setup tasarım masası"; i.OnInteract = () => Game.UI.OpenJobs(JobType.Setup); break;
                case FurnitureKind.DepotRack: i.Prompt = () => "Depo ve tedarik"; i.OnInteract = () => Game.UI.OpenManagement("tedarik"); break;
            }
        }
    }
}
