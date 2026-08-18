using CineCam.Managers;
using CineCam.UI;
using CineCam.Configuration;
using CineCam.Services;
using CineCam.Services.Smoke;
using MelonLoader;
using System;
using CineCam;
#if MONO
using ScheduleOne.DevUtilities;
using ScheduleOne.PlayerScripts;
#else
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.PlayerScripts;
#endif
using UnityEngine;
using HarmonyLib;
using UnityEngine.SceneManagement;

[assembly: MelonInfo(typeof(CineCam.Core), "CineCam", VersionInfo.VERSION_STRING, "Bars", null)]
[assembly: MelonGame("TVGS", "Schedule I")]

namespace CineCam
{
    [HarmonyPatch]
    public class PlayerCameraPatches
    {
        // Patch for player camera initialization
        [HarmonyPatch(typeof(PlayerCamera), "Awake")]
        [HarmonyPostfix]
        public static void OnPlayerCameraAwake(PlayerCamera __instance)
        {
            try
            {
                if (Core.Instance != null)
                {
                    Core.Instance.LoggerInstance.Msg("PlayerCamera Awake detected via Harmony patch!");
                    Core.Instance.OnPlayerCameraInitialized(__instance);
                    
#if MONO
                    Core.Instance.EnsureMonoUpdateHelper();
#endif
                }
                else
                {
                    MelonLogger.Msg("PlayerCamera Awake detected but Core instance is null");
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error in PlayerCamera Awake patch: {ex.Message}");
            }
        }
    }

    // Helper class to ensure Update is called in Mono
    public class UpdateHelper : MonoBehaviour
    {
        public Core CoreInstance;

        void Update()
        {
            if (CoreInstance != null)
            {
                CoreInstance.MonoUpdate();
            }
        }
    }

    public class Core : MelonMod
    {
        public static Core Instance { get; private set; }
        public CinematicCameraManager CameraManager { get; private set; }
        public static CineCamSettings Settings { get; private set; }
        public static MelonPreferences_Category CameraSettings => Settings?.Category;
        public static MelonPreferences_Entry<float> CameraMovementSpeed => Settings?.CameraMovementSpeed;
        public static MelonPreferences_Entry<bool> ShowControlsOnStartup => Settings?.ShowControlsOnStartup;
        public static MelonPreferences_Entry<float> CameraFollowSmoothness => Settings?.CameraFollowSmoothness;
        public static MelonPreferences_Entry<bool> ShowGridOverlay => Settings?.ShowGridOverlay;
        public static MelonPreferences_Entry<float> DefaultFov => Settings?.DefaultFov;
        public static MelonPreferences_Entry<float> CameraZoomSpeed => Settings?.CameraZoomSpeed;
        public static MelonPreferences_Entry<bool> DisableNPCEyeMovement => Settings?.DisableNPCEyeMovement;
        public static MelonPreferences_Entry<bool> DisableCameraEffectsInFreeCam => Settings?.DisableCameraEffectsInFreeCam;
        private TimeScaleController _timeScaleController;
        private bool _isWaitingForPlayer;
        private float _playerCheckTimer;
        private const float PlayerCheckInterval = 0.5f; // How often to check for player existence
        private const float PlayerCheckTimeout = 60f;
        private float _playerCheckElapsed;
        private bool _hasLoggedCameraControls;
        private EditorUI _editorUi;
        private bool _editorUiInitialized;
        private static Texture2D _gridTexture;
        private static bool _gridInitialized;
#if MONO
        private bool _hasLoggedMonoUpdate;
#endif
        private bool _isGameplaySceneActive;
        private string _currentSceneName = string.Empty;
        private CineCamSmokeTestRunner _smokeTestRunner;
        private EditorInputLockService _editorInputLockService;
#if MONO
        private bool _monoUpdateHelperCreated;
#endif

        public override void OnInitializeMelon()
        {
            try
            {
                Instance = this;
                InitializePreferences();
                Services.InputManager.Initialize();
                CameraShotManager.Initialize();
                _timeScaleController = new TimeScaleController();
                _editorInputLockService = new EditorInputLockService(LoggerInstance);

                _editorUi = new EditorUI(ShowControlsOnStartup.Value);
                _editorUiInitialized = true;
                _smokeTestRunner = CineCamSmokeTestRunner.TryCreate(this, LoggerInstance);

                LoggerInstance.Msg($"CineCam v{VersionInfo.Version} initialized.");
            }
            catch (Exception ex)
            {
                LoggerInstance.Error($"Failed to initialize CineCam: {ex.Message}\nStack trace: {ex.StackTrace}");
            }
        }

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
#if MONO
            LoggerInstance.Msg($"OnSceneWasLoaded called in Mono runtime - Scene: {sceneName}, buildIndex: {buildIndex}");
#endif
            _currentSceneName = sceneName ?? string.Empty;
            _playerCheckTimer = 0f;
            _playerCheckElapsed = 0f;
            bool isGameplayScene = IsGameplayScene(_currentSceneName);
            _editorUi?.UpdateCameraStatus(CameraManager, LoggerInstance);
            LoggerInstance.Msg($"Loaded scene: {sceneName}");

