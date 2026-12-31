using System;
using UnityEngine;

namespace RigRepair
{
    [Serializable] public class CategoryWeight { public Category category; public float weight = 1; }

    [CreateAssetMenu(menuName = "RigRepair/Müşteri Tipi")]
    public class CustomerTypeDef : ScriptableObject
    {
        public string id;
        public string displayName;
        public string Title => Loc.T(displayName);
        public int minBudget, maxBudget;
        [Tooltip("1 = normal. Yüksekse fiyata daha duyarlı.")] public float priceSensitivity = 1;
        [Tooltip("Kaliteye verdiği önem 0-1")] public float qualityFocus = 0.4f;
        public float patienceSeconds = 90;
        public float spawnWeight = 1;
        public int unlockLevel = 1;
        [Range(0, 1)] public float repairChance = .2f, buildChance = .1f, setupChance = .05f;
        public CategoryWeight[] interests = new CategoryWeight[0];
        public Purpose[] buildPurposes = new Purpose[0];
        [TextArea] public string[] greetings = new string[0];
        [TextArea] public string[] shelfQuestions = new string[0];
        public Color[] outfitColors = new Color[0];
    }
}
