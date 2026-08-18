using Newtonsoft.Json;

namespace CineCam.Models.Playback
{
    public sealed class EntityBinding
    {
        public EntityBindingKind Kind { get; set; }
        public string EntityId { get; set; }
        public string DisplayName { get; set; }
        public string TransformPath { get; set; }

        [JsonConstructor]
        public EntityBinding(
            EntityBindingKind kind = EntityBindingKind.None,
            string entityId = null,
            string displayName = null,
            string transformPath = null)
        {
            Kind = kind;
            EntityId = entityId;
            DisplayName = displayName;
            TransformPath = transformPath;
        }

        public static EntityBinding None => new EntityBinding();

        public static EntityBinding LocalPlayer(string displayName = "Local Player")
        {
            return new EntityBinding(EntityBindingKind.LocalPlayer, "local-player", displayName);
        }

        public static EntityBinding ForTransformPath(string transformPath, string displayName = null)
        {
            return new EntityBinding(EntityBindingKind.TransformPath, transformPath, displayName, transformPath);
        }
    }
}
