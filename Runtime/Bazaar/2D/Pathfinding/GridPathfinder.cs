using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Bazaar2D
{
    /// <summary>
    /// Generates a 2D grid of nodes and provides a shared flow field (many agents, any number of
    /// tagged targets) and A* (one-off paths). 4-directional movement.
    /// </summary>
    [AddComponentMenu("Bazaar 2D/Grid Pathfinder")]
    public class GridPathfinder : MonoBehaviour
    {
        /// <summary>Size of the grid to create and use.</summary>
        [Header("Grid"), Tooltip("Size of the grid to create and use.")]
        public Vector2Int gridSize = new(10, 10);

        /// <summary>Size of each node (Unity units).</summary>
        [Tooltip("Size of each node (Unity units).")]
        public float nodeSize = 1f;

        /// <summary>Layers that block movement. Exclude the player and enemies.</summary>
        [Header("Settings"), Tooltip("Obstacle layers only. Exclude the player and enemies.")]
        public LayerMask walkabilityLayerMask = -1;

        /// <summary>Clearance radius used for walkability and line checks.</summary>
        [Tooltip("Radius of your largest enemy (Unity units).")]
        public float agentRadius = 0.4f;

        /// <summary>Everything with this tag is chased.</summary>
        [Header("Targets"), Tooltip("Everything with this tag is chased.")]
        public string targetTag = "Player";

        /// <summary>How often to look for added or removed targets (seconds).</summary>
        [Tooltip("How often to look for added or removed targets (seconds).")]
        public float targetRefreshInterval = 0.5f;

        // Saved by the editor bake
        [SerializeField, HideInInspector] private byte[] _bakedCells;
        [SerializeField, HideInInspector] private int _bakedWidth;
        [SerializeField, HideInInspector] private int _bakedHeight;
        [SerializeField, HideInInspector] private Vector3 _bakedOrigin;
        [SerializeField, HideInInspector] private string _bakedSettings;
        [SerializeField, HideInInspector] private int _prunedCells;
        [SerializeField, HideInInspector] private int _prunedAreas;

        // Cell flags. Bits 0-3 are the open directions.
        private const byte WalkableFlag = 16;
        private const byte PrunedFlag = 32;

        private const int StepCost = 10;
        private const int Unreached = int.MaxValue;

        private static readonly Vector2Int[] Directions =
            { new(1, 0), new(-1, 0), new(0, 1), new(0, -1) };

        private Node[,] _grid;
        private Node[] _nodes;      // Flat view of _grid: index = x * height + y
        private int[] _links;       // 4 entries per node: neighbour index, or -1 if blocked
        private Vector3 _gridOrigin; // Centre of cell (0, 0)

        // Flow field
        private int[] _flowDistance;
        private int[] _flowQueue;
        private int[] _flowOwner;    // Which entry of _flowTargets each node leads to
        private readonly List<Transform> _targets = new();     // Everything found by tag
        private readonly List<Transform> _flowTargets = new(); // What the current field was built from
        private readonly List<int> _flowCells = new();
        private readonly List<Transform> _newTargets = new();
        private readonly List<int> _newCells = new();
        private float _nextTargetRefresh;
        private int _lastTargetFrame = -1;

        /// <summary>Goes up each time the grid is rebuilt.</summary>
        public int GridVersion { get; private set; }

        /// <summary>Is there saved data from "Build and prune grid"?</summary>
        public bool HasBake => _bakedCells != null && _bakedCells.Length > 0;

        /// <summary>Has anything that affects the bake changed since it was made?</summary>
        public bool BakeIsStale => HasBake && _bakedSettings != CurrentSettings();

        // A* scratch data, reused between searches
        private int[] _gCost;
        private int[] _parent;
        private int[] _seenStamp;
        private int[] _closedStamp;
        private int _searchStamp;
        private readonly List<(int f, int h, int index)> _heap = new();

        private void Awake()
        {
            if (HasBake && !BakeIsStale)
            {
                Load(_bakedCells, _bakedWidth, _bakedHeight, _bakedOrigin);
                return;
            }

            if (HasBake)
                Debug.LogWarning("Grid settings changed since the last bake. Scanning again; please rebuild in the editor.", this);
            CreateGrid();
        }

        /// <summary>
        /// Scan the scene and build the grid. Call again if obstacles change at runtime.
        /// Prunes too, if this grid has been baked.
        /// </summary>
        public void CreateGrid()
        {
            var width = gridSize.x;
            var height = gridSize.y;
            var cells = Scan(out var origin);

            if (HasBake)
                Prune(ref cells, ref width, ref height, ref origin, out _, out _);

            Load(cells, width, height, origin);
        }

        /// <summary>
        /// Scan the grid, remove areas that no target can reach, crop, and save the result.
        /// </summary>
        public bool Bake()
        {
            Physics2D.SyncTransforms();
            var width = gridSize.x;
            var height = gridSize.y;
            var cells = Scan(out var origin);

            if (!Prune(ref cells, ref width, ref height, ref origin, out var removedCells, out var removedAreas))
            {
                Debug.LogWarning("No walkable cells found. Check the grid position and layer mask.", this);
                return false;
            }

            _bakedCells = cells;
            _bakedWidth = width;
            _bakedHeight = height;
            _bakedOrigin = origin;
            _bakedSettings = CurrentSettings();
            _prunedCells = removedCells;
            _prunedAreas = removedAreas;
            return true;
        }

        /// <summary>Remove the saved data, so the grid is scanned on Awake.</summary>
        public void ClearBake()
        {
            _bakedCells = null;
            _bakedSettings = null;
            _bakedWidth = _bakedHeight = _prunedCells = _prunedAreas = 0;
        }

        /// <summary>Short description of the saved bake, for the inspector.</summary>
        public string BakeSummary => !HasBake
            ? "Not baked: the grid is scanned on Awake."
            : $"Baked {_bakedWidth} x {_bakedHeight} (from {gridSize.x} x {gridSize.y}). "
              + $"Removed {_prunedCells} unreachable cells in {_prunedAreas} areas.";

        private string CurrentSettings() =>
            $"{gridSize.x},{gridSize.y},{nodeSize},{agentRadius},{walkabilityLayerMask.value},{transform.position}";

        private byte[] Scan(out Vector3 origin)
        {
            var width = gridSize.x;
            var height = gridSize.y;
            var halfCell = new Vector3(nodeSize / 2, nodeSize / 2, 0);
            origin = transform.position - new Vector3(width * nodeSize, height * nodeSize, 0) / 2 + halfCell;
            var cells = new byte[width * height];

            for (var x = 0; x < width; x++)
            {
                for (var y = 0; y < height; y++)
                {
                    var position = origin + new Vector3(x * nodeSize, y * nodeSize, 0);
                    if (!Physics2D.OverlapCircle(position, agentRadius, walkabilityLayerMask))
                        cells[x * height + y] = WalkableFlag;
                }
            }

            // Work out connections once, so thin walls between two cells are respected
            for (var x = 0; x < width; x++)
            {
                for (var y = 0; y < height; y++)
                {
                    if ((cells[x * height + y] & WalkableFlag) == 0) continue;

                    var from = origin + new Vector3(x * nodeSize, y * nodeSize, 0);
                    for (var d = 0; d < 4; d++)
                    {
                        var nx = x + Directions[d].x;
                        var ny = y + Directions[d].y;
                        if (nx < 0 || nx >= width || ny < 0 || ny >= height) continue;
                        if ((cells[nx * height + ny] & WalkableFlag) == 0) continue;

                        if (HasClearLine(from, origin + new Vector3(nx * nodeSize, ny * nodeSize, 0)))
                            cells[x * height + y] |= (byte)(1 << d);
                    }
                }
            }

            return cells;
        }

        // Removes areas with no target or agent in them, then crops
        private bool Prune(ref byte[] cells, ref int width, ref int height, ref Vector3 origin,
            out int removedCells, out int removedAreas)
        {
            removedCells = 0;
            removedAreas = 0;

            // Label each connected area
            var area = new int[cells.Length];
            var sizes = new List<int> { 0 }; // Area 0 means "none"
            var queue = new Queue<int>();

            for (var start = 0; start < cells.Length; start++)
            {
                if ((cells[start] & WalkableFlag) == 0 || area[start] != 0) continue;

                var id = sizes.Count;
                sizes.Add(0);
                area[start] = id;
                queue.Enqueue(start);

                while (queue.Count > 0)
                {
                    var current = queue.Dequeue();
                    sizes[id]++;

                    for (var d = 0; d < 4; d++)
                    {
                        if ((cells[current] & (1 << d)) == 0) continue;
                        var next = current + Directions[d].x * height + Directions[d].y;
                        if (area[next] != 0) continue;
                        area[next] = id;
                        queue.Enqueue(next);
                    }
                }
            }

            if (sizes.Count == 1) return false;

            // Keep every area that contains a target or an agent
            var keep = new HashSet<int>();
            var seeds = new List<Vector3>();
            foreach (var found in GameObject.FindGameObjectsWithTag(targetTag))
                seeds.Add(found.transform.position);
            foreach (var agent in FindObjectsByType<GridMovement>())
                seeds.Add(agent.transform.position);

            foreach (var seed in seeds)
            {
                var local = seed - origin;
                var x = Mathf.FloorToInt(local.x / nodeSize + 0.5f);
                var y = Mathf.FloorToInt(local.y / nodeSize + 0.5f);
                if (x >= 0 && x < width && y >= 0 && y < height && area[x * height + y] != 0)
                    keep.Add(area[x * height + y]);
            }

            // Nothing placed yet: keep the largest enclosed area, as anything
            // touching the edge of the grid is usually outside the map
            if (keep.Count == 0)
            {
                var onEdge = new HashSet<int>();
                for (var i = 0; i < cells.Length; i++)
                {
                    var x = i / height;
                    var y = i % height;
                    if (x == 0 || y == 0 || x == width - 1 || y == height - 1)
                        onEdge.Add(area[i]);
                }

                var best = 0;
                for (var id = 1; id < sizes.Count; id++)
                    if (!onEdge.Contains(id) && sizes[id] > sizes[best]) best = id;

                // Open map with no enclosed area: fall back to the largest
                if (best == 0)
                    for (var id = 1; id < sizes.Count; id++)
                        if (sizes[id] > sizes[best]) best = id;

                keep.Add(best);
                Debug.LogWarning("No targets or agents on walkable cells, so kept the largest enclosed area.", this);
            }

            removedAreas = sizes.Count - 1 - keep.Count;

            // Mark removed cells and find the bounds of what is left
            int minX = width, minY = height, maxX = 0, maxY = 0;
            for (var i = 0; i < cells.Length; i++)
            {
                if (area[i] == 0) continue;

                if (!keep.Contains(area[i]))
                {
                    cells[i] = PrunedFlag;
                    removedCells++;
                    continue;
                }

                minX = Mathf.Min(minX, i / height);
                maxX = Mathf.Max(maxX, i / height);
                minY = Mathf.Min(minY, i % height);
                maxY = Mathf.Max(maxY, i % height);
            }

            var newWidth = maxX - minX + 1;
            var newHeight = maxY - minY + 1;
            var cropped = new byte[newWidth * newHeight];
            for (var x = 0; x < newWidth; x++)
                for (var y = 0; y < newHeight; y++)
                    cropped[x * newHeight + y] = cells[(x + minX) * height + y + minY];

            origin += new Vector3(minX * nodeSize, minY * nodeSize, 0);
            cells = cropped;
            width = newWidth;
            height = newHeight;
            return true;
        }

        private void Load(byte[] cells, int width, int height, Vector3 origin)
        {
            var count = width * height;

            _grid = new Node[width, height];
            _nodes = new Node[count];
            _links = new int[count * 4];
            _flowDistance = new int[count];
            _flowOwner = new int[count];
            _flowQueue = new int[count];
            _gCost = new int[count];
            _parent = new int[count];
            _seenStamp = new int[count];
            _closedStamp = new int[count];
            _searchStamp = 0;
            _gridOrigin = origin;
            _flowTargets.Clear();
            _flowCells.Clear();
            _lastTargetFrame = -1;
            GridVersion++;

            for (var i = 0; i < count; i++)
            {
                var x = i / height;
                var y = i % height;
                var worldPosition = origin + new Vector3(x * nodeSize, y * nodeSize, 0);
                var node = new Node((cells[i] & WalkableFlag) != 0, worldPosition, x, y);
                _grid[x, y] = node;
                _nodes[i] = node;
                _flowDistance[i] = Unreached;
                _flowOwner[i] = -1;

                for (var d = 0; d < 4; d++)
                    _links[i * 4 + d] = (cells[i] & (1 << d)) != 0
                        ? i + Directions[d].x * height + Directions[d].y
                        : -1;
            }
        }

        private int IndexOf(Node node) => node.GridX * _grid.GetLength(1) + node.GridY;

        /// <summary>The node whose cell contains this position (clamped to the grid).</summary>
        public Node NodeFromWorldPoint(Vector3 worldPosition)
        {
            var local = worldPosition - _gridOrigin;
            var x = Mathf.Clamp(Mathf.FloorToInt(local.x / nodeSize + 0.5f), 0, _grid.GetLength(0) - 1);
            var y = Mathf.Clamp(Mathf.FloorToInt(local.y / nodeSize + 0.5f), 0, _grid.GetLength(1) - 1);
            return _grid[x, y];
        }

        /// <summary>
        /// Find the closest walkable node to this position.
        /// </summary>
        /// <returns>Closest walkable node, or null if there are none.</returns>
        public Node GetClosestValidNode(Vector3 worldPosition)
        {
            var centre = NodeFromWorldPoint(worldPosition);
            if (centre.Walkable) return centre;

            var width = _grid.GetLength(0);
            var height = _grid.GetLength(1);
            Node best = null;
            var bestSqr = float.MaxValue;
            var lastRing = Mathf.Max(width, height);

            // Search outwards in square rings
            for (var r = 1; r <= lastRing; r++)
            {
                for (var dx = -r; dx <= r; dx++)
                {
                    var step = Mathf.Abs(dx) == r ? 1 : 2 * r;
                    for (var dy = -r; dy <= r; dy += step)
                    {
                        var x = centre.GridX + dx;
                        var y = centre.GridY + dy;
                        if (x < 0 || x >= width || y < 0 || y >= height || !_grid[x, y].Walkable)
                            continue;

                        var sqr = (_grid[x, y].WorldPosition - worldPosition).sqrMagnitude;
                        if (sqr >= bestSqr) continue;
                        bestSqr = sqr;
                        best = _grid[x, y];
                    }
                }

                // A corner of this ring can be further away than a side of a later one
                if (best != null)
                    lastRing = Mathf.Min(lastRing, Mathf.CeilToInt(r * 1.5f) + 1);
            }

            return best;
        }

        /// <summary>Can a circle of agentRadius travel between these points?</summary>
        public bool HasClearLine(Vector3 from, Vector3 to)
        {
            Vector2 delta = to - from;
            var distance = delta.magnitude;
            if (distance < 0.0001f) return true;
            return !Physics2D.CircleCast(from, agentRadius, delta / distance, distance, walkabilityLayerMask);
        }

        /// <summary>
        /// Find tagged targets and rebuild the flow field if any has changed cell.
        /// Safe to call from every agent: it only does work once per frame.
        /// </summary>
        public void UpdateTargets()
        {
            if (Time.frameCount == _lastTargetFrame) return;
            _lastTargetFrame = Time.frameCount;

            if (Time.time >= _nextTargetRefresh)
            {
                _nextTargetRefresh = Time.time + targetRefreshInterval;
                _targets.Clear();
                foreach (var found in GameObject.FindGameObjectsWithTag(targetTag))
                    _targets.Add(found.transform);
            }

            _newTargets.Clear();
            _newCells.Clear();
            foreach (var target in _targets)
            {
                // Skip destroyed or deactivated targets straight away
                if (target == null || !target.gameObject.activeInHierarchy) continue;
                _newTargets.Add(target);
                _newCells.Add(IndexOf(NodeFromWorldPoint(target.position)));
            }

            var changed = _newCells.Count != _flowCells.Count;
            for (var i = 0; !changed && i < _newCells.Count; i++)
                changed = _newCells[i] != _flowCells[i] || _newTargets[i] != _flowTargets[i];

            if (changed) BuildFlowField();
        }

        // One search seeded from every target, so each node leads to its nearest one
        private void BuildFlowField()
        {
            _flowTargets.Clear();
            _flowTargets.AddRange(_newTargets);
            _flowCells.Clear();
            _flowCells.AddRange(_newCells);

            for (var i = 0; i < _flowDistance.Length; i++)
            {
                _flowDistance[i] = Unreached;
                _flowOwner[i] = -1;
            }

            var head = 0;
            var tail = 0;
            for (var t = 0; t < _flowTargets.Count; t++)
            {
                var node = GetClosestValidNode(_flowTargets[t].position);
                if (node == null) continue;

                var index = IndexOf(node);
                if (_flowDistance[index] == 0) continue; // Another target is already here
                _flowDistance[index] = 0;
                _flowOwner[index] = t;
                _flowQueue[tail++] = index;
            }

            while (head < tail)
            {
                var current = _flowQueue[head++];
                for (var d = 0; d < 4; d++)
                {
                    var next = _links[current * 4 + d];
                    if (next < 0 || _flowDistance[next] != Unreached) continue;
                    _flowDistance[next] = _flowDistance[current] + 1;
                    _flowOwner[next] = _flowOwner[current];
                    _flowQueue[tail++] = next;
                }
            }
        }

        /// <summary>
        /// The target that is the shortest walk from this position, or null if none can be reached.
        /// </summary>
        public Transform GetClosestTarget(Vector3 worldPosition)
        {
            UpdateTargets();
            var node = GetClosestValidNode(worldPosition);
            if (node == null) return null;

            var owner = _flowOwner[IndexOf(node)];
            return owner < 0 ? null : _flowTargets[owner];
        }

        /// <summary>
        /// The next node on the way to the flow target.
        /// </summary>
        /// <param name="from">Node to step from.</param>
        /// <param name="randomnessFactor">Chance (0-1) of picking any equally short step.</param>
        /// <returns>The neighbour to move to, or <paramref name="from"/> if at the target or cut off.</returns>
        public Node NextStep(Node from, float randomnessFactor = 0f)
        {
            var index = IndexOf(from);
            var bestDistance = _flowDistance[index];
            var best = index;
            var ties = 0;
            var explore = Random.value < randomnessFactor;

            for (var d = 0; d < 4; d++)
            {
                var next = _links[index * 4 + d];
                if (next < 0 || _flowDistance[next] >= _flowDistance[index]) continue;

                if (_flowDistance[next] < bestDistance)
                {
                    bestDistance = _flowDistance[next];
                    best = next;
                    ties = 1;
                }
                else if (explore && Random.Range(0, ++ties) == 0)
                {
                    best = next;
                }
            }

            return _nodes[best];
        }

        /// <summary>
        /// Find a path from A to B with A*. The shortest path when randomnessFactor is 0.
        /// </summary>
        /// <param name="startPos">In-game starting position.</param>
        /// <param name="targetPos">In-game target position.</param>
        /// <param name="randomnessFactor">How much randomness to add to the path (0-1).</param>
        /// <returns>Nodes to visit, or null if the target cannot be reached.</returns>
        public List<Node> FindPath(Vector3 startPos, Vector3 targetPos, float randomnessFactor = 0f)
        {
            var start = GetClosestValidNode(startPos);
            var target = GetClosestValidNode(targetPos);
            if (start == null || target == null) return null;

            var startIndex = IndexOf(start);
            var targetIndex = IndexOf(target);
            var maxNoise = Mathf.RoundToInt(StepCost * Mathf.Clamp01(randomnessFactor));

            _searchStamp++;
            _heap.Clear();
            _gCost[startIndex] = 0;
            _seenStamp[startIndex] = _searchStamp;
            Push((0, 0, startIndex));

            while (_heap.Count > 0)
            {
                var current = Pop().index;
                if (_closedStamp[current] == _searchStamp) continue; // Stale duplicate
                _closedStamp[current] = _searchStamp;

                if (current == targetIndex)
                {
                    var path = new List<Node>();
                    for (var i = targetIndex; i != startIndex; i = _parent[i])
                        path.Add(_nodes[i]);
                    // Visit the start node first if heading straight past it would clip a wall
                    // (or if we had to snap to it from a blocked cell)
                    if (start != NodeFromWorldPoint(startPos)
                        || (path.Count > 0 && !HasClearLine(startPos, path[path.Count - 1].WorldPosition)))
                        path.Add(start);
                    path.Reverse();
                    return path;
                }

                for (var d = 0; d < 4; d++)
                {
                    var next = _links[current * 4 + d];
                    if (next < 0 || _closedStamp[next] == _searchStamp) continue;

                    var cost = _gCost[current] + StepCost + Random.Range(0, maxNoise + 1);
                    if (_seenStamp[next] == _searchStamp && cost >= _gCost[next]) continue;

                    _seenStamp[next] = _searchStamp;
                    _gCost[next] = cost;
                    _parent[next] = current;

                    var node = _nodes[next];
                    var h = StepCost * (Mathf.Abs(node.GridX - target.GridX) + Mathf.Abs(node.GridY - target.GridY));
                    Push((cost + h, h, next));
                }
            }

            return null;
        }

        // Binary min-heap ordered by F cost, then H cost
        private static bool Less((int f, int h, int index) a, (int f, int h, int index) b)
            => a.f < b.f || (a.f == b.f && a.h < b.h);

        private void Push((int f, int h, int index) item)
        {
            _heap.Add(item);
            var i = _heap.Count - 1;
            while (i > 0)
            {
                var parent = (i - 1) / 2;
                if (!Less(item, _heap[parent])) break;
                _heap[i] = _heap[parent];
                i = parent;
            }
            _heap[i] = item;
        }

        private (int f, int h, int index) Pop()
        {
            var top = _heap[0];
            var last = _heap[_heap.Count - 1];
            _heap.RemoveAt(_heap.Count - 1);
            if (_heap.Count == 0) return top;

            var i = 0;
            while (i * 2 + 1 < _heap.Count)
            {
                var child = i * 2 + 1;
                if (child + 1 < _heap.Count && Less(_heap[child + 1], _heap[child])) child++;
                if (!Less(_heap[child], last)) break;
                _heap[i] = _heap[child];
                i = child;
            }
            _heap[i] = last;
            return top;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.92f, 0.016f, 0.5f);
            Gizmos.DrawWireCube(transform.position, new Vector3(gridSize.x * nodeSize, gridSize.y * nodeSize, 0));

            var size = Vector3.one * (nodeSize * 0.9f);
            var open = new Color(1f, 1f, 1f, 0.35f);
            var blocked = new Color(1f, 0f, 0f, 0.5f);

            if (Application.isPlaying && _nodes != null)
            {
                foreach (var node in _nodes)
                {
                    Gizmos.color = node.Walkable ? open : blocked;
                    Gizmos.DrawCube(node.WorldPosition, size);
                }
            }
            else if (HasBake)
            {
                // Preview of the bake: white = walkable, red = blocked, magenta = pruned
                for (var i = 0; i < _bakedCells.Length; i++)
                {
                    Gizmos.color = (_bakedCells[i] & WalkableFlag) != 0 ? open
                        : (_bakedCells[i] & PrunedFlag) != 0 ? new Color(1f, 0f, 1f, 0.125f)
                        : blocked;
                    var offset = new Vector3(i / _bakedHeight * nodeSize, i % _bakedHeight * nodeSize, 0);
                    Gizmos.DrawCube(_bakedOrigin + offset, size);
                }
            }
        }

        private void OnValidate()
        {
            if (gridSize.x < 1) gridSize.x = 1;
            if (gridSize.y < 1) gridSize.y = 1;
            if (nodeSize <= 0) nodeSize = 0.1f;
            if (agentRadius <= 0) agentRadius = 0.05f;
        }
    }

#if UNITY_EDITOR
    [CustomEditor(typeof(GridPathfinder))]
    public class GridPathfinderEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var pathfinder = (GridPathfinder)target;

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(pathfinder.BakeSummary, MessageType.Info);
            if (pathfinder.BakeIsStale)
                EditorGUILayout.HelpBox("Settings or position changed. Build the grid again.", MessageType.Warning);

            using (new EditorGUI.DisabledScope(Application.isPlaying))
            {
                if (GUILayout.Button("Build and prune grid"))
                {
                    Undo.RecordObject(pathfinder, "Build grid");
                    if (pathfinder.Bake()) Save(pathfinder);
                }

                if (pathfinder.HasBake && GUILayout.Button("Clear bake"))
                {
                    Undo.RecordObject(pathfinder, "Clear grid bake");
                    pathfinder.ClearBake();
                    Save(pathfinder);
                }
            }
        }

        private static void Save(GridPathfinder pathfinder)
        {
            EditorUtility.SetDirty(pathfinder);
            PrefabUtility.RecordPrefabInstancePropertyModifications(pathfinder);
            SceneView.RepaintAll();
        }
    }
#endif
}