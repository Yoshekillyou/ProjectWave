using UnityEngine;

namespace Player
{
    /// <summary>
    /// Handles buoyancy-like movement controls when swimming inside the planet.
    /// Movement is relative to the local gravity vector from SphericalAlignment.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(PlanetSwim))]
    [RequireComponent(typeof(SphericalAlignment))]
    public class PlanetSwimController : MonoBehaviour
    {
        [Header("Swim Movement")]
        [SerializeField] private float _swimSpeed = 8f;
        [SerializeField] private float _swimAcceleration = 50f;
        [SerializeField] private float _maxSwimVelocity = 15f;
        [SerializeField] private float _swimSprintMultiplier = 1.5f;
        [SerializeField] private float _maxSwimSprintVelocity = 22f;
        
        [Header("Transition Smoothing")]
        [Tooltip("Duration in seconds for velocity blending when entering/exiting swim mode")]
        [SerializeField] private float _transitionBlendDuration = 0.2f;
        
        [Header("Buoyancy")]
        [SerializeField] private float _buoyancyForce = 5f;
        [Tooltip("Distance from planet center where buoyancy reverses (0 = always toward center)")]
        [SerializeField] private float _neutralBuoyancyRadius = 0f;
        
        [Header("Vertical Swim Controls")]
        [SerializeField] private float _ascendSpeed = 6f;
        [SerializeField] private float _descendSpeed = 6f;
        
        [Header("Damping")]
        [SerializeField] private float _swimDamping = 2f;
        
        [Header("Planet Boundary")]
        [Tooltip("Maximum distance from planet center allowed while swimming (relative to planet radius). 1.0 = exactly at surface, 1.5 = 50% beyond surface")]
        [SerializeField] private float _maxSwimDistanceMultiplier = 1.1f;
        [Tooltip("Force applied to pull player back toward planet when beyond max distance")]
        [SerializeField] private float _boundaryRestoreForce = 50f;
        [Tooltip("Auto-exit swim mode if player moves beyond this distance (0 = disabled)")]
        [SerializeField] private float _autoExitDistanceMultiplier = 2f;
        
        private Rigidbody _rigidbody;
        private PlanetSwim _planetSwim;
        private SphericalAlignment _alignment;
        private PlanetInfo _planetInfo;
        private Vector3 _cachedGravityDirection = Vector3.up; // Fallback for core traversal
        private bool _isSprinting = false;
        private float _targetMaxVelocity = 15f;
        private float _currentMaxVelocity = 15f;
        private bool _wasSwimmingLastFrame = false;

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
            _planetSwim = GetComponent<PlanetSwim>();
            _alignment = GetComponent<SphericalAlignment>();
        }

        private void Start()
        {
            // PlanetInfo should be found via PlanetSwim's reference or in scene
            // We'll access it through reflection or find it directly
            _planetInfo = FindFirstObjectByType<PlanetInfo>();
            if (_planetInfo == null)
            {
                Debug.LogWarning($"PlanetSwimController on {gameObject.name}: PlanetInfo not found in scene. Planet swim may not work correctly.");
            }
        }

        private void FixedUpdate()
        {
            bool isSwimming = _planetSwim.IsSwimming;
            
            // Handle transition state changes
            if (isSwimming && !_wasSwimmingLastFrame)
            {
                // Just entered swim mode - initialize transition
                _currentMaxVelocity = _rigidbody.linearVelocity.magnitude;
            }
            else if (!isSwimming && _wasSwimmingLastFrame)
            {
                // Just exited swim mode - clear swim velocity to prevent carry-over
                Vector3 swimVelocity = _rigidbody.linearVelocity;
                float swimSpeed = swimVelocity.magnitude;
                if (swimSpeed > 0.1f)
                {
                    // Dampen swim velocity smoothly
                    _rigidbody.linearVelocity = swimVelocity * 0.5f;
                }
            }
            
            _wasSwimmingLastFrame = isSwimming;
            
            if (!isSwimming)
            {
                // Smooth transition of max velocity when exiting
                SmoothVelocityTransition();
                return;
            }

            // Update target max velocity based on sprint state
            _targetMaxVelocity = _isSprinting ? _maxSwimSprintVelocity : _maxSwimVelocity;
            SmoothVelocityTransition();

            ApplyBuoyancy();
            HandleSwimMovement();
            EnforcePlanetBoundary();
            ClampSwimVelocity();
        }
        
        private void SmoothVelocityTransition()
        {
            // Smoothly blend target max velocity during transitions
            float blendSpeed = Time.fixedDeltaTime / Mathf.Max(_transitionBlendDuration, 0.01f);
            _currentMaxVelocity = Mathf.Lerp(_currentMaxVelocity, _targetMaxVelocity, blendSpeed);
        }

