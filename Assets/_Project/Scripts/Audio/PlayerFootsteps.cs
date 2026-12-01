using MazeGame.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace MazeGame.Audio
{
    /// <summary>
    /// Footstep sounds for the player. Plays only while the player is moving,
    /// faster while sprinting, and stops when the player stops or the game is paused/won/lost.
    ///
    /// Two ways to use it (pick one):
    ///   A) Step Clips: 2-4 short single-step sounds. One plays every "Step Interval" seconds,
    ///      picked at random with a slight pitch change so it never sounds repetitive.
    ///   B) Loop Clip: one looping walking sound. It plays while moving and stops when still.
    /// If both are filled in, Step Clips are used.
    ///
    /// Put this on the Player (next to PlayerController). Owner: Shi Chee.
    /// </summary>
    [RequireComponent(typeof(MazeGame.Player.PlayerController))]
    public class PlayerFootsteps : MonoBehaviour
    {
        [Header("Option A: single steps")]
        [SerializeField] private AudioClip[] stepClips;
        [Tooltip("Seconds between steps while walking.")]
        [SerializeField] private float stepInterval = 0.4f;
        [Tooltip("Seconds between steps while sprinting.")]
        [SerializeField] private float sprintStepInterval = 0.25f;

        [Header("Option B: looping walk sound")]
        [SerializeField] private AudioClip loopClip;
        [Tooltip("Pitch of the loop while sprinting (1 = normal).")]
        [SerializeField] private float sprintPitch = 1.3f;

        [Header("General")]
        [Range(0f, 1f)][SerializeField] private float volume = 0.6f;
        [Tooltip("Minimum speed (m/s) that counts as moving.")]
        [SerializeField] private float moveThreshold = 0.2f;
        [Tooltip("Optional: the SFX group of the AudioMixer.")]
        [SerializeField] private AudioMixerGroup output;

        private MazeGame.Player.PlayerController player;
        private AudioSource source;
        private float stepTimer;

        private void Awake()
        {
            player = GetComponent<MazeGame.Player.PlayerController>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;          // 2D: the camera follows the player anyway
            source.volume = volume;
            if (output != null) source.outputAudioMixerGroup = output;
        }

        private void Update()
        {
            bool playing = GameManager.Instance == null || GameManager.Instance.State == GameState.Playing;
            bool moving = playing && player.CurrentSpeed > moveThreshold;

            if (stepClips != null && stepClips.Length > 0) UpdateSteps(moving);
            else if (loopClip != null) UpdateLoop(moving);
        }

        private void UpdateSteps(bool moving)
        {
            if (!moving) { stepTimer = 0f; return; }   // next step plays as soon as you start moving

            stepTimer -= Time.deltaTime;
            if (stepTimer > 0f) return;

            var clip = stepClips[Random.Range(0, stepClips.Length)];
            if (clip != null)
            {
                source.pitch = Random.Range(0.92f, 1.08f);
                source.PlayOneShot(clip, volume);
            }
            stepTimer = player.IsSprinting ? sprintStepInterval : stepInterval;
        }

        private void UpdateLoop(bool moving)
        {
            if (moving)
            {
                if (source.clip != loopClip) { source.clip = loopClip; source.loop = true; }
                source.volume = volume;
                source.pitch = player.IsSprinting ? sprintPitch : 1f;
                if (!source.isPlaying) source.Play();
            }
            else if (source.isPlaying)
            {
                source.Stop();
            }
        }

        private void OnDisable()
        {
            if (source != null) source.Stop();
        }
    }
}