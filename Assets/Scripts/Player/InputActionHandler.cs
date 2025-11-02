using UnityEngine;

namespace Player
{
    /// <summary>
    /// Wraps InputSystem_Actions for easy access to player inputs.
    /// Provides normalized movement vector and look delta.
    /// </summary>
    public class InputActionHandler : MonoBehaviour
    {
        private InputSystem_Actions1 _inputActions;

        /// <summary>Normalized movement input (WASD/gamepad stick).</summary>
        public Vector2 MoveInput { get; private set; }
        
        /// <summary>Look input delta (mouse/right stick).</summary>
        public Vector2 LookInput { get; private set; }
        
        /// <summary>Jump button pressed this frame.</summary>
        public bool JumpPressed { get; private set; }
        
        /// <summary>Sprint button held.</summary>
        public bool SprintPressed { get; private set; }
        
        /// <summary>Respawn button pressed this frame.</summary>
        public bool RespawnPressed { get; private set; }
        
        /// <summary>Toggle Planet Swim mode button pressed this frame.</summary>
        public bool TogglePlanetSwimPressed { get; private set; }
        
        /// <summary>Swim ascend button held.</summary>
        public bool SwimAscendPressed { get; private set; }
        
        /// <summary>Swim descend button held.</summary>
        public bool SwimDescendPressed { get; private set; }

        private void Awake()
        {
            _inputActions = new InputSystem_Actions1();
        }

        private void OnEnable()
        {
            _inputActions.Enable();
        }

        private void OnDisable()
        {
            if (_inputActions != null)
            {
                _inputActions.Disable();
            }
        }

        private void Update()
        {
            if (_inputActions == null) return;
            
            // Read all inputs directly each frame to avoid event callback issues
            MoveInput = _inputActions.Player.Move.ReadValue<Vector2>();
            LookInput = _inputActions.Player.Look.ReadValue<Vector2>();
            SprintPressed = _inputActions.Player.Sprint.ReadValue<float>() > 0.5f;
            
            // Jump and Respawn are checked per frame
            JumpPressed = _inputActions.Player.Jump.WasPressedThisFrame();
            RespawnPressed = _inputActions.Player.Respawn.WasPressedThisFrame();
            
            // Planet Swim inputs
            TogglePlanetSwimPressed = _inputActions.Player.TogglePlanetSwim.WasPressedThisFrame();
            SwimAscendPressed = _inputActions.Player.SwimAscend.ReadValue<float>() > 0.5f;
            SwimDescendPressed = _inputActions.Player.SwimDescend.ReadValue<float>() > 0.5f;
        }
    }
}