        private void ApplyBuoyancy()
        {
            if (_planetInfo == null)
            {
                Debug.LogWarning("PlanetSwimController: PlanetInfo is null. Buoyancy disabled.");
                return;
            }

            Vector3 radialDirection = GetRadialDirectionSafe();
            float distanceFromCenter = Vector3.Distance(transform.position, _planetInfo.PlanetCenter);
            
            // Safety check: prevent divide-by-zero at planet center
            if (distanceFromCenter < 0.1f)
            {
                // At or very near center - use cached direction
                radialDirection = _cachedGravityDirection;
            }
            else
            {
                // Cache valid direction for next frame
                _cachedGravityDirection = radialDirection;
            }
            float maxAllowedDistance = _planetInfo.PlanetRadius * _maxSwimDistanceMultiplier;
            
            // Calculate buoyancy direction
            // If inside neutral radius, push toward center (sink)
            // If outside neutral radius, push away from center (float)
            Vector3 buoyancyDirection;
            if (_neutralBuoyancyRadius > 0f && distanceFromCenter < _neutralBuoyancyRadius)
            {
                // Below neutral point - float up (away from center)
                buoyancyDirection = radialDirection;
            }
            else
            {
                // Above neutral point - sink down (toward center)
                buoyancyDirection = -radialDirection;
            }
            
            // Reduce or prevent buoyancy if it would push player beyond boundary
            float buoyancyMultiplier = 1f;
            if (Vector3.Dot(buoyancyDirection, radialDirection) > 0.5f) // Moving away from center
            {
                // Near or at boundary - prevent/reduce upward buoyancy
                if (distanceFromCenter >= maxAllowedDistance * 0.9f)
                {
                    float boundaryProximity = (distanceFromCenter / maxAllowedDistance);
                    buoyancyMultiplier = Mathf.Clamp01(1f - (boundaryProximity - 0.9f) * 10f); // Rapidly reduce as approaching boundary
                }
            }
            
            // Apply buoyancy force
            _rigidbody.AddForce(buoyancyDirection * _buoyancyForce * buoyancyMultiplier, ForceMode.Acceleration);
        }

        private void HandleSwimMovement()
        {
            // This will be called from PlayerController when swim input is received
            // For now, just apply damping
            _rigidbody.linearDamping = _swimDamping;
        }

        /// <summary>
        /// Applies horizontal swim movement (forward/back/left/right relative to gravity).
        /// </summary>
        /// <param name="moveInput">Normalized movement input (x = horizontal, y = forward)</param>
        /// <param name="isSprinting">Whether sprint modifier should be applied</param>
        public void ApplySwimMovement(Vector2 moveInput, bool isSprinting = false)
        {
            if (!_planetSwim.IsSwimming) return;
            if (_planetInfo == null)
            {
                Debug.LogWarning("PlanetSwimController: PlanetInfo is null. Swim movement disabled.");
                return;
            }

            _isSprinting = isSprinting;
            Vector3 radialDirection = GetRadialDirectionSafe();
            
            // Build local coordinate system: up = radial, forward = transform.forward projected onto tangent plane
            Vector3 localUp = radialDirection;
            Vector3 forward = transform.forward;
            Vector3 right = transform.right;
            
            // Project forward/right onto plane perpendicular to radial direction
            Vector3 tangentForward = Vector3.ProjectOnPlane(forward, localUp).normalized;
            Vector3 tangentRight = Vector3.ProjectOnPlane(right, localUp).normalized;
            
            // If projections are too small, use camera forward/right fallback
            if (tangentForward.magnitude < 0.1f)
            {
                tangentForward = Vector3.Cross(tangentRight, localUp).normalized;
            }
            if (tangentRight.magnitude < 0.1f)
            {
                tangentRight = Vector3.Cross(localUp, tangentForward).normalized;
            }
            
            // Calculate movement direction in tangent plane
            Vector3 moveDirection = (tangentForward * moveInput.y + tangentRight * moveInput.x).normalized;
            
            // Apply sprint multiplier to speed
            float currentSpeed = _swimSpeed;
            if (isSprinting)
            {
                currentSpeed *= _swimSprintMultiplier;
            }
            
            // Apply force
            float forceMagnitude = currentSpeed * _swimAcceleration;
            _rigidbody.AddForce(moveDirection * forceMagnitude, ForceMode.Force);
        }
        
        /// <summary>
        /// Gets radial direction with safety fallback for planet center traversal.
        /// </summary>
        private Vector3 GetRadialDirectionSafe()
        {
            if (_planetInfo == null) return _cachedGravityDirection;
            
            Vector3 radialDirection = _planetInfo.GetRadialDirection(transform.position);
            
            // Safety: if direction is invalid (near center), use cached or alignment fallback
            if (radialDirection.magnitude < 0.1f)
            {
                if (_alignment != null)
                {
                    radialDirection = _alignment.GetRadialDirection();
                    if (radialDirection.magnitude > 0.1f)
                    {
                        _cachedGravityDirection = radialDirection;
                        return radialDirection;
                    }
                }
                return _cachedGravityDirection;
            }
            
            // Cache valid direction
            _cachedGravityDirection = radialDirection;
            return radialDirection;
        }

