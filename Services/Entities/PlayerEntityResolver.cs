using CineCam.Models.Playback;
using UnityEngine;
#if MONO
using ScheduleOne.PlayerScripts;
#else
using Il2CppScheduleOne.PlayerScripts;
#endif

namespace CineCam.Services.Entities
{
    public sealed class PlayerEntityResolver : IEntityResolver
    {
        public bool CanResolve(EntityBinding binding)
        {
            return binding != null && binding.Kind == EntityBindingKind.LocalPlayer;
        }

        public EntityResolutionResult Resolve(EntityBinding binding)
        {
            if (Player.Local == null || Player.Local.transform == null)
            {
                return EntityResolutionResult.Unresolved("Local player is not available.");
            }

            return EntityResolutionResult.Resolved(Player.Local.transform);
        }
    }
}
