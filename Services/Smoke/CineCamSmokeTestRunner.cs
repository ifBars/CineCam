using System;
using System.IO;
using System.Linq;
using CineCam.Managers;
using CineCam.Models;
using CineCam.Models.Playback;
using CineCam.Services.Playback;
using MelonLoader;
using UnityEngine;
using UnityEngine.SceneManagement;
#if MONO
using ScheduleOne.DevUtilities;
using ScheduleOne.Persistence;
using ScheduleOne.PlayerScripts;
using ScheduleOne.UI;
#else
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.Persistence;
using Il2CppScheduleOne.PlayerScripts;
using Il2CppScheduleOne.UI;
#endif

namespace CineCam.Services.Smoke
{
    internal sealed class CineCamSmokeTestRunner
    {
        private enum SmokeState
        {
            Disabled,
            WaitingForMenuServices,
            WaitingForMainScene,
            WaitingForCameraRuntime,
            Capturing,
            Completed
        }

        private readonly Core core;
        private readonly MelonLogger.Instance logger;
        private readonly string outputDirectory;
        private readonly string resultPath;
        private readonly string screenshotPath;
        private readonly int saveSlot;
        private readonly float timeoutSeconds;

        private SmokeState state = SmokeState.Disabled;
        private float elapsedSeconds;
        private float stateElapsedSeconds;
        private bool loadRequested;
        private bool screenshotRequested;
        private bool transitionProbePassed;
        private bool harmonyPatchProbePassed;

        private CineCamSmokeTestRunner(
            Core core,
            MelonLogger.Instance logger,
            string outputDirectory,
            int saveSlot,
            float timeoutSeconds)
        {
            this.core = core;
            this.logger = logger;
            this.outputDirectory = outputDirectory;
            this.saveSlot = saveSlot;
            this.timeoutSeconds = timeoutSeconds;
            resultPath = Path.Combine(outputDirectory, "result.txt");
            screenshotPath = Path.Combine(outputDirectory, "cinecam-main-ui.png");
        }

        public bool IsEnabled => state != SmokeState.Disabled;

        public static CineCamSmokeTestRunner TryCreate(Core core, MelonLogger.Instance logger)
        {
            string[] args = Environment.GetCommandLineArgs();
            bool enabled = false;
            string outputDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Temp",
                "CineCam.Smoke");
            int saveSlot = 1;
            float timeoutSeconds = 120f;

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (arg == "--cinecam-smoke")
                {
                    enabled = true;
                }
                else if (arg == "--cinecam-smoke-dir" && i + 1 < args.Length)
                {
                    outputDirectory = args[++i];
                }
                else if (arg == "--cinecam-smoke-save-slot" && i + 1 < args.Length && int.TryParse(args[++i], out int parsedSlot))
                {
                    saveSlot = parsedSlot;
                }
                else if (arg == "--cinecam-smoke-timeout" && i + 1 < args.Length && float.TryParse(args[++i], out float parsedTimeout))
                {
                    timeoutSeconds = parsedTimeout;
                }
            }

            if (!enabled)
            {
                return null;
            }

            Directory.CreateDirectory(outputDirectory);
            DeleteIfExists(Path.Combine(outputDirectory, "result.txt"));
            DeleteIfExists(Path.Combine(outputDirectory, "cinecam-main-ui.png"));

