using CineCam.Models.Playback;
using UnityEngine;

namespace CineCam.Services.Entities
{
    public interface IEntityResolver
    {
        bool CanResolve(EntityBinding binding);
        EntityResolutionResult Resolve(EntityBinding binding);
    }

    public sealed class EntityResolutionResult
    {
        private EntityResolutionResult(bool isResolved, Transform transform, string message)
        {
            IsResolved = isResolved;
            Transform = transform;
            Message = message;
        }

        public bool IsResolved { get; }
        public Transform Transform { get; }
        public string Message { get; }

        public static EntityResolutionResult Resolved(Transform transform)
        {
            return new EntityResolutionResult(transform != null, transform, transform == null ? "Resolved transform was null." : null);
        }

        public static EntityResolutionResult Unresolved(string message)
        {
            return new EntityResolutionResult(false, null, message);
        }
    }
}
