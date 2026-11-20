using UnityEngine;

namespace MazeGame.Data
{
    /// <summary>
    /// All tunable settings for one level, stored as an asset (ScriptableObject).
    /// Create one per level: Project window > right-click > Create > MazeGame > Level Data.
    ///
    /// Why a ScriptableObject: Kevin can balance difficulty (keys, timer, enemy speed)
    /// in the Inspector without touching code or the scene, and each level gets its
    /// own asset. Compare with hard-coded values in the report.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelData", menuName = "MazeGame/Level Data")]
    public class LevelData : ScriptableObject
    {
        [Header("Level")]
        public string levelName = "Level 1";
        [Tooltip("Scene to load after winning. Leave empty to return to the main menu.")]
        public string nextSceneName = "";

        [Header("Goal")]
        [Min(0)] public int keysRequired = 3;
        [Tooltip("0 = no time limit.")]
        [Min(0)] public float timeLimitSeconds = 0f;

        [Header("Star rating (seconds)")]
        [Min(0)] public float threeStarTime = 90f;
        [Min(0)] public float twoStarTime = 150f;

        [Header("Resource (our twist: light / oxygen / time)")]
        public bool useResource = false;
        [Min(1)] public float resourceMax = 100f;
        [Min(0)] public float resourceDrainPerSecond = 1f;

        [Header("Enemy")]
        public bool enemyEnabled = false;
        [Min(0)] public float enemyPatrolSpeed = 2f;
        [Min(0)] public float enemyChaseSpeed = 4.5f;
        [Min(0)] public float enemyDetectRange = 10f;
        [Tooltip("Seconds the enemy keeps searching after losing sight of the player.")]
        [Min(0)] public float enemySearchTime = 4f;
    }
}
