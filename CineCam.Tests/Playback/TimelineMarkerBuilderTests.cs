using CineCam.Models;
using CineCam.Models.Playback;
using CineCam.Services.Playback;

namespace CineCam.Tests.Playback
{
    public sealed class TimelineMarkerBuilderTests
    {
        public void BuildsOrderedCameraAndDollyMarkersForActiveRole()
        {
            var document = new CineTimelineDocument("Markers");
            TimelineClip mainClip = new TimelineClip("Main", 0f, 5f);
            document.GetCameraTrack(CameraOutputRole.Main).Clips.Add(mainClip);
            mainClip.CameraKeyframes.Add(CreateKeyframe("main-late", 4f));
            mainClip.CameraKeyframes.Add(CreateKeyframe("main-early", 1f));
            mainClip.DollyPath = new DollyPath("Main Dolly");
            mainClip.DollyPath.Points.Add(CreatePoint("main-dolly", 2f));

            TimelineClip previewClip = new TimelineClip("Preview", 0f, 5f);
            document.GetCameraTrack(CameraOutputRole.Preview).Clips.Add(previewClip);
            previewClip.CameraKeyframes.Add(CreateKeyframe("preview", 3f));

            IReadOnlyList<TimelineMarkerSnapshot> markers = TimelineMarkerBuilder.Build(document, CameraOutputRole.Main);

            AssertEqual(3, markers.Count, "Builder should include only markers for the requested camera role.");
            AssertEqual(1f, markers[0].Time, "Markers should be ordered by timeline time.");
            AssertEqual(TimelineMarkerKind.CameraKeyframe, markers[0].Kind, "First marker should be the early keyframe.");
            AssertEqual(2f, markers[1].Time, "Dolly point should keep its authored time.");
            AssertEqual(TimelineMarkerKind.DollyPoint, markers[1].Kind, "Second marker should be the dolly point.");
            AssertEqual(4f, markers[2].Time, "Late keyframe should be last.");
        }

        public void ReturnsEmptyMarkersForMissingDocument()
        {
            IReadOnlyList<TimelineMarkerSnapshot> markers = TimelineMarkerBuilder.Build(null, CameraOutputRole.Main);

            AssertEqual(0, markers.Count, "Missing documents should have no timeline markers.");
        }

        public void MarksAttachedKeyframesAndDollyPoints()
        {
            var document = new CineTimelineDocument("Attached Markers");
            TimelineClip clip = new TimelineClip("Main", 0f, 5f);
            document.GetCameraTrack(CameraOutputRole.Main).Clips.Add(clip);

            CameraKeyframe keyframe = CreateKeyframe("attached-key", 1f);
            keyframe.EntityBinding = EntityBinding.LocalPlayer("Player");
            clip.CameraKeyframes.Add(keyframe);

            clip.DollyPath = new DollyPath("Attached Dolly");
            DollyPathPoint point = CreatePoint("attached-dolly", 2f);
            point.EntityBinding = EntityBinding.ForTransformPath("World/Target", "Target");
            clip.DollyPath.Points.Add(point);

            IReadOnlyList<TimelineMarkerSnapshot> markers = TimelineMarkerBuilder.Build(document, CameraOutputRole.Main);

            AssertEqual(true, markers[0].IsAttached, "Attached keyframes should be visible in marker snapshots.");
            AssertEqual("Player", markers[0].AttachedEntityName, "Attached keyframe should expose a user-facing entity name.");
            AssertEqual(EntityBindingKind.LocalPlayer, markers[0].EntityBinding.Kind, "Attached keyframe should carry its entity binding.");
            AssertEqual(true, markers[1].IsAttached, "Attached dolly points should be visible in marker snapshots.");
            AssertEqual("Target", markers[1].AttachedEntityName, "Attached dolly point should expose a user-facing entity name.");
            AssertEqual(EntityBindingKind.TransformPath, markers[1].EntityBinding.Kind, "Attached dolly point should carry its entity binding.");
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
