using CineCam.Models.Playback;
using UnityEngine;

namespace CineCam.Services.Entities
{
    public sealed class SceneObjectEntityResolver : IEntityResolver
    {
        public bool CanResolve(EntityBinding binding)
        {
            return binding != null &&
                   (binding.Kind == EntityBindingKind.SceneObject ||
                    binding.Kind == EntityBindingKind.TransformPath);
        }

        public EntityResolutionResult Resolve(EntityBinding binding)
        {
            string path = !string.IsNullOrWhiteSpace(binding.TransformPath)
                ? binding.TransformPath
                : binding.EntityId;

            if (string.IsNullOrWhiteSpace(path))
            {
                return EntityResolutionResult.Unresolved("Scene object binding has no transform path.");
            }

            GameObject gameObject = GameObject.Find(path);
            if (gameObject == null || gameObject.transform == null)
            {
                return EntityResolutionResult.Unresolved($"Scene object was not found: {path}");
            }

            return EntityResolutionResult.Resolved(gameObject.transform);
        }
    }
}
