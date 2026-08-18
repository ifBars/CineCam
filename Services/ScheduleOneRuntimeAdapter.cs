using System.Reflection;
#if MONO
using ScheduleOne.DevUtilities;
using ScheduleOne.PlayerScripts;
using ScheduleOne.Vehicles;
#else
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.PlayerScripts;
using Il2CppScheduleOne.Vehicles;
#endif

namespace CineCam.Services
{
    public static class ScheduleOneRuntimeAdapter
    {
        public static bool GetLocalPlayerIsDriver(LandVehicle vehicle)
        {
            if (vehicle == null)
            {
                return false;
            }

            return vehicle.LocalPlayerIsDriver;
        }

        public static PropertyInfo GetVehicleProperty(string monoName, string il2CppName)
        {
#if IL2CPP
            string propertyName = il2CppName;
#else
            string propertyName = monoName;
#endif
            return typeof(LandVehicle).GetProperty(
                propertyName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        }

        public static void ApplyVehicleHandbrake(LandVehicle vehicle)
        {
            if (vehicle == null)
            {
                return;
            }

            vehicle.BrakesApplied = true;
            vehicle.handbrakeOverride = true;
        }

        public static void SetPlayerCanMove(bool canMove)
        {
            if (!PlayerSingleton<PlayerMovement>.InstanceExists)
            {
                return;
            }

            PlayerSingleton<PlayerMovement>.Instance.CanMove = canMove;
        }

        public static void SetPlayerCanJump(bool canJump)
        {
            if (!PlayerSingleton<PlayerMovement>.InstanceExists)
            {
                return;
            }

#if IL2CPP
            PlayerSingleton<PlayerMovement>.Instance.CanJump = canJump;
#else
            PlayerSingleton<PlayerMovement>.Instance.CanJump = canJump;
#endif
        }
    }
}
