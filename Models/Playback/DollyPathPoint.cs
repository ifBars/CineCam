using Newtonsoft.Json;

namespace CineCam.Models.Playback
{
    public sealed class DollyPathPoint
    {
        public string Id { get; set; }
        public float Time { get; set; }
        public Vector3JsonConverter Position { get; set; }
        public QuaternionJsonConverter Rotation { get; set; }
        public float FieldOfView { get; set; }
        public EntityBinding EntityBinding { get; set; }
        public Vector3JsonConverter LocalPositionOffset { get; set; }
        public QuaternionJsonConverter LocalRotationOffset { get; set; }

        [JsonConstructor]
        public DollyPathPoint(
            string id,
            float time,
            Vector3JsonConverter position,
            QuaternionJsonConverter rotation,
            float fieldOfView,
            EntityBinding entityBinding = null,
            Vector3JsonConverter localPositionOffset = null,
            QuaternionJsonConverter localRotationOffset = null)
        {
            Id = string.IsNullOrWhiteSpace(id) ? TimelineId.New("dolly-point") : id;
            Time = time;
            Position = position ?? new Vector3JsonConverter(0f, 0f, 0f);
            Rotation = rotation ?? new QuaternionJsonConverter(0f, 0f, 0f, 1f);
            FieldOfView = fieldOfView;
            EntityBinding = entityBinding;
            LocalPositionOffset = localPositionOffset;
            LocalRotationOffset = localRotationOffset;
        }

        public CameraKeyframe ToKeyframe()
        {
            return new CameraKeyframe(
                Id,
                Time,
                Position,
                Rotation,
                FieldOfView,
                EntityBinding,
                LocalPositionOffset,
                LocalRotationOffset);
        }
    }
}
