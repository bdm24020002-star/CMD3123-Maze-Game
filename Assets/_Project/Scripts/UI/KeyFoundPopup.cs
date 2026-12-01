using System.Collections;
using MazeGame.Core;
using UnityEngine;

namespace MazeGame.UI
{
    /// <summary>
    /// Shows Esther's "You found a key!" panel for a moment each time a key is collected,
    /// and keeps it hidden the rest of the time.
    ///
    /// Put this on the Canvas (NOT on the panel itself: a disabled panel would stop listening),
    /// and drag the panel into "Panel". MazeGame > 2D Look > Build Maze sets this up automatically
    /// when the scene has an object named "KeyPanel".
    /// Owner: Esther (UI). Listens to GameEvents like the HUD does.
    /// </summary>
    public class KeyFoundPopup : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [Tooltip("Seconds the popup stays on screen (real time, works while paused).")]
        [SerializeField] private float showSeconds = 1.5f;

        private Coroutine routine;

        private void OnEnable()
        {
            GameEvents.OnKeyCollected += HandleKey;
        }

        private void OnDisable()
        {
            GameEvents.OnKeyCollected -= HandleKey;
        }

        private void Start()
        {
            if (panel != null) panel.SetActive(false);
        }

        private void HandleKey(int collected, int required)
        {
            if (panel == null) return;
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Show());
        }

        private IEnumerator Show()
        {
            panel.SetActive(true);
            yield return new WaitForSecondsRealtime(showSeconds);
            panel.SetActive(false);
            routine = null;
        }
    }
}
