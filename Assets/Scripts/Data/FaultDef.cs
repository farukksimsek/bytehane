using UnityEngine;

namespace RigRepair
{
    public enum FaultKind { DeadPsu, WeakPsu, BadRam, SingleRam, BadSsd, BadGpu, LooseGpu, DryPaste, Dust, BadFan, Malware, SlowDisk }

    [CreateAssetMenu(menuName = "RigRepair/Arıza")]
    public class FaultDef : ScriptableObject
    {
        public string id;
        public FaultKind kind;
        public string Diagnosis => Loc.T(diagnosisName);
        public string Hint => Loc.T(hint);
        [Tooltip("Teşhis listesinde görünen ad")] public string diagnosisName;
        [Tooltip("Servis kaydındaki şikâyet başlığı")] public string complaintTitle;
        [TextArea] public string[] complaints = new string[0];
        [TextArea] public string hint;
        [Tooltip("İşçilik ücreti (TL)")] public int laborFee = 600;
        public bool needsPart;
        public Category partCategory;
        public int unlockLevel = 1;
        [Range(1, 5)] public int difficulty = 1;
    }
}
