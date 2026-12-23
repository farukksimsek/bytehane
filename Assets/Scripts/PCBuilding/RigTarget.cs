using UnityEngine;

namespace Bytehane
{
    public enum RigKind { Panel, PanelScrew, Screw, Part, Cable, Tray, Cpu }

    /// <summary>Tezgâhtaki tıklanabilir bir öğe.</summary>
    public class RigTarget : MonoBehaviour
    {
        public RigKind kind; public Slot slot; public int index;
    }
}