            logger.Msg($"CineCam smoke mode enabled. Output: {outputDirectory}");
            return new CineCamSmokeTestRunner(core, logger, outputDirectory, saveSlot, timeoutSeconds)
            {
                state = SmokeState.WaitingForMenuServices
            };
        }

        public void Update()
        {
            if (state == SmokeState.Disabled || state == SmokeState.Completed)
            {
                return;
            }

            elapsedSeconds += Time.unscaledDeltaTime;
            stateElapsedSeconds += Time.unscaledDeltaTime;
            if (elapsedSeconds > timeoutSeconds)
            {
                Fail($"Timed out in state {state} after {timeoutSeconds:0}s");
                return;
            }

            switch (state)
            {
                case SmokeState.WaitingForMenuServices:
                    UpdateWaitingForMenuServices();
                    break;
                case SmokeState.WaitingForMainScene:
                    UpdateWaitingForMainScene();
                    break;
                case SmokeState.WaitingForCameraRuntime:
                    UpdateWaitingForCameraRuntime();
                    break;
                case SmokeState.Capturing:
                    UpdateCapturing();
                    break;
            }
        }

        private void UpdateWaitingForMenuServices()
        {
            if (loadRequested)
            {
                return;
            }

            if (!Singleton<LoadManager>.InstanceExists || !Singleton<SaveManager>.InstanceExists)
            {
                return;
            }

            LoadManager loadManager = Singleton<LoadManager>.Instance;
            if (loadManager.IsLoading)
            {
                return;
            }

            loadManager.RefreshSaveInfo();
            SaveInfo saveInfo = ResolveSaveInfo();
            if (saveInfo == null)
            {
                Fail($"No save available for smoke test. Requested slot: {saveSlot}");
                return;
            }

            logger.Msg($"CineCam smoke loading save '{saveInfo.OrganisationName}' from {saveInfo.SavePath}");
            loadRequested = true;
            loadManager.StartGame(saveInfo, allowLoadStacking: false, allowSaveBackup: false);
            Advance(SmokeState.WaitingForMainScene);
        }

        private void UpdateWaitingForMainScene()
        {
            if (SceneManager.GetActiveScene().name != "Main")
            {
                return;
            }

            if (!Singleton<LoadManager>.InstanceExists || Singleton<LoadManager>.Instance.IsLoading)
            {
                return;
            }

            if (!Singleton<LoadManager>.Instance.IsGameLoaded)
            {
                return;
            }

            if (!Singleton<LoadManager>.Instance.IsInGameScene)
            {
                return;
            }

            if (Singleton<LoadingScreen>.InstanceExists &&
                (Singleton<LoadingScreen>.Instance.IsOpen || Singleton<LoadingScreen>.Instance.Canvas.enabled))
            {
                return;
            }

            Advance(SmokeState.WaitingForCameraRuntime);
        }

        private void UpdateWaitingForCameraRuntime()
        {
            if (core.CameraManager == null)
            {
                return;
            }

            if (!transitionProbePassed && !RunTransitionProbe())
            {
                return;
            }

            bool shown = core.TryShowEditorForSmoke();
            if (!shown)
            {
                return;
            }

            logger.Msg("CineCam smoke editor UI opened in Main scene.");
            Advance(SmokeState.Capturing);
        }

        private void UpdateCapturing()
        {
            if (!screenshotRequested)
            {
                if (stateElapsedSeconds < 1.0f)
                {
                    return;
                }

                ScreenCapture.CaptureScreenshot(screenshotPath);
                screenshotRequested = true;
                logger.Msg($"CineCam smoke screenshot requested: {screenshotPath}");
                return;
            }

            if (stateElapsedSeconds < 3.0f && !File.Exists(screenshotPath))
            {
                return;
            }

            Pass();
        }

        private SaveInfo ResolveSaveInfo()
        {
            int index = Mathf.Clamp(saveSlot, 1, LoadManager.SaveGames.Length) - 1;
            SaveInfo selected = LoadManager.SaveGames[index];
            if (selected != null)
            {
                return selected;
            }

            if (LoadManager.LastPlayedGame != null)
            {
                return LoadManager.LastPlayedGame;
            }

            foreach (SaveInfo save in LoadManager.SaveGames)
            {
                if (save != null)
                {
                    return save;
                }
            }

            return null;
        }

        private void Advance(SmokeState nextState)
        {
            state = nextState;
            stateElapsedSeconds = 0f;
            logger.Msg($"CineCam smoke state: {state}");
        }

        private void Pass()
        {
#if MONO
            const string runtime = "Mono";
#else
            const string runtime = "Il2cpp";
#endif
            string text = $"PASS|Runtime={runtime}|Scene={SceneManager.GetActiveScene().name}|Screenshot={screenshotPath}|UiVisible={core.IsEditorVisibleForSmoke}|CameraReady={core.CameraManager != null}|InputLocked={core.IsEditorInputLockedForSmoke}|HarmonyPatches={harmonyPatchProbePassed}|TransitionProbe={transitionProbePassed}|ReplayEditor=ComingSoon";
            File.WriteAllText(resultPath, text);
            logger.Msg($"[CineCamSmoke] {text}");
            state = SmokeState.Completed;
            Application.Quit();
        }

        private bool RunTransitionProbe()
        {
            try
            {
                if (!PlayerSingleton<PlayerMovement>.InstanceExists || !PlayerSingleton<PlayerCamera>.InstanceExists)
                {
                    return false;
                }

                AssertHarmonyPatchDiscovery();

                var manager = core.CameraManager;
                manager.SetCineCamFreeCam(false);
                AssertState("normal", canMove: true, canJump: true, canLook: true);

                manager.SetCineCamFreeCam(true);
                AssertState("freecam", canMove: false, canJump: false, canLook: false);

                if (!core.TryShowEditorForSmoke() || !core.IsEditorInputLockedForSmoke)
                {
                    throw new InvalidOperationException("Editor overlay did not lock input.");
                }

                if (!core.TryHideEditorForSmoke())
                {
                    throw new InvalidOperationException("Editor overlay did not hide.");
                }
                AssertState("freecam after editor hide", canMove: false, canJump: false, canLook: false);

                manager.ToggleCameraLock();
                AssertState("camera lock", canMove: false, canJump: false, canLook: false);

                if (!core.TryShowEditorForSmoke() || !core.IsEditorInputLockedForSmoke)
                {
                    throw new InvalidOperationException("Editor overlay did not lock camera-lock input.");
                }

                if (!core.TryHideEditorForSmoke())
                {
                    throw new InvalidOperationException("Editor overlay did not hide from camera lock.");
                }
                AssertState("camera lock after editor hide", canMove: false, canJump: false, canLook: false);

                if (!manager.IsCameraLocked)
                {
                    throw new InvalidOperationException("Camera lock was lost after closing the editor overlay.");
                }

                manager.ToggleCameraLock();
                AssertState("freecam after lock release", canMove: false, canJump: false, canLook: false);

                manager.TogglePlayerControl();
                AssertState("player control", canMove: true, canJump: true, canLook: true);

                if (!core.TryShowEditorForSmoke() || !core.IsEditorInputLockedForSmoke)
                {
                    throw new InvalidOperationException("Editor overlay did not lock player-control input.");
                }

                if (!core.TryHideEditorForSmoke())
                {
                    throw new InvalidOperationException("Editor overlay did not hide from player control.");
                }
                AssertState("player control after editor hide", canMove: true, canJump: true, canLook: true);

                manager.TogglePlayerControl();
                AssertState("freecam after player-control release", canMove: false, canJump: false, canLook: false);

                manager.SetCineCamFreeCam(false);
                AssertState("normal after exit", canMove: true, canJump: true, canLook: true);

                transitionProbePassed = true;
                logger.Msg("CineCam smoke transition probe passed.");
                return true;
            }
            catch (Exception ex)
            {
                Fail($"Transition probe failed: {ex.Message}");
                return false;
            }
        }

        private void AssertHarmonyPatchDiscovery()
        {
            var target = HarmonyLib.AccessTools.Method(typeof(PlayerCamera), "UpdateCameraBob");
            var patchInfo = target == null ? null : HarmonyLib.Harmony.GetPatchInfo(target);
            harmonyPatchProbePassed = patchInfo != null && patchInfo.Prefixes.Any(
                patch => patch.PatchMethod?.DeclaringType?.Assembly == typeof(Core).Assembly);
            if (!harmonyPatchProbePassed)
            {
                throw new InvalidOperationException("MelonLoader did not discover CineCam's camera patches.");
            }
        }

        private static void AssertState(string label, bool canMove, bool canJump, bool canLook)
        {
            PlayerMovement movement = PlayerSingleton<PlayerMovement>.Instance;
            PlayerCamera camera = PlayerSingleton<PlayerCamera>.Instance;

            if (movement.CanMove != canMove || movement.CanJump != canJump || camera.CanLook != canLook)
            {
                throw new InvalidOperationException(
                    $"{label} state mismatch. Move={movement.CanMove}, Jump={movement.CanJump}, Look={camera.CanLook}");
            }
        }

        private bool RunAuthoringProbe()
        {
            try
            {
                var manager = core.CameraManager;
                manager.CreateNewTimeline("Smoke Authoring Probe");

                CameraShot first = CreateSmokeShot("Smoke Shot 1", 0f);
                CameraShot second = CreateSmokeShot("Smoke Shot 2", 2f);

                manager.AddShotToTimeline(first);
                manager.AddShotToTimeline(second);
                AssertDuration("saved shot timeline append", manager.TimelineDuration);
                AssertMarkerCount("saved shot timeline markers", manager.TimelineMarkers, TimelineMarkerKind.CameraKeyframe, 2);
                manager.ScrubTimelineTo(ManualTimelineAuthoring.DefaultShotSpacing);
                if (!manager.DeleteNearestTimelineMarker(out TimelineMarkerSnapshot removedMarker) ||
                    removedMarker.Kind != TimelineMarkerKind.CameraKeyframe)
                {
                    throw new InvalidOperationException("Failed to delete nearest authored keyframe.");
                }
                AssertMarkerCount("saved shot timeline markers after delete", manager.TimelineMarkers, TimelineMarkerKind.CameraKeyframe, 1);

                manager.CreateNewTimeline("Smoke Dolly Probe");
                manager.AddShotToDollyPath(first);
                manager.AddShotToDollyPath(second);
                AssertDuration("saved shot dolly append", manager.TimelineDuration);
                AssertMarkerCount("saved shot dolly markers", manager.TimelineMarkers, TimelineMarkerKind.DollyPoint, 2);
                AssertDisplayAssignment(manager);

                const string smokeTargetName = "CineCamSmokeAttachTarget";
                GameObject smokeTarget = new GameObject(smokeTargetName);
                smokeTarget.transform.position = PlayerSingleton<PlayerCamera>.Instance.transform.position + new Vector3(0f, 1f, 0f);
                manager.ScrubTimelineTo(0f);
                if (!manager.AttachCurrentCameraToTransformPath(smokeTargetName, smokeTargetName))
                {
                    throw new InvalidOperationException("Failed to attach nearest dolly point to smoke target path.");
                }
                AssertAttachedMarkerCount("saved shot dolly transform-path markers", manager.TimelineMarkers, TimelineMarkerKind.DollyPoint, EntityBindingKind.TransformPath, 1);

                manager.ScrubTimelineTo(ManualTimelineAuthoring.DefaultShotSpacing);
                if (!manager.AttachCurrentCameraToLocalPlayer())
                {
                    throw new InvalidOperationException("Failed to attach nearest dolly point to local player.");
                }
                AssertAttachedMarkerCount("saved shot dolly local-player markers", manager.TimelineMarkers, TimelineMarkerKind.DollyPoint, EntityBindingKind.LocalPlayer, 1);

                manager.PlayTimeline();
                if (!manager.InSequence)
                {
                    throw new InvalidOperationException("Timeline playback did not enter active state.");
                }

                manager.StopTimeline();
                if (manager.InSequence)
                {
                    throw new InvalidOperationException("Timeline playback did not stop.");
                }

                logger.Msg("CineCam smoke authoring probe passed.");
                return true;
            }
            catch (Exception ex)
            {
                Fail($"Authoring probe failed: {ex.Message}");
                return false;
            }
        }

        private CameraShot CreateSmokeShot(string name, float offset)
        {
            PlayerCamera camera = PlayerSingleton<PlayerCamera>.Instance;
            Vector3 position = camera.transform.position + new Vector3(offset, 0f, 0f);
            return new CameraShot(name, position, camera.transform.rotation, camera.Camera.fieldOfView);
        }

        private static void AssertDisplayAssignment(CinematicCameraManager manager)
        {
            string mainStatus = manager.AssignCameraRigToDisplay(CameraOutputRole.Preview, 0);
            if (mainStatus != "Single display" && mainStatus != "Main display")
            {
                throw new InvalidOperationException($"Unexpected main display assignment status: {mainStatus}");
            }

            if (manager.AvailableDisplayCount <= 1)
            {
                string unavailableStatus = manager.AssignCameraRigToDisplay(CameraOutputRole.Preview, 1);
                if (unavailableStatus != "Display unavailable")
                {
                    throw new InvalidOperationException($"Unexpected single-display assignment status: {unavailableStatus}");
                }
            }
        }

        private static void AssertDuration(string label, float actual)
        {
            float expected = ManualTimelineAuthoring.DefaultShotSpacing + ManualTimelineAuthoring.DefaultHoldDuration;
            if (Math.Abs(actual - expected) > 0.01f)
            {
                throw new InvalidOperationException($"{label} duration mismatch. Expected {expected:0.00}, actual {actual:0.00}.");
            }
        }

        private static void AssertMarkerCount(
            string label,
            IReadOnlyList<TimelineMarkerSnapshot> markers,
            TimelineMarkerKind kind,
            int expectedCount)
        {
            int actualCount = 0;
            foreach (TimelineMarkerSnapshot marker in markers)
            {
                if (marker.Kind == kind)
                {
                    actualCount++;
                }
            }

            if (actualCount != expectedCount)
            {
                throw new InvalidOperationException($"{label} count mismatch. Expected {expectedCount}, actual {actualCount}.");
            }
        }

        private static void AssertAttachedMarkerCount(
            string label,
            IReadOnlyList<TimelineMarkerSnapshot> markers,
            TimelineMarkerKind kind,
            EntityBindingKind bindingKind,
            int expectedCount)
        {
            int actualCount = 0;
            foreach (TimelineMarkerSnapshot marker in markers)
            {
                if (marker.Kind == kind && marker.IsAttached && marker.EntityBinding?.Kind == bindingKind)
                {
                    actualCount++;
                }
            }

            if (actualCount != expectedCount)
            {
                throw new InvalidOperationException($"{label} count mismatch. Expected {expectedCount}, actual {actualCount}.");
            }
        }

        private void Fail(string reason)
        {
            string text = $"FAIL|State={state}|Reason={reason}";
            File.WriteAllText(resultPath, text);
            logger.Error($"[CineCamSmoke] {text}");
            state = SmokeState.Completed;
            Application.Quit();
        }

        private static void DeleteIfExists(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
