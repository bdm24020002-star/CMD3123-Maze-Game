using UnityEngine;
using UnityEngine.SceneManagement;

namespace MazeGame.UI
{
    /// <summary>
    /// Buttons for the MainMenu scene. Remember to add every scene to
    /// File > Build Profiles (or Build Settings) so they can be loaded by name.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private string firstLevelScene = "Level1";

        private void Start()
        {
            Time.timeScale = 1f;
        }

        public void OnPlayButton()
        {
            SceneManager.LoadScene(firstLevelScene);
        }

        public void OnLoadLevelButton(string sceneName)
        {
            SceneManager.LoadScene(sceneName);
        }

        public void OnQuitButton()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
