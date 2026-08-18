using CineCam.Models;
using CineCam.Models.Playback;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CineCam.Services.Playback
{
    public sealed class DollyPathEvaluator
    {
        public CameraTimelineSample Evaluate(DollyPath path, float time)
        {
            if (path == null || path.Points == null || path.Points.Count == 0)
            {
                return null;
            }

            List<DollyPathPoint> points = path.Points
                .Where(point => point != null)
                .OrderBy(point => point.Time)
                .ToList();

            if (points.Count == 0)
            {
                return null;
            }

            if (points.Count == 1)
            {
                return CameraTimelineSample.FromKeyframe(time, points[0].ToKeyframe(), points[0].Id, points[0].Id);
            }

            float sampleTime = NormalizeTime(path, points, time);
            int segmentIndex = FindSegment(points, sampleTime);
            DollyPathPoint from = points[segmentIndex];
            DollyPathPoint to = points[segmentIndex + 1];
            float segmentDuration = Math.Max(0.0001f, to.Time - from.Time);
            float t = Clamp01((sampleTime - from.Time) / segmentDuration);

            if (path.Mode == DollyPathMode.Linear || path.Mode == DollyPathMode.Keyframes)
            {
                return CameraTimelineSample.Interpolate(sampleTime, from.ToKeyframe(), to.ToKeyframe(), t);
            }

            DollyPathPoint p0 = points[Math.Max(0, segmentIndex - 1)];
            DollyPathPoint p3 = points[Math.Min(points.Count - 1, segmentIndex + 2)];

            Vector3JsonConverter position = CatmullRom(p0.Position, from.Position, to.Position, p3.Position, t);
            CameraTimelineSample rotationAndFov = CameraTimelineSample.Interpolate(sampleTime, from.ToKeyframe(), to.ToKeyframe(), t);

            return CameraTimelineSample.Create(
                sampleTime,
                position,
                rotationAndFov.Rotation,
                rotationAndFov.FieldOfView,
                from.Id,
                to.Id,
                from.EntityBinding ?? to.EntityBinding,
                CameraTimelineSample.LerpNullable(from.LocalPositionOffset, to.LocalPositionOffset, t),
                CameraTimelineSample.LerpNullable(from.LocalRotationOffset, to.LocalRotationOffset, t));
        }

        private static float NormalizeTime(DollyPath path, IReadOnlyList<DollyPathPoint> points, float time)
        {
            float firstTime = points[0].Time;
            float lastTime = points[points.Count - 1].Time;

            if (!path.LoopEnabled || lastTime <= firstTime)
            {
                if (time <= firstTime) return firstTime;
                if (time >= lastTime) return lastTime;
                return time;
            }

            float duration = lastTime - firstTime;
            float wrapped = (time - firstTime) % duration;
            if (wrapped < 0f)
            {
                wrapped += duration;
            }

            return firstTime + wrapped;
        }

        private static int FindSegment(IReadOnlyList<DollyPathPoint> points, float time)
        {
            for (int i = 0; i < points.Count - 1; i++)
            {
                if (time >= points[i].Time && time <= points[i + 1].Time)
                {
                    return i;
                }
            }

            return points.Count - 2;
        }

        private static Vector3JsonConverter CatmullRom(
            Vector3JsonConverter p0,
            Vector3JsonConverter p1,
            Vector3JsonConverter p2,
            Vector3JsonConverter p3,
            float t)
        {
            return new Vector3JsonConverter(
                CatmullRom(p0.X, p1.X, p2.X, p3.X, t),
                CatmullRom(p0.Y, p1.Y, p2.Y, p3.Y, t),
                CatmullRom(p0.Z, p1.Z, p2.Z, p3.Z, t));
        }

        private static float CatmullRom(float p0, float p1, float p2, float p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * ((2f * p1) +
                           ((-p0 + p2) * t) +
                           (((2f * p0) - (5f * p1) + (4f * p2) - p3) * t2) +
                           ((-p0 + (3f * p1) - (3f * p2) + p3) * t3));
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }
    }
}
