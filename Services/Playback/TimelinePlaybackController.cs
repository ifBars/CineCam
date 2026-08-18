using CineCam.Models;
using CineCam.Models.Playback;
using CineCam.Services.Animation;
using CineCam.Services.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
#if MONO
using ScheduleOne.PlayerScripts;
#else
using Il2CppScheduleOne.PlayerScripts;
#endif

namespace CineCam.Services.Playback
{
    public sealed class TimelinePlaybackController
    {
        private const float DefaultFrameStep = 1f / 30f;

        private readonly PlayerCamera playerCamera;
        private readonly Func<bool> ensureFreeCamEnabled;
        private readonly Func<bool> isCameraLocked;
        private readonly Action<bool> setCameraLocked;
        private readonly Action<Vector3, Quaternion> updateLockedCameraState;
        private readonly TimelineRepository repository;
        private readonly PlaybackClock clock;
        private readonly CameraTimelineEvaluator evaluator;
        private readonly CineEntityRegistry entityRegistry;
        private readonly AnimationTargetRegistry animationTargetRegistry;
        private readonly AnimationControlService animationControlService;
        private readonly HashSet<string> triggeredAnimationActionIds = new HashSet<string>();

        private bool restoreLockOnStop;
        private float originalFreeCamSpeed;
        private float previousPlaybackTime;
        private bool hasLastResolvedAttachedTransform;
        private Vector3 lastResolvedAttachedPosition;
        private Quaternion lastResolvedAttachedRotation;
        private CameraOutputRole activeOutputRole = CameraOutputRole.Main;

        public TimelinePlaybackController(
            PlayerCamera playerCamera,
            Func<bool> ensureFreeCamEnabled,
            Func<bool> isCameraLocked,
            Action<bool> setCameraLocked,
            Action<Vector3, Quaternion> updateLockedCameraState,
            TimelineRepository repository = null,
            PlaybackClock clock = null,
            CameraTimelineEvaluator evaluator = null,
            CineEntityRegistry entityRegistry = null,
            AnimationTargetRegistry animationTargetRegistry = null,
            AnimationControlService animationControlService = null)
        {
            this.playerCamera = playerCamera ?? throw new ArgumentNullException(nameof(playerCamera));
            this.ensureFreeCamEnabled = ensureFreeCamEnabled ?? throw new ArgumentNullException(nameof(ensureFreeCamEnabled));
            this.isCameraLocked = isCameraLocked ?? throw new ArgumentNullException(nameof(isCameraLocked));
            this.setCameraLocked = setCameraLocked ?? throw new ArgumentNullException(nameof(setCameraLocked));
            this.updateLockedCameraState = updateLockedCameraState ?? throw new ArgumentNullException(nameof(updateLockedCameraState));
            this.repository = repository ?? new TimelineRepository();
            this.clock = clock ?? new PlaybackClock();
            this.evaluator = evaluator ?? new CameraTimelineEvaluator();
            this.entityRegistry = entityRegistry ?? CineEntityRegistry.CreateDefault();
            this.animationControlService = animationControlService ?? new AnimationControlService();
            this.animationTargetRegistry = animationTargetRegistry ?? new AnimationTargetRegistry(this.entityRegistry, this.animationControlService);
        }

        public CineTimelineDocument CurrentDocument { get; private set; }
        public PlaybackState State => clock.State;
        public float CurrentTime => clock.CurrentTime;
        public float Duration => clock.Duration;
        public CameraOutputRole ActiveOutputRole => activeOutputRole;
        public bool IsActive => State == PlaybackState.Playing || State == PlaybackState.Paused || State == PlaybackState.Scrubbing;
        public bool IsPlaying => State == PlaybackState.Playing;
        public IReadOnlyList<TimelineMarkerSnapshot> CurrentMarkers => TimelineMarkerBuilder.Build(CurrentDocument, activeOutputRole);

