using CineCam.Models.Playback;
using CineCam.Services.Entities;

namespace CineCam.Services.Animation
{
    public sealed class AnimationTargetRegistry
    {
        private readonly CineEntityRegistry entityRegistry;
        private readonly AnimationControlService animationControlService;

        public AnimationTargetRegistry(CineEntityRegistry entityRegistry = null, AnimationControlService animationControlService = null)
        {
            this.entityRegistry = entityRegistry ?? CineEntityRegistry.CreateDefault();
            this.animationControlService = animationControlService ?? new AnimationControlService();
        }

        public AnimationTarget Resolve(EntityBinding binding)
        {
            EntityResolutionResult entity = entityRegistry.Resolve(binding);
            if (!entity.IsResolved)
            {
                return AnimationTarget.Unavailable(entity.Message);
            }

            return animationControlService.GetTarget(entity.Transform);
        }
    }
}
