using System;
using UnityEngine;

namespace RigRepair
{
    /// <summary>Yanına gelince E ya da tıklama ile çalışan her nesnenin ortak bileşeni.</summary>
    public class Interactable : MonoBehaviour
    {
        public Func<string> Prompt = () => Loc.T("Etkileşim");
        public Func<bool> Available = () => true;
        public Action OnInteract;
        /// <summary>Oyuncunun duracağı nokta; boşsa nesnenin kendisi.</summary>
        public Func<Vector3> StandPoint;
        public float radius = 1.3f;
        public float labelHeight = 1.7f;
        public int priority;

        public Vector3 Stand => StandPoint != null ? StandPoint() : transform.position;
        public Vector3 LabelPoint => transform.position + Vector3.up * labelHeight;
        public float DistanceTo(Vector3 p) { var a = Stand - p; a.y *= .5f; var b = transform.position - p; b.y *= .5f; return Mathf.Min(a.magnitude, b.magnitude); }

        void OnEnable() => InteractionManager.All.Add(this);
        void OnDisable() => InteractionManager.All.Remove(this);
    }
}
