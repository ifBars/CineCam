using CineCam.Models;
using CineCam.Models.Playback;
using CineCam.Services.Playback;
using System;
using System.Collections.Generic;
using UnityEngine;
#if MONO
using ScheduleOne.PlayerScripts;
#else
using Il2CppScheduleOne.PlayerScripts;
#endif

namespace CineCam.Services
{
    public sealed class CameraShotPlaybackController
    {
        private readonly PlayerCamera playerCamera;
        private readonly Func<bool> ensureFreeCamEnabled;
        private readonly Func<bool> isCameraLocked;
        private readonly Action<bool> setCameraLocked;
        private readonly Action<Vector3, Quaternion> updateLockedCameraState;
        private readonly TimelinePlaybackController timelinePlaybackController;
        private readonly LegacyShotSequenceImporter legacyImporter;

        public bool InSequence => timelinePlaybackController.IsActive;
        public float TimelineCurrentTime => timelinePlaybackController.CurrentTime;
        public float TimelineDuration => timelinePlaybackController.Duration;
        public CameraOutputRole ActiveOutputRole => timelinePlaybackController.ActiveOutputRole;
        public IReadOnlyList<TimelineMarkerSnapshot> TimelineMarkers => timelinePlaybackController.CurrentMarkers;
        public TimelinePlaybackController TimelinePlaybackController => timelinePlaybackController;

        public CameraShotPlaybackController(
            PlayerCamera playerCamera,
            Func<bool> ensureFreeCamEnabled,
            Func<bool> isCameraLocked,
            Action<bool> setCameraLocked,
            Action<Vector3, Quaternion> updateLockedCameraState)
        {
            this.playerCamera = playerCamera ?? throw new ArgumentNullException(nameof(playerCamera));
            this.ensureFreeCamEnabled = ensureFreeCamEnabled ?? throw new ArgumentNullException(nameof(ensureFreeCamEnabled));
            this.isCameraLocked = isCameraLocked ?? throw new ArgumentNullException(nameof(isCameraLocked));
            this.setCameraLocked = setCameraLocked ?? throw new ArgumentNullException(nameof(setCameraLocked));
            this.updateLockedCameraState = updateLockedCameraState ?? throw new ArgumentNullException(nameof(updateLockedCameraState));
            legacyImporter = new LegacyShotSequenceImporter();
            timelinePlaybackController = new TimelinePlaybackController(
                playerCamera,
                ensureFreeCamEnabled,
                isCameraLocked,
                setCameraLocked,
                updateLockedCameraState);
        }

        public void SaveShot(string name, string screenshotPath = null)
        {
            if (playerCamera.transform == null || playerCamera.Camera == null)
            {
                Core.Instance.LoggerInstance.Error("Cannot save shot, player camera references are not valid.");
                return;
            }

            CameraShot shot = new CameraShot(
                name,
                playerCamera.transform.position,
                playerCamera.transform.rotation,
                playerCamera.Camera.fieldOfView,
                screenshotPath);

            CameraShotManager.SaveShot(shot);
        }

        public void QuickSave()
        {
            SaveShot("QuickShot");
            Core.Instance.LoggerInstance.Msg("Quick saved camera position");
        }

        public void LoadShot(CameraShot shot)
        {
            if (shot == null)
            {
                return;
            }

            ApplyCameraShot(shot);
            Core.Instance.LoggerInstance.Msg($"Loaded camera shot: {shot.Name}");
        }

        public void ToggleSequence()
        {
            if (InSequence)
            {
                StopSequence();
                return;
            }

            StartSequence();
        }

        public CineTimelineDocument LoadAllSavedShotsAsTimeline(string timelineName = "Imported Saved Shots")
        {
            List<CameraShot> shots = CameraShotManager.GetAllShots();
            if (shots.Count == 0)
            {
                Core.Instance.LoggerInstance.Msg("No camera shots available to import into a timeline.");
                return null;
            }

            CineTimelineDocument document = legacyImporter.ImportShots(timelineName, shots);
            timelinePlaybackController.LoadDocument(document);
            Core.Instance.LoggerInstance.Msg($"Loaded {shots.Count} saved shots into timeline playback.");
            return document;
        }

        public bool PlayAllSavedShotsAsTimeline()
        {
            CineTimelineDocument document = LoadAllSavedShotsAsTimeline("Saved Shots Replay");
            if (document == null || document.Duration <= 0.01f)
            {
                return false;
            }

            timelinePlaybackController.Play();
            Core.Instance.LoggerInstance.Msg("Started saved shot replay through timeline playback.");
            return true;
        }

