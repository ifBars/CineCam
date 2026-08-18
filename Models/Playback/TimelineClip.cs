using System.Collections.Generic;
using Newtonsoft.Json;

namespace CineCam.Models.Playback
{
    public sealed class TimelineClip
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public float StartTime { get; set; }
        public float Duration { get; set; }
        public InterpolationMode Interpolation { get; set; }
        public string SourceShotName { get; set; }
        public EntityBinding EntityBinding { get; set; }
        public DollyPath DollyPath { get; set; }
        public List<CameraKeyframe> CameraKeyframes { get; set; }
        public List<AnimationActionClip> AnimationActions { get; set; }
        public Dictionary<string, string> Metadata { get; set; }

        [JsonConstructor]
        public TimelineClip(
            string id,
            string name,
            float startTime,
            float duration,
            InterpolationMode interpolation = InterpolationMode.SmoothStep,
            string sourceShotName = null,
            EntityBinding entityBinding = null,
            DollyPath dollyPath = null,
            List<CameraKeyframe> cameraKeyframes = null,
            List<AnimationActionClip> animationActions = null,
            Dictionary<string, string> metadata = null)
        {
            Id = string.IsNullOrWhiteSpace(id) ? TimelineId.New("clip") : id;
            Name = string.IsNullOrWhiteSpace(name) ? "Clip" : name;
            StartTime = startTime;
            Duration = duration < 0f ? 0f : duration;
            Interpolation = interpolation;
            SourceShotName = sourceShotName;
            EntityBinding = entityBinding;
            DollyPath = dollyPath;
            CameraKeyframes = cameraKeyframes ?? new List<CameraKeyframe>();
            AnimationActions = animationActions ?? new List<AnimationActionClip>();
            Metadata = metadata ?? new Dictionary<string, string>();
        }

        public TimelineClip(string name, float startTime, float duration)
            : this(TimelineId.New("clip"), name, startTime, duration)
        {
        }
    }
}
