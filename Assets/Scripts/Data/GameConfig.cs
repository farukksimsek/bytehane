using UnityEngine;

namespace RigRepair
{
    /// <summary>Tasarımcı tarafından Inspector'dan ayarlanabilen denge değerleri.</summary>
    [CreateAssetMenu(menuName = "RigRepair/Oyun Ayarları")]
    public class GameConfig : ScriptableObject
    {
        [Header("Kamera")]
        public float cameraPitch = 42;
        public float cameraYaw = 32;
        public float cameraFov = 26;
        public float minDistance = 7;
        public float maxDistance = 38;
        public float startDistance = 21;
        public float zoomStep = 2.6f;
        public float zoomSmooth = 7;
        public float followSmooth = 6;

        [Header("Zaman")]
        [Tooltip("Gerçek bir saniyede geçen oyun dakikası")] public float minutesPerSecond = 1.4f;

        [Header("Ekonomi")]
        public int startMoney = 45000;
        public int baseRent = 350;
        public int baseElectricity = 90;
        [Tooltip("Stokta olmayan parçayı kurye ile hemen getirme farkı")] public float expressMarkup = .12f;
        public int baseDepotCapacity = 70;
        [Tooltip("Kasa bu değerin altına düşerse esnaf desteği devreye girer")] public int supportThreshold = 1500;
        public int supportAmount = 6000;

        [Header("Müşteri")]
        public float baseSpawnInterval = 15;
        public int baseMaxCustomers = 4;

        [Header("Oyuncu")]
        public float walkSpeed = 3.6f;
        public float acceleration = 14;
    }
}
