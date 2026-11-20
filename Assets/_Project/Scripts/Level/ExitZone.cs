using MazeGame.Core;
using UnityEngine;

namespace MazeGame.Level
{
    /// <summary>
    /// Trigger area behind the exit door. Reaching it with all keys wins the level.
    /// Setup: an empty object with a Box Collider (Is Trigger) and this script.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ExitZone : MonoBehaviour
    {
        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            if (GameManager.Instance == null) return;

            if (GameManager.Instance.HasAllKeys)
                GameManager.Instance.WinLevel();
        }
    }
}
