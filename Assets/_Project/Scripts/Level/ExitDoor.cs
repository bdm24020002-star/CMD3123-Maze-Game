using System.Collections;
using MazeGame.Core;
using UnityEngine;

namespace MazeGame.Level
{
    /// <summary>
    /// The locked exit door. Opens by itself once all keys are collected.
    /// If an Animator is assigned it fires the "Open" trigger; otherwise the door slides
    /// by Open Offset (e.g. down into the floor), which is enough for the greybox.
    ///
    /// Owner: Esther.
    /// </summary>
    public class ExitDoor : MonoBehaviour
    {
        [SerializeField] private Vector3 openOffset = new Vector3(0f, -3f, 0f);
        [SerializeField] private float openDuration = 1.5f;
        [Tooltip("Optional. If set, the door uses this Animator instead of sliding.")]
        [SerializeField] private Animator animator;
        [SerializeField] private string openTrigger = "Open";

        public bool IsOpen { get; private set; }

        private void OnEnable()
        {
            GameEvents.OnAllKeysCollected += Open;
        }

        private void OnDisable()
        {
            GameEvents.OnAllKeysCollected -= Open;
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            GameEvents.DoorOpened();

            if (animator != null) animator.SetTrigger(openTrigger);
            else StartCoroutine(Slide());
        }

        private IEnumerator Slide()
        {
            Vector3 start = transform.position;
            Vector3 end = start + openOffset;
            float t = 0f;

            while (t < 1f)
            {
                t += Time.deltaTime / Mathf.Max(0.01f, openDuration);
                transform.position = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
        }
    }
}
