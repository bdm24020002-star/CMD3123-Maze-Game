using MazeGame.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MazeGame.Core
{
    /// <summary>
    /// Runs one level: tracks the game state, keys, timer, and win/lose.
    /// Put exactly ONE GameManager in each level scene and assign that level's LevelData.
    ///
    /// Owner: Esther (Kevin keeps the public API stable so others can rely on it).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private LevelData levelData;
        [SerializeField] private string mainMenuScene = "MainMenu";

        public LevelData Level => levelData;
        public GameState State { get; private set; } = GameState.Playing;
        public int KeysCollected { get; private set; }
        public int KeysRequired => levelData != null ? levelData.keysRequired : 0;
        public bool HasAllKeys => KeysCollected >= KeysRequired;
        public float ElapsedTime { get; private set; }

        /// <summary>Seconds left, or -1 when the level has no time limit.</summary>
        public float TimeRemaining =>
            levelData != null && levelData.timeLimitSeconds > 0f
                ? Mathf.Max(0f, levelData.timeLimitSeconds - ElapsedTime)
                : -1f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("Two GameManagers in the scene. Removing the extra one.", this);
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (levelData == null)
                Debug.LogError("GameManager has no LevelData assigned.", this);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            GameEvents.OnPlayerCaught += LoseLevel;
            GameEvents.OnResourceDepleted += LoseLevel;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerCaught -= LoseLevel;
            GameEvents.OnResourceDepleted -= LoseLevel;
        }

        private void Start()
        {
            SetState(GameState.Playing);
            GameEvents.KeyCollected(KeysCollected, KeysRequired);
            if (KeysRequired == 0) GameEvents.AllKeysCollected();
        }

        private void Update()
        {
            if (State != GameState.Playing) return;

            ElapsedTime += Time.deltaTime;
            GameEvents.TimeChanged(ElapsedTime);

            if (levelData != null && levelData.timeLimitSeconds > 0f && ElapsedTime >= levelData.timeLimitSeconds)
                LoseLevel();
        }

        // ------------------------------------------------------------------
        // Called by gameplay scripts
        // ------------------------------------------------------------------

        public void CollectKey()
        {
            if (State != GameState.Playing) return;

            KeysCollected++;
            GameEvents.KeyCollected(KeysCollected, KeysRequired);

            if (KeysCollected == KeysRequired)
                GameEvents.AllKeysCollected();
        }

        public void WinLevel()
        {
            if (State != GameState.Playing) return;

            SaveProgress();
            SetState(GameState.Won);
            GameEvents.LevelWon();
        }

        public void LoseLevel()
        {
            if (State != GameState.Playing) return;
            SetState(GameState.Lost);
        }

        /// <summary>1 to 3 stars based on completion time (see LevelData).</summary>
        public int GetStars()
        {
            if (levelData == null) return 1;
            if (ElapsedTime <= levelData.threeStarTime) return 3;
            if (ElapsedTime <= levelData.twoStarTime) return 2;
            return 1;
        }

        // ------------------------------------------------------------------
        // Called by UI buttons (ScreenController)
        // ------------------------------------------------------------------

        public void TogglePause()
        {
            if (State == GameState.Playing) SetState(GameState.Paused);
            else if (State == GameState.Paused) SetState(GameState.Playing);
        }

        public void RestartLevel()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void LoadNextLevel()
        {
            Time.timeScale = 1f;
            bool hasNext = levelData != null && !string.IsNullOrEmpty(levelData.nextSceneName);
            SceneManager.LoadScene(hasNext ? levelData.nextSceneName : mainMenuScene);
        }

        public void QuitToMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(mainMenuScene);
        }

        // ------------------------------------------------------------------

        private void SetState(GameState newState)
        {
            State = newState;
            // Freeze gameplay when not playing. UI that animates while paused
            // should use unscaled time.
            Time.timeScale = newState == GameState.Playing ? 1f : 0f;
            GameEvents.GameStateChanged(newState);
        }

        private void SaveProgress()
        {
            if (levelData == null) return;

            string key = "BestTime_" + levelData.levelName;
            float best = PlayerPrefs.GetFloat(key, float.MaxValue);
            if (ElapsedTime < best) PlayerPrefs.SetFloat(key, ElapsedTime);

            if (!string.IsNullOrEmpty(levelData.nextSceneName))
                PlayerPrefs.SetInt("Unlocked_" + levelData.nextSceneName, 1);

            PlayerPrefs.Save();
        }
    }
}
