using CineCam.Managers;
using System;
using UnityEngine;
#if MONO
using ScheduleOne.PlayerScripts;
#else
using Il2CppScheduleOne.PlayerScripts;
#endif

namespace CineCam.Services
{
    public sealed class CameraFollowController
    {
        private readonly PlayerCamera playerCamera;
        private readonly Func<bool> isPlayerControlMode;
        private readonly Func<bool> isCameraLocked;
        private readonly Func<Vector3> getLockedPosition;
        private readonly Func<Quaternion> getLockedRotation;
        private readonly Action<Vector3, Quaternion> updateLockedCameraState;

        private CameraFollowMode currentMode = CameraFollowMode.None;
        private Transform followTarget;
        private Vector3 localPositionOffset;
        private Vector3 worldPositionOffset;
        private bool useLocalSpaceOffset = true;
        private bool positionEnabled = true;
        private bool rotationEnabled = true;

        public bool IsActive => currentMode != CameraFollowMode.None;
        public bool IsPositionActive => (currentMode & CameraFollowMode.Position) == CameraFollowMode.Position;
        public bool IsRotationActive => (currentMode & CameraFollowMode.Rotation) == CameraFollowMode.Rotation;
        public CameraFollowMode CurrentMode => currentMode;

        public bool PositionEnabled
        {
            get => positionEnabled;
            set => positionEnabled = value;
        }

        public bool RotationEnabled
        {
            get => rotationEnabled;
            set => rotationEnabled = value;
        }

        public CameraFollowController(
            PlayerCamera playerCamera,
            Func<bool> isPlayerControlMode,
            Func<bool> isCameraLocked,
            Func<Vector3> getLockedPosition,
            Func<Quaternion> getLockedRotation,
            Action<Vector3, Quaternion> updateLockedCameraState)
        {
            this.playerCamera = playerCamera ?? throw new ArgumentNullException(nameof(playerCamera));
            this.isPlayerControlMode = isPlayerControlMode ?? throw new ArgumentNullException(nameof(isPlayerControlMode));
            this.isCameraLocked = isCameraLocked ?? throw new ArgumentNullException(nameof(isCameraLocked));
            this.getLockedPosition = getLockedPosition ?? throw new ArgumentNullException(nameof(getLockedPosition));
            this.getLockedRotation = getLockedRotation ?? throw new ArgumentNullException(nameof(getLockedRotation));
            this.updateLockedCameraState = updateLockedCameraState ?? throw new ArgumentNullException(nameof(updateLockedCameraState));
        }

        public void Update()
        {
            if (currentMode == CameraFollowMode.None || !isPlayerControlMode() || playerCamera == null || playerCamera.transform == null)
            {
                return;
            }

            if (followTarget != null)
            {
                UpdateCurrentTarget();
                return;
            }

            if (Player.Local != null)
            {
                UpdateFallbackTarget();
                return;
            }

            Core.Instance.LoggerInstance.Warning("Camera follow mode: Target references are null. Disabling follow.");
            Disable();
        }

        public void SetMode(CameraFollowMode mode)
        {
            if (mode != CameraFollowMode.None && !isPlayerControlMode())
            {
                Core.Instance.LoggerInstance.Msg("Camera follow mode requires player control mode (F6) to be active.");
                return;
            }

            if (mode != CameraFollowMode.None && (Player.Local == null || Player.Local.transform == null))
            {
                Core.Instance.LoggerInstance.Warning("Cannot enable camera follow mode: Player reference is null.");
                return;
            }

            if (mode != CameraFollowMode.None && (playerCamera == null || playerCamera.transform == null))
            {
                Core.Instance.LoggerInstance.Warning("Cannot enable camera follow mode: Camera reference is null.");
                return;
            }

            CameraFollowMode previousMode = currentMode;
            currentMode = mode;

            Transform targetTransform = ResolveDefaultTarget(mode);
            followTarget = targetTransform;

            ConfigurePositionMode(mode, previousMode, targetTransform);
            ConfigureRotationMode(mode, previousMode);
            LogModeStatus(mode);
        }

