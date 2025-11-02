using UnityEngine;

namespace Player
{
    /// <summary>
    /// Provides information about the planet's geometry for surface detection
    /// and distance calculations. Attach to the Planet GameObject.
    /// </summary>
    public class PlanetInfo : MonoBehaviour
    {
        [Header("Planet Configuration")]
        [SerializeField] private float _planetRadius = 50f;
        [Tooltip("If null, uses this transform's position as planet center")]
        [SerializeField] private Transform _planetCenterOverride;

        /// <summary>Gets the planet's radius in world units.</summary>
        public float PlanetRadius => _planetRadius;

        /// <summary>Gets the planet center position in world space.</summary>
        public Vector3 PlanetCenter => _planetCenterOverride != null 
            ? _planetCenterOverride.position 
            : transform.position;

        /// <summary>Checks if a world position is inside the planet volume.</summary>
        public bool IsInsidePlanet(Vector3 worldPosition)
        {
            float distanceFromCenter = Vector3.Distance(worldPosition, PlanetCenter);
            return distanceFromCenter < _planetRadius;
        }

        /// <summary>
        /// Gets the signed distance from the planet surface.
        /// Positive = outside planet, Negative = inside planet.
        /// </summary>
        public float GetDistanceFromSurface(Vector3 worldPosition)
        {
            float distanceFromCenter = Vector3.Distance(worldPosition, PlanetCenter);
            return distanceFromCenter - _planetRadius;
        }

        /// <summary>Gets the radial direction (normalized) from planet center to a position.</summary>
        public Vector3 GetRadialDirection(Vector3 worldPosition)
        {
            Vector3 direction = worldPosition - PlanetCenter;
            if (direction.magnitude < 0.01f)
            {
                // At planet center, return arbitrary direction (should not happen in practice)
                return Vector3.up;
            }
            return direction.normalized;
        }

        private void OnValidate()
        {
            if (_planetRadius <= 0f)
            {
                Debug.LogWarning($"PlanetInfo on {gameObject.name}: Planet radius must be positive. Setting to 50.");
                _planetRadius = 50f;
            }
        }

        private void OnDrawGizmosSelected()
        {
            // Draw planet radius wireframe in editor
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(PlanetCenter, _planetRadius);
            
            // Draw planet center
            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(PlanetCenter, 0.5f);
        }
    }
}

