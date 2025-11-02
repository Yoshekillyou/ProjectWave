using UnityEngine;

namespace Player
{
    /// <summary>
    /// Manages planet swim mode state transitions and surface detection.
    /// Handles collision ignoring with specific planet colliders when entering/exiting planet.
    /// Player still collides with other objects while swimming.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PlanetSwim : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlanetInfo _planetInfo;
        [Tooltip("If null, will find Planet GameObject and use its colliders")]
        [SerializeField] private GameObject _planetObject;
        
        [Header("Surface Detection")]
        [SerializeField] private float _surfaceDetectionRadius = 2f;
        [Tooltip("Minimum distance from surface required to toggle swim mode (prevents accidental toggles)")]
        [SerializeField] private float _minToggleDistance = 0.5f;
        
        [Header("Transition Gating")]
        [Tooltip("Maximum velocity allowed for safe entry/exit (m/s). Prevents physics glitches during rapid movement.")]
        [SerializeField] private float _maxToggleVelocity = 5f;
        [Tooltip("Cooldown time between toggle attempts (seconds). Prevents rapid toggling.")]
        [SerializeField] private float _toggleCooldown = 0.3f;
        
        [Header("Debug")]
        [SerializeField] private bool _showDebugGizmos = true;

        private Rigidbody _rigidbody;
        private Collider[] _playerColliders;
        private Collider[] _planetColliders;
        private bool _isSwimming = false;
        private bool _initialized = false;
        private float _lastToggleTime = -100f;
        
