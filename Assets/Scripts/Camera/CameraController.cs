using UnityEngine;

namespace RigRepair
{
    /// <summary>Üstten, hafif izometrik takip kamerası; yumuşak zoom, harita sınırı ve odaklanma.</summary>
    [RequireComponent(typeof(Camera))]
    public class CameraController : GameSystem
    {
        public Camera Cam { get; private set; }
        public float Yaw => Game.Cfg.cameraYaw;
        public float Distance => dist;
        public bool FreePan { get; set; }
        float wantDist, dist; Vector3 focus, focusWant; Transform follow; Vector3? pinned; float pinnedDist;

        public override void Init()
        {
            Cam = GetComponent<Camera>(); var c = Game.Cfg; Cam.fieldOfView = c.cameraFov; Cam.nearClipPlane = .5f; Cam.farClipPlane = 160;
            wantDist = dist = c.startDistance; follow = Game.Player.transform; focus = focusWant = follow.position; Apply();
        }

        /// <summary>Çalışma alanına geçici yakınlaşma. null ile takip moduna döner.</summary>
        public void Focus(Vector3? point, float distance = 7) { pinned = point; pinnedDist = distance; }
        public void SetZoom(float d) => wantDist = Mathf.Clamp(d, Game.Cfg.minDistance, Game.Cfg.maxDistance);
        public void SnapToPlayer() { focus = focusWant = Clamp(follow.position); dist = wantDist; Apply(); }

        void LateUpdate()
        {
            if (!follow) return; var c = Game.Cfg; float dt = Time.unscaledDeltaTime;
            if (!Game.UI.PointerOverUI && !Game.UI.Blocking)
            {
                float z = GameInput.ZoomDelta; if (z != 0) SetZoom(wantDist - z * c.zoomStep * (wantDist / 20f + .35f));
            }
            if (FreePan)
            {
                Vector2 m = GameInput.Move.ReadValue<Vector2>(); focusWant += Quaternion.Euler(0, Yaw, 0) * new Vector3(m.x, 0, m.y) * (dist * .55f * dt);
            }
            else focusWant = follow.position + Vector3.up * .7f;
            focusWant = Clamp(focusWant); var target = pinned ?? focusWant; float td = pinned.HasValue ? pinnedDist : wantDist;
            focus = Vector3.Lerp(focus, target, 1 - Mathf.Exp(-c.followSmooth * dt)); dist = Mathf.Lerp(dist, td, 1 - Mathf.Exp(-c.zoomSmooth * dt)); Apply();
        }

        /// <summary>Uzaklaştıkça merkeze çekilir; böylece görüntü haritanın dışına taşmaz.</summary>
        Vector3 Clamp(Vector3 p)
        {
            if (Game.Store == null) return p; var b = Game.Store.WorldBounds; float t = Mathf.InverseLerp(Game.Cfg.minDistance, Game.Cfg.maxDistance, wantDist); var ext = b.extents * Mathf.Lerp(1, .25f, t);
            p.x = Mathf.Clamp(p.x, b.center.x - ext.x, b.center.x + ext.x); p.z = Mathf.Clamp(p.z, b.center.z - ext.z, b.center.z + ext.z); return p;
        }

        void Apply()
        {
            var rot = Quaternion.Euler(Game.Cfg.cameraPitch, Yaw, 0); transform.SetPositionAndRotation(focus - rot * Vector3.forward * dist, rot);
        }
    }
}
