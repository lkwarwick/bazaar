using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bazaar2D
{
    /// <summary>
    /// Moves an object along a path of nodes, or chases the nearest tagged target using the pathfinder's flow field.
    /// </summary>
    [AddComponentMenu("Bazaar2D/Grid Movement")]
    public class GridMovement : MonoBehaviour
    {
        /// <summary>
        /// Invoked when the end of a path is reached, or each time a chase gets within stoppingDistance.
        /// </summary>
        public event Action TargetReached;

        /// <summary>Speed to move the object (units/s).</summary>
        [Header("Settings"), Tooltip("Speed to move the object (units/s).")]
        public float speed = 2;

        /// <summary>How much chasers vary between equally short routes (0-1).</summary>
        [Range(0f, 1f), Tooltip("How much chasers vary between equally short routes.")]
        public float pathRandomness = 0.1f;

        /// <summary>Start chasing as soon as this object is enabled.</summary>
        [Header("Chasing"), Tooltip("Start chasing as soon as this object is enabled.")]
        public bool chaseOnEnable = true;

        /// <summary>Optional. Found in the scene if left empty.</summary>
        [Tooltip("Optional. Found in the scene if left empty (prefabs cannot reference scene objects).")]
        public GridPathfinder pathfinder;

        /// <summary>How close to get to a chased target.</summary>
        [Tooltip("How close to get to a chased target.")]
        public float stoppingDistance = 0.5f;

        /// <summary>Chasers closer than this push apart. 0 disables.</summary>
        [Tooltip("Chasers closer than this push apart. 0 disables.")]
        public float separationRadius = 0.8f;

        /// <summary>The target being chased, or null.</summary>
        public Transform CurrentTarget { private set; get; }

        /// <summary>Is the object currently moving?</summary>
        public bool IsMoving { private set; get; }

        /// <summary>Current velocity (units/s).</summary>
        public Vector2 Velocity { private set; get; }

        /// <summary>Last non-zero velocity (units/s).</summary>
        public Vector2 LastVelocity { private set; get; }

        private const float SightInterval = 0.1f;
        private static readonly List<GridMovement> Chasers = new();

        private readonly List<Node> _path = new();
        private int _pathIndex;
        private bool _followingPath;

        private GridPathfinder _pathfinder;
        private bool _wantsChase;
        private int _gridVersion;
        private Node _waypoint;
        private bool _canSeeTarget;
        private bool _hasReached;
        private float _nextSightCheck;

        /// <summary>
        /// Set and start the path traversal. Replaces any chase or current path.
        /// </summary>
        /// <param name="path">Path of nodes to iterate over.</param>
        public void SetPath(IEnumerable<Node> path)
        {
            if (path == null) return;

            StopMovement();
            _path.AddRange(path);
            _followingPath = true;
            IsMoving = true;
        }

        /// <summary>
        /// Chase the nearest target until StopMovement is called.
        /// </summary>
        /// <param name="gridPathfinder">Optional. Defaults to the assigned or first found pathfinder.</param>
        public void Chase(GridPathfinder gridPathfinder = null)
        {
            StopMovement();

            if (gridPathfinder != null) pathfinder = gridPathfinder;
            if (pathfinder == null) pathfinder = FindAnyObjectByType<GridPathfinder>();
            if (pathfinder == null)
            {
                Debug.LogWarning("No GridPathfinder in the scene.", this);
                return;
            }

            _pathfinder = pathfinder;
            _nextSightCheck = 0f;
            Chasers.Add(this);
        }

        /// <summary>Stop moving, and clear any path or chase.</summary>
        public void StopMovement()
        {
            Chasers.Remove(this);
            _path.Clear();
            _pathIndex = 0;
            _followingPath = false;
            _pathfinder = null;
            CurrentTarget = null;
            _wantsChase = false;
            _waypoint = null;
            _canSeeTarget = false;
            _hasReached = false;
            IsMoving = false;
            Velocity = Vector2.zero;
        }

        private void OnEnable()
        {
            _wantsChase = chaseOnEnable;
        }

        private void OnDisable()
        {
            StopMovement();
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f) return;

            // Deferred to Update so the whole scene has woken up first
            if (_wantsChase && !_followingPath && _pathfinder == null) Chase();
            _wantsChase = false;

            if (_followingPath) FollowPath();
            else if (_pathfinder != null) ChaseTarget();
        }

        private void FollowPath()
        {
            var start = transform.position;
            var budget = speed * Time.deltaTime;

            // Leftover movement carries into the next node
            while (_pathIndex < _path.Count && MoveTowards(_path[_pathIndex].WorldPosition, ref budget))
                _pathIndex++;

            SetVelocity(transform.position - start);

            if (_pathIndex < _path.Count) return;

            StopMovement();
            TargetReached?.Invoke();
        }

        private void ChaseTarget()
        {
            var start = transform.position;
            var target = _pathfinder.GetClosestTarget(start);

            if (_gridVersion != _pathfinder.GridVersion)
            {
                _gridVersion = _pathfinder.GridVersion;
                _waypoint = null;
            }

            if (target != CurrentTarget)
            {
                CurrentTarget = target;
                _hasReached = false;
                _canSeeTarget = false;
                _nextSightCheck = 0f;
            }

            if (target == null) // Nothing to chase yet: wait
            {
                IsMoving = false;
                Velocity = Vector2.zero;
                return;
            }

            var targetPosition = target.position;
            targetPosition.z = start.z;

            // Spread the physics checks across frames
            if (Time.time >= _nextSightCheck)
            {
                _nextSightCheck = Time.time + SightInterval * UnityEngine.Random.Range(0.8f, 1.2f);
                _canSeeTarget = _pathfinder.HasClearLine(start, targetPosition);

                // Separation may have pushed us somewhere the waypoint is now behind a wall
                if (_waypoint != null && !_pathfinder.HasClearLine(start, _waypoint.WorldPosition))
                    _waypoint = null;
            }

            var distance = Vector2.Distance(start, targetPosition);
            var reached = distance <= stoppingDistance
                          && !Physics2D.Linecast(start, targetPosition, _pathfinder.walkabilityLayerMask);

            if (!reached)
            {
                var budget = speed * Time.deltaTime;
                if (_canSeeTarget)
                {
                    _waypoint = null;
                    budget = Mathf.Min(budget, Mathf.Max(0f, distance - stoppingDistance));
                    MoveTowards(targetPosition, ref budget);
                }
                else
                {
                    FollowFlow(ref budget);
                }

                // The target and crowd move between sight checks, so verify the step itself.
                // (Skipped if already overlapping a wall, so a badly spawned agent can get out.)
                if (!_pathfinder.HasClearLine(start, transform.position)
                    && !Physics2D.OverlapCircle(start, _pathfinder.agentRadius, _pathfinder.walkabilityLayerMask))
                {
                    transform.position = start;
                    _waypoint = null;
                    _canSeeTarget = false;
                    _nextSightCheck = 0f;
                }
            }

            Separate();
            SetVelocity(transform.position - start);
            IsMoving = !reached && Velocity != Vector2.zero;

            var justReached = reached && !_hasReached;
            _hasReached = reached;
            if (justReached) TargetReached?.Invoke();
        }

        private void FollowFlow(ref float budget)
        {
            if (_waypoint == null)
            {
                var cell = _pathfinder.GetClosestValidNode(transform.position);
                if (cell == null) return;

                var next = _pathfinder.NextStep(cell, pathRandomness);
                // Go via the cell centre if heading straight on would clip a corner
                _waypoint = _pathfinder.HasClearLine(transform.position, next.WorldPosition) ? next : cell;
            }

            // In a crowd the exact centre may be occupied, so passing close by is enough
            else if (Vector2.Distance(transform.position, _waypoint.WorldPosition) < _pathfinder.nodeSize * 0.5f)
            {
                var next = _pathfinder.NextStep(_waypoint, pathRandomness);
                if (_pathfinder.HasClearLine(transform.position, next.WorldPosition))
                    _waypoint = next;
            }

            // Bounded so a very fast agent cannot loop for long in one frame
            for (var i = 0; i < 8 && MoveTowards(_waypoint.WorldPosition, ref budget); i++)
            {
                var next = _pathfinder.NextStep(_waypoint, pathRandomness);
                if (next == _waypoint) break;
                _waypoint = next;
            }
        }

        private void Separate()
        {
            if (separationRadius <= 0f) return;

            var position = transform.position;
            var push = Vector2.zero;

            foreach (var other in Chasers)
            {
                if (other == this) continue;

                Vector2 away = position - other.transform.position;
                var sqr = away.sqrMagnitude;
                if (sqr >= separationRadius * separationRadius) continue;

                if (sqr < 0.000001f) // Exactly stacked: pick opposite directions
                    away = GetEntityId() < other.GetEntityId() ? Vector2.left : Vector2.right;

                // Each of the pair corrects half the overlap
                push += away.normalized * ((separationRadius - Mathf.Sqrt(sqr)) * 0.5f);
            }

            if (push == Vector2.zero) return;

            var offset = Vector2.ClampMagnitude(push, speed * 1.5f * Time.deltaTime);
            var destination = position + new Vector3(offset.x, offset.y, 0f);

            // Never push anyone into a wall
            if (_pathfinder.HasClearLine(position, destination))
                transform.position = destination;
        }

        /// <summary>Move towards a point, spending from budget. True if it was reached.</summary>
        private bool MoveTowards(Vector3 point, ref float budget)
        {
            var position = transform.position;
            point.z = position.z;
            var delta = point - position;
            var distance = delta.magnitude;

            if (distance <= budget)
            {
                transform.position = point;
                budget -= distance;
                return true;
            }

            transform.position = position + delta * (budget / distance);
            budget = 0f;
            return false;
        }

        private void SetVelocity(Vector3 displacement)
        {
            Velocity = (Vector2)displacement / Time.deltaTime;
            if (Velocity != Vector2.zero) LastVelocity = Velocity;
        }
    }
}