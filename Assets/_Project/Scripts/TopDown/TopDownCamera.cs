using UnityEngine;

namespace MazeGame.TopDown
{
    /// <summary>
    /// Orthographic camera looking straight down that follows the player and stays inside
    /// the maze. This is what makes the 3D level read as a flat 2D game.
    ///
    /// Cinemachine would also work, but a Cinemachine Brain on the same camera overrides this
    /// script, so any Brain / Cinemachine Camera is switched off automatically while it runs.
    /// PlayerController already handles a straight-down camera (it uses camera.up as "forward"),
    /// so W / stick-up moves towards the top of the screen.
    /// Owner: Kevin (2D look).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class TopDownCamera : MonoBehaviour
    {
        [Tooltip("Leave empty to follow the object tagged \"Player\".")]
        [SerializeField] private Transform target;
        [Tooltip("Half the visible height in world units. Smaller = more zoomed in.")]
        [SerializeField] private float orthographicSize = 7f;
        [SerializeField] private float height = 30f;
        [SerializeField] private float smoothTime = 0.12f;

        [Header("Maze bounds (filled in by MazeGame > 2D Look > Build Maze)")]
        [SerializeField] private bool clampToBounds = true;
        [SerializeField] private Vector2 boundsMin = new Vector2(-17f, -13f);
        [SerializeField] private Vector2 boundsMax = new Vector2(17f, 13f);

        private Camera cam;
        private Vector3 velocity;

        public void SetBounds(Vector2 min, Vector2 max)
        {
            boundsMin = min;
            boundsMax = max;
        }

        public void SetTarget(Transform t) => target = t;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = orthographicSize;
            transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            DisableCinemachine();
        }

        private void Start()
        {
            if (target == null)
            {
                var player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) target = player.transform;
            }
            if (target != null) transform.position = Desired();
        }

        private void LateUpdate()
        {
            if (target == null) return;
            cam.orthographicSize = orthographicSize;
            transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            transform.position = Vector3.SmoothDamp(transform.position, Desired(), ref velocity, smoothTime);
        }

        private Vector3 Desired()
        {
            Vector3 p = target.position;
            float x = p.x, z = p.z;
            if (clampToBounds)
            {
                float halfH = orthographicSize;
                float halfW = orthographicSize * cam.aspect;
                x = ClampAxis(x, boundsMin.x, boundsMax.x, halfW);
                z = ClampAxis(z, boundsMin.y, boundsMax.y, halfH);
            }
            return new Vector3(x, height, z);
        }

        private static float ClampAxis(float v, float min, float max, float half)
        {
            if (max - min <= half * 2f) return (min + max) * 0.5f;   // maze smaller than the view: centre it
            return Mathf.Clamp(v, min + half, max - half);
        }

        /// <summary>Turns off a Cinemachine Brain here and any Cinemachine Camera, by type name
        /// (so this script has no hard dependency on the Cinemachine package).</summary>
        private void DisableCinemachine()
        {
            foreach (var b in GetComponents<Behaviour>())
                if (b != null && b.GetType().Name == "CinemachineBrain") b.enabled = false;

            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (mb != null && mb.GetType().Name == "CinemachineCamera") mb.gameObject.SetActive(false);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            var c = new Vector3((boundsMin.x + boundsMax.x) * 0.5f, 0f, (boundsMin.y + boundsMax.y) * 0.5f);
            Gizmos.DrawWireCube(c, new Vector3(boundsMax.x - boundsMin.x, 0.1f, boundsMax.y - boundsMin.y));
        }
    }
}
