namespace Instructions
{
    /// <summary>
    /// Session log for implementing Planet Swim ability in Sovereigns Quarrel.
    /// This file documents the step-by-step plan and changes made during development.
    /// </summary>
    internal static class SessionLog
    {
        /*
         * SESSION GOAL
         * ============
         * Implement a gravity-aware "planet swim" ability for Sovereigns Quarrel so the 
         * first-person character can enter the planet's volume and swim through it using 
         * the existing planetary gravity as reference.
         * 
         * DEFINITION OF DONE
         * ==================
         * - Player can toggle into Planet Swim mode at runtime
         * - Seamlessly pass through the surface into the planet
         * - Move freely inside with buoyancy-like controls aligned to the gravity vector field
         * - Maintain stable camera orientation
         * - Exit back to the surface without getting stuck or desynced
         * - Input actions and core scripts compile with no errors
         * - A Main scene demonstrates the feature
         * 
         * ASSUMPTIONS & DEFAULTS
         * ======================
         * - Unity 6000.0.60f1
         * - URP render pipeline
         * - New Input System (InputSystem_Actions asset exists)
         * - Planet is represented by a GameObject named "Planet" (or assigned to SphericalAlignment)
         * - Planet radius determined by collider size or explicit component
         * - Main scene: Assets/Scenes/Main.unity (or SampleScene.unity for now)
         * - Physics: default Unity settings, queries hit triggers enabled
         * - Camera stability uses existing SphericalAlignment when outside, custom handling inside
         * 
         * IMPLEMENTATION PLAN
         * ===================
         * 
         * Phase 1: Input System Setup
         * ---------------------------
         * 1.1. Add new input actions to InputSystem_Actions asset:
         *      - TogglePlanetSwim (Button, Keyboard: F, Gamepad: RightShoulder)
         *      - SwimAscend (Button, Keyboard: Space, Gamepad: ButtonSouth) 
         *      - SwimDescend (Button, Keyboard: LeftControl, Gamepad: ButtonEast)
         * 1.2. Regenerate InputSystem_Actions.cs wrapper
         * 1.3. Update InputActionHandler.cs to expose new inputs
         * 
         * Phase 2: Planet Swim Core Component
         * ----------------------------------
         * 2.1. Create Assets/Scripts/Player/PlanetSwim.cs:
         *      - Manages swim mode state (inside/outside planet)
         *      - Handles surface detection using planet center + radius
         *      - Switches collider detection mode (query triggers when inside)
         *      - Manages physics layer transitions
         *      - Provides IsSwimming property for PlayerController
         * 2.2. Create Assets/Scripts/Player/PlanetSwimController.cs:
         *      - Handles buoyancy-like movement inside planet
         *      - Uses SphericalAlignment to get gravity direction
         *      - Applies swim forces relative to gravity vector
         *      - Speed clamping to prevent tunneling
         *      - Smooth entry/exit transitions
         * 
         * Phase 3: PlayerController Integration
         * --------------------------------------
         * 3.1. Modify PlayerController.cs:
         *      - Add reference to PlanetSwim component
         *      - Disable normal movement/gravity when swimming
         *      - Enable swim controls when in swim mode
         *      - Restore normal controls on exit
         *      - Handle camera stability during transition
         * 
         * Phase 4: Planet Surface Detection
         * -----------------------------------
         * 4.1. Create or locate PlanetInfo component:
         *      - Stores planet center Transform reference
         *      - Stores planet radius (float)
         *      - Helper method: IsInsidePlanet(Vector3 position) -> bool
         *      - Helper method: GetDistanceFromSurface(Vector3 position) -> float
         * 4.2. Integrate with SphericalAlignment for shared planet reference
         * 
         * Phase 5: Camera & Visual Stability
         * -----------------------------------
         * 5.1. Update SphericalAlignment or create CameraStabilizer:
         *      - Prevent camera roll when transitioning inside/outside
         *      - Smooth orientation updates during swim
         *      - Handle edge case at planet core (where radial direction flips)
         * 
         * Phase 6: Scene Setup & Testing
         * -------------------------------
         * 6.1. Ensure Main.unity (or create from SampleScene.unity):
         *      - Planet GameObject with collider (radius ~50 units default)
         *      - Player prefab instantiated on surface
         *      - Assign Planet reference to SphericalAlignment
         * 6.2. Add PlanetSwim component to Player prefab
         * 6.3. Configure PlanetSwimController settings (swim speed, buoyancy force, etc.)
         * 
         * Phase 7: Edge Case Handling
         * ----------------------------
         * 7.1. Prevent soft-locks:
         *      - Auto-exit if stuck in geometry
         *      - Minimum distance from surface check before allowing toggle
         * 7.2. Handle missing planet reference gracefully
         * 7.3. Restore collider states reliably on exit
         * 7.4. Speed clamping to prevent tunneling through walls
         * 
         * ACCEPTANCE TESTS
         * ================
         * 1. Tapping TogglePlanetSwim at surface allows player to pass inside without collision jolts
         *    and immediately switches to swim controls.
         * 2. While inside, SwimAscend/SwimDescend move player relative to local gravity vector, Look 
         *    controls remain smooth, and speed remains capped across radii.
         * 3. Tapping TogglePlanetSwim near inner surface exits back to ground-walk mode with correct 
         *    collider states, gravity, and camera alignment; no stuck states, no console errors.
         * 4. Player can swim through planet core without orientation flipping.
         * 5. Toggling while already inside planet (deep) still works correctly.
         * 
         * OPEN QUESTIONS / BLOCKERS
         * =========================
         * - How is planet radius determined? (Collider bounds, explicit value, component?)
         *   → DEFAULT: Create PlanetInfo component that requires explicit radius assignment
         * - Should swim mode disable all collision or just pass through planet surface?
         *   → DEFAULT: Disable collision with planet layer when inside, keep other collisions
         * - What visual feedback indicates swim mode? (None for now, debug log acceptable)
         *   → DEFAULT: No visual feedback initially, add later if needed
         * - Should swim movement use rigidbody forces or direct position updates?
         *   → DEFAULT: Rigidbody forces for consistency with existing PlayerController
         * 
         * CHANGELOG
         * =========
         * [2025-11-02] Initial session plan created.
         *              - Documented full implementation approach
         *              - Created instruction folder structure
         *              - Defined phases 1-7 with substeps
         *              - Listed acceptance criteria
         * 
         * [2025-11-02] Phase 2, 3, 4: Core components implemented.
         *              - Created PlanetInfo.cs: Provides planet radius and surface detection
         *              - Created PlanetSwim.cs: Manages swim mode state and layer collisions
         *              - Created PlanetSwimController.cs: Handles buoyancy and swim movement
         *              - Updated PlayerController.cs: Integrated swim mode toggle and controls
         *              - Updated InputActionHandler.cs: Added placeholder swim input properties
         *              - Fixed layer collision logic in PlanetSwim
         *              - All scripts compile with no errors
         *              - Git repository initialized (commit pending)
         * 
         * [2025-11-02] Phase 1: Input System Setup completed.
         *              - Fixed expectedControlType for TogglePlanetSwim, SwimAscend, SwimDescend to "Button"
         *              - Added gamepad bindings: RightShoulder (TogglePlanetSwim), ButtonSouth (SwimAscend), ButtonEast (SwimDescend)
         *              - Enabled input reading in InputActionHandler.cs (uncommented lines 69-71)
         *              - All code files now fully configured and ready
         * 
         * REMAINING SETUP (Unity Editor required):
         *              - Phase 6: Setup scene with Planet GameObject and PlanetInfo component
         *              - Phase 6: Configure PlanetSwim component on Player (assign PlanetInfo reference)
         *              - Test swim mode entry/exit and movement
         * 
         * [2025-11-02] Bug fixes: Collision and performance issues resolved.
         *              - FIXED: Player no longer phases through all objects when swimming
         *                Changed from layer-based collision ignoring to specific collider ignoring
         *                Only planet colliders are ignored, player still collides with other objects
         *              - FIXED: Removed 20-second freeze on Play mode
         *                Moved initialization from Awake to Start to avoid order issues
         *                Added initialization caching to prevent repeated FindObject calls
         *                Cached planet colliders at startup instead of finding them each time
         *              - Optimized: Planet references initialized once and cached
         *              - Changed: Removed PlanetLayerMask field (now uses specific collider references)
         */
    }
}

