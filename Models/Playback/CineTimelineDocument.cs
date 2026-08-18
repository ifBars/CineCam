using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace CineCam.Models.Playback
{
    public sealed class CineTimelineDocument
    {
        public const int CurrentSchemaVersion = 1;

        public string Id { get; set; }
        public int SchemaVersion { get; set; }
        public string Name { get; set; }
        public float Duration { get; set; }
        public bool LoopEnabled { get; set; }
        public List<TimelineTrack> Tracks { get; set; }
        public Dictionary<string, string> Metadata { get; set; }

        [JsonConstructor]
        public CineTimelineDocument(
            string id,
            int schemaVersion,
            string name,
            float duration,
            bool loopEnabled = false,
            List<TimelineTrack> tracks = null,
            Dictionary<string, string> metadata = null)
        {
            Id = string.IsNullOrWhiteSpace(id) ? TimelineId.New("timeline") : id;
            SchemaVersion = schemaVersion <= 0 ? CurrentSchemaVersion : schemaVersion;
            Name = string.IsNullOrWhiteSpace(name) ? "Untitled" : name;
            Duration = duration < 0f ? 0f : duration;
            LoopEnabled = loopEnabled;
            Tracks = tracks ?? new List<TimelineTrack> { TimelineTrack.CreateDefaultCameraTrack() };
            Metadata = metadata ?? new Dictionary<string, string>();
        }

        public CineTimelineDocument(string name = "Untitled")
            : this(
                TimelineId.New("timeline"),
                CurrentSchemaVersion,
                name,
                0f)
        {
        }

        public TimelineTrack GetPrimaryCameraTrack()
        {
            return GetCameraTrack(CameraOutputRole.Main);
        }

        public TimelineTrack GetCameraTrack(CameraOutputRole role)
        {
            TimelineTrack cameraTrack = Tracks.FirstOrDefault(track =>
                track.Type == TimelineTrackType.Camera &&
                track.CameraOutputRole == role);

            if (cameraTrack != null)
            {
                return cameraTrack;
            }

            cameraTrack = TimelineTrack.CreateDefaultCameraTrack();
            cameraTrack.CameraOutputRole = role;
            cameraTrack.Name = $"{role} Camera";
            Tracks.Add(cameraTrack);
            return cameraTrack;
        }
    }

    internal static class TimelineId
    {
        public static string New(string prefix)
        {
            return $"{prefix}-{Guid.NewGuid():N}";
        }
    }
}
