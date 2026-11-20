using UnityEngine;

namespace MazeGame.Platform
{
    /// <summary>
    /// Platform-specific setup, run once when a level loads:
    ///   - shows the on-screen joystick and buttons only on phones/tablets
    ///   - switches to a lighter quality level and caps the frame rate on mobile
    ///   - keeps the phone screen awake during play
    ///
    /// Put one in each level scene. Tick "Force Mobile In Editor" to test the mobile
    /// layout on PC.
    ///
    /// Owner: Esther. Report: this is our "platform-specific implementation".
    /// </summary>
    public class PlatformSettings : MonoBehaviour
    {
        [Tooltip("Parent object holding the On-Screen Stick and buttons.")]
        [SerializeField] private GameObject mobileControlsRoot;
        [Tooltip("Index in Project Settings > Quality. -1 = don't change.")]
        [SerializeField] private int mobileQualityLevel = 0;
        [SerializeField] private int mobileTargetFrameRate = 60;
        [SerializeField] private bool forceMobileInEditor = false;

        public static bool IsMobile { get; private set; }

        private void Awake()
        {
            IsMobile = Application.isMobilePlatform;
#if UNITY_EDITOR
            IsMobile |= forceMobileInEditor;
#endif

            if (mobileControlsRoot != null)
                mobileControlsRoot.SetActive(IsMobile);

            if (IsMobile)
            {
                if (mobileQualityLevel >= 0 && mobileQualityLevel < QualitySettings.names.Length)
                    QualitySettings.SetQualityLevel(mobileQualityLevel, true);

                Application.targetFrameRate = mobileTargetFrameRate;
            }

#if UNITY_ANDROID || UNITY_IOS
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
#endif
        }
    }
}
