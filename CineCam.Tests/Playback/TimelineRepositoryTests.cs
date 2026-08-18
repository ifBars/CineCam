using CineCam.Models;
using CineCam.Models.Playback;
using CineCam.Services.Playback;

namespace CineCam.Tests.Playback
{
    public sealed class TimelineRepositoryTests
    {
        public void SaveLoadListDeleteRoundTrip()
        {
            string root = CreateTempDirectory();
            var repository = new TimelineRepository(root);
            var document = new CineTimelineDocument("Route A");
            TimelineTrack cameraTrack = document.GetPrimaryCameraTrack();
            var clip = new TimelineClip("Opening Dolly", 0f, 3f);
            clip.CameraKeyframes.Add(new CameraKeyframe(
                "kf-a",
                0f,
                new Vector3JsonConverter(0f, 0f, 0f),
                new QuaternionJsonConverter(0f, 0f, 0f, 1f),
                60f));
            clip.CameraKeyframes.Add(new CameraKeyframe(
                "kf-b",
                3f,
                new Vector3JsonConverter(1f, 2f, 3f),
                new QuaternionJsonConverter(0f, 0f, 0f, 1f),
                45f));
            cameraTrack.Clips.Add(clip);
            document.Duration = 3f;

            repository.Save(document);

            CineTimelineDocument loaded = repository.Load("Route A");
            AssertNotNull(loaded, "Expected saved timeline to load.");
            AssertEqual("Route A", loaded.Name, "Timeline name should round-trip.");
            AssertEqual(1, loaded.Tracks.Count, "Timeline should keep one camera track.");
            AssertEqual(1, loaded.Tracks[0].Clips.Count, "Camera track should keep one clip.");
            AssertEqual(2, loaded.Tracks[0].Clips[0].CameraKeyframes.Count, "Clip should keep two keyframes.");

            IReadOnlyList<CineTimelineDocument> allTimelines = repository.LoadAll();
            AssertEqual(1, allTimelines.Count, "Repository should list the saved timeline.");

            bool deleted = repository.Delete("Route A");
            AssertTrue(deleted, "Delete should report success for an existing timeline.");
            AssertEqual(0, repository.LoadAll().Count, "Repository should be empty after deletion.");
        }

        public void SanitizesInvalidFileNameCharacters()
        {
            string root = CreateTempDirectory();
            var repository = new TimelineRepository(root);
            var document = new CineTimelineDocument("A:B?C");

            repository.Save(document);

            string expectedPath = Path.Combine(root, "A_B_C.json");
            AssertTrue(File.Exists(expectedPath), "Repository should save using a sanitized filename.");
        }

        private static string CreateTempDirectory()
        {
            string root = Path.Combine(Path.GetTempPath(), "CineCam.Tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            return root;
        }

        private static void AssertTrue(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void AssertNotNull(object value, string message)
        {
            if (value == null)
            {
                throw new InvalidOperationException(message);
            }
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