        public void LoadDocument(CineTimelineDocument document)
        {
            CurrentDocument = document ?? throw new ArgumentNullException(nameof(document));
            clock.Duration = CurrentDocument.Duration;
            clock.LoopEnabled = CurrentDocument.LoopEnabled;
            clock.Stop();
            triggeredAnimationActionIds.Clear();
            previousPlaybackTime = 0f;
        }

        public CineTimelineDocument CreateNewDocument(string name = "Untitled")
        {
            var document = new CineTimelineDocument(string.IsNullOrWhiteSpace(name) ? "Untitled" : name.Trim());
            GetOrCreateCameraClip(document, activeOutputRole);
            LoadDocument(document);
            return document;
        }

        public CineTimelineDocument LoadSavedDocument(string name)
        {
            CineTimelineDocument document = repository.Load(name);
            if (document == null)
            {
                Core.Instance?.LoggerInstance.Warning($"Timeline not found: {name}");
                return null;
            }

            LoadDocument(document);
            return document;
        }

        public IReadOnlyList<CineTimelineDocument> ListSavedDocuments()
        {
            return repository.LoadAll();
        }

        public void SaveCurrentDocument()
        {
            if (CurrentDocument == null)
            {
                return;
            }

            repository.Save(CurrentDocument);
        }

        public void RenameCurrentDocument(string name)
        {
            if (CurrentDocument == null || string.IsNullOrWhiteSpace(name))
            {
                return;
            }

            CurrentDocument.Name = name.Trim();
        }

        public void Play()
        {
            if (CurrentDocument == null)
            {
                Core.Instance.LoggerInstance.Warning("No timeline loaded for playback.");
                return;
            }

            ensureFreeCamEnabled();
            CapturePlaybackEntryState();
            clock.Play();
            previousPlaybackTime = CurrentTime;
            ApplyCurrentSample();
        }

        public void Pause()
        {
            clock.Pause();
        }

        public void Stop()
        {
            bool wasActive = IsActive;
            clock.Stop();
            triggeredAnimationActionIds.Clear();
            previousPlaybackTime = 0f;

            if (wasActive)
            {
                RestorePlaybackEntryState();
            }
        }

        public void ScrubTo(float time)
        {
            if (CurrentDocument == null)
            {
                return;
            }

            ensureFreeCamEnabled();
            CapturePlaybackEntryState();
            clock.ScrubTo(time);
            triggeredAnimationActionIds.Clear();
            previousPlaybackTime = CurrentTime;
            ApplyCurrentSample();
        }

        public void StepFrame(int direction)
        {
            float nextTime = CurrentTime + (Math.Sign(direction == 0 ? 1 : direction) * DefaultFrameStep);
            ScrubTo(nextTime);
        }

        public void SetLoop(bool enabled)
        {
            clock.LoopEnabled = enabled;
            if (CurrentDocument != null)
            {
                CurrentDocument.LoopEnabled = enabled;
            }
        }

        public void SetPlaybackSpeed(float speed)
        {
            clock.PlaybackSpeed = speed;
        }

        public void SetActiveOutputRole(CameraOutputRole role)
        {
            activeOutputRole = role;
            if (CurrentDocument != null && IsActive)
            {
                ApplyCurrentSample();
            }
        }

        public CameraKeyframe CaptureCameraKeyframe(float? time = null)
        {
            float keyframeTime = time ?? CurrentTime;
            var keyframe = new CameraKeyframe(
                keyframeTime,
                playerCamera.transform.position,
                playerCamera.transform.rotation,
                playerCamera.Camera.fieldOfView);

            GetOrCreateCameraClip(EnsureDocument(), activeOutputRole).CameraKeyframes.Add(keyframe);
            RecalculateDuration();
            return keyframe;
        }

        public CameraKeyframe CaptureCameraKeyframe(CameraOutputRole role, float? time = null)
        {
            float keyframeTime = time ?? CurrentTime;
            var keyframe = new CameraKeyframe(
                keyframeTime,
                playerCamera.transform.position,
                playerCamera.transform.rotation,
                playerCamera.Camera.fieldOfView);

            GetOrCreateCameraClip(EnsureDocument(), role).CameraKeyframes.Add(keyframe);
            RecalculateDuration();
            return keyframe;
        }

