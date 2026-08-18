using CineCam.Models.Playback;
using System;
using System.Collections.Generic;

namespace CineCam.Services.Entities
{
    public sealed class CineEntityRegistry
    {
        private readonly List<IEntityResolver> resolvers = new List<IEntityResolver>();

        public CineEntityRegistry()
        {
        }

        public static CineEntityRegistry CreateDefault()
        {
            var registry = new CineEntityRegistry();
            registry.Register(new PlayerEntityResolver());
            registry.Register(new SceneObjectEntityResolver());
            return registry;
        }

        public void Register(IEntityResolver resolver)
        {
            if (resolver == null)
            {
                throw new ArgumentNullException(nameof(resolver));
            }

            resolvers.Add(resolver);
        }

        public EntityResolutionResult Resolve(EntityBinding binding)
        {
            if (binding == null || binding.Kind == EntityBindingKind.None)
            {
                return EntityResolutionResult.Unresolved("No entity binding was provided.");
            }

            foreach (IEntityResolver resolver in resolvers)
            {
                if (resolver.CanResolve(binding))
                {
                    return resolver.Resolve(binding);
                }
            }

            return EntityResolutionResult.Unresolved($"No resolver was registered for entity binding kind {binding.Kind}.");
        }
    }
}
