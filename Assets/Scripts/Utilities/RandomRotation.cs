using UnityEngine;

namespace Utilities
{
    /// <summary>
    /// Applies a random rotation to the GameObject on start.
    /// Useful for adding visual variety to objects in the scene.
    /// </summary>
    public class RandomRotation : MonoBehaviour
    {
        [Header("Rotation Settings")]
        [Tooltip("Random rotation on X axis (in degrees)")]
        [SerializeField] private bool _randomizeX = false;
        
        [Tooltip("Random rotation on Y axis (in degrees)")]
        [SerializeField] private bool _randomizeY = true;
        
        [Tooltip("Random rotation on Z axis (in degrees)")]
        [SerializeField] private bool _randomizeZ = false;
        
        [Header("Random Range")]
        [Tooltip("Minimum rotation angle (in degrees)")]
        [SerializeField] private float _minAngle = 0f;
        
        [Tooltip("Maximum rotation angle (in degrees)")]
        [SerializeField] private float _maxAngle = 360f;
        
        [Header("Stepped Rotation")]
        [Tooltip("If enabled, rotation snaps to specific intervals (e.g., 50, 100, 150 degrees)")]
        [SerializeField] private bool _useSteps = false;
        
        [Tooltip("Angle interval for stepped rotation (e.g., 50 = rotations at 0, 50, 100, 150, etc.)")]
        [SerializeField] private float _stepAngle = 50f;
        
        [Header("Options")]
        [Tooltip("If true, rotation is applied in Start. If false, applies in Awake.")]
        [SerializeField] private bool _applyOnStart = false;
        
        [Tooltip("If true, uses local rotation instead of world rotation")]
        [SerializeField] private bool _useLocalRotation = false;

        private void Awake()
        {
            if (!_applyOnStart)
            {
                ApplyRandomRotation();
            }
        }

        private void Start()
        {
            if (_applyOnStart)
            {
                ApplyRandomRotation();
            }
        }

        private void ApplyRandomRotation()
        {
            float x = _randomizeX ? GetRandomAngle() : transform.eulerAngles.x;
            float y = _randomizeY ? GetRandomAngle() : transform.eulerAngles.y;
            float z = _randomizeZ ? GetRandomAngle() : transform.eulerAngles.z;
            
            Vector3 randomRotation = new Vector3(x, y, z);
            
            if (_useLocalRotation)
            {
                transform.localRotation = Quaternion.Euler(randomRotation);
            }
            else
            {
                transform.rotation = Quaternion.Euler(randomRotation);
            }
        }
        
        /// <summary>Gets a random angle, either continuous or stepped.</summary>
        private float GetRandomAngle()
        {
            if (_useSteps && _stepAngle > 0)
            {
                // Calculate number of steps in the range
                int minStep = Mathf.FloorToInt(_minAngle / _stepAngle);
                int maxStep = Mathf.CeilToInt(_maxAngle / _stepAngle);
                
                // Pick a random step
                int randomStep = Random.Range(minStep, maxStep + 1);
                
                // Return the angle for that step (snapped to the interval)
                return randomStep * _stepAngle;
            }
            else
            {
                // Standard continuous random rotation
                return Random.Range(_minAngle, _maxAngle);
            }
        }
        
        /// <summary>Manually trigger a random rotation (useful for runtime variety).</summary>
        public void RandomizeRotation()
        {
            ApplyRandomRotation();
        }
    }
}