        public CameraKeyframe AddShotAsKeyframe(CameraShot shot, float? time = null)
        {
            if (shot == null)
            {
                throw new ArgumentNullException(nameof(shot));
            }

            TimelineClip clip = GetOrCreateCameraClip(EnsureDocument(), activeOutputRole);
            float keyframeTime = ManualTimelineAuthoring.ResolveCameraKeyframeTime(clip, time);
            var keyframe = new CameraKeyframe(
                $"legacy-shot-{TimelineRepository.SanitizeFileName(shot.Name)}",
                keyframeTime,
                shot.Position,
                shot.Rotation,
                shot.FieldOfView);

            clip.CameraKeyframes.Add(keyframe);
            ManualTimelineAuthoring.ExtendClipForAuthoredPoint(clip, keyframeTime);
            RecalculateDuration();
            return keyframe;
        }

        public DollyPathPoint CaptureDollyPoint(float? time = null)
        {
            TimelineClip clip = GetOrCreateCameraClip(EnsureDocument(), activeOutputRole);
            float pointTime = time ?? CurrentTime;
            var point = new DollyPathPoint(
                TimelineId.New("dolly-point"),
                pointTime,
                new Vector3JsonConverter(playerCamera.transform.position),
                new QuaternionJsonConverter(playerCamera.transform.rotation),
                playerCamera.Camera.fieldOfView);

            clip.DollyPath = EnsureDollyPath(clip);
            clip.DollyPath.Points.Add(point);
            clip.DollyPath.Points = clip.DollyPath.Points.OrderBy(pathPoint => pathPoint.Time).ToList();
            ManualTimelineAuthoring.ExtendClipForAuthoredPoint(clip, pointTime);
            RecalculateDuration();
            return point;
        }

        public bool AttachCurrentCameraToLocalPlayer()
        {
            return AttachCurrentCameraToEntity(EntityBinding.LocalPlayer());
        }

        public bool AttachCurrentCameraToTransformPath(string transformPath, string displayName = null)
        {
            if (string.IsNullOrWhiteSpace(transformPath))
            {
                return false;
            }

            return AttachCurrentCameraToEntity(EntityBinding.ForTransformPath(transformPath.Trim(), displayName));
        }

        public bool AttachCurrentCameraToEntity(EntityBinding binding)
        {
            if (binding == null || binding.Kind == EntityBindingKind.None)
            {
                return false;
            }

            CineTimelineDocument document = EnsureDocument();
            TimelineClip clip = GetOrCreateCameraClip(document, activeOutputRole);
            EntityResolutionResult resolution = entityRegistry.Resolve(binding);
            if (!resolution.IsResolved)
            {
                Core.Instance?.LoggerInstance.Warning($"Cannot attach camera to entity: {resolution.Message}");
                return false;
            }

            Vector3 localPosition = resolution.Transform.InverseTransformPoint(playerCamera.transform.position);
            Quaternion localRotation = Quaternion.Inverse(resolution.Transform.rotation) * playerCamera.transform.rotation;

            DollyPathPoint point = FindNearestDollyPoint(clip, CurrentTime);
            if (point != null)
            {
                point.EntityBinding = binding;
                point.LocalPositionOffset = new Vector3JsonConverter(localPosition);
                point.LocalRotationOffset = new QuaternionJsonConverter(localRotation);
                Core.Instance?.LoggerInstance.Msg($"Attached dolly point to {binding.DisplayName ?? binding.EntityId}");
                return true;
            }

            CameraKeyframe keyframe = FindNearestCameraKeyframe(clip, CurrentTime) ?? CaptureCameraKeyframe(activeOutputRole, CurrentTime);
            keyframe.EntityBinding = binding;
            keyframe.LocalPositionOffset = new Vector3JsonConverter(localPosition);
            keyframe.LocalRotationOffset = new QuaternionJsonConverter(localRotation);
            Core.Instance?.LoggerInstance.Msg($"Attached camera keyframe to {binding.DisplayName ?? binding.EntityId}");
            return true;
        }

