using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Bazaar2D
{
    /// <summary>
    /// A reusable Unity component for smoothly following a target (e.g., player) with damping and optional screen shake. Useful for creating dynamic, responsive camera motion that feels natural while maintaining focus on the target.
    /// </summary>
    [DisallowMultipleComponent, AddComponentMenu("Bazaar2D/Camera Follow 2D")]
    public class CameraFollow2D : MonoBehaviour
    {
        public static CameraFollow2D Instance { private set; get;}

        /// <summary>
        /// Target transform to follow.
        /// </summary>
        [Tooltip("Target transform to follow.")]
        public Transform target;

        /// <summary>
        /// Offset to use from the target.
        /// </summary>
        [Tooltip("Offset to use from the target.")]
        public Vector3 offset;

        /// <summary>
        /// If true, ignores following the z-axis.
        /// </summary>
        [Tooltip("If true, ignores following the z-axis.")]
        public bool ignoreZ = true;

        /// <summary>
        /// The time it takes to smooth.
        /// </summary>
        [Tooltip("The time it takes to smooth.")]
        public float smoothTime = 0.3f;

        /// <summary>
        /// Maximum distance to delay behind the target.
        /// </summary>
        [Tooltip("Maximum distance to delay behind the target.")]
        public float maxDistance = 10f;

        /// <summary>
        /// Speed multiplier when far from target.
        /// </summary>
        [Tooltip("Speed multiplier when far from target.")]
        public float speedMultiplier = 2f;

        private Vector3 _velocity = Vector3.zero;
        private Vector3 _originalPosition;
        private bool _isShaking;

        private void Awake()
        {
            if (Instance && Instance != this)
            {
                Debug.LogWarning("Multiple CameraFollow2D instances found. Destroying duplicate");
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        protected virtual void FixedUpdate()
        {
            // Only move the camera if we aren't shaking
            // if (_isShaking) return;

            // Return if no target is present
            if (target == null) return;

            var targetPosition = target.position + offset;
            var currentPosition = transform.position;

            // Calculate distance to target
            var distance = Vector3.Distance(currentPosition, targetPosition);

            // Adjust smooth time based on distance
            var adjustedSmoothTime = smoothTime;
            if (distance > maxDistance)
            {
                adjustedSmoothTime /= speedMultiplier;
            }

            // Calculate new position
            var newPos = Vector3.SmoothDamp(currentPosition, targetPosition, ref _velocity, adjustedSmoothTime);

            // Clamp to max distance if needed
            if (distance > maxDistance)
            {
                newPos = Vector3.ClampMagnitude(newPos - targetPosition, maxDistance) + targetPosition;
            }

            // Ignore Z if specified
            if (ignoreZ)
            {
                newPos.z = currentPosition.z;
            }

            transform.position = newPos;
        }

        /// <summary>
        /// Move the camera instantly to a position, regardless of the target.
        /// </summary>
        /// <param name="position">The position to move the camera to.</param>
        public static void MoveToPosition(Vector3 position)
        {
            if (Instance == null) return;

            Instance.transform.position = position;
            Instance._velocity = Vector3.zero;
        }

        /// <summary>
        /// Shake the camera.
        /// </summary>
        /// <param name="shakeStrength">Strength enumerator.</param>
        /// <param name="duration">Time to shake for.</param>
        public static void Shake(ShakeStrength shakeStrength, float duration)
        {
            if (Instance._isShaking) return;

            Instance.StartCoroutine(Instance.ShakeCoroutine(shakeStrength, duration));
        }

        private IEnumerator ShakeCoroutine(ShakeStrength shakeStrength, float duration)
        {
            _isShaking = true;
            _originalPosition = transform.localPosition;
            var elapsed = 0f;

            while (elapsed < duration)
            {
                var x = Random.Range(-1f, 1f) * GetShakeIntensity(shakeStrength);
                var y = Random.Range(-1f, 1f) * GetShakeIntensity(shakeStrength);

                transform.localPosition += new Vector3(x, y, 0);

                elapsed += Time.deltaTime;

                yield return null;
            }

            _isShaking = false;
        }

        private static float GetShakeIntensity(ShakeStrength strength)
        {
            return strength switch
            {
                ShakeStrength.Low => 0.03f,
                ShakeStrength.Medium => 0.06f,
                ShakeStrength.High => 0.09f,
                _ => GetShakeIntensity(ShakeStrength.Low)
            };
        }
    }
    
    /// <summary>
    /// Strength values to shake by.
    /// </summary>
    public enum ShakeStrength
    {
        Low,
        Medium,
        High
    }
}
