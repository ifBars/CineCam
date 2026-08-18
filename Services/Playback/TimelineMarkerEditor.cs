using CineCam.Models.Playback;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CineCam.Services.Playback
{
    public static class TimelineMarkerEditor
    {
        public const float DefaultDeleteWindowSeconds = 0.75f;

        public static bool DeleteNearestMarker(
            CineTimelineDocument document,
            CameraOutputRole role,
            float time,
            out TimelineMarkerSnapshot removedMarker,
            float maxDistanceSeconds = DefaultDeleteWindowSeconds)
        {
            removedMarker = null;
            if (document == null)
            {
                return false;
            }

            MarkerCandidate candidate = FindNearestMarker(document, role, time);
            if (candidate == null || candidate.Distance > maxDistanceSeconds)
            {
                return false;
            }

            if (candidate.Kind == TimelineMarkerKind.DollyPoint)
            {
                candidate.Clip.DollyPath.Points.Remove(candidate.DollyPoint);
            }
            else
            {
                candidate.Clip.CameraKeyframes.Remove(candidate.Keyframe);
            }

            candidate.Clip.Duration = CalculateClipMarkerDuration(candidate.Clip);

            removedMarker = new TimelineMarkerSnapshot(
                candidate.Time,
                candidate.Kind,
                role,
                candidate.Kind == TimelineMarkerKind.DollyPoint ? "Dolly" : "Key",
                candidate.EntityBinding);

            return true;
        }

        public static float CalculateDuration(CineTimelineDocument document)
        {
            if (document == null)
            {
                return 0f;
            }

            return document.Tracks
                .SelectMany(track => track.Clips)
                .SelectMany(GetClipEndTimes)
                .DefaultIfEmpty(0f)
                .Max();
        }

        private static MarkerCandidate FindNearestMarker(CineTimelineDocument document, CameraOutputRole role, float time)
        {
            var candidates = new List<MarkerCandidate>();
            foreach (TimelineTrack track in document.Tracks.Where(track => track.Enabled && track.Type == TimelineTrackType.Camera && track.CameraOutputRole == role))
            {
                foreach (TimelineClip clip in track.Clips)
                {
                    foreach (CameraKeyframe keyframe in clip.CameraKeyframes)
                    {
                        float markerTime = clip.StartTime + keyframe.Time;
                        candidates.Add(MarkerCandidate.ForKeyframe(clip, keyframe, markerTime, Math.Abs(markerTime - time)));
                    }

                    if (clip.DollyPath == null)
                    {
                        continue;
                    }

                    foreach (DollyPathPoint point in clip.DollyPath.Points)
                    {
                        float markerTime = clip.StartTime + point.Time;
                        candidates.Add(MarkerCandidate.ForDollyPoint(clip, point, markerTime, Math.Abs(markerTime - time)));
                    }
                }
            }

            return candidates
                .OrderBy(candidate => candidate.Distance)
                .ThenBy(candidate => candidate.Kind)
                .FirstOrDefault();
        }

        private static IEnumerable<float> GetClipEndTimes(TimelineClip clip)
        {
            yield return clip.StartTime + clip.Duration;

            foreach (CameraKeyframe keyframe in clip.CameraKeyframes)
            {
                yield return clip.StartTime + keyframe.Time;
            }

            if (clip.DollyPath != null)
            {
                foreach (DollyPathPoint point in clip.DollyPath.Points)
                {
                    yield return clip.StartTime + point.Time;
                }
            }

            foreach (AnimationActionClip action in clip.AnimationActions)
            {
                yield return clip.StartTime + action.StartTime + action.Duration;
            }
        }

        private static float CalculateClipMarkerDuration(TimelineClip clip)
        {
            if (clip == null)
            {
                return 0f;
            }

            return GetClipMarkerTimes(clip)
                .DefaultIfEmpty(0f)
                .Max();
        }

        private static IEnumerable<float> GetClipMarkerTimes(TimelineClip clip)
        {
            foreach (CameraKeyframe keyframe in clip.CameraKeyframes)
            {
                yield return keyframe.Time;
            }

            if (clip.DollyPath != null)
            {
                foreach (DollyPathPoint point in clip.DollyPath.Points)
                {
                    yield return point.Time;
                }
            }

            foreach (AnimationActionClip action in clip.AnimationActions)
            {
                yield return action.StartTime + action.Duration;
            }
        }

        private sealed class MarkerCandidate
        {
            private MarkerCandidate(
                TimelineClip clip,
                TimelineMarkerKind kind,
                float time,
                float distance,
                CameraKeyframe keyframe = null,
                DollyPathPoint dollyPoint = null)
            {
                Clip = clip;
                Kind = kind;
                Time = time;
                Distance = distance;
                Keyframe = keyframe;
                DollyPoint = dollyPoint;
            }

            public TimelineClip Clip { get; }
            public TimelineMarkerKind Kind { get; }
            public float Time { get; }
            public float Distance { get; }
            public CameraKeyframe Keyframe { get; }
            public DollyPathPoint DollyPoint { get; }
            public EntityBinding EntityBinding => Kind == TimelineMarkerKind.DollyPoint
                ? DollyPoint?.EntityBinding
                : Keyframe?.EntityBinding;

            public static MarkerCandidate ForKeyframe(TimelineClip clip, CameraKeyframe keyframe, float time, float distance)
            {
                return new MarkerCandidate(clip, TimelineMarkerKind.CameraKeyframe, time, distance, keyframe: keyframe);
            }

            public static MarkerCandidate ForDollyPoint(TimelineClip clip, DollyPathPoint point, float time, float distance)
            {
                return new MarkerCandidate(clip, TimelineMarkerKind.DollyPoint, time, distance, dollyPoint: point);
            }
        }
    }
}