        public DollyPathPoint AddShotAsDollyPoint(CameraShot shot, float? time = null)
        {
            if (shot == null)
            {
                throw new ArgumentNullException(nameof(shot));
            }

            TimelineClip clip = GetOrCreateCameraClip(EnsureDocument(), activeOutputRole);
            clip.DollyPath = EnsureDollyPath(clip);
            float pointTime = ManualTimelineAuthoring.ResolveDollyPointTime(clip, time);
            var point = new DollyPathPoint(
                $"legacy-dolly-{TimelineRepository.SanitizeFileName(shot.Name)}",
                pointTime,
                shot.Position,
                shot.Rotation,
                shot.FieldOfView);

            clip.DollyPath.Points.Add(point);
            clip.DollyPath.Points = clip.DollyPath.Points.OrderBy(pathPoint => pathPoint.Time).ToList();
            ManualTimelineAuthoring.ExtendClipForAuthoredPoint(clip, pointTime);
            RecalculateDuration();
            return point;
        }

        public void SetDollyPathMode(DollyPathMode mode)
        {
            TimelineClip clip = GetOrCreateCameraClip(EnsureDocument(), activeOutputRole);
            clip.DollyPath = EnsureDollyPath(clip);
            clip.DollyPath.Mode = mode;
        }

        public bool DeleteNearestMarker(out TimelineMarkerSnapshot removedMarker, float? time = null)
        {
            removedMarker = null;
            if (CurrentDocument == null)
            {
                return false;
            }

            bool deleted = TimelineMarkerEditor.DeleteNearestMarker(
                CurrentDocument,
                activeOutputRole,
                time ?? CurrentTime,
                out removedMarker);

            if (deleted)
            {
                RecalculateDuration(allowShrink: true);
                clock.ScrubTo(Math.Min(CurrentTime, Duration));
            }

            return deleted;
        }

        public AnimationActionClip AddLocalPlayerAnimationAction(string clipName, float? startTime = null, float duration = 1f, float crossFadeDuration = 0.15f)
        {
            return AddAnimationAction(EntityBinding.LocalPlayer(), clipName, startTime, duration, crossFadeDuration);
        }

        public AnimationActionClip AddAnimationAction(
            EntityBinding binding,
            string clipName,
            float? startTime = null,
            float duration = 1f,
            float crossFadeDuration = 0.15f)
        {
            if (binding == null || binding.Kind == EntityBindingKind.None)
            {
                throw new ArgumentException("Animation action requires an entity binding.", nameof(binding));
            }

            if (string.IsNullOrWhiteSpace(clipName))
            {
                throw new ArgumentException("Animation clip name cannot be empty.", nameof(clipName));
            }

            CineTimelineDocument document = EnsureDocument();
            TimelineTrack track = GetOrCreateAnimationTrack(document, binding);
            TimelineClip clip = GetOrCreateAnimationClip(track);
            float actionStartTime = startTime ?? CurrentTime;
            var action = new AnimationActionClip(
                TimelineId.New("animation"),
                clipName.Trim(),
                binding,
                clipName.Trim(),
                actionStartTime,
                duration,
                crossFadeDuration);

            clip.AnimationActions.Add(action);
            clip.Duration = Math.Max(clip.Duration, actionStartTime + action.Duration - clip.StartTime);
            RecalculateDuration();
            return action;
        }

        public void Update(float deltaSeconds)
        {
            if (CurrentDocument == null || State != PlaybackState.Playing)
            {
                return;
            }

            PlaybackState previousState = State;
            float previousTime = CurrentTime;
            clock.Tick(deltaSeconds);
            ApplyCurrentSample();
            TriggerAnimationActions(previousTime, CurrentTime);
            previousPlaybackTime = CurrentTime;

            if (previousState == PlaybackState.Playing && State != PlaybackState.Playing && !clock.LoopEnabled)
            {
                RestorePlaybackEntryState();
            }
        }

