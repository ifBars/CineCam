using System.Collections.Generic;
#if MONO
using ScheduleOne.AvatarFramework.Animation;
#else
using Il2CppScheduleOne.AvatarFramework.Animation;
#endif
using UnityEngine;

namespace CineCam.Services
{
    public sealed class NpcEyeMovementController
    {
        private const float NpcCheckInterval = 5.0f;

        private readonly Dictionary<AvatarLookController, bool> avatarLookControllers = new Dictionary<AvatarLookController, bool>();
        private bool controllersDisabled;
        private float lastNpcCheckTime;

        public void Disable()
        {
            if (!Core.DisableNPCEyeMovement.Value || controllersDisabled)
            {
                return;
            }

            AvatarLookController[] controllers = UnityEngine.Object.FindObjectsOfType<AvatarLookController>();
            if (controllers.Length == 0)
            {
                return;
            }

            avatarLookControllers.Clear();
            foreach (AvatarLookController controller in controllers)
            {
                DisableController(controller);
            }

            controllersDisabled = true;
            lastNpcCheckTime = Time.time;
        }

        public void Update(bool freeCamEnabled)
        {
            if (!freeCamEnabled || !controllersDisabled)
            {
                return;
            }

            if (Time.time - lastNpcCheckTime < NpcCheckInterval)
            {
                return;
            }

            DisableNewControllers();
            lastNpcCheckTime = Time.time;
        }

        public void Restore()
        {
            if (!controllersDisabled || avatarLookControllers.Count == 0)
            {
                return;
            }

            foreach (KeyValuePair<AvatarLookController, bool> entry in avatarLookControllers)
            {
                AvatarLookController controller = entry.Key;
                if (controller != null)
                {
                    controller.AutoLookAtPlayer = entry.Value;
                }
            }

            avatarLookControllers.Clear();
            controllersDisabled = false;
        }

        private void DisableNewControllers()
        {
            if (!Core.DisableNPCEyeMovement.Value)
            {
                return;
            }

            AvatarLookController[] currentControllers = UnityEngine.Object.FindObjectsOfType<AvatarLookController>();
            foreach (AvatarLookController controller in currentControllers)
            {
                if (controller != null && !avatarLookControllers.ContainsKey(controller))
                {
                    DisableController(controller);
                }
            }
        }

        private void DisableController(AvatarLookController controller)
        {
            if (controller == null || avatarLookControllers.ContainsKey(controller))
            {
                return;
            }

            avatarLookControllers[controller] = controller.AutoLookAtPlayer;
            controller.AutoLookAtPlayer = false;

            if (controller.Aim != null)
            {
                controller.Aim.enabled = false;
            }
        }
    }
}
