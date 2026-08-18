using CineCam.Models;
using CineCam.Models.Playback;
using CineCam.Services.Playback;

namespace CineCam.Tests.Playback
{
    public sealed class DollyPathEvaluatorTests
    {
        public void LinearPathSamplesBetweenPoints()
        {
            DollyPath path = CreatePath(DollyPathMode.Linear);
            CameraTimelineSample sample = new DollyPathEvaluator().Evaluate(path, 5f);

            AssertEqual(5f, sample.Position.X, "Linear dolly path should sample midpoint X.");
            AssertEqual(45f, sample.FieldOfView, "Linear dolly path should sample midpoint FOV.");
        }

        public void CatmullRomPathPassesThroughControlPoints()
        {
            DollyPath path = CreatePath(DollyPathMode.CatmullRom);
            CameraTimelineSample sample = new DollyPathEvaluator().Evaluate(path, 10f);

            AssertEqual(10f, sample.Position.X, "Catmull-Rom should pass through the second point at its exact time.");
            AssertEqual(30f, sample.FieldOfView, "Rotation/FOV interpolation should still use segment endpoint values at exact points.");
        }

        public void CameraTimelineEvaluatorPrefersClipDollyPath()
        {
            var document = new CineTimelineDocument("Dolly Timeline");
            TimelineTrack track = document.GetPrimaryCameraTrack();
            var clip = new TimelineClip("Dolly Clip", 0f, 10f)
            {
                DollyPath = CreatePath(DollyPathMode.Linear)
            };
            clip.CameraKeyframes.Add(CreateKeyframe("ignored-a", 0f, 100f, 90f));
            clip.CameraKeyframes.Add(CreateKeyframe("ignored-b", 10f, 200f, 90f));
            track.Clips.Add(clip);

            CameraTimelineSample sample = new CameraTimelineEvaluator().Evaluate(document, 5f);

            AssertEqual(5f, sample.Position.X, "Timeline evaluator should use the dolly path before legacy keyframes.");
            AssertEqual(45f, sample.FieldOfView, "Timeline evaluator should use dolly path FOV.");
        }

        private static DollyPath CreatePath(DollyPathMode mode)
        {
            var path = new DollyPath("Test Path")
            {
                Mode = mode
            };
            path.Points.Add(CreatePoint("p0", 0f, 0f, 60f));
            path.Points.Add(CreatePoint("p1", 10f, 10f, 30f));
            path.Points.Add(CreatePoint("p2", 20f, 20f, 45f));
            return path;
        }

        private static DollyPathPoint CreatePoint(string id, float time, float x, float fieldOfView)
        {
            return new DollyPathPoint(
                id,
                time,
                new Vector3JsonConverter(x, 0f, 0f),
                new QuaternionJsonConverter(0f, 0f, 0f, 1f),
                fieldOfView);
        }

        private static CameraKeyframe CreateKeyframe(string id, float time, float x, float fieldOfView)
        {
            return new CameraKeyframe(
                id,
                time,
                new Vector3JsonConverter(x, 0f, 0f),
                new QuaternionJsonConverter(0f, 0f, 0f, 1f),
                fieldOfView);
        }

        private static void AssertEqual<T>(T expected, T actual, string message)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new InvalidOperationException($"{message} Expected: {expected}. Actual: {actual}.");
            }
        }
    }
}
