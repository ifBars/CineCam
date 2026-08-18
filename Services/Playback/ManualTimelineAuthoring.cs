using CineCam.Models.Playback;
using System;
using System.Linq;

namespace CineCam.Services.Playback
{
    public static class ManualTimelineAuthoring
    {
        public const float DefaultShotSpacing = 4f;
        public const float DefaultHoldDuration = 1f;

        public static float ResolveCameraKeyframeTime(TimelineClip clip, float? requestedTime)
        {
            if (requestedTime.HasValue)
            {
                return Math.Max(0f, requestedTime.Value);
            }

            if (clip == null || clip.CameraKeyframes.Count == 0)
            {
                return 0f;
            }

            return clip.CameraKeyframes.Max(keyframe => keyframe.Time) + DefaultShotSpacing;
        }

        public static float ResolveDollyPointTime(TimelineClip clip, float? requestedTime)
        {
            if (requestedTime.HasValue)
            {
                return Math.Max(0f, requestedTime.Value);
            }

            if (clip?.DollyPath == null || clip.DollyPath.Points.Count == 0)
            {
                return 0f;
            }

            return clip.DollyPath.Points.Max(point => point.Time) + DefaultShotSpacing;
        }

        public static void ExtendClipForAuthoredPoint(TimelineClip clip, float pointTime)
        {
            if (clip == null)
            {
                return;
            }

            clip.Duration = Math.Max(clip.Duration, Math.Max(0f, pointTime) + DefaultHoldDuration);
        }
    }
}