        private void TriggerAnimationActions(float previousTime, float currentTime)
        {
            if (CurrentDocument == null)
            {
                return;
            }

            if (currentTime < previousTime)
            {
                triggeredAnimationActionIds.Clear();
            }

            foreach (TimelineTrack track in CurrentDocument.Tracks.Where(track => track.Enabled && track.Type == TimelineTrackType.Animation))
            {
                foreach (TimelineClip clip in track.Clips)
                {
                    foreach (AnimationActionClip action in clip.AnimationActions)
                    {
                        float actionStart = clip.StartTime + action.StartTime;
                        float actionEnd = actionStart + Math.Max(0.01f, action.Duration);
                        if (currentTime < actionStart || currentTime > actionEnd || triggeredAnimationActionIds.Contains(action.Id))
                        {
                            continue;
                        }

                        AnimationTarget target = animationTargetRegistry.Resolve(action.EntityBinding);
                        if (!target.IsAvailable)
                        {
                            Core.Instance?.LoggerInstance.Warning($"Animation target unavailable for {action.Name}: {target.UnavailableReason}");
                            triggeredAnimationActionIds.Add(action.Id);
                            continue;
                        }

                        bool triggered = action.CrossFadeDuration > 0f
                            ? animationControlService.CrossFade(target, action.ClipName, action.CrossFadeDuration)
                            : animationControlService.Play(target, action.ClipName);

                        if (triggered)
                        {
                            triggeredAnimationActionIds.Add(action.Id);
                        }
                    }
                }
            }
        }

        private CineTimelineDocument EnsureDocument()
        {
            if (CurrentDocument != null)
            {
                return CurrentDocument;
            }

            CurrentDocument = new CineTimelineDocument("Untitled");
            var clip = new TimelineClip("Camera Path", 0f, 0f);
            CurrentDocument.GetPrimaryCameraTrack().Clips.Add(clip);
            clock.Duration = CurrentDocument.Duration;
            return CurrentDocument;
        }

        private static TimelineClip GetOrCreatePrimaryCameraClip(CineTimelineDocument document)
        {
            return GetOrCreateCameraClip(document, CameraOutputRole.Main);
        }

        private static TimelineClip GetOrCreateCameraClip(CineTimelineDocument document, CameraOutputRole role)
        {
            TimelineTrack track = document.GetCameraTrack(role);
            TimelineClip clip = track.Clips.FirstOrDefault();

            if (clip != null)
            {
                return clip;
            }

            clip = new TimelineClip("Camera Path", 0f, 0f);
            track.Clips.Add(clip);
            return clip;
        }

        private static DollyPath EnsureDollyPath(TimelineClip clip)
        {
            if (clip.DollyPath != null)
            {
                return clip.DollyPath;
            }

            clip.DollyPath = new DollyPath("Dolly Path")
            {
                Mode = DollyPathMode.CatmullRom
            };
            return clip.DollyPath;
        }

        private static TimelineTrack GetOrCreateAnimationTrack(CineTimelineDocument document, EntityBinding binding)
        {
            TimelineTrack track = document.Tracks.FirstOrDefault(candidate =>
                candidate.Type == TimelineTrackType.Animation &&
                candidate.EntityBinding != null &&
                candidate.EntityBinding.Kind == binding.Kind &&
                candidate.EntityBinding.EntityId == binding.EntityId);

            if (track != null)
            {
                return track;
            }

            track = new TimelineTrack(
                TimelineId.New("track"),
                $"{binding.DisplayName ?? binding.EntityId ?? binding.Kind.ToString()} Animation",
                TimelineTrackType.Animation,
                entityBinding: binding);
            document.Tracks.Add(track);
            return track;
        }

