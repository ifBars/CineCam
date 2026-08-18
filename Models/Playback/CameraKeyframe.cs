using Newtonsoft.Json;
using UnityEngine;

namespace CineCam.Models.Playback
{
    public sealed class CameraKeyframe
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
        public CameraKeyframe(
            string id,
            float time,
            Vector3JsonConverter position,
            QuaternionJsonConverter rotation,
            float fieldOfView,
            EntityBinding entityBinding = null,
            Vector3JsonConverter localPositionOffset = null,
            QuaternionJsonConverter localRotationOffset = null)
        {
            Id = string.IsNullOrWhiteSpace(id) ? TimelineId.New("keyframe") : id;
            Time = time;
            Position = position ?? new Vector3JsonConverter(Vector3.zero);
            Rotation = rotation ?? new QuaternionJsonConverter(Quaternion.identity);
            FieldOfView = fieldOfView;
            EntityBinding = entityBinding;
            LocalPositionOffset = localPositionOffset;
            LocalRotationOffset = localRotationOffset;
        }

        public CameraKeyframe(float time, Vector3 position, Quaternion rotation, float fieldOfView)
            : this(
                TimelineId.New("keyframe"),
                time,
                new Vector3JsonConverter(position),
                new QuaternionJsonConverter(rotation),
                fieldOfView)
        {
        }
    }
}
