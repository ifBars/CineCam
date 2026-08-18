using CineCam.Models;
using CineCam.Models.Playback;
using CineCam.Services.Playback;

namespace CineCam.Tests.Playback
{
    public sealed class ManualTimelineAuthoringTests
    {
        public void AppendsSavedShotsAfterExistingKeyframes()
        {
            var clip = new TimelineClip("Camera Path", 0f, 0f);

            float firstTime = ManualTimelineAuthoring.ResolveCameraKeyframeTime(clip, null);
            clip.CameraKeyframes.Add(CreateKeyframe("first", firstTime));
            ManualTimelineAuthoring.ExtendClipForAuthoredPoint(clip, firstTime);

            float secondTime = ManualTimelineAuthoring.ResolveCameraKeyframeTime(clip, null);
            clip.CameraKeyframes.Add(CreateKeyframe("second", secondTime));
            ManualTimelineAuthoring.ExtendClipForAuthoredPoint(clip, secondTime);

            AssertEqual(0f, firstTime, "First saved shot should start at the beginning.");
            AssertEqual(ManualTimelineAuthoring.DefaultShotSpacing, secondTime, "Second saved shot should append after the default spacing.");
            AssertEqual(
                ManualTimelineAuthoring.DefaultShotSpacing + ManualTimelineAuthoring.DefaultHoldDuration,
                clip.Duration,
                "Clip duration should leave visible hold time after the appended shot.");
        }

        public void AppendsSavedShotsToDollyPath()
        {
            var clip = new TimelineClip("Dolly Path", 0f, 0f)
            {
                DollyPath = new DollyPath("Dolly")
            };

            float firstTime = ManualTimelineAuthoring.ResolveDollyPointTime(clip, null);
            clip.DollyPath.Points.Add(CreatePoint("first", firstTime));
            ManualTimelineAuthoring.ExtendClipForAuthoredPoint(clip, firstTime);

            float secondTime = ManualTimelineAuthoring.ResolveDollyPointTime(clip, null);
            clip.DollyPath.Points.Add(CreatePoint("second", secondTime));
            ManualTimelineAuthoring.ExtendClipForAuthoredPoint(clip, secondTime);

            AssertEqual(0f, firstTime, "First dolly point should start at the beginning.");
            AssertEqual(ManualTimelineAuthoring.DefaultShotSpacing, secondTime, "Second dolly point should append after the default spacing.");
            AssertEqual(
                ManualTimelineAuthoring.DefaultShotSpacing + ManualTimelineAuthoring.DefaultHoldDuration,
                clip.Duration,
                "Dolly clip duration should leave visible hold time after the appended point.");
        }

        public void HonorsExplicitInsertionTime()
        {
            var clip = new TimelineClip("Camera Path", 0f, 0f);
            clip.CameraKeyframes.Add(CreateKeyframe("first", 12f));

            float explicitTime = ManualTimelineAuthoring.ResolveCameraKeyframeTime(clip, 2.5f);

            AssertEqual(2.5f, explicitTime, "Explicit insertions should use the requested playhead time.");
        }

        private static CameraKeyframe CreateKeyframe(string id, float time)
        {
            return new CameraKeyframe(
                id,
                time,
                new Vector3JsonConverter(0f, 0f, 0f),
                new QuaternionJsonConverter(0f, 0f, 0f, 1f),
                60f);
        }

        private static DollyPathPoint CreatePoint(string id, float time)
        {
            return new DollyPathPoint(
                id,
                time,
                new Vector3JsonConverter(0f, 0f, 0f),
                new QuaternionJsonConverter(0f, 0f, 0f, 1f),
                60f);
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
