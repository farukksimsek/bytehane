using UnityEngine;

namespace RigRepair
{
    /// <summary>
    /// Atölye, PC toplama ve setup sahnelerinin kökü. Sahne mağazanın üzerine eklenir;
    /// kendi yörünge kamerasını ve çalışma noktasını taşır.
    /// </summary>
    public class StationRoot : MonoBehaviour
    {
        public Camera cam;
        public Transform anchor;
        public Vector3 target = new(1.3f, 1.9f, 0);
        public float distance = 15, minDistance = 4, maxDistance = 20, yaw = 10, pitch = 16, maxYaw = 78, minPitch = -4, maxPitch = 72;
        public static StationRoot Current { get; private set; }
        Vector3 focus, wantFocus; float dist, wantDist, y, p; Vector2 last; bool rotating;

        void Awake() { Current = this; focus = wantFocus = target; dist = wantDist = distance; y = yaw; p = pitch; Apply(); }
        void OnDestroy() { if (Current == this) Current = null; }

        public void Focus(Vector3 local, float d) { wantFocus = local; wantDist = Mathf.Clamp(d, minDistance, maxDistance); }
        public void ResetView() { wantFocus = target; wantDist = distance; y = yaw; p = pitch; }
        public void View(float ny, float np) { y = Mathf.Clamp(ny, -maxYaw, maxYaw); p = Mathf.Clamp(np, minPitch, maxPitch); }

        void LateUpdate()
        {
            var ui = Game.UI; if (ui && !ui.PointerOverUI)
            {
                float z = GameInput.ZoomDelta; if (z != 0) wantDist = Mathf.Clamp(wantDist * (1 - z * .11f), minDistance, maxDistance); if (GameInput.AltClick.WasPressedThisFrame()) { rotating = true; last = GameInput.Pointer; }
            }
            if (!GameInput.AltClick.IsPressed()) rotating = false; if (rotating) { var d = GameInput.Pointer - last; last = GameInput.Pointer; View(y + d.x * .28f, p - d.y * .2f); }
            var mv = GameInput.Move.ReadValue<Vector2>(); if (mv != Vector2.zero) { wantFocus += (cam.transform.right * mv.x + cam.transform.up * mv.y) * (dist * .5f * Time.unscaledDeltaTime); wantFocus = Vector3.Max(target - Vector3.one * distance * .35f, Vector3.Min(target + Vector3.one * distance * .35f, wantFocus)); }
            float k = 1 - Mathf.Exp(-8 * Time.unscaledDeltaTime); focus = Vector3.Lerp(focus, wantFocus, k); dist = Mathf.Lerp(dist, wantDist, k); Apply();
        }
        void Apply() { if (!cam || !anchor) return; var r = Quaternion.Euler(p, y, 0); cam.transform.SetPositionAndRotation(anchor.position + focus - r * Vector3.forward * dist, r); }
    }
}
