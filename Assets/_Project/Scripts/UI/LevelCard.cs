using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MazeGame.UI
{
    /// <summary>
    /// One level card on the Level Select panel.
    ///  - Locked until the previous level is won. GameManager saves "Unlocked_&lt;scene&gt;"
    ///    when a level whose LevelData has "Next Scene Name" set is won.
    ///  - Shows the real keys and best time for this level, read from saved progress
    ///    ("BestTime_&lt;Level Name&gt;", saved by GameManager on a win).
    /// Refreshes every time the panel is opened.
    ///
    /// Built automatically by MazeGame > Menu > Build Level Select Panel.
    /// Owner: Esther (UI) / Kevin (integration).
    /// </summary>
    public class LevelCard : MonoBehaviour
    {
        [Header("Level")]
        [Tooltip("Scene to load, exactly as in the build list (e.g. Level2).")]
        [SerializeField] private string sceneName = "Level1";
        [Tooltip("Must match the Level Name in this level's LevelData (e.g. \"Level 2\"). Used for the best time.")]
        [SerializeField] private string levelName = "Level 1";
        [SerializeField] private int keysRequired = 3;
        [Tooltip("Tick for Level 1.")]
        [SerializeField] private bool alwaysUnlocked;

        [Header("UI")]
        [SerializeField] private Button playButton;
        [Tooltip("Shown while the level is locked.")]
        [SerializeField] private GameObject lockedOverlay;
        [Tooltip("Optional: shown only while the level is unlocked (used when the art is painted locked).")]
        [SerializeField] private GameObject unlockedOverlay;
        [SerializeField] private TMP_Text keysText;
        [SerializeField] private TMP_Text bestTimeText;

        private string UnlockKey => "Unlocked_" + sceneName;
        private string BestTimeKey => "BestTime_" + levelName;

        public bool IsUnlocked => alwaysUnlocked || PlayerPrefs.GetInt(UnlockKey, 0) == 1;
        public bool IsCompleted => PlayerPrefs.HasKey(BestTimeKey);

        private void OnEnable() => Refresh();

        public void Refresh()
        {
            bool open = IsUnlocked;
            if (playButton != null) playButton.interactable = open;
            if (lockedOverlay != null) lockedOverlay.SetActive(!open);
            if (unlockedOverlay != null) unlockedOverlay.SetActive(open);

            bool done = IsCompleted;
            if (keysText != null) keysText.text = $"{(done ? keysRequired : 0)}/{keysRequired}";
            if (bestTimeText != null)
            {
                if (done)
                {
                    float t = PlayerPrefs.GetFloat(BestTimeKey);
                    bestTimeText.text = $"{Mathf.FloorToInt(t / 60f)}:{Mathf.FloorToInt(t % 60f):00}";
                }
                else
                {
                    bestTimeText.text = "--:--";
                }
            }
        }

        // ---- Testing: right-click the component title in the Inspector ----

        [ContextMenu("Unlock this level (testing)")]
        private void UnlockForTesting()
        {
            PlayerPrefs.SetInt(UnlockKey, 1);
            PlayerPrefs.Save();
            Refresh();
        }

        [ContextMenu("Reset ALL saved progress (testing)")]
        private void ResetAllProgress()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            Refresh();
        }
    }
}
