using System.Collections.Generic;
using Newtonsoft.Json;

namespace CineCam.Models.Playback
{
    public sealed class TimelineTrack
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public TimelineTrackType Type { get; set; }
        public bool Enabled { get; set; }
        public bool Locked { get; set; }
        public CameraOutputRole CameraOutputRole { get; set; }
        public EntityBinding EntityBinding { get; set; }
        public List<TimelineClip> Clips { get; set; }
        public Dictionary<string, string> Metadata { get; set; }

        [JsonConstructor]
        public TimelineTrack(
            string id,
            string name,
            TimelineTrackType type,
            bool enabled = true,
            bool locked = false,
            CameraOutputRole cameraOutputRole = CameraOutputRole.Main,
            EntityBinding entityBinding = null,
            List<TimelineClip> clips = null,
            Dictionary<string, string> metadata = null)
        {
            Id = string.IsNullOrWhiteSpace(id) ? TimelineId.New("track") : id;
            Name = string.IsNullOrWhiteSpace(name) ? $"{type} Track" : name;
            Type = type;
            Enabled = enabled;
            Locked = locked;
            CameraOutputRole = cameraOutputRole;
            EntityBinding = entityBinding;
            Clips = clips ?? new List<TimelineClip>();
            Metadata = metadata ?? new Dictionary<string, string>();
        }

        public static TimelineTrack CreateDefaultCameraTrack()
        {
            return new TimelineTrack(
                TimelineId.New("track"),
                "Camera 1",
                TimelineTrackType.Camera,
                cameraOutputRole: CameraOutputRole.Main);
        }
    }
}
