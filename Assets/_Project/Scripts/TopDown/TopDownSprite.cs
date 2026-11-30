using System.Collections.Generic;
using UnityEngine;

namespace MazeGame.TopDown
{
    /// <summary>
    /// Shows a flat 2D sprite for a 3D gameplay object, so the game looks 2D from the
    /// top-down orthographic camera while physics, triggers and NavMesh stay 3D.
    ///
    /// Two modes:
    ///   - Animated: frames in a Resources folder named Idle_Down_00, Walk_Side_03, ...
    ///     (Down = facing the viewer, Up = back view, Side = facing right; left is flipped).
    ///     Direction and idle/walk are picked from how the object actually moves, so it works
    ///     for the CharacterController player and the NavMeshAgent enemy alike.
    ///   - Static: one sprite (keys, enemy placeholder art).
    ///
    /// The sprite lies flat, always faces the camera (ignores the object's rotation) and is
    /// drawn above the maze walls. The object's own mesh is hidden while playing.
    /// Owner: Kevin (2D look). Puddle frames come from Puddle/render_sprites.py in Blender.
    /// </summary>
    public class TopDownSprite : MonoBehaviour
    {
        [Header("Frames")]
        [Tooltip("Folder under a Resources folder holding Idle_*/Walk_* frames. Empty = use Static Sprite.")]
        [SerializeField] private string resourcesFolder = "Sprites/Puddle";
        [SerializeField] private Sprite staticSprite;
        [SerializeField] private float walkFps = 12f;
        [SerializeField] private float idleFps = 5f;
        [Tooltip("Horizontal speed (m/s) above which the walk animation plays.")]
        [SerializeField] private float moveThreshold = 0.3f;

        [Header("Display")]
        [Tooltip("Height of the sprite in world units.")]
        [SerializeField] private float worldSize = 1.9f;
        [Tooltip("World Y of the sprite. Keep it above the wall height so walls never cover it.")]
        [SerializeField] private float drawHeight = 2.6f;
        [SerializeField] private int sortingOrder = 10;
        [SerializeField] private bool hideMeshRenderers = true;

        private enum Facing { Down, Up, Side }

        private SpriteRenderer spriteRenderer;
        private Transform visual;
        private readonly Dictionary<string, Sprite[]> clips = new Dictionary<string, Sprite[]>();
        private Vector3 lastPosition;
        private Facing facing = Facing.Down;
        private bool faceLeft;
        private bool moving;
        private float animTime;

        /// <summary>The SpriteRenderer created at runtime (e.g. to tint it when caught).</summary>
        public SpriteRenderer Renderer => spriteRenderer;

        private void Awake()
        {
            visual = new GameObject("SpriteVisual").transform;
            visual.SetParent(transform, false);
            spriteRenderer = visual.gameObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sortingOrder = sortingOrder;

            if (!string.IsNullOrEmpty(resourcesFolder)) LoadFrames();
            if (clips.Count == 0 && staticSprite == null)
                Debug.LogWarning($"TopDownSprite on {name}: no frames in Resources/{resourcesFolder} and no static sprite.", this);

            if (hideMeshRenderers)
                foreach (var r in GetComponentsInChildren<MeshRenderer>()) r.enabled = false;

            lastPosition = transform.position;
            ShowFrame();
        }

        private void LoadFrames()
        {
            var all = Resources.LoadAll<Sprite>(resourcesFolder);
            var groups = new Dictionary<string, List<Sprite>>();
            foreach (var s in all)
            {
                int cut = s.name.LastIndexOf('_');           // "Walk_Side_03" -> "Walk_Side"
                if (cut <= 0) continue;
                string key = s.name.Substring(0, cut);
                if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<Sprite>();
                list.Add(s);
            }
            foreach (var g in groups)
            {
                g.Value.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                clips[g.Key] = g.Value.ToArray();
            }
        }

        private void LateUpdate()
        {
            float dt = Mathf.Max(Time.deltaTime, 1e-5f);
            Vector3 velocity = (transform.position - lastPosition) / dt;
            velocity.y = 0f;
            lastPosition = transform.position;

            bool nowMoving = velocity.magnitude > moveThreshold;
            if (nowMoving)
            {
                if (Mathf.Abs(velocity.x) > Mathf.Abs(velocity.z) * 1.1f)
                {
                    facing = Facing.Side;
                    faceLeft = velocity.x < 0f;
                }
                else
                {
                    facing = velocity.z > 0f ? Facing.Up : Facing.Down;
                }
            }
            if (nowMoving != moving) animTime = 0f;
            moving = nowMoving;
            animTime += dt;

            ShowFrame();
        }

        private void ShowFrame()
        {
            Sprite sprite = staticSprite;
            string clip = (moving ? "Walk_" : "Idle_") + facing;
            if (clips.TryGetValue(clip, out var frames) && frames.Length > 0)
            {
                float fps = moving ? walkFps : idleFps;
                sprite = frames[(int)(animTime * fps) % frames.Length];
            }
            else if (clips.TryGetValue("Idle_Down", out var fallback) && fallback.Length > 0)
            {
                sprite = fallback[0];
            }

            spriteRenderer.sprite = sprite;
            spriteRenderer.flipX = facing == Facing.Side && faceLeft;

            // Lie flat facing the top-down camera, above the walls, independent of the object's rotation.
            Vector3 p = transform.position;
            visual.position = new Vector3(p.x, drawHeight, p.z);
            visual.rotation = Quaternion.Euler(90f, 0f, 0f);

            if (sprite != null)
            {
                float s = worldSize / Mathf.Max(sprite.bounds.size.y, 0.001f);
                Vector3 parentScale = transform.lossyScale;
                visual.localScale = new Vector3(
                    s / Mathf.Max(Mathf.Abs(parentScale.x), 1e-4f),
                    s / Mathf.Max(Mathf.Abs(parentScale.y), 1e-4f),
                    s / Mathf.Max(Mathf.Abs(parentScale.z), 1e-4f));
            }
        }
    }
}