        private static TimelineClip GetOrCreateAnimationClip(TimelineTrack track)
        {
            TimelineClip clip = track.Clips.FirstOrDefault();
            if (clip != null)
            {
                return clip;
            }

            clip = new TimelineClip("Animation Actions", 0f, 0f);
            track.Clips.Add(clip);
            return clip;
        }

        private static DollyPathPoint FindNearestDollyPoint(TimelineClip clip, float time)
        {
            if (clip.DollyPath == null || clip.DollyPath.Points.Count == 0)
            {
                return null;
            }

            return clip.DollyPath.Points
                .OrderBy(point => Math.Abs((clip.StartTime + point.Time) - time))
                .FirstOrDefault();
        }

        private static CameraKeyframe FindNearestCameraKeyframe(TimelineClip clip, float time)
        {
            if (clip.CameraKeyframes.Count == 0)
            {
                return null;
            }

            return clip.CameraKeyframes
                .OrderBy(keyframe => Math.Abs((clip.StartTime + keyframe.Time) - time))
                .FirstOrDefault();
        }

        private void ApplyCurrentSample()
        {
            CameraTimelineSample sample = evaluator.Evaluate(CurrentDocument, CurrentTime, activeOutputRole);
            if (sample == null)
            {
                return;
            }

            Vector3 position = sample.Position.ToVector3();
            Quaternion rotation = sample.Rotation.ToQuaternion();

            if (sample.EntityBinding != null && sample.EntityBinding.Kind != EntityBindingKind.None)
            {
                ApplyEntityBinding(sample, ref position, ref rotation);
            }

            playerCamera.transform.position = position;
            playerCamera.transform.rotation = rotation;
            playerCamera.OverrideFOV(sample.FieldOfView, 0.1f);
            updateLockedCameraState(position, rotation);
        }

        private void ApplyEntityBinding(CameraTimelineSample sample, ref Vector3 position, ref Quaternion rotation)
        {
            EntityResolutionResult resolution = entityRegistry.Resolve(sample.EntityBinding);
            if (resolution.IsResolved)
            {
                Vector3 localPosition = sample.LocalPositionOffset != null
                    ? sample.LocalPositionOffset.ToVector3()
                    : sample.Position.ToVector3();
                Quaternion localRotation = sample.LocalRotationOffset != null
                    ? sample.LocalRotationOffset.ToQuaternion()
                    : sample.Rotation.ToQuaternion();

                position = resolution.Transform.TransformPoint(localPosition);
                rotation = resolution.Transform.rotation * localRotation;
                lastResolvedAttachedPosition = position;
                lastResolvedAttachedRotation = rotation;
                hasLastResolvedAttachedTransform = true;
                return;
            }

            if (hasLastResolvedAttachedTransform)
            {
                position = lastResolvedAttachedPosition;
                rotation = lastResolvedAttachedRotation;
            }

            Core.Instance?.LoggerInstance.Warning($"Timeline entity binding unresolved: {resolution.Message}");
        }

        private void CapturePlaybackEntryState()
        {
            if (IsActive)
            {
                return;
            }

            restoreLockOnStop = !isCameraLocked();
            originalFreeCamSpeed = playerCamera.FreeCamSpeed;

            if (restoreLockOnStop)
            {
                setCameraLocked(true);
            }

            playerCamera.FreeCamSpeed = 0f;
        }

        private void RestorePlaybackEntryState()
        {
            if (restoreLockOnStop)
            {
                setCameraLocked(false);
                playerCamera.FreeCamSpeed = originalFreeCamSpeed;
            }
            else
            {
                playerCamera.FreeCamSpeed = 0f;
            }

            restoreLockOnStop = false;
        }

        private void RecalculateDuration(bool allowShrink = false)
        {
            if (CurrentDocument == null)
            {
                return;
            }

            float maxTime = TimelineMarkerEditor.CalculateDuration(CurrentDocument);

            CurrentDocument.Duration = allowShrink
                ? maxTime
                : Math.Max(CurrentDocument.Duration, maxTime);
            clock.Duration = CurrentDocument.Duration;
        }
    }
}
