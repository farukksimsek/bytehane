using System;
using UnityEngine;
using UnityEngine.AI;

namespace Bytehane
{
    /// <summary>WASD ile yumuşak hareket; uzaktaki bir nesneye tıklanınca oraya yürür.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : GameSystem
    {
        public CharacterRig Rig { get; private set; }
        public bool Locked { get; set; }
        CharacterController cc; Vector3 vel; float fall; NavMeshPath path; int corner; Action onArrive; Vector3 face;

        public override void Init()
        {
            cc = GetComponent<CharacterController>(); cc.radius = .24f; cc.height = 1.5f; cc.center = new Vector3(0, .77f, 0); cc.stepOffset = .25f; cc.skinWidth = .03f;
            gameObject.layer = Layers.Character; path = new NavMeshPath();
            Rig = CharacterRig.Create(CharacterLook.Player, Game.Art, transform);
            Teleport(new Vector3(Game.State.playerX, .05f, Game.State.playerZ));
        }

        public void Teleport(Vector3 p) { cc.enabled = false; transform.position = p; cc.enabled = true; vel = Vector3.zero; Cancel(); }
        public void Cancel() { onArrive = null; path?.ClearCorners(); corner = 0; }

        /// <summary>Hedefe yürü, varınca eylemi çalıştır.</summary>
        public bool WalkTo(Vector3 p, Vector3 lookAt, Action arrive)
        {
            if (!NavMesh.SamplePosition(p, out var hit, 1.5f, NavMesh.AllAreas) || !NavMesh.SamplePosition(transform.position, out var from, 1.5f, NavMesh.AllAreas)) return false;
            if (!NavMesh.CalculatePath(from.position, hit.position, NavMesh.AllAreas, path) || path.status == NavMeshPathStatus.PathInvalid) return false;
            corner = 1; onArrive = arrive; face = lookAt; return true;
        }
        public bool Walking => onArrive != null;

        public void Face(Vector3 p) { var d = p - transform.position; d.y = 0; if (d.sqrMagnitude > .01f) face = p; faceTimer = .6f; }
        float faceTimer;

        void Update()
        {
            if (Game.State == null || cc == null) return;
            bool Locked = this.Locked || Game.UI.Blocking; Vector2 input = Locked ? Vector2.zero : GameInput.Move.ReadValue<Vector2>(); Vector3 want = Vector3.zero;
            if (input.sqrMagnitude > .01f)
            {
                if (onArrive != null) Cancel();
                var yaw = Quaternion.Euler(0, Game.Camera.Yaw, 0); want = yaw * new Vector3(input.x, 0, input.y); if (want.sqrMagnitude > 1) want.Normalize();
            }
            else if (onArrive != null && !Locked)
            {
                var cs = path.corners;
                if (corner >= cs.Length) { var a = onArrive; Cancel(); Face(face); a(); }
                else { var d = cs[corner] - transform.position; d.y = 0; if (d.magnitude < (corner == cs.Length - 1 ? .16f : .25f)) corner++; else want = d.normalized; }
            }
            vel = Vector3.MoveTowards(vel, want * Game.Cfg.walkSpeed, Game.Cfg.acceleration * Time.deltaTime);
            fall = cc.isGrounded ? -1 : fall - 12 * Time.deltaTime;
            cc.Move((vel + Vector3.up * fall) * Time.deltaTime); Rig.speed = new Vector2(vel.x, vel.z).magnitude;
            faceTimer -= Time.deltaTime; Vector3 dir = vel; if (vel.sqrMagnitude < .05f && faceTimer > 0) dir = face - transform.position; dir.y = 0;
            // Modelin önü -Z
            if (dir.sqrMagnitude > .02f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(-dir), 1 - Mathf.Exp(-12 * Time.deltaTime));
            if (transform.position.y < -3) Teleport(new Vector3(5, .1f, 3));
            Game.State.playerX = transform.position.x; Game.State.playerZ = transform.position.z;
        }
    }
}
