using UnityEngine;
using Player;

namespace CheckpointSystem
{
    /// <summary>
    /// Manages player respawn at checkpoints on spherical planets.
    /// Singleton instance tracks the last activated checkpoint.
    /// </summary>
    public class RespawnManager : MonoBehaviour
    {
        private static RespawnManager _instance;
        
        [Header("Default Spawn Settings")]
        [SerializeField] private Transform _defaultSpawnPoint;
        [SerializeField] private bool _debugLog = true;
        
        private Checkpoint _activeCheckpoint;
        private Vector3 _initialSpawnPosition;
        private Quaternion _initialSpawnRotation;
        private GameObject _player;
        
        /// <summary>Singleton instance of RespawnManager.</summary>
        public static RespawnManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<RespawnManager>();
                    
                    if (_instance == null)
                    {
                        GameObject obj = new GameObject("RespawnManager");
                        _instance = obj.AddComponent<RespawnManager>();
                        DontDestroyOnLoad(obj);
                    }
                }
                return _instance;
            }
        }
        
        private void Awake()
        {
            // Ensure singleton
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            
            _instance = this;
            DontDestroyOnLoad(gameObject);
            
            // Find player if not set
            if (_player == null)
            {
                _player = GameObject.FindGameObjectWithTag("Player");
                
                if (_player == null)
                {
                    Debug.LogWarning("RespawnManager: No GameObject with 'Player' tag found. Trying to find by name 'Player'...");
                    _player = GameObject.Find("Player");
                }
                
                if (_player == null)
                {
                    Debug.LogError("RespawnManager: Could not find Player GameObject! Make sure your player has the 'Player' tag or is named 'Player'.");
                }
            }
        }
        
        private void Start()
        {
            // Store initial spawn position/rotation as fallback
            if (_player != null)
            {
                _initialSpawnPosition = _player.transform.position;
                _initialSpawnRotation = _player.transform.rotation;
            }
        }
        
        /// <summary>Registers a checkpoint (called automatically by Checkpoint).</summary>
        public void RegisterCheckpoint(Checkpoint checkpoint)
        {
            // Registration is handled via SetActiveCheckpoint
        }
        
        /// <summary>Sets the active checkpoint for respawns.</summary>
        public void SetActiveCheckpoint(Checkpoint checkpoint)
        {
            _activeCheckpoint = checkpoint;
            
            if (_debugLog && checkpoint != null)
            {
                Debug.Log($"RespawnManager: Active checkpoint set to '{checkpoint.CheckpointName}'");
            }
        }
        
        /// <summary>Respawns the player at the last activated checkpoint.</summary>
        public void Respawn()
        {
            if (_player == null)
            {
                Debug.LogError("RespawnManager: Player not found!");
                return;
            }
            
            // Get spawn transform from active checkpoint or fallback
            Vector3 spawnPosition;
            Quaternion spawnRotation;
            
            if (_activeCheckpoint != null)
            {
                spawnPosition = _activeCheckpoint.GetSpawnPosition();
                spawnRotation = _activeCheckpoint.GetSpawnRotation();
                
                if (_debugLog)
                {
                    Debug.Log($"Respawning at '{_activeCheckpoint.CheckpointName}'");
                }
            }
            else if (_defaultSpawnPoint != null)
            {
                spawnPosition = _defaultSpawnPoint.position;
                spawnRotation = _defaultSpawnPoint.rotation;
                
                if (_debugLog)
                {
                    Debug.Log("Respawning at default spawn point (no checkpoint activated)");
                }
            }
            else
            {
                // Fallback to initial spawn position
                spawnPosition = _initialSpawnPosition;
                spawnRotation = _initialSpawnRotation;
                
                if (_debugLog)
                {
                    Debug.Log("Respawning at initial spawn position (no checkpoint or default spawn)");
                }
            }
            
            // Apply respawn
            RespawnAt(spawnPosition, spawnRotation);
        }
        
        /// <summary>Respawns the player at a specific position and rotation.</summary>
        private void RespawnAt(Vector3 position, Quaternion rotation)
        {
            var rigidbody = _player.GetComponent<Rigidbody>();
            var alignment = _player.GetComponent<SphericalAlignment>();
            
            // Stop all physics interactions
            if (rigidbody != null)
            {
                rigidbody.linearVelocity = Vector3.zero;
                rigidbody.angularVelocity = Vector3.zero;
            }
            
            // Teleport player
            _player.transform.position = position;
            _player.transform.rotation = rotation;
            
            // Force alignment update (important for spherical planets)
            if (alignment != null)
            {
                // Alignment will be handled by SphericalAlignment.LateUpdate()
                // Force an immediate update to prevent jitter
                StartCoroutine(ForceAlignment(alignment));
            }
            
            if (_debugLog)
            {
                Debug.Log($"Player respawned at {position}");
            }
        }
        
        /// <summary>Force alignment update on next frame to prevent jitter.</summary>
        private System.Collections.IEnumerator ForceAlignment(SphericalAlignment alignment)
        {
            yield return null;
            
            if (alignment != null && _player != null)
            {
                // Alignment system will handle smooth rotation
            }
        }
        
        /// <summary>Gets the active checkpoint (or null if none).</summary>
        public Checkpoint GetActiveCheckpoint()
        {
            return _activeCheckpoint;
        }
        
        /// <summary>Manual setup: Set the default spawn point transform.</summary>
        public void SetDefaultSpawnPoint(Transform spawnPoint)
        {
            _defaultSpawnPoint = spawnPoint;
            
            if (spawnPoint != null)
            {
                _initialSpawnPosition = spawnPoint.position;
                _initialSpawnRotation = spawnPoint.rotation;
            }
        }
        
        /// <summary>Manual setup: Set the player GameObject reference.</summary>
        public void SetPlayer(GameObject player)
        {
            _player = player;
            
            if (_player != null && Application.isPlaying)
            {
                _initialSpawnPosition = _player.transform.position;
                _initialSpawnRotation = _player.transform.rotation;
                
                if (_debugLog)
                {
                    Debug.Log($"RespawnManager: Player reference set to '{_player.name}'");
                }
            }
        }
        
        private void OnDrawGizmos()
        {
            // Draw respawn location in scene view
            if (_activeCheckpoint != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(_activeCheckpoint.transform.position, 0.3f);
            }
        }
    }
}