        /// <summary>True if player is currently in planet swim mode (inside planet).</summary>
        public bool IsSwimming => _isSwimming;

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
            _playerColliders = GetComponentsInChildren<Collider>();
        }

        private void Start()
        {
            // Initialize in Start to avoid Awake order issues and reduce freeze time
            InitializePlanetReferences();
        }

        private void InitializePlanetReferences()
        {
            if (_initialized) return;

            // Find PlanetInfo if not assigned
            if (_planetInfo == null)
            {
                if (_planetObject != null)
                {
                    _planetInfo = _planetObject.GetComponent<PlanetInfo>();
                }
                
                if (_planetInfo == null)
                {
                    _planetInfo = FindFirstObjectByType<PlanetInfo>();
                }
                
                if (_planetInfo == null)
                {
                    Debug.LogError($"PlanetSwim on {gameObject.name}: PlanetInfo not found. Please assign a PlanetInfo component to the Planet GameObject.");
                    return;
                }
            }

            // Find planet GameObject if not assigned
            if (_planetObject == null)
            {
                _planetObject = _planetInfo.gameObject;
            }

            // Cache planet colliders once at startup
            if (_planetObject != null)
            {
                _planetColliders = _planetObject.GetComponentsInChildren<Collider>();
            }

            _initialized = true;
        }

        /// <summary>
        /// Attempts to toggle swim mode. Returns true if toggle was successful.
        /// Includes velocity and cooldown gating for safe transitions.
        /// </summary>
        public bool TryToggleSwimMode()
        {
            // Ensure initialization happens if needed
            if (!_initialized)
            {
                InitializePlanetReferences();
                if (!_initialized || _planetInfo == null)
                {
                    Debug.LogWarning("PlanetSwim: Cannot toggle - PlanetInfo not found. Please assign PlanetInfo to the Planet GameObject.");
                    return false;
                }
            }

            // Cooldown check - prevent rapid toggling
            float timeSinceLastToggle = Time.time - _lastToggleTime;
            if (timeSinceLastToggle < _toggleCooldown)
            {
                if (_showDebugGizmos)
                {
                    Debug.Log($"PlanetSwim: Toggle on cooldown. Wait {_toggleCooldown - timeSinceLastToggle:F2}s");
                }
                return false;
            }

            // Velocity check - require low velocity for safe transition
            float currentVelocity = _rigidbody.linearVelocity.magnitude;
            if (currentVelocity > _maxToggleVelocity)
            {
                if (_showDebugGizmos)
                {
                    Debug.Log($"PlanetSwim: Velocity too high for safe toggle ({currentVelocity:F2} m/s, max: {_maxToggleVelocity} m/s). Slow down first.");
                }
                return false;
            }

            float distanceFromSurface = _planetInfo.GetDistanceFromSurface(transform.position);
            
            if (_isSwimming)
            {
                // Currently swimming - exit if near surface or outside
                // Allow exit if distance is positive (outside) or very close to surface (within toggle distance)
                if (distanceFromSurface < -_minToggleDistance)
                {
                    // Still deep inside, can't exit yet
                    if (_showDebugGizmos)
                    {
                        Debug.Log($"PlanetSwim: Too deep to exit. Distance: {distanceFromSurface:F2}m (need >= -{_minToggleDistance:F2}m)");
                    }
                    return false;
                }
                ExitSwimMode();
                _lastToggleTime = Time.time;
            }
            else
            {
                // Currently outside - enter if close enough to surface
                // Allow entry if distance is negative (inside) or very close to surface (within toggle distance)
                if (distanceFromSurface > _minToggleDistance)
                {
                    // Too far from surface to enter
                    if (_showDebugGizmos)
                    {
                        Debug.Log($"PlanetSwim: Too far from surface to enter. Distance: {distanceFromSurface:F2}m (need <= {_minToggleDistance:F2}m)");
                    }
                    return false;
                }
                EnterSwimMode();
                _lastToggleTime = Time.time;
            }

            return true;
        }

        /// <summary>Checks if player position is currently inside the planet.</summary>
        public bool IsInsidePlanet()
        {
            if (_planetInfo == null) return false;
            return _planetInfo.IsInsidePlanet(transform.position);
        }

        /// <summary>Gets the distance from planet surface (negative = inside, positive = outside).</summary>
        public float GetDistanceFromSurface()
        {
            if (_planetInfo == null) return float.MaxValue;
            return _planetInfo.GetDistanceFromSurface(transform.position);
        }

        private void EnterSwimMode()
        {
            if (_isSwimming) return;
            
            if (!_initialized)
            {
                InitializePlanetReferences();
                if (!_initialized) return;
            }
            
            _isSwimming = true;
            
            // Ignore collisions only with planet's colliders (not the entire layer)
            // This allows player to still collide with other objects
            if (_planetColliders != null && _playerColliders != null)
            {
                foreach (Collider playerCol in _playerColliders)
                {
                    if (playerCol == null) continue;
                    
                    foreach (Collider planetCol in _planetColliders)
                    {
                        if (planetCol == null) continue;
                        Physics.IgnoreCollision(playerCol, planetCol, true);
                    }
                }
            }
            
            Debug.Log($"PlanetSwim: Entered swim mode. Position: {transform.position}");
        }

        private void ExitSwimMode()
        {
            if (!_isSwimming) return;
            
            if (!_initialized)
            {
                InitializePlanetReferences();
                if (!_initialized) return;
            }
            
            _isSwimming = false;
            
            // Re-enable collisions with planet's colliders (safety: always restore even if some references are null)
            if (_planetColliders != null && _playerColliders != null)
            {
                foreach (Collider playerCol in _playerColliders)
                {
                    if (playerCol == null) continue;
                    
                    foreach (Collider planetCol in _planetColliders)
                    {
                        if (planetCol == null) continue;
                        Physics.IgnoreCollision(playerCol, planetCol, false);
                    }
                }
            }
            else
            {
                // Safety fallback: try to restore collisions even if arrays are null
                Debug.LogWarning("PlanetSwim: Collider arrays are null during exit. Attempting to re-initialize.");
                InitializePlanetReferences();
            }
            
            // Ensure rigidbody constraints are restored (if they were modified)
            if (_rigidbody != null)
            {
                _rigidbody.constraints = RigidbodyConstraints.FreezeRotation;
            }
            
            Debug.Log($"PlanetSwim: Exited swim mode. Position: {transform.position}");
        }

        private void OnDrawGizmos()
        {
            if (!_showDebugGizmos || _planetInfo == null) return;
            
            // Draw distance from surface
            float distance = GetDistanceFromSurface();
            Gizmos.color = _isSwimming ? Color.green : Color.red;
            Vector3 surfacePoint = _planetInfo.PlanetCenter + 
                _planetInfo.GetRadialDirection(transform.position) * _planetInfo.PlanetRadius;
            Gizmos.DrawLine(transform.position, surfacePoint);
            
            // Draw toggle detection radius
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, _surfaceDetectionRadius);
        }
    }
}

