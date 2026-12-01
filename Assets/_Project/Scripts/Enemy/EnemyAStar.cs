using System.Collections.Generic;
using MazeGame.Core;
using MazeGame.TopDown;
using UnityEngine;

namespace MazeGame.Enemy
{
    public class EnemyAStar : MonoBehaviour
    {
        [SerializeField] private MazeLayout maze;
        [SerializeField] private Transform player;
        [SerializeField] private Transform[] patrolPoints;
        [SerializeField] private LayerMask wallMask;
        [SerializeField] private float catchDistance = 1.2f;
        [SerializeField] private float eyeHeight = 1.5f;
        [SerializeField] private float repathInterval = 0.3f;
        [SerializeField] private bool showPathGizmos = true;
        [SerializeField] private bool logTrackingDiagnostics;
        [SerializeField] private bool wanderWhenPlayerLost = true;
        [SerializeField, Min(1f)] private float lastSeenSpeedMultiplier = 1.35f;

        private enum EnemyState { Patrol, Chase, Search }

        private static readonly Vector2Int[] Directions =
        {
            Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down
        };

        private readonly List<int> patrolCells = new List<int>();
        private List<int> path;
        private List<int> openSet;
        private bool[] walkable;
        private bool[] inOpenSet;
        private bool[] closedSet;
        private int[] gScore;
        private int[] fScore;
        private int[] cameFrom;

        private EnemyState state;
        private int width;
        private int height;
        private float startingY;
        private float patrolSpeed = 2f;
        private float chaseSpeed = 3.5f;
        private float detectRange = 8f;
        private float searchTime = 3f;
        private int patrolIndex;
        private int pathIndex;
        private int lastSeenCell;
        private int chaseGoal = -1;
        private float repathIn;
        private float searchWait;
        private bool caughtPlayer;
        private bool roundEnded;
        private string lastSightDiagnostic;
        private string lastPathDiagnostic;
        private string lastMovementPhase;
        private float lastMovementSpeed;
        private bool takingWanderStep;
        private bool reachedSearchArea;

        private void Start()
        {
            var manager = GameManager.Instance;
            var level = manager != null ? manager.Level : null;
            if (level != null)
            {
                if (!level.enemyEnabled)
                {
                    gameObject.SetActive(false);
                    return;
                }

                patrolSpeed = level.enemyPatrolSpeed;
                chaseSpeed = level.enemyChaseSpeed;
                detectRange = level.enemyDetectRange;
                searchTime = level.enemySearchTime;
            }

            string[] rows = maze != null ? maze.Rows() : null;
            width = maze != null ? maze.Width() : 0;
            height = rows != null ? rows.Length : 0;
            if (width <= 0 || height <= 0 || maze.cellSize <= 0f)
            {
                Debug.LogError("EnemyAStar requires a MazeLayout with a nonempty grid and positive cell size.", this);
                enabled = false;
                return;
            }

            startingY = transform.position.y;
            BuildGrid(rows);
            BuildPatrolRoute(rows);
            FindPlayerIfNeeded();
        }

        private void BuildGrid(string[] rows)
        {
            int cellCount = width * height;
            walkable = new bool[cellCount];
            inOpenSet = new bool[cellCount];
            closedSet = new bool[cellCount];
            gScore = new int[cellCount];
            fScore = new int[cellCount];
            cameFrom = new int[cellCount];
            openSet = new List<int>(cellCount);
            path = new List<int>(cellCount);

            Physics.SyncTransforms();
            float halfWidth = 0.4f * maze.cellSize;
            Vector3 halfExtents = new Vector3(halfWidth, 0.5f, halfWidth);
            for (int row = 0; row < height; row++)
            {
                string line = rows[row] ?? string.Empty;
                for (int column = 0; column < width && column < line.Length; column++)
                {
                    char tile = line[column];
                    if (tile == '#' || tile == ' ' || tile == 'E' || tile == 'X')
                        continue;

                    Vector3 center = maze.CellToWorld(column, row);
                    center.y = 1f;
                    walkable[row * width + column] = !Physics.CheckBox(
                        center, halfExtents, Quaternion.identity, wallMask, QueryTriggerInteraction.Ignore);
                }
            }
        }

        private void BuildPatrolRoute(string[] rows)
        {
            if (patrolPoints != null)
            {
                foreach (Transform point in patrolPoints)
                {
                    if (point != null)
                        patrolCells.Add(WorldToCell(point.position));
                }
            }

            if (patrolCells.Count > 0)
                return;

            // Use the maze's numbered markers when no patrol transforms were assigned.
            for (char marker = '1'; marker <= '9'; marker++)
            {
                for (int row = 0; row < height; row++)
                {
                    string line = rows[row] ?? string.Empty;
                    for (int column = 0; column < width && column < line.Length; column++)
                    {
                        if (line[column] == marker)
                            patrolCells.Add(row * width + column);
                    }
                }
            }
        }