            if (!isGameplayScene)
            {
                DeactivateSceneCameraRuntime($"scene '{_currentSceneName}' loaded");
                return;
            }

            if (CameraManager != null)
            {
                DeactivateCurrentCameraManager($"gameplay scene '{_currentSceneName}' loaded");
            }

            _isGameplaySceneActive = true;
            _isWaitingForPlayer = true;
            LoggerInstance.Msg("Starting to wait for player to spawn...");
#if MONO
            LoggerInstance.Msg($"_isWaitingForPlayer set to: {_isWaitingForPlayer}");
#endif
        }

        public override void OnUpdate()
        {
            try
            {
                // In IL2CPP, we use the normal OnUpdate from MelonLoader
                Services.InputManager.UpdateKeyStates();
                _smokeTestRunner?.Update();
                RunCameraUpdateLoop();
            }
            catch (Exception ex)
            {
                LoggerInstance.Error($"Error in OnUpdate: {ex.Message}");
            }
        }

        private void RunCameraUpdateLoop()
        {
            UpdatePendingPlayerSpawn();
            HandleEscapeInput();

            if (!HandleEditorToggle())
            {
                UpdateEditorInputLock();
                return;
            }

            UpdateEditorInputLock();

            if (!CanUseSceneCameraRuntime() || CameraManager == null) return;
            if (!ShouldLockPlayerForEditor())
            {
                HandleCameraControls();
            }

            CameraManager.OnUpdate();
            RefreshEditorCameraStatus();
            LogCameraControlsOnce();
        }

        private void UpdatePendingPlayerSpawn()
        {
            if (!_isWaitingForPlayer || !CanUseSceneCameraRuntime())
            {
                return;
            }

            _playerCheckTimer += Time.deltaTime;
            _playerCheckElapsed += Time.deltaTime;

            if (_playerCheckTimer < PlayerCheckInterval)
            {
                return;
            }

            _playerCheckTimer = 0f;
            CheckForPlayerSpawn();

            if (_playerCheckElapsed > PlayerCheckTimeout)
            {
                LoggerInstance.Error($"Timed out waiting for player after {PlayerCheckTimeout} seconds");
                _isWaitingForPlayer = false;
            }
        }

        private void HandleEscapeInput()
        {
            if (CanUseSceneCameraRuntime() && Input.GetKeyDown(KeyCode.Escape) && CameraManager is { IsActive: true })
            {
                CameraManager.HandleEscapeInput();
            }
        }

        private bool HandleEditorToggle()
        {
            if (!Input.GetKeyDown(KeyCode.F1))
            {
                return true;
            }

            if (!_editorUiInitialized)
            {
                LoggerInstance.Error("EditorUI not initialized yet");
                return false;
            }

            bool shouldShow = !_editorUi.ShowUI;
            SetEditorVisibility(shouldShow);

            if (_editorUi.ShowUI)
            {
                _editorUi.UpdateCameraStatus(CameraManager, LoggerInstance);
            }

            return true;
        }

        private void SetEditorVisibility(bool visible)
        {
            if (!_editorUiInitialized || _editorUi == null)
            {
                return;
            }

            if (visible && !_editorUi.IsCreated)
            {
                _editorUi.CreateUI(LoggerInstance);
            }

            _editorUi.ShowUI = visible;
            UpdateEditorInputLock();
        }

        private bool ShouldLockPlayerForEditor()
        {
            return CanUseSceneCameraRuntime() &&
                   _editorUiInitialized &&
                   _editorUi != null &&
                   _editorUi.IsCreated &&
                   _editorUi.ShowUI;
        }

        private void UpdateEditorInputLock()
        {
            bool wasLocked = _editorInputLockService?.IsLocked == true;
            bool shouldLock = ShouldLockPlayerForEditor();

            if (shouldLock)
            {
                _editorInputLockService?.Update(true);
                return;
            }

            bool cameraManagerOwnsInputState = CameraManager?.IsActive == true;
            _editorInputLockService?.Release(!cameraManagerOwnsInputState);

            if (wasLocked && !shouldLock)
            {
                CameraManager?.ReconcilePlayerInputState();
            }
        }

