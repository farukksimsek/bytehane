using System;
using UnityEngine.UIElements;

namespace RigRepair
{
    /// <summary>Bütün pencerelerin ortak çerçevesi: başlık, gövde, alt çubuk ve kapatma.</summary>
    public abstract class UiWindow : VisualElement
    {
        protected readonly VisualElement body, foot, headRight; readonly Label title; bool dirty;
        public bool Closable = true; public Action Closed;
        protected UiWindow(string name, string icon, string size)
        {
            this.Cls("win " + size); title = Ui.Text(name, "h1"); headRight = Ui.Row(); body = Ui.Box("win-body"); foot = Ui.Box("win-foot"); var x = Ui.Btn("", RequestClose, "small close", "close"); x.name = "kapat"; Add(Ui.Box("win-head", Ui.Box("win-icon", Ui.Icon(icon, Ui.White, 28)), title, Ui.Grow(), headRight, x)); Add(body); Add(foot);
        }
        protected void SetTitle(string t) => title.text = t;
        public void MarkDirty() => dirty = true;
        /// <summary>Tıklama sürerken yeniden çizmez; aksi hâlde basılan düğme kaybolur.</summary>
        public void Tick() { this.Q("kapat").style.display = Closable ? DisplayStyle.Flex : DisplayStyle.None; if (dirty && !GameInput.ClickHeld && !GameInput.ClickUp) { dirty = false; Rebuild(); } OnTick(); }
        public void Rebuild() { body.Clear(); foot.Clear(); headRight.Clear(); Build(); foot.style.display = foot.childCount > 0 ? DisplayStyle.Flex : DisplayStyle.None; }
        protected abstract void Build();
        protected virtual void OnTick() { }
        public virtual void RequestClose() { if (Closable) Close(); }
        public void Close() { Game.UI.Remove(this); Closed?.Invoke(); }
    }
}