        public void Toggle()
        {
            bool effectivePositionEnabled = positionEnabled;
            bool effectiveRotationEnabled = rotationEnabled;

            if (!effectivePositionEnabled && !effectiveRotationEnabled)
            {
                effectivePositionEnabled = true;
                effectiveRotationEnabled = true;
            }

            CameraFollowMode nextMode = CameraFollowMode.None;

            if (currentMode == CameraFollowMode.None)
            {
                if (effectivePositionEnabled)
                {
                    nextMode = CameraFollowMode.Position;
                }
                else if (effectiveRotationEnabled)
                {
                    nextMode = CameraFollowMode.Rotation;
                }
            }
            else if (currentMode == CameraFollowMode.Position)
            {
                nextMode = effectiveRotationEnabled ? CameraFollowMode.Rotation : CameraFollowMode.None;
            }
            else if (currentMode == CameraFollowMode.Rotation)
            {
                nextMode = effectivePositionEnabled && effectiveRotationEnabled
                    ? CameraFollowMode.Position | CameraFollowMode.Rotation
                    : CameraFollowMode.None;
            }

            SetMode(nextMode);
        }

        public void Disable()
        {
            currentMode = CameraFollowMode.None;
            followTarget = null;

            if (isPlayerControlMode() && playerCamera != null && isCameraLocked())
            {
                playerCamera.transform.rotation = getLockedRotation();
            }
        }

        public void SetTarget(Transform target)
        {
            if (target == null)
            {
                Core.Instance.LoggerInstance.Warning("Cannot set null follow target");
                return;
            }

            followTarget = target;

            if (IsPositionActive && playerCamera?.transform != null)
            {
                ConfigureLocalOffset(target);
                return;
            }

            Core.Instance.LoggerInstance.Msg($"Follow target set to: {target.name}");
        }

        public Transform GetTarget()
        {
            return followTarget;
        }

        public void AdjustPositionOffset(Vector3 offsetAdjustment)
        {
            if (followTarget == null)
            {
                Core.Instance.LoggerInstance.Warning("No follow target set");
                return;
            }

            if (useLocalSpaceOffset)
            {
                localPositionOffset += offsetAdjustment;
                Core.Instance.LoggerInstance.Msg($"Local position offset adjusted by: {offsetAdjustment}");
            }
            else
            {
                worldPositionOffset += offsetAdjustment;
                Core.Instance.LoggerInstance.Msg($"World position offset adjusted by: {offsetAdjustment}");
            }
        }

        private void UpdateCurrentTarget()
        {
            try
            {
                float smoothness = GetSmoothness();

                if (IsPositionActive)
                {
                    Vector3 targetCameraPosition = useLocalSpaceOffset
                        ? followTarget.TransformPoint(localPositionOffset)
                        : followTarget.position + worldPositionOffset;

                    playerCamera.transform.position = Vector3.Lerp(
                        playerCamera.transform.position,
                        targetCameraPosition,
                        Time.deltaTime / smoothness);

                    updateLockedCameraState(playerCamera.transform.position, getLockedRotation());
                }
                else if (isCameraLocked())
                {
                    playerCamera.transform.position = getLockedPosition();
                }

                if (IsRotationActive)
                {
                    RotateToward(followTarget.position, smoothness);
                }
            }
            catch (Exception ex)
            {
                currentMode = CameraFollowMode.None;
                Core.Instance.LoggerInstance.Error($"Error in camera follow mode: {ex.Message}\n{ex.StackTrace}");
            }
        }

        private void UpdateFallbackTarget()
        {
            try
            {
                Vector3 targetPosition;
                if (Player.Local.CurrentVehicle != null)
                {
                    targetPosition = Player.Local.CurrentVehicle.transform.position;
                    followTarget = Player.Local.CurrentVehicle.transform;
                }
                else
                {
                    targetPosition = Player.Local.transform.position;
                    followTarget = Player.Local.transform;
                }

                float smoothness = GetSmoothness();

                if (IsPositionActive)
                {
                    Vector3 targetCameraPosition = targetPosition + worldPositionOffset;
                    playerCamera.transform.position = Vector3.Lerp(
                        playerCamera.transform.position,
                        targetCameraPosition,
                        Time.deltaTime / smoothness);
                    updateLockedCameraState(playerCamera.transform.position, getLockedRotation());
                }

                if (IsRotationActive)
                {
                    if (isCameraLocked() && !IsPositionActive)
                    {
                        playerCamera.transform.position = getLockedPosition();
                    }

                    RotateToward(targetPosition, smoothness);
                }
            }
            catch (Exception ex)
            {
                currentMode = CameraFollowMode.None;
                Core.Instance.LoggerInstance.Error($"Error in camera follow mode fallback: {ex.Message}\n{ex.StackTrace}");
            }
        }

