using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace RigRepair
{
    /// <summary>Raf gözleri solda, depodaki uygun ürünler sağda. Göz seç, ürüne tıkla.</summary>
    public class ShelfWindow : UiWindow
    {
        readonly FurnitureInstance f; int slot; public ShelfWindow(FurnitureInstance f) : base(f.Def.Title, "box", "w-l") { this.f = f; slot = Mathf.Max(0, f.Data.slots.FindIndex(s => s.count == 0)); }
        protected override void Build()
        {
            var inv = Game.Inventory; var slots = Ui.Box("grid slots"); for (int i = 0; i < f.Data.slots.Count; i++)
            {
                int k = i; var s = f.Data.slots[i]; var p = Game.Db.Product(s.id); var c = Ui.Box("slot" + (i == slot ? " on" : "") + (s.count == 0 ? " empty-slot" : "")); if (p && s.count > 0) c.With(Ui.Thumb(p, 84), Ui.Text(p.Title, "slot-t"), Ui.Row(Ui.Text($"{s.count}/{CategoryInfo.StackSize(p.category)}", "b"), Ui.Grow(), Ui.Text(Fmt.Money(Game.Products.Price(p)), "price"))); else c.With(Ui.Icon("plus", Ui.Muted, 34), Ui.Text(p ? Loc.T("Tükendi: ") + p.Title : Loc.T("Boş göz"), "muted center-t")); c.RegisterCallback<ClickEvent>(_ => { slot = k; GameEvents.Play("tik"); MarkDirty(); }); slots.Add(c);
            }
            var cur = f.Data.slots[slot]; var side = Ui.Box("side wide", Ui.Text(Loc.F($"{slot + 1}. göz"), "h3")); if (cur.count > 0) side.Add(Ui.Btn(Loc.T("Bu gözü depoya boşalt"), () => { inv.ClearSlot(f, slot); GameEvents.Play("birak"); MarkDirty(); }, "small", "box")); side.Add(Ui.Text(Loc.T("Depodaki uygun ürünler"), "b")); var list = Ui.Scroll("raf").Cls("grow"); int n = 0;
            foreach (var st in Game.State.stock.Where(s => s.depot > 0)) { var p = Game.Db.Product(st.id); if (!p || !f.Def.Accepts(p.category)) continue; n++; var c = Ui.Box("pick", Ui.Thumb(p, 64), Ui.Col(Ui.Text(p.Title, "b"), Ui.Text(Loc.F($"Depoda {st.depot} · {Fmt.Money(Game.Products.Price(p))}"), "muted")).Cls("grow"), Ui.Icon("plus", Ui.Teal, 26)); c.RegisterCallback<ClickEvent>(_ => Put(p)); list.Add(c); }
            if (n == 0) list.Add(Ui.Text(Loc.T("Bu rafa uygun ürün depoda yok. Tedarikçilerden sipariş ver."), "p muted")); side.Add(list); body.Add(Ui.Box("row grow", Ui.Scroll("gozler", slots).Cls("grow"), side));
            foot.With(Ui.Text(Loc.F($"Depo {inv.DepotUsed}/{inv.DepotCapacity} birim"), "muted"), Ui.Grow(), Ui.Btn(Loc.T("Sipariş ver"), () => { Close(); Game.UI.OpenManagement("tedarik"); }, "", "truck"), Ui.Btn(Loc.T("Otomatik doldur"), () => { int k = inv.AutoFill(f); GameEvents.Play(k > 0 ? "yerlestir" : "hata"); MarkDirty(); }, "primary", "box"));
        }
        void Put(ProductDef p)
        {
            var s = f.Data.slots[slot]; if (s.count > 0 && s.id != p.id) { int e = f.Data.slots.FindIndex(x => x.id == p.id && x.count < CategoryInfo.StackSize(p.category)); if (e < 0) e = f.Data.slots.FindIndex(x => x.count == 0); if (e < 0) { GameEvents.Notify(Loc.T("Boş göz yok. Önce bir gözü boşalt."), ToastKind.Bad); GameEvents.Play("hata"); return; } slot = e; }
            int n = Game.Inventory.PutOnShelf(f, slot, p.id, 99); if (n > 0) { Game.Player.Rig.Play(CharacterRig.Pose.Interact, .5f); GameEvents.Play("yerlestir"); int next = f.Data.slots.FindIndex(x => x.count == 0); if (next >= 0) slot = next; } else GameEvents.Play("hata"); MarkDirty();
        }
    }
}