        private void RefreshEditorCameraStatus()
        {
            if (_editorUiInitialized && _editorUi.ShowUI && _editorUi.IsCreated)
            {
                _editorUi.UpdateCameraStatus(CameraManager, LoggerInstance);
            }
        }

        private void LogCameraControlsOnce()
        {
            if (_hasLoggedCameraControls)
            {
                return;
            }

            LoggerInstance.Msg("Camera controls are now active:");
            LoggerInstance.Msg("F1 - Open camera editor UI");
            LoggerInstance.Msg("F2 - Toggle free camera mode");
            LoggerInstance.Msg("F5 - Toggle camera lock");
            LoggerInstance.Msg("F6 - Toggle player control");
            LoggerInstance.Msg("F7 - Toggle camera follow");
            LoggerInstance.Msg("F8 - Toggle time freeze");
            LoggerInstance.Msg("G - Toggle grid overlay");
            LoggerInstance.Msg("PageUp/PageDown - Zoom camera");
            _hasLoggedCameraControls = true;
        }

        public override void OnGUI()
        {
            // Draw grid overlay if enabled
            if (CanUseSceneCameraRuntime() && ShowGridOverlay.Value && CameraManager != null && CameraManager.IsActive)
            {
                DrawGridOverlay();
            }
        }

        private void DrawGridOverlay()
        {
            if (!_gridInitialized)
            {
                InitializeGridTexture();
            }

            if (_gridTexture != null)
            {
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _gridTexture, ScaleMode.StretchToFill);
            }
        }

        private void InitializeGridTexture()
        {
            try
            {
                int size = 512;
                _gridTexture = new Texture2D(size, size);
                _gridTexture.filterMode = FilterMode.Bilinear;

                Color[] colors = new Color[size * size];
                for (int i = 0; i < colors.Length; i++)
                {
                    colors[i] = new Color(1, 1, 1, 0);
                }

                for (int x = 0; x < size; x++)
                {
                    for (int y = 0; y < size; y++)
                    {
                        if (y == size / 3 || y == 2 * size / 3)
                        {
                            colors[y * size + x] = new Color(1, 1, 1, 0.5f);
                        }
                        else if (x == size / 3 || x == 2 * size / 3)
                        {
                            colors[y * size + x] = new Color(1, 1, 1, 0.5f);
                        }
                    }
                }

                _gridTexture.SetPixels(colors);
                _gridTexture.Apply();
                _gridInitialized = true;
            }
            catch (Exception ex)
            {
                LoggerInstance.Error($"Failed to initialize grid texture: {ex.Message}");
            }
        }

        private void CheckForPlayerSpawn()
        {
#if MONO
            LoggerInstance.Msg($"CheckForPlayerSpawn - PlayerSingleton<PlayerCamera>.InstanceExists: {PlayerSingleton<PlayerCamera>.InstanceExists}");
#endif
            if (!CanUseSceneCameraRuntime() || !PlayerSingleton<PlayerCamera>.InstanceExists) return;
            
            PlayerCamera playerCamera = PlayerSingleton<PlayerCamera>.Instance;
#if MONO
            LoggerInstance.Msg($"CheckForPlayerSpawn - playerCamera: {(playerCamera != null ? "not null" : "null")}");
            if (playerCamera != null)
            {
                LoggerInstance.Msg($"CheckForPlayerSpawn - playerCamera.transform: {(playerCamera.transform != null ? "not null" : "null")}");
                LoggerInstance.Msg($"CheckForPlayerSpawn - playerCamera.Camera: {(playerCamera.Camera != null ? "not null" : "null")}");
            }
#endif
            if (playerCamera == null || playerCamera.transform == null || playerCamera.Camera == null) return;
            TryInitializeCameraManager(playerCamera, "spawn check");
        }

