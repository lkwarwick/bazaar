using UnityEngine;

namespace Bazaar
{
    public static class BazaarMaths
    {
        /// <summary>
        /// Randomly get a value between -1f and 1f.
        /// </summary>
        public static float signedValue => Random.value * 2f - 1f;

        /// <summary>
        /// Find points in a circle which are spread out evenly.
        /// </summary>
        /// <param name="center">Center position of the circle.</param>
        /// <param name="radius">Radius of the circle.</param>
        /// <param name="count">Number of points to find.</param>
        /// <param name="seed">Optional seed for reproducible points without changing Unity's random state.</param>
        /// <returns>Array of positions for each point.</returns>
        public static Vector3[] PointsInRadius2D(Vector3 center, float radius, int count, int? seed = null)
        {
            var points = new Vector3[count];
            using var randomState = new RandomSeedScope(seed);

            float goldenAngle = Mathf.PI * (3f - Mathf.Sqrt(5f));

            // One random rotation for the entire layout
            float rotationOffset = Random.value * Mathf.PI * 2f;

            // Randomly mirror X and/or Y
            bool mirrorX = Random.value > 0.5f;
            bool mirrorY = Random.value > 0.5f;

            int rings = Mathf.Clamp(count / 5, 1, 3); // 1–3 concentric rings
            int pointsPerRing = Mathf.CeilToInt(count / (float)rings);
            int index = 0;

            for (int ring = 0; ring < rings; ring++)
            {
                // radial distance: evenly spread rings from center to full radius
                float ringRadius = radius * (ring + 1) / rings;

                // per-ring rotation variation
                float ringRotation = rotationOffset + ring * Random.value * Mathf.PI / 3f;

                for (int i = 0; i < pointsPerRing && index < count; i++, index++)
                {
                    float t = (i + 0.5f) / pointsPerRing;
                    float r = ringRadius * t; // linear spacing in the ring

                    float angle = i * goldenAngle + ringRotation;

                    float x = Mathf.Cos(angle) * r;
                    float y = Mathf.Sin(angle) * r;

                    if (mirrorX) x = -x;
                    if (mirrorY) y = -y;

                    points[index] = new Vector3(center.x + x, center.y + y, center.z);
                }
            }

            return points;
        }

        /// <summary>
        /// Find evenly spaced points on a circle with a random rotation.
        /// </summary>
        /// <param name="center">Center position of the circle.</param>
        /// <param name="radius">Radius of the circle.</param>
        /// <param name="count">Number of points to find; must be non-negative.</param>
        /// <param name="seed">Optional seed for reproducible points without changing Unity's random state.</param>
        /// <returns>Array of positions for each point.</returns>
        public static Vector3[] PointsOnRadius2D(Vector3 center, float radius, int count, int? seed = null)
        {
            var points = new Vector3[count];
            if (count == 0) return points;

            using var randomState = new RandomSeedScope(seed);
            var rotationOffset = Random.value * Mathf.PI * 2f;
            var angleStep = Mathf.PI * 2f / count;

            for (var i = 0; i < count; i++)
            {
                var angle = rotationOffset + i * angleStep;
                points[i] = new Vector3(
                    center.x + Mathf.Cos(angle) * radius,
                    center.y + Mathf.Sin(angle) * radius,
                    center.z);
            }

            return points;
        }

        private readonly struct RandomSeedScope : System.IDisposable
        {
            private readonly Random.State _previousState;
            private readonly bool _restoreState;

            public RandomSeedScope(int? seed)
            {
                _restoreState = seed.HasValue;
                _previousState = _restoreState ? Random.state : default;
                if (_restoreState) Random.InitState(seed.Value);
            }

            public void Dispose()
            {
                if (_restoreState) Random.state = _previousState;
            }
        }
    }
}