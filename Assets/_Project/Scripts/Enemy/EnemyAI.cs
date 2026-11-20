using MazeGame.Core;
using UnityEngine;
using UnityEngine.AI;

namespace MazeGame.Enemy
{
    /// <summary>
    /// Enemy that patrols, chases the player on sight, and searches where it last saw them.
    /// Uses a NavMeshAgent for pathfinding (install the "AI Navigation" package and bake a
    /// NavMeshSurface on the level). Speeds and ranges come from LevelData.
    ///
    ///   Patrol --sees player--> Chase --loses sight--> Search --timeout--> Patrol
    ///                                 <--sees player--
    ///
    /// Owner: Nicole. This is a starting point. Ideas to build on:
    ///   - Hearing: if the player IsSprinting within a hearing range, go to Search at that spot.
    ///   - Animation, footstep audio, and a "spotted" sound/VFX when entering Chase.
    /// Report: compare NavMesh pathfinding with writing our own A*.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class EnemyAI : MonoBehaviour
    {
        public enum State { Patrol, Chase, Search }

        [Header("References")]
        [SerializeField] private Transform[] patrolPoints;
        [Tooltip("Leave empty to find the object tagged \"Player\".")]
        [SerializeField] private Transform player;
        [Tooltip("Optional. Needs a float parameter named \"Speed\".")]
        [SerializeField] private Animator animator;

        [Header("Senses")]
        [SerializeField] private float fieldOfView = 110f;
        [SerializeField] private float eyeHeight = 1.5f;
        [Tooltip("Layers that block sight (walls). Exclude the enemy's own layer.")]
        [SerializeField] private LayerMask sightBlockers = ~0;
        [SerializeField] private float catchDistance = 1.2f;

        [Header("Fallback values (used if no LevelData)")]
        [SerializeField] private float patrolSpeed = 2f;
        [SerializeField] private float chaseSpeed = 4.5f;
        [SerializeField] private float detectRange = 10f;
        [SerializeField] private float searchTime = 4f;

        public State Current { get; private set; }

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private NavMeshAgent agent;
        private int patrolIndex;
        private float lastSeenTime;
        private Vector3 lastKnownPosition;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
        }

        private void Start()
        {
            if (player == null)
            {
                var found = GameObject.FindGameObjectWithTag("Player");
                if (found != null) player = found.transform;
            }

            var level = GameManager.Instance != null ? GameManager.Instance.Level : null;
            if (level != null)
            {
                if (!level.enemyEnabled)
                {
                    gameObject.SetActive(false); // this level has no enemy
                    return;
                }
                patrolSpeed = level.enemyPatrolSpeed;
                chaseSpeed = level.enemyChaseSpeed;
                detectRange = level.enemyDetectRange;
                searchTime = level.enemySearchTime;
            }

            EnterState(State.Patrol);
        }

        private void Update()
        {
            if (!agent.isOnNavMesh) return; // NavMesh not baked yet, or enemy placed off the mesh

            bool playing = GameManager.Instance == null || GameManager.Instance.State == GameState.Playing;
            agent.isStopped = !playing;
            if (!playing || player == null) return;

            bool seesPlayer = CanSeePlayer();
            if (seesPlayer)
            {
                lastKnownPosition = player.position;
                lastSeenTime = Time.time;
            }

            switch (Current)
            {
                case State.Patrol:
                    if (seesPlayer) EnterState(State.Chase);
                    else if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.1f)
                        GoToNextPatrolPoint();
                    break;

                case State.Chase:
                    if (seesPlayer) agent.SetDestination(player.position);
                    else if (Time.time - lastSeenTime > 0.5f) EnterState(State.Search);
                    break;

                case State.Search:
                    if (seesPlayer) EnterState(State.Chase);
                    else if (Time.time - lastSeenTime > searchTime) EnterState(State.Patrol);
                    break;
            }

            if (Vector3.Distance(transform.position, player.position) <= catchDistance)
                GameEvents.PlayerCaught();

            if (animator != null) animator.SetFloat(SpeedHash, agent.velocity.magnitude);
        }

        private void EnterState(State next)
        {
            Current = next;
            if (!agent.isOnNavMesh)
            {
                Debug.LogWarning("EnemyAI is not on a NavMesh. Bake a NavMeshSurface first.", this);
                return;
            }

            switch (next)
            {
                case State.Patrol:
                    agent.speed = patrolSpeed;
                    GoToNextPatrolPoint();
                    break;
                case State.Chase:
                    agent.speed = chaseSpeed;
                    break;
                case State.Search:
                    agent.speed = patrolSpeed * 1.25f;
                    agent.SetDestination(lastKnownPosition);
                    break;
            }
        }

        private void GoToNextPatrolPoint()
        {
            if (patrolPoints == null || patrolPoints.Length == 0) return;

            Transform point = patrolPoints[patrolIndex];
            if (point != null) agent.SetDestination(point.position);
            patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
        }

        private bool CanSeePlayer()
        {
            Vector3 eye = transform.position + Vector3.up * eyeHeight;
            Vector3 target = player.position + Vector3.up * eyeHeight;
            Vector3 toPlayer = target - eye;
            float distance = toPlayer.magnitude;

            if (distance < 0.01f) return true;
            if (distance > detectRange) return false;
            if (Vector3.Angle(transform.forward, toPlayer) > fieldOfView * 0.5f) return false;

            if (Physics.Raycast(eye, toPlayer / distance, out RaycastHit hit, distance, sightBlockers, QueryTriggerInteraction.Ignore))
                return hit.transform == player || hit.transform.IsChildOf(player);

            return true;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, detectRange);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, catchDistance);
        }
    }
}
