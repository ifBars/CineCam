using CineCam.Models;
using CineCam.Models.Playback;
using CineCam.Services;
using CineCam.Services.Cameras;
using CineCam.UI;
using CineCam.Patches; // Add this for CinematicCameraIntegration
using MelonLoader;
#if MONO
using ScheduleOne.DevUtilities;
using ScheduleOne.PlayerScripts;
using ScheduleOne.UI;
using ScheduleOne.Skating;
using ScheduleOne.Interaction;
using ScheduleOne.Vehicles;
using ScheduleOne.Doors;
using ScheduleOne.AvatarFramework.Animation;
#else
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.PlayerScripts;
using Il2CppScheduleOne.UI;
using Il2CppScheduleOne.Skating;
using Il2CppScheduleOne.Vehicles;
using Il2CppScheduleOne.Interaction;
using Il2CppScheduleOne.Doors;
using Il2CppScheduleOne.AvatarFramework.Animation;
#endif
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace CineCam.Managers
{
    /// <summary>
    /// Defines the different camera follow modes
    /// </summary>
    [Flags]
    public enum CameraFollowMode
    {
        None = 0,
        Position = 1,  // Camera follows relative position to target
        Rotation = 2   // Camera rotates to look at target
    }

    public class CinematicCameraManager
    {
        // References
        public readonly PlayerCamera playerCamera;

        // Camera state
        private Vector3 lockedCameraPosition;
        private Quaternion lockedCameraRotation;
        private bool cameraLocked = false;
        private bool playerControlMode = false;
        private CameraMotionController motionController;
        private CameraShotPlaybackController shotPlaybackController;
        private CameraFollowController followController;
        private NpcEyeMovementController npcEyeMovementController;
        private VehicleSkateboardCameraController vehicleSkateboardController;
        private CameraRigManager cameraRigManager;

        // Store the original camera mode to restore it later
        private PlayerCamera.ECameraMode originalCameraMode;
        // Properties
        public bool IsActive => cameraLocked || playerCamera.FreeCamEnabled || playerControlMode;
        public bool IsCameraLocked => cameraLocked;
        public bool IsPlayerControlMode => playerControlMode;
        public bool IsFreeCamEnabled => playerCamera.FreeCamEnabled && !playerControlMode;
        public bool InSequence => shotPlaybackController?.InSequence == true;
        public float TimelineCurrentTime => shotPlaybackController?.TimelineCurrentTime ?? 0f;
        public float TimelineDuration => shotPlaybackController?.TimelineDuration ?? 0f;
        public IReadOnlyList<TimelineMarkerSnapshot> TimelineMarkers => shotPlaybackController?.TimelineMarkers ?? new List<TimelineMarkerSnapshot>();
        public string MultiDisplayStatus => cameraRigManager?.MultiDisplayStatus ?? "Single display";
        public int AvailableDisplayCount => cameraRigManager?.AvailableDisplayCount ?? 1;
        public CameraOutputRole ActiveCameraOutputRole => shotPlaybackController?.ActiveOutputRole ?? CameraOutputRole.Main;
        public bool IsCameraFollowModeActive => followController?.IsActive == true;
        public bool IsPositionFollowActive => followController?.IsPositionActive == true;
        public bool IsRotationFollowActive => followController?.IsRotationActive == true;
        public CameraFollowMode CurrentFollowMode => followController?.CurrentMode ?? CameraFollowMode.None;
        public bool CameraFollowPositionEnabled 
        { 
            get => followController?.PositionEnabled ?? true;
            set
            {
                if (followController != null)
                {
                    followController.PositionEnabled = value;
                }
            }
        }
        public bool CameraFollowRotationEnabled 
        { 
            get => followController?.RotationEnabled ?? true;
            set
            {
                if (followController != null)
                {
                    followController.RotationEnabled = value;
                }
            }
        }
        public float CurrentFOV => motionController.CurrentFov;
        public float FreeCamSpeed
        {
            get => motionController.FreeCamSpeed;
            set => motionController.FreeCamSpeed = value;
        }

        /// <summary>
        /// Creates a new instance of the cinematic camera controller
        /// 
        /// Features:
        /// - Camera bob and sprint FOV changes are automatically disabled when in free-cam mode
        /// - Viewmodel sway effects are suppressed for cleaner cinematic shots
        /// - All effects can be controlled via the "Disable Camera Effects in Free-Cam" preference
        /// </summary>
        public CinematicCameraManager(PlayerCamera playerCamera)
        {
            this.playerCamera = playerCamera;
            originalCameraMode = playerCamera.CameraMode;
            motionController = new CameraMotionController(
                playerCamera,
                () => cameraLocked,
                () => playerControlMode);

            // Initialize the camera shot manager
            CameraShotManager.Initialize();
            shotPlaybackController = new CameraShotPlaybackController(
                playerCamera,
                () =>
                {
                    if (!playerCamera.FreeCamEnabled)
                    {
                        SetCineCamFreeCam(true);
                    }

                    return playerCamera.FreeCamEnabled;
                },
                () => cameraLocked,
                value => cameraLocked = value,
                (position, rotation) =>
                {
                    lockedCameraPosition = position;
                    lockedCameraRotation = rotation;
                });
            followController = new CameraFollowController(
                playerCamera,
                () => playerControlMode,
                () => cameraLocked,
                () => lockedCameraPosition,
                () => lockedCameraRotation,
                (position, rotation) =>
                {
                    lockedCameraPosition = position;
                    lockedCameraRotation = rotation;
                });
            npcEyeMovementController = new NpcEyeMovementController();
            vehicleSkateboardController = new VehicleSkateboardCameraController();
            cameraRigManager = new CameraRigManager(playerCamera);

            // Initialize the input manager
            // InputManager.Initialize();

            Core.Instance.LoggerInstance.Msg("Cinematic camera manager initialized.");
        }

        public void Shutdown(string reason)
        {
            Core.Instance?.LoggerInstance.Msg($"Shutting down CineCam scene runtime: {reason}");

            try
            {
                shotPlaybackController?.Stop();
            }
            catch (System.Exception ex)
            {
                Core.Instance?.LoggerInstance.Warning($"Failed to stop timeline during shutdown: {ex.Message}");
            }

            try
            {
                if (playerControlMode)
                {
                    TogglePlayerControl();
                }
                else if (cameraLocked || playerCamera.FreeCamEnabled)
                {
                    SetCineCamFreeCam(false);
                }
            }
            catch (System.Exception ex)
            {
                Core.Instance?.LoggerInstance.Warning($"Failed to restore camera state during shutdown: {ex.Message}");
            }

            try
            {
                followController?.Disable();
                cameraRigManager?.DestroyAll();
                CinematicCameraIntegration.ForceInactive();
            }
            catch (System.Exception ex)
            {
                Core.Instance?.LoggerInstance.Warning($"Failed to clear camera auxiliaries during shutdown: {ex.Message}");
            }

            cameraLocked = false;
            playerControlMode = false;
        }

        /// <summary>
        /// Process input and update the camera state
        /// </summary>
        public void OnUpdate()
        {
            // Only process input if we're in the game and UI isn't active
            // Check for focused text input fields to determine if we're typing
            bool isTyping = false;
            if (UnityEngine.EventSystems.EventSystem.current != null &&
                UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject != null)
            {
                var inputField = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject.GetComponent<UnityEngine.UI.InputField>();
                isTyping = inputField != null && inputField.isFocused;
            }

            if (isTyping)
                return;

            npcEyeMovementController.Update(playerCamera.FreeCamEnabled);

            shotPlaybackController.Update(Time.deltaTime);

            followController.Update();

            // Check for CinematicCameraIntegration changes
            CinematicCameraIntegration.CheckCinematicStateChange();
        }

        /// <summary>
        /// Find and store references to vehicle/skateboard components
        /// </summary>
        private void FindCameraComponents()
        {
            vehicleSkateboardController.FindComponents();
        }

        /// <summary>
        /// Disable vehicle/skateboard camera components
        /// </summary>
        private void DisableCameraComponents()
        {
            vehicleSkateboardController.DisableCameraComponents();
        }

        /// <summary>
        /// Restore vehicle/skateboard camera components to their original state
        /// </summary>
        private void RestoreCameraComponents()
        {
            vehicleSkateboardController.RestoreCameraComponents();
        }

        public void HandlePlayerInteraction()
        {
            if (!playerControlMode)
            {
                return;
            }

            if (Player.Local == null)
            {
                return;
            }

            // Cast a ray from player position (at eye level) in the direction they're facing
            Vector3 eyePosition = Player.Local.transform.position + new Vector3(0, 0, 0);
            Vector3 forward = Player.Local.transform.forward;

            float interactDistance = 3.0f;

            RaycastHit hit;
            if (Physics.Raycast(eyePosition, forward, out hit, interactDistance))
            {
                // APPROACH 1: Try to find a DoorController directly
                DoorController doorController = hit.collider.GetComponent<DoorController>();
                if (doorController == null)
                {
                    doorController = hit.collider.GetComponentInParent<DoorController>();
                }
                if (doorController == null)
                {
                    doorController = hit.collider.GetComponentInChildren<DoorController>();
                }

                if (doorController != null)
                {
                    Debug.Log($"[CinematicCameraManager] Found DoorController on {doorController.gameObject.name}, door is {(doorController.IsOpen ? "open" : "closed")}");
                    if (!doorController.IsOpen)
                    {
                        doorController.InteriorHandleInteracted();
                    }
                    else
                    {
                        doorController.ExteriorHandleInteracted();
                    }
                    return;
                }

                // APPROACH 2: Find the door through a DoorSensor
                DoorSensor doorSensor = hit.collider.GetComponent<DoorSensor>();
                if (doorSensor == null)
                {
                    doorSensor = hit.collider.GetComponentInParent<DoorSensor>();
                }
                if (doorSensor == null)
                {
                    doorSensor = hit.collider.GetComponentInChildren<DoorSensor>();
                }

                if (doorSensor != null && doorSensor.Door != null)
                {
                    Debug.Log($"[CinematicCameraManager] Found Door through DoorSensor on {doorSensor.gameObject.name}, door is {(doorSensor.Door.IsOpen ? "open" : "closed")}");
                    if (!doorSensor.Door.IsOpen)
                    {
                        doorSensor.Door.InteriorHandleInteracted();
                    }
                    else
                    {
                        doorSensor.Door.ExteriorHandleInteracted();
                    }
                    return;
                }

                // APPROACH 3: Look for InteractableObjects like before as a fallback
                InteractableObject interactable = hit.collider.GetComponent<InteractableObject>();
                if (interactable == null)
                {
                    interactable = hit.collider.GetComponentInParent<InteractableObject>();
                }
                if (interactable == null)
                {
                    InteractableObject[] childInteractables = hit.collider.GetComponentsInChildren<InteractableObject>();
                    if (childInteractables != null && childInteractables.Length > 0)
                    {
                        interactable = childInteractables[0];
                    }
                }

                if (interactable != null)
                {
                    // First hover to show the UI
                    // interactable.Hovered();
                    // Trigger the interaction
                    interactable.StartInteract();
                }
            }
        }

        private string GetObjectPath(Transform transform)
        {
            string path = transform.name;
            Transform current = transform.parent;

            while (current != null)
            {
                path = current.name + "/" + path;
                current = current.parent;
            }

            return path;
        }

        /// <summary>
        /// Disable vehicle/skateboard input
        /// </summary>
        private void DisableVehicleSkateboardInput()
        {
            vehicleSkateboardController.DisableInput();
        }

        /// <summary>
        /// Restore vehicle/skateboard input to original state
        /// </summary>
        private void RestoreVehicleSkateboardInput()
        {
            vehicleSkateboardController.RestoreInput();
        }

        /// <summary>
        /// Disable vehicle HUD components
        /// </summary>
        private void DisableVehicleHUD()
        {
            vehicleSkateboardController.DisableHud();
        }

        /// <summary>
        /// Restore vehicle HUD components
        /// </summary>
        private void RestoreVehicleHUD()
        {
            vehicleSkateboardController.RestoreHud();
        }

        private void StopActiveVehicle()
        {
            vehicleSkateboardController.StopActiveVehicle();
        }

        /// <summary>
        /// Set free camera mode with enhanced control over player visibility
        /// </summary>
        public void SetCineCamFreeCam(bool enable, bool showPlayer = true)
        {
            if (enable)
            {
                // Find vehicle/skateboard camera components
                FindCameraComponents();

                // Store current camera mode and FOV before entering free cam mode
                originalCameraMode = playerCamera.CameraMode;
                motionController.CaptureInitialFov();

                // Disable vehicle/skateboard camera components
                DisableCameraComponents();

                // Disable vehicle/skateboard input when in free cam mode
                DisableVehicleSkateboardInput();

                // Always disable vehicle HUD in free cam mode
                DisableVehicleHUD();

                // Stop vehicle completely when entering cinematic camera mode
                if (vehicleSkateboardController.HasActiveVehicle)
                {
                    StopActiveVehicle();
                }

                // Special handling for vehicle and skateboard modes
                if (originalCameraMode == PlayerCamera.ECameraMode.Vehicle ||
                    originalCameraMode == PlayerCamera.ECameraMode.Skateboard)
                {
                    // Store the current position/rotation before enabling freecam
                    // This helps maintain the vehicle/skateboard camera position
                    lockedCameraPosition = playerCamera.transform.position;
                    lockedCameraRotation = playerCamera.transform.rotation;
                }

                // Disable NPC eye movement when free cam is enabled
                npcEyeMovementController.Disable();

                playerCamera.SetFreeCam(enable);

                // For vehicle/skateboard modes, restore the position after enabling freecam
                if (originalCameraMode == PlayerCamera.ECameraMode.Vehicle ||
                    originalCameraMode == PlayerCamera.ECameraMode.Skateboard)
                {
                    playerCamera.transform.position = lockedCameraPosition;
                    playerCamera.transform.rotation = lockedCameraRotation;
                }

                if (Player.Local != null && showPlayer)
                {
                    Player.Local.SetVisibleToLocalPlayer(true);
                }
                else if (Player.Local != null)
                {
                    Player.Local.SetVisibleToLocalPlayer(false);
                }
                SetHudCanvasEnabled(false);
            }
            else
            {
                playerCamera.SetFreeCam(enable);

                // Restore original camera mode when exiting
                playerCamera.SetCameraMode(originalCameraMode);

                // Restore vehicle/skateboard camera components only if we found them
                RestoreCameraComponents();

                // Restore vehicle/skateboard input only if we found them
                RestoreVehicleSkateboardInput();

                // Only restore vehicle HUD when completely exiting free cam mode
                RestoreVehicleHUD();

                // Restore original FOV when exiting free cam mode
                ResetFOV();

                // Re-enable NPC eye movement when free cam is disabled
                npcEyeMovementController.Restore();

                if (Player.Local != null)
                {
                    Player.Local.SetVisibleToLocalPlayer(false);
                }
                SetHudCanvasEnabled(true);

                // Special case for skateboard/vehicle to ensure everything still works
                if (Player.Local != null && originalCameraMode == PlayerCamera.ECameraMode.Skateboard && Player.Local.IsSkating)
                {
                    // Make sure player visibility is correct for skateboard
                    Player.Local.SetVisibleToLocalPlayer(true);
                }
                else if (Player.Local != null && originalCameraMode == PlayerCamera.ECameraMode.Vehicle && Player.Local.CurrentVehicle != null)
                {
                    // Make sure vehicle camera settings are restored
                    Player.Local.SetVisibleToLocalPlayer(false);
                }

                // Reset state tracking variables
                vehicleSkateboardController.Clear();
            }

            ReconcilePlayerInputState();
        }

        /// <summary>
        /// Toggle between locked and unlocked camera position
        /// </summary>
        public void ToggleCameraLock()
        {
            cameraLocked = !cameraLocked;
            Type playerCameraType = typeof(PlayerCamera);
            PropertyInfo freeCamEnabled = playerCameraType.GetProperty("FreeCamEnabled", BindingFlags.Instance |
                BindingFlags.NonPublic |
                BindingFlags.Public);

            if (cameraLocked)
            {
                // Save current camera position and rotation
                lockedCameraPosition = playerCamera.transform.position;
                lockedCameraRotation = playerCamera.transform.rotation;

                // Make sure player is visible if we're in free cam (don't toggle free cam)
                if (playerCamera.FreeCamEnabled)
                {
                    if (Player.Local != null)
                    {
                        Player.Local.SetVisibleToLocalPlayer(true);
                    }

                    // Set freeCamSpeed to 0 to prevent camera movement
                    playerCamera.FreeCamSpeed = 0f;
                    if (freeCamEnabled != null) freeCamEnabled.SetValue(playerCamera, false);
                }
            }
            else
            {
                if (freeCamEnabled != null) freeCamEnabled.SetValue(playerCamera, true);
                // Use the preference value when unlocking
                playerCamera.FreeCamSpeed = Core.CameraMovementSpeed.Value;
            }

            ReconcilePlayerInputState();
        }

        /// <summary>
        /// Toggle player movement on/off while maintaining free cam view
        /// </summary>
        public void TogglePlayerControl()
        {
            Type playerCameraType = typeof(PlayerCamera);
            PropertyInfo freeCamEnabled = playerCameraType.GetProperty("FreeCamEnabled", BindingFlags.Instance |
                BindingFlags.NonPublic |
                BindingFlags.Public);

            // Store current FOV before toggling modes
            float currentFOV = CurrentFOV;

            playerControlMode = !playerControlMode;

            if (playerControlMode)
            {
                // Special handling for vehicle/skateboard modes
                if (originalCameraMode == PlayerCamera.ECameraMode.Vehicle ||
                    originalCameraMode == PlayerCamera.ECameraMode.Skateboard)
                {
                    // Don't re-enable vehicle/skateboard camera components
                    // We want to keep using freecam view

                    // Re-enable vehicle/skateboard input
                    RestoreVehicleSkateboardInput();

                    // Keep vehicle HUD disabled in player control mode
                    DisableVehicleHUD();

                    // Save current camera position and rotation
                    lockedCameraPosition = playerCamera.transform.position;
                    lockedCameraRotation = playerCamera.transform.rotation;
                    cameraLocked = true;

                    // Freeze the camera by setting speed to 0
                    playerCamera.FreeCamSpeed = 0f;

                    // Keep freecam mode enabled - DO NOT switch back to vehicle camera
                    // Just make sure freecam is properly enabled
                    if (!playerCamera.FreeCamEnabled)
                    {
                        playerCamera.SetFreeCam(true);
                    }

                    // Allow player movement while keeping camera fixed
                    ScheduleOneRuntimeAdapter.SetPlayerCanMove(true);

                    // Make sure the camera stays in position
                    playerCamera.transform.position = lockedCameraPosition;
                    playerCamera.transform.rotation = lockedCameraRotation;
                    playerCamera.SetCanLook(false); // Don't allow looking in vehicle/skateboard modes

                    // Keep player model visible for skateboard (but not for vehicle)
                    if (originalCameraMode == PlayerCamera.ECameraMode.Skateboard)
                    {
                        Player.Local.SetVisibleToLocalPlayer(true);
                    }

                    // Hide HUD in cinematic mode
                    SetHudCanvasEnabled(false);

                    // When enabling player control mode for a vehicle, make sure it's at a complete stop initially
                    if (originalCameraMode == PlayerCamera.ECameraMode.Vehicle && vehicleSkateboardController.HasActiveVehicle)
                    {
                        // Reset vehicle speed and physics state initially
                        StopActiveVehicle();
                    }
                }
                else
                {
                    // Original behavior for default mode
                    lockedCameraPosition = playerCamera.transform.position;
                    lockedCameraRotation = playerCamera.transform.rotation;
                    cameraLocked = true;

                    if (playerCamera.FreeCamEnabled)
                    {
                        playerCamera.FreeCamSpeed = 0f;
                    }
                    else
                    {
                        playerCamera.SetFreeCam(true);
                        playerCamera.FreeCamSpeed = 0f;
                    }

                    ScheduleOneRuntimeAdapter.SetPlayerCanMove(true);
                    playerCamera.transform.position = lockedCameraPosition;
                    playerCamera.transform.rotation = lockedCameraRotation;
                    playerCamera.SetCanLook(true);
                    if (freeCamEnabled != null) freeCamEnabled.SetValue(playerCamera, false);
                    if (Player.Local != null)
                    {
                        Player.Local.SetVisibleToLocalPlayer(true);
                    }
                    SetHudCanvasEnabled(false);
                }
            }
            else
            {
                // When disabling player control mode
                ScheduleOneRuntimeAdapter.SetPlayerCanMove(false);

                // Different handling for vehicle/skateboard modes
                if (originalCameraMode == PlayerCamera.ECameraMode.Vehicle ||
                    originalCameraMode == PlayerCamera.ECameraMode.Skateboard)
                {
                    // Disable vehicle/skateboard camera components to allow free camera movement
                    DisableCameraComponents();

                    // Disable vehicle/skateboard input when in camera mode
                    DisableVehicleSkateboardInput();

                    // Keep vehicle HUD disabled while still in free cam
                    DisableVehicleHUD();

                    // Make sure freecam is properly enabled and not locked
                    if (!playerCamera.FreeCamEnabled)
                    {
                        playerCamera.SetFreeCam(true);
                    }
                    playerCamera.SetCanLook(true);
                }
                else
                {
                    playerCamera.SetCanLook(false);
                    if (freeCamEnabled != null) freeCamEnabled.SetValue(playerCamera, true);
                }

                // Disable camera follow mode when exiting player control
                if (IsCameraFollowModeActive)
                {
                    followController.Disable();
                }

                // Ensure we're at the locked position
                playerCamera.transform.position = lockedCameraPosition;
                playerCamera.transform.rotation = lockedCameraRotation;

                // Restore FOV to what it was before toggling modes
                SetFOV(currentFOV);

                // Keep player model visible
                if (Player.Local != null)
                {
                    Player.Local.SetVisibleToLocalPlayer(true);
                }

                // Keep free cam enabled but allow movement again
                if (playerCamera.FreeCamEnabled)
                {
                    playerCamera.FreeCamSpeed = Core.CameraMovementSpeed.Value;
                }

                // Hide HUD in cinematic mode
                SetHudCanvasEnabled(false);
                cameraLocked = false;
            }

            ReconcilePlayerInputState();
        }

        public void ReconcilePlayerInputState()
        {
            if (playerCamera == null)
            {
                return;
            }

            if (playerControlMode)
            {
                ScheduleOneRuntimeAdapter.SetPlayerCanMove(true);
                ScheduleOneRuntimeAdapter.SetPlayerCanJump(true);

                bool canLook = originalCameraMode != PlayerCamera.ECameraMode.Vehicle &&
                               originalCameraMode != PlayerCamera.ECameraMode.Skateboard;
                playerCamera.SetCanLook(canLook);

                if (playerCamera.FreeCamEnabled)
                {
                    playerCamera.FreeCamSpeed = 0f;
                }

                return;
            }

            if (cameraLocked)
            {
                ScheduleOneRuntimeAdapter.SetPlayerCanMove(false);
                ScheduleOneRuntimeAdapter.SetPlayerCanJump(false);
                playerCamera.SetCanLook(false);

                if (playerCamera.FreeCamEnabled)
                {
                    playerCamera.FreeCamSpeed = 0f;
                }

                return;
            }

            if (playerCamera.FreeCamEnabled)
            {
                ScheduleOneRuntimeAdapter.SetPlayerCanMove(false);
                ScheduleOneRuntimeAdapter.SetPlayerCanJump(false);
                playerCamera.SetCanLook(false);
                playerCamera.FreeCamSpeed = Core.CameraMovementSpeed.Value;
                return;
            }

            ScheduleOneRuntimeAdapter.SetPlayerCanMove(true);
            ScheduleOneRuntimeAdapter.SetPlayerCanJump(true);
            playerCamera.SetCanLook(true);
        }

        private static void SetHudCanvasEnabled(bool enabled)
        {
            try
            {
                if (Singleton<HUD>.InstanceExists && Singleton<HUD>.Instance?.canvas != null)
                {
                    Singleton<HUD>.Instance.canvas.enabled = enabled;
                }
            }
            catch (System.Exception ex)
            {
                Core.Instance?.LoggerInstance.Warning($"Failed to set HUD canvas state: {ex.Message}");
            }
        }

        /// <summary>
        /// Move the camera in the specified direction
        /// </summary>
        public void MoveCamera(Vector3 direction)
        {
            motionController.Move(direction);
        }

        /// <summary>
        /// Adjust the camera FOV in real-time
        /// </summary>
        public void SetFOV(float newFOV)
        {
            motionController.SetFov(newFOV);
        }

        /// <summary>
        /// Reset the camera FOV to the default value
        /// </summary>
        public void ResetFOV()
        {
            motionController.ResetFov();
        }

        /// <summary>
        /// Zoom the camera view using the zoom speed setting
        /// </summary>
        public void ZoomCamera(float zoomAmount)
        {
            motionController.Zoom(zoomAmount);
        }

        /// <summary>
        /// Set the FreeCam speed directly 
        /// </summary>
        public void SetFreeCamSpeed(float speed)
        {
            motionController.SetFreeCamSpeed(speed);
        }

        /// <summary>
        /// Set specific camera follow mode
        /// </summary>
        public void SetCameraFollowMode(CameraFollowMode mode)
        {
            followController.SetMode(mode);
        }

        /// <summary>
        /// Toggle camera follow mode for tracking player movement
        /// </summary>
        public void ToggleCameraFollow()
        {
            followController.Toggle();
        }

        /// <summary>
        /// Handles the escape key input when the camera is active - only called from OnUpdate
        /// </summary>
        public void HandleEscapeInput()
        {
            // If in a sequence, stop it
            if (InSequence)
            {
                shotPlaybackController.StopSequence();
                return;
            }

            // If camera follow mode is enabled, disable it first
            if (IsCameraFollowModeActive)
            {
                ToggleCameraFollow();
                return;
            }

            // If in player control mode, exit that mode
            if (playerControlMode)
            {
                TogglePlayerControl();
                return;
            }

            // If camera is locked, unlock it
            if (cameraLocked)
            {
                ToggleCameraLock();
                return;
            }

            // If in free cam mode, disable it (exit to normal game mode)
            if (playerCamera.FreeCamEnabled)
            {
                SetCineCamFreeCam(false);
            }
        }

        /// <summary>
        /// Save a camera shot with the given name
        /// </summary>
        public void SaveShotWithName(string name)
        {
            shotPlaybackController.SaveShot(name);
            Core.Instance.LoggerInstance.Msg($"Saved camera shot: {name}");
        }

        /// <summary>
        /// Saves a camera shot with the given name and an optional screenshot path.
        /// This is intended to be called from UI panels like ShotPanel.
        /// </summary>
        public void SaveShotWithNameAndOptionalScreenshot(string name, string screenshotPath)
        {
            shotPlaybackController.SaveShot(name, screenshotPath);
        }

        /// <summary>
        /// Quick save the current camera position without a prompt
        /// </summary>
        public void QuickSaveCameraShot()
        {
            shotPlaybackController.QuickSave();
        }

        /// <summary>
        /// Load a camera shot
        /// </summary>
        public void LoadShot(CameraShot shot)
        {
            shotPlaybackController.LoadShot(shot);
        }

        /// <summary>
        /// Toggle camera sequence playback
        /// </summary>
        public void ToggleCameraSequence()
        {
            shotPlaybackController.ToggleSequence();
        }

        public CineTimelineDocument LoadAllSavedShotsAsTimeline(string timelineName = "Imported Saved Shots")
        {
            return shotPlaybackController.LoadAllSavedShotsAsTimeline(timelineName);
        }

        public bool PlayAllSavedShotsAsTimeline()
        {
            return shotPlaybackController.PlayAllSavedShotsAsTimeline();
        }

        public void LoadTimelineDocument(CineTimelineDocument document)
        {
            shotPlaybackController.LoadDocument(document);
        }

        public CineTimelineDocument CreateNewTimeline(string name = "Untitled")
        {
            return shotPlaybackController.CreateNewTimeline(name);
        }

        public CineTimelineDocument LoadSavedTimeline(string name)
        {
            return shotPlaybackController.LoadSavedTimeline(name);
        }

        public IReadOnlyList<string> ListSavedTimelineNames()
        {
            IReadOnlyList<CineTimelineDocument> documents = shotPlaybackController.ListSavedTimelines();
            var names = new List<string>();
            foreach (CineTimelineDocument document in documents)
            {
                if (!string.IsNullOrWhiteSpace(document.Name))
                {
                    names.Add(document.Name);
                }
            }

            return names;
        }

        public void SaveCurrentTimeline()
        {
            shotPlaybackController.SaveCurrentTimeline();
        }

        public void RenameCurrentTimeline(string name)
        {
            shotPlaybackController.RenameCurrentTimeline(name);
        }

        public void PlayTimeline()
        {
            shotPlaybackController.Play();
        }

        public void PauseTimeline()
        {
            shotPlaybackController.Pause();
        }

        public void StopTimeline()
        {
            shotPlaybackController.Stop();
        }

        public void ScrubTimelineTo(float time)
        {
            shotPlaybackController.ScrubTo(time);
        }

        public void StepTimelineFrame(int direction)
        {
            shotPlaybackController.StepFrame(direction);
        }

        public void SetTimelineLoop(bool enabled)
        {
            shotPlaybackController.SetLoop(enabled);
        }

        public void SetTimelinePlaybackSpeed(float speed)
        {
            shotPlaybackController.SetPlaybackSpeed(speed);
        }

        public CameraKeyframe CaptureTimelineKeyframe(float? time = null)
        {
            return shotPlaybackController.CaptureCameraKeyframe(time);
        }

        public CameraKeyframe CaptureTimelineKeyframe(CameraOutputRole role, float? time = null)
        {
            return shotPlaybackController.CaptureCameraKeyframe(role, time);
        }

        public CameraKeyframe AddShotToTimeline(CameraShot shot, float? time = null)
        {
            return shotPlaybackController.AddShotToTimeline(shot, time);
        }

        public DollyPathPoint CaptureDollyPoint(float? time = null)
        {
            return shotPlaybackController.CaptureDollyPoint(time);
        }

        public DollyPathPoint AddShotToDollyPath(CameraShot shot, float? time = null)
        {
            return shotPlaybackController.AddShotToDollyPath(shot, time);
        }

        public void SetDollyPathMode(DollyPathMode mode)
        {
            shotPlaybackController.SetDollyPathMode(mode);
        }

        public void SetActiveCameraOutputRole(CameraOutputRole role)
        {
            shotPlaybackController.SetActiveOutputRole(role);
            cameraRigManager.SetOnlyActive(role);
        }

        public bool DeleteNearestTimelineMarker(out TimelineMarkerSnapshot removedMarker)
        {
            return shotPlaybackController.DeleteNearestTimelineMarker(out removedMarker);
        }

        public bool AttachCurrentCameraToLocalPlayer()
        {
            return shotPlaybackController.AttachCurrentCameraToLocalPlayer();
        }

        public bool AttachCurrentCameraToTransformPath(string transformPath, string displayName = null)
        {
            return shotPlaybackController.AttachCurrentCameraToTransformPath(transformPath, displayName);
        }

        public AnimationActionClip AddLocalPlayerAnimationAction(string clipName, float? startTime = null, float duration = 1f)
        {
            return shotPlaybackController.AddLocalPlayerAnimationAction(clipName, startTime, duration);
        }

        public string AssignCameraRigToDisplay(CameraOutputRole role, int displayIndex)
        {
            return cameraRigManager.AssignRigToDisplay(role, displayIndex);
        }

        /// <summary>
        /// Enables or disables precision mode for fine camera movements
        /// </summary>
        public void SetPrecisionMode(bool enabled)
        {
            motionController.SetPrecisionMode(enabled);
        }

        /// <summary>
        /// Manually set the follow target for advanced cinematic shots
        /// </summary>
        public void SetFollowTarget(Transform target)
        {
            followController.SetTarget(target);
        }

        /// <summary>
        /// Get the current follow target
        /// </summary>
        public Transform GetFollowTarget()
        {
            return followController.GetTarget();
        }

        /// <summary>
        /// Manually adjust the position offset for fine-tuning camera position relative to target
        /// </summary>
        public void AdjustPositionOffset(Vector3 offsetAdjustment)
        {
            followController.AdjustPositionOffset(offsetAdjustment);
        }
    }
}
