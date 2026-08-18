using Newtonsoft.Json;

namespace CineCam.Models.Playback
{
    public sealed class AnimationActionClip
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public EntityBinding EntityBinding { get; set; }
        public string ClipName { get; set; }
        public float StartTime { get; set; }
        public float Duration { get; set; }
        public float CrossFadeDuration { get; set; }

        [JsonConstructor]
        public AnimationActionClip(
            string id,
            string name,
            EntityBinding entityBinding,
            string clipName,
            float startTime,
            float duration,
            float crossFadeDuration = 0.15f)
        {
            Id = string.IsNullOrWhiteSpace(id) ? TimelineId.New("animation") : id;
            Name = string.IsNullOrWhiteSpace(name) ? "Animation Action" : name;
            EntityBinding = entityBinding;
            ClipName = clipName;
            StartTime = startTime;
            Duration = duration < 0f ? 0f : duration;
            CrossFadeDuration = crossFadeDuration < 0f ? 0f : crossFadeDuration;
        }
    }
}
