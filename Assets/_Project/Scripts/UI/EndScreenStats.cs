using MazeGame.Core;
using TMPro;
using UnityEngine;

namespace MazeGame.UI
{
    /// <summary>
    /// Fills the Win / Lose screen with real results when the screen appears:
    /// level name, time taken, keys collected, and best time for this level.
    ///
    /// Put it on WinPanel (and on LosePanel for the level name). Empty fields are found
    /// automatically by Esther's object names:
    ///   "level 1", "left/Time record", "middle/Keys record", "right/Time record".
    /// Any field left empty (and not found) is simply skipped.
    /// Owner: Esther (UI).
    /// </summary>
    public class EndScreenStats : MonoBehaviour
    {
        [SerializeField] private TMP_Text levelTitleText;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private TMP_Text keysText;
        [SerializeField] private TMP_Text bestTimeText;

        private void OnEnable()
        {
            AutoFind();

            var gm = GameManager.Instance;
            if (gm == null) return;

            if (levelTitleText != null && gm.Level != null) levelTitleText.text = gm.Level.levelName;
            if (timeText != null) timeText.text = Format(gm.ElapsedTime);
            if (keysText != null) keysText.text = $"{gm.KeysCollected}/{gm.KeysRequired}";

            if (bestTimeText != null && gm.Level != null)
            {
                // GameManager saves the best time before the Win screen opens.
                string key = "BestTime_" + gm.Level.levelName;
                bestTimeText.text = PlayerPrefs.HasKey(key) ? Format(PlayerPrefs.GetFloat(key)) : "--:--";
            }
        }

        private void AutoFind()
        {
            if (levelTitleText == null) levelTitleText = Find("level 1");
            if (timeText == null) timeText = Find("left/Time record");
            if (keysText == null) keysText = Find("middle/Keys record");
            if (bestTimeText == null) bestTimeText = Find("right/Time record");
        }

        private TMP_Text Find(string path)
        {
            var t = transform.Find(path);
            return t != null ? t.GetComponent<TMP_Text>() : null;
        }

        private static string Format(float seconds)
        {
            int m = Mathf.FloorToInt(seconds / 60f);
            int s = Mathf.FloorToInt(seconds % 60f);
            return $"{m:00}:{s:00}";
        }
    }
}
