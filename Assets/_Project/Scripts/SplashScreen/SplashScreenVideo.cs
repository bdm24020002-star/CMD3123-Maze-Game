using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Plays the Five Keys Studio splash video (with its dolly push-in and sound),
/// preloads the next scene meanwhile, then fades smoothly into it - like Unity's own splash.
/// Put this on the Main Camera of your splash scene, together with a VideoPlayer.
/// </summary>
[RequireComponent(typeof(VideoPlayer))]
[RequireComponent(typeof(AudioSource))]
public class SplashScreenVideo : MonoBehaviour
{
    [Tooltip("Volume of the splash sound effects (embedded in the video).")]
    [Range(0f, 1f)] public float volume = 0.8f;

    [Tooltip("Name of the scene to load after the splash (must be in Build Profiles > Scene List).")]
    public string nextScene = "MainMenu";

    [Header("Skipping")]
    [Tooltip("Let the player skip with any key, click, tap or gamepad A.")]
    public bool allowSkip = true;

    [Tooltip("Seconds before skipping is allowed, so the logo is always seen briefly.")]
    public float minSecondsBeforeSkip = 1.0f;

    [Header("Transition into the next scene")]
    [Tooltip("When skipped: how long the splash takes to fade out to the paper colour.")]
    public float skipFadeOutSeconds = 0.35f;

    [Tooltip("How long the next scene (e.g. main menu) takes to fade in from the paper colour.")]
    public float fadeInSeconds = 0.9f;

    [Tooltip("Safety net: move on after this many seconds even if the video fails.")]
    public float maxSeconds = 8f;

    // Matches the video's paper colour (#F6EFE1): letterboxing, the video's last frame and the fade all blend.
    static readonly Color Paper = new Color32(0xF6, 0xEF, 0xE1, 0xFF);

    VideoPlayer _video;
    AudioSource _audio;
    AsyncOperation _load;
    bool _leaving, _endedNaturally;
    float _startTime;
    float _overlayAlpha;          // paper-coloured cover drawn on top of everything (see OnGUI)

    void Awake()
    {
        _video = GetComponent<VideoPlayer>();
        _video.playOnAwake = false;
        _video.isLooping = false;
        _video.renderMode = VideoRenderMode.CameraFarPlane;
        var ownCam = GetComponent<Camera>();
        _video.targetCamera = ownCam != null ? ownCam : Camera.main;   // Unity objects: don't use ??
        _video.aspectRatio = VideoAspectRatio.FitInside;

        // Route the video's embedded sound effects through an AudioSource
        // (works on every platform, respects your Audio Mixer).
        _audio = GetComponent<AudioSource>();
        _audio.playOnAwake = false;
        _audio.volume = volume;
        _video.audioOutputMode = VideoAudioOutputMode.AudioSource;
        _video.controlledAudioTrackCount = 1;
        _video.EnableAudioTrack(0, true);
        _video.SetTargetAudioSource(0, _audio);

        var cam = _video.targetCamera;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Paper;
        }
    }

    IEnumerator Start()
    {
        _startTime = Time.unscaledTime;

        // Start loading the next scene in the background but don't show it yet.
        if (!string.IsNullOrEmpty(nextScene))
        {
            _load = SceneManager.LoadSceneAsync(nextScene);
            if (_load != null) _load.allowSceneActivation = false;
        }

        _video.loopPointReached += _ => { _endedNaturally = true; Leave(); };
        _video.errorReceived += (_, msg) => { Debug.LogWarning("Splash video error: " + msg); Leave(); };

        _video.Prepare();
        while (!_video.isPrepared && Time.unscaledTime - _startTime < 3f) yield return null;
        _video.Play();
    }

    void Update()
    {
        if (_leaving) return;
        float elapsed = Time.unscaledTime - _startTime;
        if (elapsed > maxSeconds) { Leave(); return; }
        if (allowSkip && elapsed > minSecondsBeforeSkip && SkipPressed()) Leave();
    }

    static bool SkipPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) return true;
        if (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame) return true;
        return false;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.anyKeyDown || Input.touchCount > 0;
#else
        return false;
#endif
    }

    void Leave()
    {
        if (_leaving) return;
        _leaving = true;
        StartCoroutine(TransitionToNextScene());
    }

    IEnumerator TransitionToNextScene()
    {
        // 1. Cover the screen with paper. If the video played to the end it already faded to paper,
        //    so the cover starts fully opaque; if skipped, fade the logo and sound out quickly.
        if (_endedNaturally)
        {
            _overlayAlpha = 1f;
        }
        else
        {
            float startVol = _audio.volume;
            for (float t = 0; t < skipFadeOutSeconds; t += Time.unscaledDeltaTime)
            {
                float p = t / skipFadeOutSeconds;
                _overlayAlpha = p;
                _audio.volume = startVol * (1f - p);
                yield return null;
            }
            _overlayAlpha = 1f;
        }
        _video.Stop();

        // 2. Survive the scene change so the fade can continue over the new scene.
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        if (_load != null)
        {
            _load.allowSceneActivation = true;                 // show the preloaded scene
            while (!_load.isDone) yield return null;
        }
        else if (!string.IsNullOrEmpty(nextScene))
        {
            yield return SceneManager.LoadSceneAsync(nextScene);
        }

        // 3. Hand rendering and audio over to the new scene's camera.
        var cam = GetComponent<Camera>();
        if (cam != null) cam.enabled = false;
        var listener = GetComponent<AudioListener>();
        if (listener != null) listener.enabled = false;

        // 4. Fade the paper away to reveal the main menu.
        yield return null;                                     // let the new scene render one frame
        for (float t = 0; t < fadeInSeconds; t += Time.unscaledDeltaTime)
        {
            float p = t / fadeInSeconds;
            _overlayAlpha = 1f - p * p * (3f - 2f * p);        // smoothstep
            yield return null;
        }
        Destroy(gameObject);
    }

    // Immediate-mode GUI draws after all cameras and UI canvases, so this cover sits on top of
    // everything without needing a Canvas or the UI package.
    void OnGUI()
    {
        if (_overlayAlpha <= 0f || Event.current.type != EventType.Repaint) return;
        GUI.depth = -1000;
        var c = Paper; c.a = _overlayAlpha;
        GUI.color = c;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