        /// <summary>
        /// Applies vertical swim movement (ascend relative to gravity = away from planet center).
        /// </summary>
        /// <param name="isSprinting">Whether sprint modifier should be applied</param>
        public void ApplyAscend(bool isSprinting = false)
        {
            if (!_planetSwim.IsSwimming) return;
            if (_planetInfo == null) return;
            
            _isSprinting = isSprinting;

            // Check if already at or beyond boundary - reduce or prevent ascend
            float distanceFromCenter = Vector3.Distance(transform.position, _planetInfo.PlanetCenter);
            float maxAllowedDistance = _planetInfo.PlanetRadius * _maxSwimDistanceMultiplier;
            
            if (distanceFromCenter >= maxAllowedDistance)
            {
                // At or beyond boundary - don't allow ascending further
                return;
            }
            
            // Reduce ascend force as approaching boundary
            float boundaryProximity = (distanceFromCenter / maxAllowedDistance);
            float ascendMultiplier = Mathf.Clamp01(1f - boundaryProximity * 0.8f); // Reduce force when near boundary
            
            // Apply sprint multiplier
            float currentAscendSpeed = _ascendSpeed;
            if (isSprinting)
            {
                currentAscendSpeed *= _swimSprintMultiplier;
            }
            
            Vector3 radialDirection = GetRadialDirectionSafe();
            _rigidbody.AddForce(radialDirection * currentAscendSpeed * _swimAcceleration * ascendMultiplier, ForceMode.Force);
        }

        /// <summary>
        /// Applies vertical swim movement (descend relative to gravity = toward planet center).
        /// </summary>
        /// <param name="isSprinting">Whether sprint modifier should be applied</param>
        public void ApplyDescend(bool isSprinting = false)
        {
            if (!_planetSwim.IsSwimming) return;
            if (_planetInfo == null) return;

            _isSprinting = isSprinting;
            
            // Apply sprint multiplier
            float currentDescendSpeed = _descendSpeed;
            if (isSprinting)
            {
                currentDescendSpeed *= _swimSprintMultiplier;
            }

            Vector3 radialDirection = GetRadialDirectionSafe();
            _rigidbody.AddForce(-radialDirection * currentDescendSpeed * _swimAcceleration, ForceMode.Force);
        }

        private void EnforcePlanetBoundary()
        {
            if (_planetInfo == null)
            {
                Debug.LogWarning("PlanetSwimController: PlanetInfo is null. Boundary enforcement disabled.");
                return;
            }

            float distanceFromCenter = Vector3.Distance(transform.position, _planetInfo.PlanetCenter);
            float maxAllowedDistance = _planetInfo.PlanetRadius * _maxSwimDistanceMultiplier;
            
            // If player has moved beyond the allowed boundary
            if (distanceFromCenter > maxAllowedDistance)
            {
                // Apply restoring force toward planet center
                Vector3 radialDirection = _planetInfo.GetRadialDirection(transform.position);
                float overshoot = distanceFromCenter - maxAllowedDistance;
                
                // Stronger force the further out they go
                float restoreForceMagnitude = _boundaryRestoreForce * (1f + overshoot);
                _rigidbody.AddForce(-radialDirection * restoreForceMagnitude, ForceMode.Acceleration);
                
                // Clamp velocity component that's moving away from planet
                Vector3 radialVelocity = Vector3.Project(_rigidbody.linearVelocity, radialDirection);
                if (Vector3.Dot(radialVelocity, radialDirection) > 0)
                {
                    // Moving away from center - strongly resist this velocity
                    // Remove most of the outward radial velocity
                    Vector3 tangentialVelocity = _rigidbody.linearVelocity - radialVelocity;
                    _rigidbody.linearVelocity = tangentialVelocity + radialVelocity * 0.1f; // Keep only 10% of outward velocity
                }
                
                // Optional: Auto-exit swim mode if way too far
                if (_autoExitDistanceMultiplier > 0f)
                {
                    float autoExitDistance = _planetInfo.PlanetRadius * _autoExitDistanceMultiplier;
                    if (distanceFromCenter > autoExitDistance)
                    {
                        Debug.Log($"PlanetSwimController: Player too far from planet ({distanceFromCenter:F2}m), auto-exiting swim mode.");
                        _planetSwim.TryToggleSwimMode();
                    }
                }
            }
        }

        private void ClampSwimVelocity()
        {
            Vector3 velocity = _rigidbody.linearVelocity;
            float currentMaxVel = _isSprinting ? _maxSwimSprintVelocity : _currentMaxVelocity;
            
            if (velocity.magnitude > currentMaxVel)
            {
                Vector3 excessVelocity = velocity - velocity.normalized * currentMaxVel;
                _rigidbody.AddForce(-excessVelocity * _swimDamping * 2f, ForceMode.Acceleration);
            }
        }
    }
}

