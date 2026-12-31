using System.Collections.Generic;
using UnityEngine;

namespace RigRepair
{
    /// <summary>En yakın / imleç altındaki etkileşimi seçer ve çalıştırır.</summary>
    public class InteractionManager : GameSystem
    {
        public static readonly List<Interactable> All = new();
        public Interactable Current { get; private set; }
        public Interactable Hovered { get; private set; }
        Transform ring; float t;

        public override void Init()
        {
            var b = new ModelBuilder("halka"); b.body.Paint(ModelUtil.Hex("FFD66B"), .3f, 0, 1.6f).Torus(Vector3.zero, Vector3.up, .34f, .018f, 40, 6);
            ring = b.Create(Game.Art, transform).transform; ring.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; ring.gameObject.SetActive(false);
        }

        void Update()
        {
            Current = Hovered = null;
            bool active = Game.State != null && !Game.UI.Blocking && !Game.Placement.Active && Game.Camera.Cam.enabled;
            if (!active) { ring.gameObject.SetActive(false); return; }
            if (!Game.UI.PointerOverUI) Hovered = UnderPointer();
            var p = Game.Player.transform.position; float best = float.MaxValue;
            foreach (var i in All)
            {
                if (!i.Available()) continue; float d = i.DistanceTo(p); if (d > i.radius) continue;
                d -= i.priority * .6f; if (d < best) { best = d; Current = i; }
            }
            var show = Hovered ? Hovered : Current; ring.gameObject.SetActive(show);
            if (show) { t += Time.deltaTime; var s = show.Stand; ring.position = new Vector3(s.x, s.y + .03f, s.z); ring.localScale = Vector3.one * (1 + Mathf.Sin(t * 4) * .07f); }
            if (GameInput.Interact.WasPressedThisFrame() && Current) Trigger(Current);
            else if (GameInput.ClickDown && Hovered) GoAndTrigger(Hovered);
        }

        public void GoAndTrigger(Interactable i)
        {
            if (i.DistanceTo(Game.Player.transform.position) <= i.radius) { Trigger(i); return; }
            Game.Player.WalkTo(i.Stand, i.transform.position, () => { if (i && i.Available()) Trigger(i); });
        }

        void Trigger(Interactable i)
        {
            Game.Player.Cancel(); Game.Player.Face(i.transform.position); Game.Player.Rig.Play(CharacterRig.Pose.Interact, .5f); GameEvents.Play("tik"); i.OnInteract?.Invoke();
        }

        Interactable UnderPointer()
        {
            var ray = Game.Camera.Cam.ScreenPointToRay(GameInput.Pointer);
            if (!Physics.Raycast(ray, out var hit, 200, (1 << Layers.Furniture) | (1 << Layers.Character) | (1 << Layers.Floor))) return null;
            var i = hit.collider.GetComponentInParent<Interactable>(); return i && i.enabled && i.Available() ? i : null;
        }
    }
}