        private void RotateToward(Vector3 targetPosition, float smoothness)
        {
            Vector3 directionToTarget = targetPosition - playerCamera.transform.position;
            if (directionToTarget == Vector3.zero)
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(directionToTarget);
            playerCamera.transform.rotation = Quaternion.Slerp(
                playerCamera.transform.rotation,
                targetRotation,
                Time.deltaTime / smoothness);
        }

        private Transform ResolveDefaultTarget(CameraFollowMode mode)
        {
            if (mode == CameraFollowMode.None)
            {
                return null;
            }

            return Player.Local.CurrentVehicle != null
                ? Player.Local.CurrentVehicle.transform
                : Player.Local.transform;
        }

        private void ConfigurePositionMode(CameraFollowMode mode, CameraFollowMode previousMode, Transform targetTransform)
        {
            if ((mode & CameraFollowMode.Position) == CameraFollowMode.Position &&
                (previousMode & CameraFollowMode.Position) != CameraFollowMode.Position &&
                targetTransform != null)
            {
                ConfigureLocalOffset(targetTransform);
                return;
            }

            if ((mode & CameraFollowMode.Position) != CameraFollowMode.Position &&
                (previousMode & CameraFollowMode.Position) == CameraFollowMode.Position)
            {
                Core.Instance.LoggerInstance.Msg("Camera follow mode: Position following disabled");
            }
        }

        private void ConfigureLocalOffset(Transform targetTransform)
        {
            Vector3 worldOffset = playerCamera.transform.position - targetTransform.position;

            try
            {
                localPositionOffset = targetTransform.InverseTransformPoint(playerCamera.transform.position);
                worldPositionOffset = worldOffset;
                useLocalSpaceOffset = true;

                Core.Instance.LoggerInstance.Msg("Camera follow mode: Position following enabled (local space)");
            }
            catch (Exception)
            {
                localPositionOffset = Vector3.zero;
                worldPositionOffset = worldOffset;
                useLocalSpaceOffset = false;

                Core.Instance.LoggerInstance.Msg("Camera follow mode: Position following enabled (world space fallback)");
            }
        }

        private void ConfigureRotationMode(CameraFollowMode mode, CameraFollowMode previousMode)
        {
            if ((mode & CameraFollowMode.Rotation) == CameraFollowMode.Rotation &&
                (previousMode & CameraFollowMode.Rotation) != CameraFollowMode.Rotation)
            {
                updateLockedCameraState(playerCamera.transform.position, playerCamera.transform.rotation);
                Core.Instance.LoggerInstance.Msg("Camera follow mode: Rotation following enabled");
                return;
            }

            if ((mode & CameraFollowMode.Rotation) != CameraFollowMode.Rotation &&
                (previousMode & CameraFollowMode.Rotation) == CameraFollowMode.Rotation)
            {
                if (isPlayerControlMode() && isCameraLocked() && (mode & CameraFollowMode.Position) != CameraFollowMode.Position)
                {
                    playerCamera.transform.rotation = getLockedRotation();
                }

                Core.Instance.LoggerInstance.Msg("Camera follow mode: Rotation following disabled");
            }
        }

        private void LogModeStatus(CameraFollowMode mode)
        {
            if (mode == CameraFollowMode.None)
            {
                Core.Instance.LoggerInstance.Msg("Camera follow mode: Disabled");
            }
            else if (mode == (CameraFollowMode.Position | CameraFollowMode.Rotation))
            {
                Core.Instance.LoggerInstance.Msg("Camera follow mode: Position and Rotation following enabled");
            }
        }

        private static float GetSmoothness()
        {
            return Core.Instance != null && Core.CameraFollowSmoothness != null && Core.CameraFollowSmoothness.Value > 0.001f
                ? Core.CameraFollowSmoothness.Value
                : 0.1f;
        }
    }
}
