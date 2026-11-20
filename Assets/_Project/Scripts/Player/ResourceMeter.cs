using MazeGame.Core;
using UnityEngine;

namespace MazeGame.Player
{
    /// <summary>
    /// A resource that drains over time: the flashlight battery, oxygen, or sanity,
    /// depending on the twist we choose. When it reaches zero the level is lost.
    ///
    /// Settings come from LevelData (useResource, resourceMax, resourceDrainPerSecond)
    /// unless "Override Level Data" is ticked. Put this on the Player.
    ///
    /// Owner: Nicole (the twist). Ideas: drain faster while sprinting, dim a flashlight
    /// Light component using Normalized, flicker below 20%.
    /// </summary>
    public class ResourceMeter : MonoBehaviour
    {
        [SerializeField] private bool overrideLevelData = false;
        [SerializeField] private float max = 100f;
        [SerializeField] private float drainPerSecond = 1f;

        public float Current { get; private set; }
        public float Max => max;
        public float Normalized => max > 0f ? Current / max : 0f;
        public bool IsActive { get; private set; } = true;

        private bool depleted;

        private void Start()
        {
            var level = GameManager.Instance != null ? GameManager.Instance.Level : null;
            if (!overrideLevelData && level != null)
            {
                IsActive = level.useResource;
                max = level.resourceMax;
                drainPerSecond = level.resourceDrainPerSecond;
            }

            Current = max;
            GameEvents.ResourceChanged(Normalized);
        }

        private void Update()
        {
            if (!IsActive || depleted) return;
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing) return;

            Current = Mathf.Max(0f, Current - drainPerSecond * Time.deltaTime);
            GameEvents.ResourceChanged(Normalized);

            if (Current <= 0f)
            {
                depleted = true;
                GameEvents.ResourceDepleted();
            }
        }

        /// <summary>Adds resource, e.g. from a battery pickup.</summary>
        public void Refill(float amount)
        {
            Current = Mathf.Min(max, Current + amount);
            depleted = false;
            GameEvents.ResourceChanged(Normalized);
        }
    }
}
