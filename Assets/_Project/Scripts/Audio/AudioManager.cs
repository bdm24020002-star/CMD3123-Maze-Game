using MazeGame.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace MazeGame.Audio
{
    /// <summary>
    /// Plays global feedback sounds and music in response to GameEvents.
    /// 3D sounds that come from a place in the world (footsteps, enemy growl, door creak)
    /// belong on AudioSources attached to those objects instead, with Spatial Blend = 1.
    ///
    /// Setup: two AudioSources (Music: loop on; SFX: 2D), each routed to its AudioMixer
    /// group. Expose the mixer volumes as "MusicVolume" and "SFXVolume" for the settings menu.
    ///
    /// Owner: Shi Chee.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [Header("Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioMixer mixer;

        [Header("Clips")]
        [SerializeField] private AudioClip levelMusic;
        [SerializeField] private AudioClip keyPickup;
        [SerializeField] private AudioClip doorOpen;
        [SerializeField] private AudioClip levelWon;
        [SerializeField] private AudioClip levelLost;
        [SerializeField] private AudioClip lowResourceWarning;

        [Header("Low resource warning")]
        [Range(0f, 1f)] [SerializeField] private float lowResourceThreshold = 0.2f;

        private bool lowWarningPlayed;

        private void OnEnable()
        {
            GameEvents.OnKeyCollected += HandleKey;
            GameEvents.OnDoorOpened += HandleDoor;
            GameEvents.OnGameStateChanged += HandleState;
            GameEvents.OnResourceChanged += HandleResource;
        }

        private void OnDisable()
        {
            GameEvents.OnKeyCollected -= HandleKey;
            GameEvents.OnDoorOpened -= HandleDoor;
            GameEvents.OnGameStateChanged -= HandleState;
            GameEvents.OnResourceChanged -= HandleResource;
        }

        private void Start()
        {
            if (musicSource != null && levelMusic != null)
            {
                musicSource.clip = levelMusic;
                musicSource.loop = true;
                musicSource.Play();
            }
        }

        private void HandleKey(int collected, int required)
        {
            if (collected > 0) PlaySfx(keyPickup); // GameManager also announces 0/3 at level start
        }

        private void HandleDoor() => PlaySfx(doorOpen);

        private void HandleState(GameState state)
        {
            if (musicSource != null)
            {
                if (state == GameState.Paused) musicSource.Pause();
                else if (state == GameState.Playing) musicSource.UnPause();
                else musicSource.Stop();
            }

            if (state == GameState.Won) PlaySfx(levelWon);
            else if (state == GameState.Lost) PlaySfx(levelLost);
        }

        private void HandleResource(float normalized)
        {
            if (normalized <= lowResourceThreshold && normalized > 0f && !lowWarningPlayed)
            {
                lowWarningPlayed = true;
                PlaySfx(lowResourceWarning);
            }
            else if (normalized > lowResourceThreshold)
            {
                lowWarningPlayed = false; // re-arm after a refill
            }
        }

        public void PlaySfx(AudioClip clip)
        {
            if (clip != null && sfxSource != null) sfxSource.PlayOneShot(clip);
        }

        // ---- Settings menu (slider 0..1) ----
        public void SetMusicVolume(float linear) => SetMixerVolume("MusicVolume", linear);
        public void SetSfxVolume(float linear) => SetMixerVolume("SFXVolume", linear);

        private void SetMixerVolume(string exposedParameter, float linear)
        {
            if (mixer == null) return;
            // Mixer volume is in decibels; convert from a 0..1 slider.
            float db = Mathf.Log10(Mathf.Clamp(linear, 0.0001f, 1f)) * 20f;
            mixer.SetFloat(exposedParameter, db);
        }
    }
}
