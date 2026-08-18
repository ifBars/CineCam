namespace CineCam.Models.Playback
{
    public sealed class TimelineMarkerSnapshot
    {
        public TimelineMarkerSnapshot(
            float time,
            TimelineMarkerKind kind,
            CameraOutputRole role,
            string label,
            EntityBinding entityBinding = null)
        {
            Time = time;
            Kind = kind;
            Role = role;
            Label = string.IsNullOrWhiteSpace(label) ? kind.ToString() : label;
            EntityBinding = entityBinding;
            IsAttached = entityBinding != null && entityBinding.Kind != EntityBindingKind.None;
            AttachedEntityName = IsAttached
                ? entityBinding.DisplayName ?? entityBinding.EntityId ?? entityBinding.Kind.ToString()
                : string.Empty;
        }

        public float Time { get; }
        public TimelineMarkerKind Kind { get; }
        public CameraOutputRole Role { get; }
        public string Label { get; }
        public EntityBinding EntityBinding { get; }
        public bool IsAttached { get; }
        public string AttachedEntityName { get; }
    }

    public enum TimelineMarkerKind
    {
        CameraKeyframe,
        DollyPoint
    }
}
