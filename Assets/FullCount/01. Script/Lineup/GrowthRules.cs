using UnityEngine;

namespace FullCount
{
    [CreateAssetMenu(menuName = "FullCount/Growth rules")]
    public sealed class GrowthRules : ScriptableObject
    {
        [Min(1)] public int xpPerLevel = 50;
        [Min(1)] public int pointsPerLevel = 3;
        [Range(1, 159)] public int maxPoints = 60;
        [Min(0)] public int appearanceXp = 5, hitXp = 10, homerXp = 10, walkXp = 5;
        [Min(0)] public int pitchingOutXp = 2, strikeoutXp = 3;
        public static GrowthRules Current => Resources.Load<GrowthRules>("FullCountGrowth");
    }
}
