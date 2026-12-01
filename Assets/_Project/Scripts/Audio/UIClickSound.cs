using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace MazeGame.Audio
{
    /// <summary>
    /// Plays a click sound whenever any Button in the scene is pressed.
    /// Put ONE of these in each scene that has buttons (MainMenu, Level1).
    ///
    /// The sound plays from a small object that survives scene changes,
    /// so the click is not cut off when the Play button loads the next level.
    /// Owner: Shi Chee.
    /// </summary>
    public class UIClickSound : MonoBehaviour
    {
        [SerializeField] private AudioClip clickClip;
        [Range(0f, 1f)][SerializeField] private float volume = 0.8f;
        [Tooltip("Optional: the SFX group of the AudioMixer.")]
        [SerializeField] private AudioMixerGroup output;

        private static AudioSource sharedSource;

        private void Awake()
        {
            if (sharedSource == null)
            {
                var go = new GameObject("UIClickAudio");
                DontDestroyOnLoad(go);
                sharedSource = go.AddComponent<AudioSource>();
                sharedSource.playOnAwake = false;
                sharedSource.spatialBlend = 0f;   // 2D sound
            }
            if (output != null) sharedSource.outputAudioMixerGroup = output;
        }

        private void Start()
        {
            // Includes buttons on hidden panels (Pause, Win, Lose).
            var buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var button in buttons)
                button.onClick.AddListener(Play);
        }

        public void Play()
        {
            if (clickClip != null && sharedSource != null)
                sharedSource.PlayOneShot(clickClip, volume);
        }
    }
}