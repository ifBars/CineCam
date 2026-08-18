using CineCam.Models;
using CineCam.Models.Playback;
using CineCam.Services.Playback;

namespace CineCam.Tests.Playback
{
    public sealed class LegacyShotSequenceImporterTests
    {
        public void ImportsShotsAsSingleCameraTrack()
        {
            var importer = new LegacyShotSequenceImporter();
            var shots = new List<CameraShot>
            {
                CreateShot("B", 1f),
                CreateShot("A", 2f)
            };

            CineTimelineDocument document = importer.ImportShots("Legacy Route", shots, 2f, 0.5f);

            AssertEqual("Legacy Route", document.Name, "Timeline name should come from import request.");
            AssertEqual(1, document.Tracks.Count, "Importer should create one camera track.");
            AssertEqual(1, document.Tracks[0].Clips.Count, "Importer should create one camera path clip.");
            AssertEqual(2, document.Tracks[0].Clips[0].CameraKeyframes.Count, "Importer should create one keyframe per shot.");
            AssertEqual(0f, document.Tracks[0].Clips[0].CameraKeyframes[0].Time, "First keyframe should start at zero.");
            AssertEqual(2.5f, document.Tracks[0].Clips[0].CameraKeyframes[1].Time, "Second keyframe should include transition plus hold spacing.");
            AssertEqual(3.0f, document.Duration, "Duration should include final hold.");
            AssertEqual("true", document.Metadata["legacyImport"], "Timeline should be marked as a legacy import.");
        }

        public void ImportsSequenceInDeclaredShotOrderAndRecordsMissingShots()
        {
            var importer = new LegacyShotSequenceImporter();
            var sequence = new CameraSequence("Sequence A", new List<string> { "Shot 2", "Missing", "Shot 1" }, 4f, 1f);
            var shots = new List<CameraShot>
            {
                CreateShot("Shot 1", 1f),
                CreateShot("Shot 2", 2f)
            };

            CineTimelineDocument document = importer.ImportSequence(sequence, shots);
            List<CameraKeyframe> keyframes = document.Tracks[0].Clips[0].CameraKeyframes;

            AssertEqual("Sequence A", document.Name, "Timeline name should come from sequence.");
            AssertEqual(2, keyframes.Count, "Importer should skip missing shots.");
            AssertEqual(2f, keyframes[0].FieldOfView, "First keyframe should follow sequence shot order.");
            AssertEqual(1f, keyframes[1].FieldOfView, "Second keyframe should follow sequence shot order.");
            AssertEqual("Missing", document.Metadata["missingShotNames"], "Missing legacy shots should be recorded in metadata.");
            AssertEqual(6f, document.Duration, "Sequence duration should use sequence transition and hold durations.");
        }

        private static CameraShot CreateShot(string name, float fieldOfView)
        {
            return new CameraShot(
                name,
                new Vector3JsonConverter(0f, 0f, 0f),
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