        private int WorldToCell(Vector3 position)
        {
            Vector3 firstCenter = maze.CellToWorld(0, 0);
            int column = Mathf.Clamp(Mathf.RoundToInt((position.x - firstCenter.x) / maze.cellSize), 0, width - 1);
            int row = Mathf.Clamp(Mathf.RoundToInt((firstCenter.z - position.z) / maze.cellSize), 0, height - 1);
            return row * width + column;
        }

        private Vector3 CellCenter(int cell)
        {
            Vector3 center = maze.CellToWorld(cell % width, cell / width);
            center.y = startingY;
            return center;
        }

        private void Update()
        {
            var manager = GameManager.Instance;
            if (manager != null)
            {
                if (manager.State == GameState.Lost || manager.State == GameState.Won)
                    roundEnded = true;

                if (manager.State != GameState.Playing)
                {
                    if (logTrackingDiagnostics)
                        LogDiagnostic(ref lastSightDiagnostic, "Waiting for Playing. Current game state: " + manager.State);
                    return;
                }

                if (roundEnded)
                    ResetForRestart();
            }

            if (caughtPlayer)
                return;

            FindPlayerIfNeeded();

            if (TryCatchPlayer())
                return;

            float deltaTime = Time.deltaTime;
            if (CanSeePlayer())
            {
                lastSeenCell = WorldToCell(player.position);
                repathIn -= deltaTime;
                bool needsNextRoute = pathIndex >= path.Count && chaseGoal != lastSeenCell;
                if (state != EnemyState.Chase || repathIn <= 0f)
                    if (state != EnemyState.Chase || repathIn <= 0f || needsNextRoute)
                    {
                        state = EnemyState.Chase;
                        takingWanderStep = false;
                        chaseGoal = lastSeenCell;
                        PlanPath(lastSeenCell);
                        repathIn = Mathf.Max(0f, repathInterval);
                    }
            }
            else if (state == EnemyState.Chase)
            {
                state = EnemyState.Search;
                searchWait = 0f;
                reachedSearchArea = false;
                PlanPath(lastSeenCell);
            }

            switch (state)
            {
                case EnemyState.Patrol:
                    UpdatePatrol(deltaTime);
                    break;
                case EnemyState.Chase:
                    if (pathIndex < path.Count)
                        LogMovement("Chase", chaseSpeed);
                    else
                        LogMovement("Chase waiting for route", 0f);
                    FollowPath(chaseSpeed, deltaTime);
                    break;
                case EnemyState.Search:
                    if (FollowPath(patrolSpeed, deltaTime))
                    {
                        searchWait += deltaTime;
                        if (searchWait >= searchTime)
                        {
                            state = EnemyState.Patrol;
                            path.Clear();
                            pathIndex = 0;
                        }
                    }
                    UpdateSearch(deltaTime);
                    break;
            }

            TryCatchPlayer();
        }

        private void UpdateSearch(float deltaTime)
        {
            if (!reachedSearchArea)
            {
                if (pathIndex < path.Count)
                    LogMovement("Run to last seen cell", LastSeenSpeed);

                reachedSearchArea = FollowPath(LastSeenSpeed, deltaTime);
                return;
            }

            searchWait += deltaTime;
            if (pathIndex < path.Count)
            {
                LogMovement("Wander", LastSeenSpeed);
                FollowPath(LastSeenSpeed, deltaTime);
                return;
            }

            if (searchWait >= searchTime)
            {
                state = EnemyState.Patrol;
                takingWanderStep = false;
                return;
            }

            if (TryPlanWanderStep())
            {
                LogMovement("Wander", LastSeenSpeed);
                FollowPath(LastSeenSpeed, deltaTime);
            }
            else
            {
                LogMovement("Search wait", 0f);
            }
        }

        // Call after resetting scene objects if Restart does not use a Lost/Won -> Playing transition.
        public void ResetForRestart()
        {
            roundEnded = false;
            caughtPlayer = false;
            state = EnemyState.Patrol;
            patrolIndex = 0;
            pathIndex = 0;
            lastSeenCell = 0;
            chaseGoal = -1;
            takingWanderStep = false;
            reachedSearchArea = false;
            repathIn = 0f;
            searchWait = 0f;
            lastSightDiagnostic = null;
            lastPathDiagnostic = null;
            lastMovementPhase = null;
            path?.Clear();
            FindPlayerIfNeeded();
        }

        private void FindPlayerIfNeeded()
        {
            if (player != null && player.gameObject.activeInHierarchy)
                return;

            GameObject taggedPlayer = GameObject.FindGameObjectWithTag("Player");
            player = taggedPlayer != null ? taggedPlayer.transform : null;
        }

