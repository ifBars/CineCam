using CineCam.Models;
using CineCam.Models.Playback;
using CineCam.Services.Playback;

namespace CineCam.Tests.Playback
{
    public sealed class TimelineMarkerEditorTests
    {
        public void DeletesNearestCameraKeyframeAndShrinksDuration()
        {
            var document = new CineTimelineDocument("Edit");
            TimelineClip clip = new TimelineClip("Main", 0f, 0f);
            clip.CameraKeyframes.Add(CreateKeyframe("a", 0f));
            clip.CameraKeyframes.Add(CreateKeyframe("b", 4f));
            document.GetCameraTrack(CameraOutputRole.Main).Clips.Add(clip);
            document.Duration = TimelineMarkerEditor.CalculateDuration(document);

            bool deleted = TimelineMarkerEditor.DeleteNearestMarker(
                document,
                CameraOutputRole.Main,
                3.9f,
                out TimelineMarkerSnapshot removed);
            document.Duration = TimelineMarkerEditor.CalculateDuration(document);

            AssertEqual(true, deleted, "Editor should delete a nearby marker.");
            AssertEqual(TimelineMarkerKind.CameraKeyframe, removed.Kind, "Removed marker should report its type.");
            AssertEqual(1, clip.CameraKeyframes.Count, "One keyframe should remain.");
            AssertEqual(0f, document.Duration, "Duration should shrink to the remaining marker time.");
        }

        public void DeletesNearestDollyPoint()
        {
            var document = new CineTimelineDocument("Edit Dolly");
            TimelineClip clip = new TimelineClip("Main", 0f, 0f)
            {
                DollyPath = new DollyPath("Dolly")
            };
            clip.DollyPath.Points.Add(CreatePoint("a", 0f));
            clip.DollyPath.Points.Add(CreatePoint("b", 4f));
            document.GetCameraTrack(CameraOutputRole.Main).Clips.Add(clip);

            bool deleted = TimelineMarkerEditor.DeleteNearestMarker(
                document,
                CameraOutputRole.Main,
                4.1f,
                out TimelineMarkerSnapshot removed);

            AssertEqual(true, deleted, "Editor should delete a nearby dolly point.");
            AssertEqual(TimelineMarkerKind.DollyPoint, removed.Kind, "Removed marker should report dolly point kind.");
            AssertEqual(1, clip.DollyPath.Points.Count, "One dolly point should remain.");
            AssertEqual("a", clip.DollyPath.Points[0].Id, "Nearest point should be removed.");
        }

        public void IgnoresMarkersOutsideRequestedRole()
        {
            var document = new CineTimelineDocument("Role");
            TimelineClip mainClip = new TimelineClip("Main", 0f, 0f);
            mainClip.CameraKeyframes.Add(CreateKeyframe("main", 0f));
            document.GetCameraTrack(CameraOutputRole.Main).Clips.Add(mainClip);

            TimelineClip previewClip = new TimelineClip("Preview", 0f, 0f);
            previewClip.CameraKeyframes.Add(CreateKeyframe("preview", 0f));
            document.GetCameraTrack(CameraOutputRole.Preview).Clips.Add(previewClip);

            bool deleted = TimelineMarkerEditor.DeleteNearestMarker(
                document,
                CameraOutputRole.Preview,
                0f,
                out _);

            AssertEqual(true, deleted, "Editor should delete from the requested role.");
            AssertEqual(1, mainClip.CameraKeyframes.Count, "Main role keyframe should remain.");
            AssertEqual(0, previewClip.CameraKeyframes.Count, "Preview role keyframe should be removed.");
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