        private bool TryInitializeCameraManager(PlayerCamera playerCamera, string source)
        {
            try
            {
                if (playerCamera == null)
                {
                    LoggerInstance.Error("PlayerCamera instance is null");
                    return false;
                }

                if (playerCamera.transform == null || playerCamera.Camera == null)
                {
                    LoggerInstance.Warning($"Cannot initialize camera manager from {source}: camera references are not valid.");
                    return false;
                }

                if (CameraManager != null && CameraManager.playerCamera == playerCamera)
                {
                    _isWaitingForPlayer = false;
                    return true;
                }

                if (!CanUseSceneCameraRuntime())
                {
                    LoggerInstance.Warning($"Skipping camera manager initialization from {source}: scene '{_currentSceneName}' does not support CineCam freecam.");
                    return false;
                }

                EnsureDefaultFov(playerCamera);

                CameraManager = new CinematicCameraManager(playerCamera);
                LoggerInstance.Msg($"Cinematic camera system ready via {source}");

                if (_editorUiInitialized && _editorUi.ShowUI && !_editorUi.IsCreated)
                {
                    _editorUi.CreateUI(LoggerInstance);
                }

                _isWaitingForPlayer = false;
                return true;
            }
            catch (Exception ex)
            {
                LoggerInstance.Error($"Failed to initialize camera manager from {source}: {ex.Message}\nStack trace: {ex.StackTrace}");
                _isWaitingForPlayer = false;
                return false;
            }
        }

        private static void EnsureDefaultFov(PlayerCamera playerCamera)
        {
            if (DefaultFov.Value <= 0)
            {
                DefaultFov.Value = playerCamera.Camera.fieldOfView;
                MelonPreferences.Save();
            }

            float currentFov = playerCamera.Camera.fieldOfView;
            if (currentFov > 0 && (DefaultFov.Value <= 0 || DefaultFov.Value > 120))
            {
                DefaultFov.Value = currentFov;
                MelonPreferences.Save();
            }
        }

        void ToggleTimeFreeze()
        {
            bool isFrozen = _timeScaleController.ToggleFreeze();
            LoggerInstance.Msg(isFrozen ? "Time frozen" : "Time unfrozen");
        }

        private void HandleCameraControls()
        {
            if (!CanUseSceneCameraRuntime() || CameraManager == null)
                return;

            if (IsTextInputFocused())
                return;

            if (CameraManager.IsPlayerControlMode && Input.GetKeyDown(KeyCode.E))
            {
                CameraManager.HandlePlayerInteraction();
            }


            if (Input.GetKeyDown(KeyCode.F2))
            {
                if (CameraManager.IsPlayerControlMode) CameraManager.TogglePlayerControl();
                CameraManager.SetCineCamFreeCam(!CameraManager.IsActive);
            }

            if (Input.GetKeyDown(KeyCode.F8))
            {
                ToggleTimeFreeze();
            }

            if (CameraManager.IsActive)
            {
                if (Input.GetKeyDown(KeyCode.F5) && !CameraManager.IsPlayerControlMode)
                {
                    CameraManager.ToggleCameraLock();
                }

                if (Input.GetKeyDown(KeyCode.F6))
                {
                    CameraManager.TogglePlayerControl();
                }

                if (Input.GetKeyDown(KeyCode.F7))
                {
                    CameraManager.ToggleCameraFollow();
                }

                if (Input.GetKeyDown(KeyCode.G))
                {
                    ShowGridOverlay.Value = !ShowGridOverlay.Value;
                }

                if (Input.GetKey(KeyCode.PageUp))
                {
                    CameraManager.ZoomCamera(CameraZoomSpeed.Value);
                }
                else if (Input.GetKey(KeyCode.PageDown))
                {
                    CameraManager.ZoomCamera(-CameraZoomSpeed.Value);
                }

                if (CameraManager.IsFreeCamEnabled && !CameraManager.IsCameraLocked)
                {
                    CameraManager.SetPrecisionMode(Input.GetKey(KeyCode.LeftAlt));
                }
            }

            if (!CameraManager.IsFreeCamEnabled || CameraManager.IsCameraLocked) return;
            if (Input.GetKey(KeyCode.Q))
            {
                CameraManager.MoveCamera(Vector3.down / 4);
            }
            else if (Input.GetKey(KeyCode.E))
            {
                CameraManager.MoveCamera(Vector3.up / 4);
            }
        }

        private static bool IsTextInputFocused()
        {
            if (UnityEngine.EventSystems.EventSystem.current == null ||
                UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject == null)
            {
                return false;
            }

            var inputField = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject.GetComponent<UnityEngine.UI.InputField>();
            return inputField != null && inputField.isFocused;
        }

        private void InitializePreferences()
        {
            Settings = CineCamSettings.Create();
        }

