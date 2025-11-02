using UnityEngine;

namespace CheckpointSystem
{
    /// <summary>
    /// Represents a spawn point checkpoint on a spherical planet.
    /// Activates when player enters trigger zone and provides respawn position.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(MeshRenderer))]
    public class Checkpoint : MonoBehaviour
    {
        [Header("Checkpoint Settings")]
        [SerializeField] private string _checkpointName = "Checkpoint";
        [SerializeField] private Color _activeColor = Color.green;
        [SerializeField] private Color _inactiveColor = Color.blue;
        
        [Header("Visual Feedback")]
        [SerializeField] private bool _useParticleEffect = false;
        // Note: _animationSpeed reserved for future animation effects
        // [SerializeField] private float _animationSpeed = 2f;
        
        private bool _isActive = false;
        private MeshRenderer _meshRenderer;
        private Material _material;
        private Collider _triggerCollider;
        
        /// <summary>Whether this checkpoint has been activated by the player.</summary>
        public bool IsActive => _isActive;
        
        /// <summary>The name identifier for this checkpoint.</summary>
        public string CheckpointName => _checkpointName;
        
        /// <summary>Gets the spawn position (radially outward from planet center).</summary>
        public Vector3 GetSpawnPosition()
        {
            // Position checkpoint slightly above surface to avoid clipping
            return transform.position + transform.up * 0.1f;
        }
        
        /// <summary>Gets the spawn rotation aligned to planet normal.</summary>
        public Quaternion GetSpawnRotation()
        {
            // Rotation is already aligned to planet surface by transform.up
            return transform.rotation;
        }
        
        private void Awake()
        {
            _meshRenderer = GetComponent<MeshRenderer>();
            _triggerCollider = GetComponent<Collider>();
            
            if (_triggerCollider == null)
            {
                Debug.LogError($"Checkpoint '{_checkpointName}' requires a Collider component!");
                return;
            }
            
            // Ensure collider is set to trigger
            if (!_triggerCollider.isTrigger)
            {
                Debug.LogWarning($"Checkpoint '{_checkpointName}' collider should be set to IsTrigger = true.");
                _triggerCollider.isTrigger = true;
            }
            
            // Create material instance for color changes
            if (_meshRenderer != null)
            {
                _material = new Material(_meshRenderer.sharedMaterial);
                _meshRenderer.material = _material;
            }
            
            // Set initial inactive color
            SetVisualState(false);
        }
        
        private void OnTriggerEnter(Collider other)
        {
            // Only activate if touched by player
            if (other.CompareTag("Player"))
            {
                ActivateCheckpoint();
            }
        }
        
        /// <summary>Activates this checkpoint and registers it with RespawnManager.</summary>
        public void ActivateCheckpoint()
        {
            if (_isActive) return; // Already activated
            
            _isActive = true;
            SetVisualState(true);
            
            Debug.Log($"Checkpoint '{_checkpointName}' activated!");
            
            // Register with RespawnManager
            var respawnManager = RespawnManager.Instance;
            if (respawnManager != null)
            {
                respawnManager.SetActiveCheckpoint(this);
            }
            else
            {
                Debug.LogWarning("RespawnManager instance not found. Checkpoint activated but won't be used for respawn.");
            }
        }
        
        /// <summary>Sets the active state of this checkpoint.</summary>
        public void SetActiveState(bool isActive)
        {
            _isActive = isActive;
            SetVisualState(isActive);
        }
        
        private void SetVisualState(bool isActive)
        {
            if (_material != null)
            {
                _material.color = isActive ? _activeColor : _inactiveColor;
            }
            
            // Optional: Add particle effect or other visual feedback here
            if (_useParticleEffect && isActive)
            {
                // TODO: Add particle system for activation effect
            }
        }
        
        /// <summary>Gets the radial direction (planet surface normal) for this checkpoint.</summary>
        public Vector3 GetRadialDirection()
        {
            return transform.up.normalized;
        }
        
        private void OnDrawGizmos()
        {
            // Draw gizmo visualization in scene view
            Gizmos.color = _isActive ? _activeColor : _inactiveColor;
            Gizmos.DrawWireSphere(transform.position, 0.5f);
            
            // Draw arrow showing spawn direction
            Gizmos.DrawRay(transform.position, transform.up * 1f);
        }
    }
}