        private bool CanSeePlayer()
        {
            if (player == null)
            {
                LogDiagnostic(ref lastSightDiagnostic, "No active Player target. Assign Player or check its tag.");
                return false;
            }

            if (HorizontalDistanceSquared(player.position) > detectRange * detectRange)
            {
                LogDiagnostic(ref lastSightDiagnostic, "Player is outside detection range.");
                return false;
            }

            Vector3 eye = transform.position + Vector3.up * eyeHeight;
            Vector3 target = player.position + Vector3.up * eyeHeight;
            if (player.TryGetComponent(out CharacterController controller) && controller.enabled)
                target = controller.bounds.center;

            Vector3 offset = target - eye;
            float distance = offset.magnitude;
            if (distance > 0.0001f && Physics.Raycast(
                eye, offset / distance, out RaycastHit hit, distance, wallMask, QueryTriggerInteraction.Ignore))
            {
                if (logTrackingDiagnostics)
                    LogDiagnostic(ref lastSightDiagnostic, "Line of sight blocked by " + hit.collider.name + ".");
                return false;
            }

            LogDiagnostic(ref lastSightDiagnostic, "Player visible.");
            return true;
        }

        private void LogDiagnostic(ref string previous, string message)
        {
            if (!logTrackingDiagnostics || previous == message)
                return;

            previous = message;
            Debug.Log("[EnemyAStar] " + message, this);
        }

        private float HorizontalDistanceSquared(Vector3 target)
        {
            Vector3 offset = target - transform.position;
            return offset.x * offset.x + offset.z * offset.z;
        }

        private bool TryCatchPlayer()
        {
            if (player == null || HorizontalDistanceSquared(player.position) > catchDistance * catchDistance)
                return false;

            caughtPlayer = true;
            GameEvents.PlayerCaught();
            var manager = GameManager.Instance;
            if (manager != null && (manager.State == GameState.Lost || manager.State == GameState.Won))
                roundEnded = true;

            return true;
        }

        private void UpdatePatrol(float deltaTime)
        {
            if (pathIndex < path.Count || patrolCells.Count == 0)
                if (pathIndex < path.Count)
                {
                    float speed = takingWanderStep ? LastSeenSpeed : patrolSpeed;
                    LogMovement(takingWanderStep ? "Wander" : "Patrol", speed);
                    FollowPath(patrolSpeed, deltaTime);
                    FollowPath(speed, deltaTime);
                    return;
                }

            takingWanderStep = false;
            // Try each marker at most once so blocked or missing routes cannot stall the loop.
            for (int attempt = 0; attempt < patrolCells.Count; attempt++)
            {
                int goal = patrolCells[patrolIndex];
                patrolIndex = (patrolIndex + 1) % patrolCells.Count;
                if (PlanPath(goal) && pathIndex < path.Count)
                {
                    LogMovement("Patrol", patrolSpeed);
                    FollowPath(patrolSpeed, deltaTime);
                    return;
                }
            }

            if (TryPlanWanderStep())
            {
                LogMovement("Wander", LastSeenSpeed);
                FollowPath(LastSeenSpeed, deltaTime);
            }
        }

        private float LastSeenSpeed => Mathf.Max(patrolSpeed, chaseSpeed) * Mathf.Max(1f, lastSeenSpeedMultiplier);

        private void LogMovement(string phase, float speed)
        {
            if (!logTrackingDiagnostics || (lastMovementPhase == phase && lastMovementSpeed == speed))
                return;

            lastMovementPhase = phase;
            lastMovementSpeed = speed;
            Debug.Log($"[EnemyAStar] {phase}. Speed {speed:0.##} m/s (playback scale {Time.timeScale:0.##}).", this);
        }

        private bool TryPlanWanderStep()
        {
            if (!wanderWhenPlayerLost)
                return false;

            int start = WorldToCell(transform.position);
            if (!walkable[start])
                return false;

            int column = start % width;
            int row = start / width;
            int chosenCell = -1;
            int availableCount = 0;
            foreach (Vector2Int direction in Directions)
            {
                int nextColumn = column + direction.x;
                int nextRow = row + direction.y;
                if (nextColumn < 0 || nextColumn >= width || nextRow < 0 || nextRow >= height)
                    continue;

                int neighbor = nextRow * width + nextColumn;
                if (!walkable[neighbor])
                    continue;

                // Each available neighbor has an equal chance without allocating a list.
                availableCount++;
                if (Random.Range(0, availableCount) == 0)
                    chosenCell = neighbor;
            }

            takingWanderStep = chosenCell >= 0 && PlanPath(chosenCell);
            return takingWanderStep;
        }