        public void Update(float deltaSeconds)
        {
            timelinePlaybackController.Update(deltaSeconds);
        }

        public void StopSequence()
        {
            if (!InSequence)
            {
                return;
            }

            timelinePlaybackController.Stop();
            Core.Instance.LoggerInstance.Msg("Stopped camera sequence");
        }

        private void StartSequence()
        {
            if (PlayAllSavedShotsAsTimeline())
            {
                Core.Instance.LoggerInstance.Msg("Auto-migrated legacy shot sequence into timeline playback.");
            }
        }

        private void ApplyCameraShot(CameraShot shot)
        {
            ensureFreeCamEnabled();

            Vector3 position = shot.Position.ToVector3();
            Quaternion rotation = shot.Rotation.ToQuaternion();

            playerCamera.transform.position = position;
            playerCamera.transform.rotation = rotation;
            playerCamera.OverrideFOV(shot.FieldOfView, 0.1f);

            if (isCameraLocked())
            {
                updateLockedCameraState(position, rotation);
            }
        }

        public void LoadDocument(CineTimelineDocument document)
        {
            timelinePlaybackController.LoadDocument(document);
        }

        public CineTimelineDocument CreateNewTimeline(string name = "Untitled")
        {
            return timelinePlaybackController.CreateNewDocument(name);
        }

        public CineTimelineDocument LoadSavedTimeline(string name)
        {
            return timelinePlaybackController.LoadSavedDocument(name);
        }

        public IReadOnlyList<CineTimelineDocument> ListSavedTimelines()
        {
            return timelinePlaybackController.ListSavedDocuments();
        }

        public void SaveCurrentTimeline()
        {
            timelinePlaybackController.SaveCurrentDocument();
        }

        public void RenameCurrentTimeline(string name)
        {
            timelinePlaybackController.RenameCurrentDocument(name);
        }

        public void Play()
        {
            timelinePlaybackController.Play();
        }

        public void Pause()
        {
            timelinePlaybackController.Pause();
        }

        public void Stop()
        {
            timelinePlaybackController.Stop();
        }

        public void ScrubTo(float time)
        {
            timelinePlaybackController.ScrubTo(time);
        }

        public void StepFrame(int direction)
        {
            timelinePlaybackController.StepFrame(direction);
        }

        public void SetLoop(bool enabled)
        {
            timelinePlaybackController.SetLoop(enabled);
        }

        public void SetPlaybackSpeed(float speed)
        {
            timelinePlaybackController.SetPlaybackSpeed(speed);
        }

        public CameraKeyframe CaptureCameraKeyframe(float? time = null)
        {
            return timelinePlaybackController.CaptureCameraKeyframe(time);
        }

        public CameraKeyframe CaptureCameraKeyframe(CameraOutputRole role, float? time = null)
        {
            return timelinePlaybackController.CaptureCameraKeyframe(role, time);
        }

        public CameraKeyframe AddShotToTimeline(CameraShot shot, float? time = null)
        {
            return timelinePlaybackController.AddShotAsKeyframe(shot, time);
        }

        public DollyPathPoint CaptureDollyPoint(float? time = null)
        {
            return timelinePlaybackController.CaptureDollyPoint(time);
        }

        public DollyPathPoint AddShotToDollyPath(CameraShot shot, float? time = null)
        {
            return timelinePlaybackController.AddShotAsDollyPoint(shot, time);
        }

        public void SetDollyPathMode(DollyPathMode mode)
        {
            timelinePlaybackController.SetDollyPathMode(mode);
        }

        public void SetActiveOutputRole(CameraOutputRole role)
        {
            timelinePlaybackController.SetActiveOutputRole(role);
        }

        public bool DeleteNearestTimelineMarker(out TimelineMarkerSnapshot removedMarker)
        {
            return timelinePlaybackController.DeleteNearestMarker(out removedMarker);
        }

        public bool AttachCurrentCameraToLocalPlayer()
        {
            return timelinePlaybackController.AttachCurrentCameraToLocalPlayer();
        }

        public bool AttachCurrentCameraToTransformPath(string transformPath, string displayName = null)
        {
            return timelinePlaybackController.AttachCurrentCameraToTransformPath(transformPath, displayName);
        }

        public AnimationActionClip AddLocalPlayerAnimationAction(string clipName, float? startTime = null, float duration = 1f)
        {
            return timelinePlaybackController.AddLocalPlayerAnimationAction(clipName, startTime, duration);
        }
    }
}
