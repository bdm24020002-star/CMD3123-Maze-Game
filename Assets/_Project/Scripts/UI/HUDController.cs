using System.Collections;
using MazeGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MazeGame.UI
{
    /// <summary>
    /// In-game HUD: key counter, timer, resource bar, and short on-screen messages.
    /// It only LISTENS to GameEvents, so it never needs references to gameplay objects.
    ///
    /// Setup: a Canvas (Scale With Screen Size, 1920x1080) with TextMeshPro texts and a Slider.
    /// Owner: Esther.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [SerializeField] private TMP_Text keysText;
        [SerializeField] private TMP_Text timerText;
        [Tooltip("Hidden automatically when the level does not use a resource.")]
        [SerializeField] private Slider resourceBar;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private float messageDuration = 2.5f;
        [SerializeField] private string allKeysMessage = "All keys found! The exit is open.";
        [Tooltip("Optional. The panel/background behind Message Text; shown and hidden together with it.")]
        [SerializeField] private GameObject messagePanel;
        [Tooltip("Show the Message Text that is already typed in the scene (e.g. the instructions) when the level starts.")]
        [SerializeField] private bool showStartMessage = true;

        private Coroutine messageRoutine;

        private void OnEnable()
        {
            GameEvents.OnKeyCollected += UpdateKeys;
            GameEvents.OnTimeChanged += UpdateTimer;
            GameEvents.OnResourceChanged += UpdateResource;
            GameEvents.OnAllKeysCollected += HandleAllKeys;
        }

        private void OnDisable()
        {
            GameEvents.OnKeyCollected -= UpdateKeys;
            GameEvents.OnTimeChanged -= UpdateTimer;
            GameEvents.OnResourceChanged -= UpdateResource;
            GameEvents.OnAllKeysCollected -= HandleAllKeys;
        }

        private void Start()
        {
            var gm = GameManager.Instance;
            if (gm != null)
            {
                UpdateKeys(gm.KeysCollected, gm.KeysRequired);
                if (resourceBar != null)
                    resourceBar.gameObject.SetActive(gm.Level != null && gm.Level.useResource);
            }

            if (messageText != null)
            {
                if (showStartMessage && !string.IsNullOrWhiteSpace(messageText.text)) ShowMessage(messageText.text);
                else SetMessageVisible(false);
            }
            UpdateTimer(0f);
        }

        private void UpdateKeys(int collected, int required)
        {
            if (keysText != null) keysText.text = $"Keys {collected}/{required}";
        }

        private void UpdateTimer(float elapsed)
        {
            if (timerText == null) return;

            // Count down when the level has a time limit, otherwise count up.
            float remaining = GameManager.Instance != null ? GameManager.Instance.TimeRemaining : -1f;
            float shown = remaining >= 0f ? remaining : elapsed;
            int minutes = Mathf.FloorToInt(shown / 60f);
            int seconds = Mathf.FloorToInt(shown % 60f);
            timerText.text = $"{minutes:00}:{seconds:00}";
        }

        private void UpdateResource(float normalized)
        {
            if (resourceBar != null) resourceBar.value = normalized;
        }

        private void HandleAllKeys()
        {
            // Skip the message in levels that need no keys.
            if (GameManager.Instance != null && GameManager.Instance.KeysRequired == 0) return;
            ShowMessage(allKeysMessage);
        }

        public void ShowMessage(string message)
        {
            if (messageText == null) return;
            if (messageRoutine != null) StopCoroutine(messageRoutine);
            messageRoutine = StartCoroutine(MessageRoutine(message));
        }

        private IEnumerator MessageRoutine(string message)
        {
            messageText.text = message;
            SetMessageVisible(true);
            yield return new WaitForSecondsRealtime(messageDuration);
            SetMessageVisible(false);
        }

        private void SetMessageVisible(bool visible)
        {
            if (messageText != null) messageText.gameObject.SetActive(visible);
            if (messagePanel != null) messagePanel.SetActive(visible);
        }
    }
}
