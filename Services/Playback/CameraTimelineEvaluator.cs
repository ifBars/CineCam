using CineCam.Models;
using CineCam.Models.Playback;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CineCam.Services.Playback
{
    public sealed class CameraTimelineEvaluator
    {
        private readonly DollyPathEvaluator dollyPathEvaluator;

        public CameraTimelineEvaluator()
            : this(new DollyPathEvaluator())
        {
        }

        public CameraTimelineEvaluator(DollyPathEvaluator dollyPathEvaluator)
        {
            this.dollyPathEvaluator = dollyPathEvaluator ?? new DollyPathEvaluator();
        }

        public CameraTimelineSample Evaluate(
            CineTimelineDocument document,
            float time,
            CameraOutputRole outputRole = CameraOutputRole.Main)
        {
            if (document == null)
            {
                return null;
            }

            CameraTimelineSample dollySample = EvaluateDollyPath(document, time, outputRole);
            if (dollySample != null)
            {
                return dollySample;
            }

            List<TimedCameraKeyframe> keyframes = GetKeyframes(document, outputRole);
            if (keyframes.Count == 0)
            {
                return null;
            }

            float sampleTime = Math.Max(0f, time);
            TimedCameraKeyframe first = keyframes[0];
            TimedCameraKeyframe last = keyframes[keyframes.Count - 1];

            if (sampleTime <= first.Time)
            {
                return CameraTimelineSample.FromKeyframe(sampleTime, first.Keyframe, first.Keyframe.Id, first.Keyframe.Id);
            }

            if (sampleTime >= last.Time)
            {
                return CameraTimelineSample.FromKeyframe(sampleTime, last.Keyframe, last.Keyframe.Id, last.Keyframe.Id);
            }

            for (int i = 0; i < keyframes.Count - 1; i++)
            {
                TimedCameraKeyframe from = keyframes[i];
                TimedCameraKeyframe to = keyframes[i + 1];

                if (sampleTime < from.Time || sampleTime > to.Time)
                {
                    continue;
                }

                float duration = Math.Max(0.0001f, to.Time - from.Time);
                float t = ApplyInterpolation((sampleTime - from.Time) / duration, from.Clip.Interpolation);
                return CameraTimelineSample.Interpolate(sampleTime, from.Keyframe, to.Keyframe, t);
            }

            return CameraTimelineSample.FromKeyframe(sampleTime, last.Keyframe, last.Keyframe.Id, last.Keyframe.Id);
        }

        private CameraTimelineSample EvaluateDollyPath(CineTimelineDocument document, float time, CameraOutputRole outputRole)
        {
            TimelineClip clip = document.Tracks
                .Where(track => track.Enabled &&
                                track.Type == TimelineTrackType.Camera &&
                                track.CameraOutputRole == outputRole)
                .SelectMany(track => track.Clips)
                .Where(candidate => candidate.DollyPath != null && candidate.DollyPath.Points.Count > 0)
                .OrderBy(candidate => candidate.StartTime)
                .FirstOrDefault(candidate => time >= candidate.StartTime && time <= candidate.StartTime + candidate.Duration);

            if (clip == null)
            {
                return null;
            }

            return dollyPathEvaluator.Evaluate(clip.DollyPath, time - clip.StartTime);
        }

        private static List<TimedCameraKeyframe> GetKeyframes(CineTimelineDocument document, CameraOutputRole outputRole)
        {
            return document.Tracks
                .Where(track => track.Enabled &&
                                track.Type == TimelineTrackType.Camera &&
                                track.CameraOutputRole == outputRole)
                .SelectMany(track => track.Clips.SelectMany(clip =>
                    clip.CameraKeyframes.Select(keyframe => new TimedCameraKeyframe(
                        clip.StartTime + keyframe.Time,
                        keyframe,
                        clip))))
                .OrderBy(item => item.Time)
                .ToList();
        }

        private static float ApplyInterpolation(float t, InterpolationMode interpolation)
        {
            t = Clamp01(t);

            switch (interpolation)
            {
                case InterpolationMode.Hold:
                    return 0f;
                case InterpolationMode.Linear:
                    return t;
                case InterpolationMode.EaseInOut:
                    return t < 0.5f
                        ? 2f * t * t
                        : 1f - (float)(Math.Pow(-2f * t + 2f, 2f) / 2f);
                case InterpolationMode.SmoothStep:
                default:
                    return t * t * (3f - (2f * t));
            }
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }

        private readonly struct TimedCameraKeyframe
        {
            public TimedCameraKeyframe(float time, CameraKeyframe keyframe, TimelineClip clip)
            {
                Time = time;
                Keyframe = keyframe;
                Clip = clip;
            }

            public float Time { get; }
            public CameraKeyframe Keyframe { get; }
            public TimelineClip Clip { get; }
        }
    }

    public sealed class CameraTimelineSample
    {
        public float Time { get; }
        public Vector3JsonConverter Position { get; }
        public QuaternionJsonConverter Rotation { get; }
        public float FieldOfView { get; }
        public string FromKeyframeId { get; }
        public string ToKeyframeId { get; }
        public EntityBinding EntityBinding { get; }
        public Vector3JsonConverter LocalPositionOffset { get; }
        public QuaternionJsonConverter LocalRotationOffset { get; }

        private CameraTimelineSample(
            float time,
            Vector3JsonConverter position,
            QuaternionJsonConverter rotation,
            float fieldOfView,
            string fromKeyframeId,
            string toKeyframeId,
            EntityBinding entityBinding,
            Vector3JsonConverter localPositionOffset,
            QuaternionJsonConverter localRotationOffset)
        {
            Time = time;
            Position = position;
            Rotation = rotation;
            FieldOfView = fieldOfView;
            FromKeyframeId = fromKeyframeId;
            ToKeyframeId = toKeyframeId;
            EntityBinding = entityBinding;
            LocalPositionOffset = localPositionOffset;
            LocalRotationOffset = localRotationOffset;
        }

        public static CameraTimelineSample Create(
            float time,
            Vector3JsonConverter position,
            QuaternionJsonConverter rotation,
            float fieldOfView,
            string fromKeyframeId,
            string toKeyframeId,
            EntityBinding entityBinding,
            Vector3JsonConverter localPositionOffset,
            QuaternionJsonConverter localRotationOffset)
        {
            return new CameraTimelineSample(
                time,
                position,
                rotation,
                fieldOfView,
                fromKeyframeId,
                toKeyframeId,
                entityBinding,
                localPositionOffset,
                localRotationOffset);
        }

        public static CameraTimelineSample FromKeyframe(
            float sampleTime,
            CameraKeyframe keyframe,
            string fromKeyframeId,
            string toKeyframeId)
        {
            return new CameraTimelineSample(
                sampleTime,
                keyframe.Position,
                keyframe.Rotation,
                keyframe.FieldOfView,
                fromKeyframeId,
                toKeyframeId,
                keyframe.EntityBinding,
                keyframe.LocalPositionOffset,
                keyframe.LocalRotationOffset);
        }

        public static CameraTimelineSample Interpolate(
            float sampleTime,
            CameraKeyframe from,
            CameraKeyframe to,
            float t)
        {
            return new CameraTimelineSample(
                sampleTime,
                Lerp(from.Position, to.Position, t),
                Lerp(from.Rotation, to.Rotation, t),
                Lerp(from.FieldOfView, to.FieldOfView, t),
                from.Id,
                to.Id,
                from.EntityBinding ?? to.EntityBinding,
                LerpNullable(from.LocalPositionOffset, to.LocalPositionOffset, t),
                LerpNullable(from.LocalRotationOffset, to.LocalRotationOffset, t));
        }

        public static Vector3JsonConverter LerpNullable(Vector3JsonConverter from, Vector3JsonConverter to, float t)
        {
            if (from == null) return to;
            if (to == null) return from;
            return Lerp(from, to, t);
        }

        public static QuaternionJsonConverter LerpNullable(QuaternionJsonConverter from, QuaternionJsonConverter to, float t)
        {
            if (from == null) return to;
            if (to == null) return from;
            return Lerp(from, to, t);
        }

        private static Vector3JsonConverter Lerp(Vector3JsonConverter from, Vector3JsonConverter to, float t)
        {
            return new Vector3JsonConverter(
                Lerp(from.X, to.X, t),
                Lerp(from.Y, to.Y, t),
                Lerp(from.Z, to.Z, t));
        }

        private static QuaternionJsonConverter Lerp(QuaternionJsonConverter from, QuaternionJsonConverter to, float t)
        {
            float toX = to.X;
            float toY = to.Y;
            float toZ = to.Z;
            float toW = to.W;
            float dot = (from.X * to.X) + (from.Y * to.Y) + (from.Z * to.Z) + (from.W * to.W);

            if (dot < 0f)
            {
                toX = -toX;
                toY = -toY;
                toZ = -toZ;
                toW = -toW;
            }

            float x = Lerp(from.X, toX, t);
            float y = Lerp(from.Y, toY, t);
            float z = Lerp(from.Z, toZ, t);
            float w = Lerp(from.W, toW, t);
            float magnitude = (float)Math.Sqrt((x * x) + (y * y) + (z * z) + (w * w));

            if (magnitude <= 0.0001f)
            {
                return new QuaternionJsonConverter(0f, 0f, 0f, 1f);
            }

            return new QuaternionJsonConverter(
                x / magnitude,
                y / magnitude,
                z / magnitude,
                w / magnitude);
        }

        private static float Lerp(float from, float to, float t)
        {
            return from + ((to - from) * t);
        }
    }
}
