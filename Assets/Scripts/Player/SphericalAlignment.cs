using UnityEngine;

namespace Player
{
    /// <summary>
    /// Aligns character orientation to stay upright relative to a spherical planet.
    /// Prevents roll/yaw drift during movement across curved surfaces.
    /// </summary>
    public class SphericalAlignment : MonoBehaviour
    {
        [Header("Planet Reference")]
        [SerializeField] private Transform _planetCenter;
        
        [Header("Alignment Settings")]
        [SerializeField] private float _alignmentSpeed = 2f; // Slower alignment
        [SerializeField] private float _updateInterval = 0.1f; // Update less frequently
        [SerializeField] private float _maxAlignmentDistance = 0.5f; // Only align if difference is significant
        
        [Header("Camera Roll Prevention")]
        [Tooltip("Distance from planet center (as % of radius) where roll prevention becomes active")]
        [SerializeField] private float _rollPreventionRadiusPercent = 0.05f; // 5% of radius
        [Tooltip("Strength of roll prevention near core (0 = disabled, 1 = full freeze)")]
        [SerializeField] private float _rollPreventionStrength = 0.9f;
        
        private float _lastUpdateTime = 0f;
        private float _planetRadius = 50f; // Cached for roll prevention calculation

        private void Awake()
        {
            if (_planetCenter == null)
            {
                Debug.LogWarning("SphericalAlignment: Planet center not assigned. Searching for GameObject named 'Planet'.");
                var planet = GameObject.Find("Planet");
                if (planet != null)
                {
                    _planetCenter = planet.transform;
                }
                else
                {
                    Debug.LogError("SphericalAlignment: No planet center found. Cannot align to sphere.");
                }
            }
            
            // Cache planet radius from PlanetInfo if available
            var planetInfo = FindFirstObjectByType<PlanetInfo>();
            if (planetInfo != null)
            {
                _planetRadius = planetInfo.PlanetRadius;
            }
        }

        private void LateUpdate()
        {
            // Only update alignment every _updateInterval seconds to reduce jitter
            if (Time.time - _lastUpdateTime < _updateInterval) return;
            _lastUpdateTime = Time.time;
            
            if (_planetCenter == null) return;

            // Calculate radial vector from planet center to character
            Vector3 radialDirection = (transform.position - _planetCenter.position).normalized;
            
            if (radialDirection.magnitude < 0.01f) return;

            // Only adjust pitch/roll, preserve yaw (horizontal rotation)
            Quaternion currentRot = transform.rotation;
            Vector3 currentUp = currentRot * Vector3.up;
            
            // Only align if the up vectors are significantly different
            float angleDifference = Vector3.Angle(currentUp, radialDirection);
            if (angleDifference < _maxAlignmentDistance) return; // Already aligned enough
            
            Vector3 currentForward = currentRot * Vector3.forward;
            
            // Build target rotation maintaining forward direction
            Vector3 targetUp = radialDirection;
            Vector3 targetRight = Vector3.Cross(targetUp, currentForward).normalized;
            Vector3 newForward = Vector3.Cross(targetRight, targetUp).normalized;
            
            Quaternion targetRot = Quaternion.LookRotation(newForward, targetUp);
            
            // Prevent camera roll near planet core (where radial direction becomes unstable)
            float distanceFromCenter = radialDirection.magnitude > 0.01f ? 
                Vector3.Distance(transform.position, _planetCenter.position) : 0f;
            float rollPreventionRadius = _planetRadius * _rollPreventionRadiusPercent;
            
            if (distanceFromCenter < rollPreventionRadius && _rollPreventionStrength > 0f)
            {
                // Near core - prevent roll accumulation by extracting and clamping roll component
                Vector3 euler = targetRot.eulerAngles;
                
                // Zero out roll (Z-axis rotation) and blend with current roll
                float currentRoll = currentRot.eulerAngles.z;
                if (currentRoll > 180f) currentRoll -= 360f; // Normalize to -180 to 180
                
                float targetRoll = 0f; // Target zero roll
                float blendedRoll = Mathf.Lerp(currentRoll, targetRoll, _rollPreventionStrength);
                
                // Apply blended roll prevention
                targetRot = Quaternion.Euler(euler.x, euler.y, blendedRoll);
            }
            
            // Very slowly interpolate to prevent jitter during movement
            transform.rotation = Quaternion.Slerp(
                currentRot, 
                targetRot, 
                _alignmentSpeed * _updateInterval
            );
        }

        /// <summary>Gets the radial direction (up vector for character).</summary>
        public Vector3 GetRadialDirection()
        {
            if (_planetCenter == null) return Vector3.up;
            Vector3 radial = (transform.position - _planetCenter.position).normalized;
            return radial.magnitude > 0.01f ? radial : Vector3.up;
        }

        /// <summary>Gets a reference to the planet center transform.</summary>
        public Transform GetPlanetCenter() => _planetCenter;
    }
}
