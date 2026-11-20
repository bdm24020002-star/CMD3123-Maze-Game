using MazeGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MazeGame.UI
{
    /// <summary>
    /// Shows the Pause, Win and Lose panels and handles their buttons.
    /// Hook each UI Button's OnClick to the public methods below.
    /// Escape (PC) or Start (gamepad) toggles pause; on mobile, wire a pause button
    /// to OnPauseButton.
    ///
    /// Owner: Esther.
    /// </summary>
    public class ScreenController : MonoBehaviour
    {
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject winPanel;
        [SerializeField] private GameObject losePanel;
        [Tooltip("Optional text on the win panel, e.g. \"3 stars - 01:24\".")]
        [SerializeField] private TMP_Text winSummaryText;

        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += ShowPanelFor;
        }

        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= ShowPanelFor;
        }

        private void Start()
        {
            ShowPanelFor(GameManager.Instance != null ? GameManager.Instance.State : GameState.Playing);
        }

        private void Update()
        {
            bool pausePressed =
                (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
                (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);

            if (pausePressed) OnPauseButton();
        }

        private void ShowPanelFor(GameState state)
        {
            if (pausePanel != null) pausePanel.SetActive(state == GameState.Paused);
            if (winPanel != null) winPanel.SetActive(state == GameState.Won);
            if (losePanel != null) losePanel.SetActive(state == GameState.Lost);

            if (state == GameState.Won && winSummaryText != null && GameManager.Instance != null)
            {
                float t = GameManager.Instance.ElapsedTime;
                int stars = GameManager.Instance.GetStars();
                winSummaryText.text = $"{stars} star{(stars == 1 ? "" : "s")} - {Mathf.FloorToInt(t / 60f):00}:{Mathf.FloorToInt(t % 60f):00}";
            }
        }

        // ---- Button hooks ----
        public void OnPauseButton()   { if (GameManager.Instance != null) GameManager.Instance.TogglePause(); }
        public void OnResumeButton()  { OnPauseButton(); }
        public void OnRestartButton() { if (GameManager.Instance != null) GameManager.Instance.RestartLevel(); }
        public void OnNextButton()    { if (GameManager.Instance != null) GameManager.Instance.LoadNextLevel(); }
        public void OnMenuButton()    { if (GameManager.Instance != null) GameManager.Instance.QuitToMenu(); }
    }
}
