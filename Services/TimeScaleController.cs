#if MONO
using ScheduleOne.DevUtilities;
using ScheduleOne.GameTime;
#else
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.GameTime;
#endif

namespace CineCam.Services
{
    public sealed class TimeScaleController
    {
        private bool isFrozen;
        private float originalTimeMultiplier;

        public bool ToggleFreeze()
        {
            if (!NetworkSingleton<TimeManager>.InstanceExists)
            {
                return isFrozen;
            }

            TimeManager timeManager = NetworkSingleton<TimeManager>.Instance;

            if (!isFrozen)
            {
                originalTimeMultiplier = GetTimeMultiplier(timeManager);
                SetTimeMultiplier(timeManager, 0f);
                isFrozen = true;
                return isFrozen;
            }

            SetTimeMultiplier(timeManager, originalTimeMultiplier);
            isFrozen = false;
            return isFrozen;
        }

        public void RestoreIfFrozen()
        {
            if (!isFrozen)
            {
                return;
            }

            if (NetworkSingleton<TimeManager>.InstanceExists)
            {
                SetTimeMultiplier(NetworkSingleton<TimeManager>.Instance, originalTimeMultiplier);
            }

            isFrozen = false;
        }

        private static float GetTimeMultiplier(TimeManager timeManager)
        {
            return timeManager.TimeSpeedMultiplier;
        }

        private static void SetTimeMultiplier(TimeManager timeManager, float multiplier)
        {
            timeManager.SetTimeSpeedMultiplier(multiplier);
        }
    }
}
