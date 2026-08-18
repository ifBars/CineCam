using System;
using UnityEngine;
#if MONO
using ScheduleOne.PlayerScripts;
#else
using Il2CppScheduleOne.PlayerScripts;
#endif

namespace CineCam.Services
{
    public sealed class CameraMotionController
    {
        private const float MinFov = 10f;
        private const float PrecisionModeMultiplier = 0.3f;

        private readonly PlayerCamera playerCamera;
        private readonly Func<bool> isCameraLocked;
        private readonly Func<bool> isPlayerControlMode;

        private float initialFov;
        private bool isPrecisionModeActive;
        private float normalCameraSpeed = 10.0f;

        public CameraMotionController(
            PlayerCamera playerCamera,
            Func<bool> isCameraLocked,
            Func<bool> isPlayerControlMode)
        {
            this.playerCamera = playerCamera ?? throw new ArgumentNullException(nameof(playerCamera));
            this.isCameraLocked = isCameraLocked ?? throw new ArgumentNullException(nameof(isCameraLocked));
            this.isPlayerControlMode = isPlayerControlMode ?? throw new ArgumentNullException(nameof(isPlayerControlMode));
            initialFov = playerCamera.Camera.fieldOfView;
        }

        public float CurrentFov => playerCamera.Camera.fieldOfView;

        public float FreeCamSpeed
        {
            get => playerCamera.FreeCamSpeed;
            set
            {
                if (playerCamera != null && playerCamera.FreeCamEnabled && !isPlayerControlMode() && !isCameraLocked())
                {
                    playerCamera.FreeCamSpeed = value;
                }
            }
        }

        public void CaptureInitialFov()
        {
            initialFov = playerCamera.Camera.fieldOfView;
        }

        public void Move(Vector3 direction)
        {
            if (playerCamera.FreeCamEnabled && !isCameraLocked() && !isPlayerControlMode())
            {
                float moveSpeed = Core.CameraMovementSpeed.Value * Time.deltaTime;
                playerCamera.transform.position += direction * moveSpeed;
            }
        }

        public void SetFov(float newFov)
        {
            if (newFov < MinFov)
            {
                newFov = MinFov;
            }

            playerCamera.OverrideFOV(newFov, 0.1f);
            Core.DefaultFov.Value = newFov;
        }

        public void ResetFov()
        {
            SetFov(initialFov);
        }

        public void Zoom(float zoomAmount)
        {
            if (!playerCamera.FreeCamEnabled && !isCameraLocked())
            {
                return;
            }

            SetFov(CurrentFov - zoomAmount);
        }

        public void SetFreeCamSpeed(float speed)
        {
            FreeCamSpeed = speed;
        }

        public void SetPrecisionMode(bool enabled)
        {
            if (isPrecisionModeActive == enabled)
            {
                return;
            }

            isPrecisionModeActive = enabled;

            if (enabled)
            {
                if (normalCameraSpeed <= 0f)
                {
                    normalCameraSpeed = playerCamera.FreeCamSpeed > 0f
                        ? playerCamera.FreeCamSpeed
                        : Core.CameraMovementSpeed.Value;
                }

                playerCamera.FreeCamSpeed = normalCameraSpeed * PrecisionModeMultiplier;
            }
            else
            {
                playerCamera.FreeCamSpeed = normalCameraSpeed;
            }
        }
    }
}