        // New method to handle player camera initialization detected by Harmony patch
        public void OnPlayerCameraInitialized(PlayerCamera playerCamera)
        {
            try
            {
                LoggerInstance.Msg("PlayerCamera initialized event received!");
                RefreshActiveSceneState();
                if (!CanUseSceneCameraRuntime())
                {
                    LoggerInstance.Msg($"Ignoring PlayerCamera in non-gameplay scene '{_currentSceneName}'.");
                    return;
                }

                LoggerInstance.Msg($"PlayerCamera transform: {(playerCamera?.transform != null ? "not null" : "null")}");
                LoggerInstance.Msg($"PlayerCamera Camera: {(playerCamera?.Camera != null ? "not null" : "null")}");
                TryInitializeCameraManager(playerCamera, "event hook");
            }
            catch (Exception ex)
            {
                LoggerInstance.Error($"Failed to initialize camera from event: {ex.Message}\nStack trace: {ex.StackTrace}");
            }
        }

        // New method for Mono to call from UpdateHelper
        public void MonoUpdate()
        {
            try
            {
#if MONO
                // Only log this once to avoid spam
                if (!_hasLoggedMonoUpdate)
                {
                    LoggerInstance.Msg("MonoUpdate called via UpdateHelper");
                    _hasLoggedMonoUpdate = true;
                }
#endif
                RunCameraUpdateLoop();
                _smokeTestRunner?.Update();
            }
            catch (Exception ex)
            {
                LoggerInstance.Error($"Error in MonoUpdate: {ex.Message}");
            }
        }

        internal bool IsEditorVisibleForSmoke => _editorUiInitialized && _editorUi != null && _editorUi.ShowUI && _editorUi.IsCreated;

        internal bool TryShowEditorForSmoke()
        {
            if (!TrySetEditorVisibilityForSmoke(true))
            {
                return false;
            }

            _editorUi.HideAllPanels();
            _editorUi.UpdateCameraStatus(CameraManager, LoggerInstance);
            return _editorUi.IsCreated && _editorUi.ShowUI;
        }

        internal bool TryHideEditorForSmoke()
        {
            return TrySetEditorVisibilityForSmoke(false);
        }

        private bool TrySetEditorVisibilityForSmoke(bool visible)
        {
            if (!_editorUiInitialized || _editorUi == null)
            {
                return false;
            }

            SetEditorVisibility(visible);
            if (visible)
            {
                _editorUi.UpdateCameraStatus(CameraManager, LoggerInstance);
            }

            UpdateEditorInputLock();
            return _editorUi.IsCreated == visible || !visible;
        }

        internal bool IsEditorInputLockedForSmoke => _editorInputLockService != null &&
                                                     _editorInputLockService.IsLocked &&
                                                     _editorInputLockService.CurrentGameInputIsLocked();

        private static bool IsGameplayScene(string sceneName)
        {
            return string.Equals(sceneName, "Main", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(sceneName, "Tutorial", StringComparison.OrdinalIgnoreCase);
        }

        private bool CanUseSceneCameraRuntime()
        {
            RefreshActiveSceneState();
            return _isGameplaySceneActive;
        }

        private void RefreshActiveSceneState()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.IsValid())
            {
                _currentSceneName = activeScene.name ?? string.Empty;
                _isGameplaySceneActive = IsGameplayScene(_currentSceneName);
            }
        }

        private void DeactivateSceneCameraRuntime(string reason)
        {
            _isGameplaySceneActive = false;
            _isWaitingForPlayer = false;
            _playerCheckTimer = 0f;
            _playerCheckElapsed = 0f;
            _editorInputLockService?.Release();

            if (CameraManager != null)
            {
                DeactivateCurrentCameraManager(reason);
            }

            if (_timeScaleController != null)
            {
                _timeScaleController.RestoreIfFrozen();
            }

            _editorUi?.UpdateCameraStatus(null, LoggerInstance);
        }

        private void DeactivateCurrentCameraManager(string reason)
        {
            try
            {
                CameraManager.Shutdown(reason);
            }
            catch (Exception ex)
            {
                LoggerInstance.Warning($"Error while shutting down camera runtime after {reason}: {ex.Message}");
            }

            CameraManager = null;
        }

#if MONO
        internal void EnsureMonoUpdateHelper()
        {
            if (_monoUpdateHelperCreated)
            {
                return;
            }

            LoggerInstance.Msg("Creating UpdateHelper GameObject for Mono");
            var updateHelper = new GameObject("CineCamUpdateHelper");
            var helper = updateHelper.AddComponent<UpdateHelper>();
            helper.CoreInstance = this;
            UnityEngine.Object.DontDestroyOnLoad(updateHelper);
            _monoUpdateHelperCreated = true;
            LoggerInstance.Msg("UpdateHelper created and attached");
        }
#endif
    }
}
