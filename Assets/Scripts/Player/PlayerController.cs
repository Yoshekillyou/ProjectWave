using UnityEngine;

namespace Player
{
    /// <summary>
    /// Controls first-person movement on a spherical surface.
    /// Moves tangentially to the sphere and handles jump input.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(SphericalAlignment))]
    [RequireComponent(typeof(InputActionHandler))]
    [RequireComponent(typeof(PlanetSwim))]
    [RequireComponent(typeof(PlanetSwimController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Camera Settings")]
        [SerializeField] private float _mouseSensitivity = 2f;
        
        [Header("Movement Settings")]
        [SerializeField] private float _moveSpeed = 5f;
        [SerializeField] private float _jumpForce = 7f;
        [SerializeField] private float _sprintMultiplier = 1.5f;
        [SerializeField] private float _gravityStrength = 30f;
        [SerializeField] private float _airborneGravityMultiplier = 0.3f; // Reduce gravity when jumping
        [SerializeField] private float _forceApplicationHeight = -0.8f; // Apply force below center
        [SerializeField] private float _maxWalkVelocity = 12f; // Target velocity when walking
        [SerializeField] private float _maxSprintVelocity = 20f; // Target velocity when sprinting
        [SerializeField] private float _maxAirborneVelocity = 12f; // Target velocity when jumping/airborne
        [SerializeField] private float _jumpCooldown = 0.1f; // Delay between jumps
        [SerializeField] private float _velocityDamping = 3f; // How hard to resist going over max velocity
        [SerializeField] private float _idleDamping = 2f; // Damping when not moving (lower = preserves momentum longer)
        [SerializeField] private float _movingDamping = 0.5f; // Damping when moving
        
        [Header("Ground Detection")]
        [SerializeField] private float _groundCheckDistance = 0.5f;
        [SerializeField] private LayerMask _groundLayer = 1;
        
        [Header("Debug")]
        [SerializeField] private bool _showVelocityDisplay = true;
        
        private Rigidbody _rigidbody;
        private SphericalAlignment _alignment;
        private InputActionHandler _input;
        private PlanetSwim _planetSwim;
        private PlanetSwimController _swimController;
        private Camera _playerCamera;
        private Transform _cameraTransform;
        
        private bool _isGrounded;
        private float _verticalRotation = 0f;
        private float _lastJumpTime = -100f;
        
        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
            _alignment = GetComponent<SphericalAlignment>();
            _input = GetComponent<InputActionHandler>();
            _planetSwim = GetComponent<PlanetSwim>();
            _swimController = GetComponent<PlanetSwimController>();
            
            // Freeze rotation - SphericalAlignment will handle all rotation
            _rigidbody.constraints = RigidbodyConstraints.FreezeRotation;
            
            _playerCamera = GetComponentInChildren<Camera>();
            if (_playerCamera == null)
            {
                GameObject cameraObj = new GameObject("PlayerCamera");
                cameraObj.transform.SetParent(transform);
                cameraObj.transform.localPosition = Vector3.up * 1.5f;
                _playerCamera = cameraObj.AddComponent<Camera>();
            }
            _cameraTransform = _playerCamera.transform;
            
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void FixedUpdate()
        {
            // Handle swim mode toggle
            HandlePlanetSwimToggle();
            
            if (_planetSwim.IsSwimming)
            {
                // In swim mode - handle swim movement
                HandleSwimMovement();
                // Swim controller handles its own physics in FixedUpdate
            }
            else
            {
                // Normal walking mode
                ApplyGravity();
                CheckGrounded();
                HandleMovement();
                ClampVelocity(); // Prevent flying off at high speeds
            }
        }
        
        private void Update()
        {
            HandleLook(); // Look always works regardless of mode
            HandlePlanetSwimInput(); // Check swim inputs in Update for responsiveness
            HandleJump(); // Check jump in Update to catch input reliably
            HandleRespawn(); // Check respawn input
        }

        private void HandlePlanetSwimToggle()
        {
            if (_input.TogglePlanetSwimPressed)
            {
                _planetSwim.TryToggleSwimMode();
            }
        }

        private void HandlePlanetSwimInput()
        {
            if (!_planetSwim.IsSwimming) return;

            bool isSprinting = _input.SprintPressed;

            // Apply swim movement controls with sprint support
            Vector2 moveInput = _input.MoveInput;
            if (moveInput.magnitude > 0.01f)
            {
                _swimController.ApplySwimMovement(moveInput, isSprinting);
            }

            // Apply vertical swim controls with sprint support
            if (_input.SwimAscendPressed)
            {
                _swimController.ApplyAscend(isSprinting);
            }
            if (_input.SwimDescendPressed)
            {
                _swimController.ApplyDescend(isSprinting);
            }
        }

        private void HandleSwimMovement()
        {
            // Movement is handled in HandlePlanetSwimInput via PlanetSwimController
            // This method exists for clarity and potential future expansion
        }

        private void ApplyGravity()
        {
            Vector3 radialDirection = _alignment.GetRadialDirection();
            
            // Apply less gravity when airborne to allow higher jumps
            float gravityMultiplier = _isGrounded ? 1f : _airborneGravityMultiplier;
            _rigidbody.AddForce(-radialDirection * _gravityStrength * gravityMultiplier, ForceMode.Acceleration);
        }

        private void CheckGrounded()
        {
            Vector3 position = transform.position;
            Vector3 radialDirection = _alignment.GetRadialDirection();
            
            // Cast downward along radial direction to check if grounded
            // Start from slightly below center to avoid hitting own capsule
            Vector3 startPosition = position - radialDirection * 0.3f;
            RaycastHit hit;
            float checkDistance = _groundCheckDistance + 0.8f; // Check further down
            _isGrounded = Physics.Raycast(startPosition, -radialDirection, out hit, checkDistance, _groundLayer);
            
            // Debug: show in console if not grounded when jumping
            if (_input.JumpPressed && !_isGrounded)
            {
                Debug.Log($"Not grounded. Dist: {checkDistance}, Hit: {hit.collider?.name ?? "None"}");
            }
        }

        private void HandleMovement()
        {
            Vector2 moveInput = _input.MoveInput;
            
            if (moveInput.magnitude < 0.01f)
            {
                // Reduce damping when idle to preserve landing velocity
                _rigidbody.linearDamping = _idleDamping;
                return;
            }

            // TODO: Re-enable ground check once character spawns properly
            // if (!_isGrounded) return;
            
            _rigidbody.linearDamping = _movingDamping;
            
            Vector3 forward = transform.forward;
            Vector3 right = transform.right;
            
            Vector3 moveDirection = (forward * moveInput.y + right * moveInput.x).normalized;
            
            float speed = _moveSpeed;
            if (_input.SprintPressed)
            {
                speed *= _sprintMultiplier;
            }
            
            // Apply force at bottom of capsule to prevent top from "falling over"
            // Don't set velocity directly, just add to existing velocity
            Vector3 forcePosition = transform.position + Vector3.up * _forceApplicationHeight;
            _rigidbody.AddForceAtPosition(moveDirection * speed * 20f, forcePosition, ForceMode.Force);
        }

        private void HandleLook()
        {
            Vector2 lookInput = _input.LookInput;
            
            if (lookInput.magnitude < 0.01f) return;

            float mouseX = lookInput.x * _mouseSensitivity;
            float mouseY = lookInput.y * _mouseSensitivity;

            // Rotate character body horizontally ONLY (preserve SphericalAlignment's up adjustment)
            float yRotation = mouseX * Time.deltaTime;
            transform.Rotate(0, yRotation, 0, Space.Self);
            
            // Rotate camera vertically
            _verticalRotation -= mouseY * Time.deltaTime;
            _verticalRotation = Mathf.Clamp(_verticalRotation, -80f, 80f);
            
            _cameraTransform.localRotation = Quaternion.Euler(_verticalRotation, 0, 0);
        }

        private void HandleJump()
        {
            // Only allow jump if grounded and enough time has passed
            if (_input.JumpPressed && _isGrounded && Time.time - _lastJumpTime > _jumpCooldown)
            {
                // Jump in radial direction - preserve horizontal velocity (clamped to walk speed)
                Vector3 radialDirection = _alignment.GetRadialDirection();
                Vector3 currentVelocity = _rigidbody.linearVelocity;
                
                // Separate radial (up) and horizontal (tangent to sphere) components
                Vector3 radialVelocity = Vector3.Project(currentVelocity, radialDirection);
                Vector3 horizontalVelocity = currentVelocity - radialVelocity;
                
                // Clamp horizontal velocity to walk speed so sprint doesn't boost jump
                if (horizontalVelocity.magnitude > _maxWalkVelocity)
                {
                    horizontalVelocity = horizontalVelocity.normalized * _maxWalkVelocity;
                }
                
                // Only modify the radial component, keep horizontal velocity
                Vector3 newRadialVelocity = radialDirection * _jumpForce;
                
                // Set velocity: horizontal at walk speed, radial with jump force
                _rigidbody.linearVelocity = horizontalVelocity + newRadialVelocity;
                
                _lastJumpTime = Time.time;
            }
        }
        
        private void ClampVelocity()
        {
            // Use damping to prevent character from escaping sphere (softer than hard clamping)
            float maxVelocity;
            if (_isGrounded)
            {
                // Use sprint or walk velocity when on ground
                maxVelocity = _input.SprintPressed ? _maxSprintVelocity : _maxWalkVelocity;
            }
            else
            {
                // Use separate airborne velocity when jumping
                maxVelocity = _maxAirborneVelocity;
            }
            
            Vector3 velocity = _rigidbody.linearVelocity;
            if (velocity.magnitude > maxVelocity)
            {
                // Apply resistive force instead of hard clamping for smoother feel
                Vector3 excessVelocity = velocity - velocity.normalized * maxVelocity;
                _rigidbody.AddForce(-excessVelocity * _velocityDamping, ForceMode.Acceleration);
            }
        }
        
        private void HandleRespawn()
        {
            if (_input.RespawnPressed)
            {
                var respawnManager = CheckpointSystem.RespawnManager.Instance;
                if (respawnManager != null)
                {
                    respawnManager.Respawn();
                }
                else
                {
                    Debug.LogError("RespawnManager instance not found!");
                }
            }
        }
        
        /// <summary>Simulates player death for testing purposes.</summary>
        public void Die()
        {
            var respawnManager = CheckpointSystem.RespawnManager.Instance;
            if (respawnManager != null)
            {
                respawnManager.Respawn();
            }
        }
        
        private void OnGUI()
        {
            if (!_showVelocityDisplay) return;
            
            Vector3 velocity = _rigidbody.linearVelocity;
            float speed = velocity.magnitude;
            
            // Draw velocity display in top-left corner
            GUI.Label(new Rect(10, 10, 400, 20), 
                $"Velocity: {speed:F2} m/s | Speed: {speed:F1}", 
                new GUIStyle(GUI.skin.label) { fontSize = 14, normal = { textColor = Color.white } });
            
            GUI.Label(new Rect(10, 30, 400, 20), 
                $"Grounded: {_isGrounded} | Sprint: {_input.SprintPressed} | Swimming: {_planetSwim.IsSwimming}", 
                new GUIStyle(GUI.skin.label) { fontSize = 14, normal = { textColor = Color.white } });
            
            // Show respawn hint
            GUI.Label(new Rect(10, 50, 400, 20), 
                $"Press R to Respawn", 
                new GUIStyle(GUI.skin.label) { fontSize = 12, normal = { textColor = Color.yellow } });
            
            // Show swim mode hint
            if (_planetSwim != null && !_planetSwim.IsSwimming)
            {
                float dist = _planetSwim.GetDistanceFromSurface();
                if (dist < 2f && dist > -2f)
                {
                    GUI.Label(new Rect(10, 70, 400, 20), 
                        $"Press F to enter Planet Swim mode (dist: {dist:F1}m)", 
                        new GUIStyle(GUI.skin.label) { fontSize = 12, normal = { textColor = Color.cyan } });
                }
            }
        }
    }
}