        private bool FollowPath(float speed, float deltaTime)
        {
            float remainingDistance = Mathf.Max(0f, speed) * deltaTime;
            Vector3 position = transform.position;
            while (pathIndex < path.Count && remainingDistance > 0f)
            {
                Vector3 target = CellCenter(path[pathIndex]);
                float distanceToTarget = Vector3.Distance(position, target);
                position = Vector3.MoveTowards(position, target, remainingDistance);
                if (distanceToTarget > remainingDistance)
                    break;

                remainingDistance -= distanceToTarget;
                pathIndex++;
            }

            transform.position = position;
            return pathIndex >= path.Count;
        }

        private bool PlanPath(int goal)
        {
            int start = WorldToCell(transform.position);
            // Finish the current segment before turning onto the replacement route.
            if (pathIndex < path.Count)
                start = path[pathIndex];

            path.Clear();
            pathIndex = 0;
            if (!walkable[start])
            {
                LogPathFailure(start, "Enemy start cell is blocked");
                return false;
            }

            bool found = walkable[goal] && FindPath(start, goal);
            if (!found)
            {
                path.Add(start);
                LogPathFailure(goal, walkable[goal] ? "No route to destination cell" : "Destination cell is blocked");
            }
            else
            {
                lastPathDiagnostic = null;
            }

            // Paths include the start so an off-center enemy can reach it smoothly.
            if (transform.position.Equals(CellCenter(start)))
                pathIndex = 1;
            return found;
        }

        private void LogPathFailure(int cell, string reason)
        {
            if (logTrackingDiagnostics && state != EnemyState.Patrol)
                LogDiagnostic(ref lastPathDiagnostic, $"{reason} (column {cell % width}, row {cell / width}).");
        }

        private bool FindPath(int start, int goal)
        {
            // 1. Reset the reusable search data and put the start in the open set.
            // gScore is the cost already traveled. fScore adds the estimated cost to the goal.
            openSet.Clear();
            for (int cell = 0; cell < walkable.Length; cell++)
            {
                inOpenSet[cell] = false;
                closedSet[cell] = false;
                gScore[cell] = int.MaxValue;
                fScore[cell] = int.MaxValue;
                cameFrom[cell] = -1;
            }

            gScore[start] = 0;
            fScore[start] = ManhattanDistance(start, goal);
            openSet.Add(start);
            inOpenSet[start] = true;

            while (openSet.Count > 0)
            {
                // 2. Expand the open cell with the lowest estimated total cost.
                int bestIndex = 0;
                for (int i = 1; i < openSet.Count; i++)
                {
                    if (fScore[openSet[i]] < fScore[openSet[bestIndex]])
                        bestIndex = i;
                }

                int current = openSet[bestIndex];
                if (current == goal)
                {
                    // 3. Follow cameFrom backward from the goal, then reverse into travel order.
                    for (int cell = goal; cell != -1; cell = cameFrom[cell])
                        path.Add(cell);

                    path.Reverse();
                    return true;
                }

                openSet.RemoveAt(bestIndex);
                inOpenSet[current] = false;
                closedSet[current] = true;

                // 4. Examine the four orthogonal neighbors. Each valid step costs one.
                int column = current % width;
                int row = current / width;
                foreach (Vector2Int direction in Directions)
                {
                    int nextColumn = column + direction.x;
                    int nextRow = row + direction.y;
                    if (nextColumn < 0 || nextColumn >= width || nextRow < 0 || nextRow >= height)
                        continue;

                    int neighbor = nextRow * width + nextColumn;
                    if (!walkable[neighbor] || closedSet[neighbor])
                        continue;

                    // 5. Keep only cheaper routes to a neighbor and update its priority.
                    int candidateCost = gScore[current] + 1;
                    if (candidateCost >= gScore[neighbor])
                        continue;

                    cameFrom[neighbor] = current;
                    gScore[neighbor] = candidateCost;
                    fScore[neighbor] = candidateCost + ManhattanDistance(neighbor, goal);
                    if (!inOpenSet[neighbor])
                    {
                        openSet.Add(neighbor);
                        inOpenSet[neighbor] = true;
                    }
                }
            }

            return false;
        }

        private int ManhattanDistance(int from, int to)
        {
            return Mathf.Abs(from % width - to % width) + Mathf.Abs(from / width - to / width);
        }

        private void OnDrawGizmosSelected()
        {
            if (!showPathGizmos)
                return;

            Gizmos.color = Color.yellow;
            const int segments = 48;
            Vector3 center = transform.position;
            Vector3 previous = center + Vector3.right * detectRange;
            for (int i = 1; i <= segments; i++)
            {
                float angle = i * (2f * Mathf.PI / segments);
                Vector3 next = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * detectRange;
                Gizmos.DrawLine(previous, next);
                previous = next;
            }

            if (maze == null || path == null)
                return;

            Gizmos.color = Color.cyan;
            for (int i = 1; i < path.Count; i++)
                Gizmos.DrawLine(CellCenter(path[i - 1]), CellCenter(path[i]));
        }
    }
}