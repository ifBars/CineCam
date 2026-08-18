using MelonLoader;
#if MONO
using ScheduleOne.DevUtilities;
using ScheduleOne.PlayerScripts;
#else
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.PlayerScripts;
#endif

namespace CineCam.Services
{
    internal sealed class EditorInputLockService
    {
        private const string ActiveUiElementName = "CineCam.Editor";
        private readonly MelonLogger.Instance logger;
        private PlayerMovement lockedMovement;
        private PlayerCamera lockedCamera;
        private bool previousCanMove;
        private bool previousCanJump;
        private bool previousCanLook;
        private bool hasMovementSnapshot;
        private bool hasCameraSnapshot;
        private bool isLocked;

        public EditorInputLockService(MelonLogger.Instance logger)
        {
            this.logger = logger;
        }

        public bool IsLocked => isLocked;

        public void Update(bool shouldLock)
        {
            if (!shouldLock)
            {
                Release();
                return;
            }

            PlayerMovement movement = PlayerSingleton<PlayerMovement>.InstanceExists
                ? PlayerSingleton<PlayerMovement>.Instance
                : null;
            PlayerCamera camera = PlayerSingleton<PlayerCamera>.InstanceExists
                ? PlayerSingleton<PlayerCamera>.Instance
                : null;

            if (movement == null && camera == null)
            {
                Release();
                return;
            }

            if (!isLocked || movement != lockedMovement || camera != lockedCamera)
            {
                CaptureSnapshot(movement, camera);
            }

            ApplyLock();
        }

        public void Release(bool restoreSnapshot = true)
        {
            if (!isLocked)
            {
                return;
            }

            try
            {
                if (restoreSnapshot && hasMovementSnapshot && lockedMovement != null)
                {
                    lockedMovement.CanMove = previousCanMove;
                    lockedMovement.CanJump = previousCanJump;
                }

                if (hasCameraSnapshot && lockedCamera != null)
                {
                    lockedCamera.RemoveActiveUIElement(ActiveUiElementName);
                    if (restoreSnapshot)
                    {
                        lockedCamera.SetCanLook(previousCanLook);
                    }
                }
            }
            catch (System.Exception ex)
            {
                logger?.Warning($"Failed to restore player input after editor lock: {ex.Message}");
            }
            finally
            {
                ClearSnapshot();
            }
        }

        public bool CurrentGameInputIsLocked()
        {
            bool movementLocked = !PlayerSingleton<PlayerMovement>.InstanceExists ||
                                  (!PlayerSingleton<PlayerMovement>.Instance.CanMove &&
                                   !PlayerSingleton<PlayerMovement>.Instance.CanJump);
            bool lookLocked = !PlayerSingleton<PlayerCamera>.InstanceExists ||
                              !PlayerSingleton<PlayerCamera>.Instance.CanLook;
            bool gameplayInputBlocked = !PlayerSingleton<PlayerCamera>.InstanceExists ||
                                        PlayerSingleton<PlayerCamera>.Instance.ActiveUIElements.Contains(ActiveUiElementName);

            return movementLocked && lookLocked && gameplayInputBlocked;
        }

        private void CaptureSnapshot(PlayerMovement movement, PlayerCamera camera)
        {
            Release();

            lockedMovement = movement;
            lockedCamera = camera;
            hasMovementSnapshot = movement != null;
            hasCameraSnapshot = camera != null;

            if (hasMovementSnapshot)
            {
                previousCanMove = movement.CanMove;
                previousCanJump = movement.CanJump;
            }

            if (hasCameraSnapshot)
            {
                previousCanLook = camera.CanLook;
            }

            isLocked = true;
        }

        private void ApplyLock()
        {
            if (lockedMovement != null)
            {
                lockedMovement.CanMove = false;
                lockedMovement.CanJump = false;
            }

            if (lockedCamera != null)
            {
                lockedCamera.SetCanLook(false);
                lockedCamera.AddActiveUIElement(ActiveUiElementName);
            }
        }

        private void ClearSnapshot()
        {
            lockedMovement = null;
            lockedCamera = null;
            hasMovementSnapshot = false;
            hasCameraSnapshot = false;
            previousCanMove = false;
            previousCanJump = false;
            previousCanLook = false;
            isLocked = false;
        }
    }
}
