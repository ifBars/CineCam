using System;
using System.Collections.Generic;
using System.Reflection;
#if MONO
using ScheduleOne.PlayerScripts;
using ScheduleOne.Skating;
using ScheduleOne.UI;
using ScheduleOne.Vehicles;
#else
using Il2CppScheduleOne.PlayerScripts;
using Il2CppScheduleOne.Skating;
using Il2CppScheduleOne.UI;
using Il2CppScheduleOne.Vehicles;
#endif
using UnityEngine;

namespace CineCam.Services
{
    public sealed class VehicleSkateboardCameraController
    {
#if MONO
        private VehicleCamera vehicleCameraComponent;
        private SkateboardCamera skateboardCameraComponent;
        private LandVehicle activeVehicle;
        private Skateboard activeSkateboard;
#else
        private Il2CppScheduleOne.Vehicles.VehicleCamera vehicleCameraComponent;
        private Il2CppScheduleOne.Skating.SkateboardCamera skateboardCameraComponent;
        private Il2CppScheduleOne.Vehicles.LandVehicle activeVehicle;
        private Il2CppScheduleOne.Skating.Skateboard activeSkateboard;
#endif
        private bool originalVehicleCameraState;
        private bool originalSkateboardCameraState;
        private bool originalVehicleDriverState;
        private bool originalSkateboardCanMove;
        private bool vehicleComponentsFound;
        private bool skateboardComponentsFound;
        private GameObject vehicleHud;
        private GameObject vehicleCanvas;

        public bool HasActiveVehicle => activeVehicle != null;
        public bool HasVehicleComponents => vehicleComponentsFound;
        public bool HasSkateboardComponents => skateboardComponentsFound;

        public void FindComponents()
        {
            ResetTrackedReferences();

            if (Player.Local == null)
            {
                Core.Instance.LoggerInstance.Warning("FindCameraComponents: Player.Local is null");
                return;
            }

            FindVehicleComponents();
            FindSkateboardComponents();
        }

        public void DisableCameraComponents()
        {
            if (vehicleCameraComponent != null)
            {
                vehicleCameraComponent.enabled = false;
            }

            if (skateboardCameraComponent != null)
            {
                skateboardCameraComponent.enabled = false;
            }
        }

        public void RestoreCameraComponents()
        {
            if (vehicleCameraComponent != null && vehicleComponentsFound)
            {
                vehicleCameraComponent.enabled = originalVehicleCameraState;
            }

            if (skateboardCameraComponent != null && skateboardComponentsFound)
            {
                skateboardCameraComponent.enabled = originalSkateboardCameraState;
            }
        }

        public void DisableInput()
        {
            DisableVehicleInput();
            DisableSkateboardInput();
        }

        public void RestoreInput()
        {
            RestoreVehicleInput();
            RestoreSkateboardInput();
        }

        public void DisableHud()
        {
            if (vehicleCanvas != null)
            {
                vehicleCanvas.SetActive(false);
            }

            if (vehicleHud != null)
            {
                vehicleHud.SetActive(false);
            }
        }

        public void RestoreHud()
        {
            if (vehicleCanvas != null)
            {
                vehicleCanvas.SetActive(true);
            }

            if (vehicleHud != null)
            {
                vehicleHud.SetActive(true);
            }
        }

        public void StopActiveVehicle()
        {
            StopVehicle(activeVehicle);
        }

        public void Clear()
        {
            ResetTrackedReferences();
        }

        private void ResetTrackedReferences()
        {
            vehicleComponentsFound = false;
            skateboardComponentsFound = false;
            activeVehicle = null;
            activeSkateboard = null;
            vehicleCameraComponent = null;
            skateboardCameraComponent = null;
            vehicleHud = null;
            vehicleCanvas = null;
        }

        private void FindVehicleComponents()
        {
            if (Player.Local.CurrentVehicle == null)
            {
                return;
            }

            activeVehicle = Player.Local.CurrentVehicle.GetComponent<LandVehicle>();
            if (activeVehicle == null)
            {
                Core.Instance.LoggerInstance.Error("Could not get LandVehicle component from CurrentVehicle");
                return;
            }

            vehicleCameraComponent = activeVehicle.GetComponent<VehicleCamera>();
            if (vehicleCameraComponent != null)
            {
                originalVehicleCameraState = vehicleCameraComponent.enabled;
                vehicleComponentsFound = true;
            }

            originalVehicleDriverState = ScheduleOneRuntimeAdapter.GetLocalPlayerIsDriver(activeVehicle);

            Transform canvasTransform = activeVehicle.transform.Find("Canvas");
            if (canvasTransform != null)
            {
                vehicleCanvas = canvasTransform.gameObject;
            }

            VehicleCanvas vehicleCanvasObject = UnityEngine.Object.FindObjectOfType<VehicleCanvas>();
            if (vehicleCanvasObject != null)
            {
                vehicleHud = vehicleCanvasObject.gameObject;
            }
        }

        private void FindSkateboardComponents()
        {
            if (!Player.Local.IsSkating)
            {
                return;
            }

            Skateboard[] skateboards = UnityEngine.Object.FindObjectsOfType<Skateboard>();
            foreach (Skateboard skateboard in skateboards)
            {
                if (skateboard.Rider != Player.Local)
                {
                    continue;
                }

                activeSkateboard = skateboard;
                skateboardCameraComponent = skateboard.GetComponent<SkateboardCamera>();
                if (skateboardCameraComponent != null)
                {
                    originalSkateboardCameraState = skateboardCameraComponent.enabled;
                    skateboardComponentsFound = true;
                }

                originalSkateboardCanMove = skateboard.enabled;
                break;
            }
        }

        private void DisableVehicleInput()
        {
            if (activeVehicle == null || !vehicleComponentsFound)
            {
                return;
            }

            PropertyInfo driverProperty = ScheduleOneRuntimeAdapter.GetVehicleProperty("localPlayerIsDriver", "LocalPlayerIsDriver");
            PropertyInfo isInVehicleProperty = ScheduleOneRuntimeAdapter.GetVehicleProperty("localPlayerIsInVehicle", "LocalPlayerIsInVehicle");

            if (driverProperty != null && isInVehicleProperty != null)
            {
                try
                {
                    MethodInfo driverSetMethod = driverProperty.GetSetMethod(true);
                    MethodInfo inVehicleSetMethod = isInVehicleProperty.GetSetMethod(true);
                    driverSetMethod?.Invoke(activeVehicle, new object[] { false });
                    inVehicleSetMethod?.Invoke(activeVehicle, new object[] { false });
                }
                catch (Exception ex)
                {
                    Core.Instance.LoggerInstance.Error($"Error setting property: {ex.Message}");
                }
            }

            if (vehicleCameraComponent != null)
            {
                vehicleCameraComponent.enabled = false;
            }

            try
            {
                PropertyInfo throttleProperty = typeof(LandVehicle).GetProperty("currentThrottle");
                if (throttleProperty != null && throttleProperty.CanWrite)
                {
                    throttleProperty.SetValue(activeVehicle, 0f);
                }
                else
                {
                    FieldInfo throttleField = typeof(LandVehicle).GetField(
                        "currentThrottle",
                        BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    throttleField?.SetValue(activeVehicle, 0f);
                }

                PropertyInfo brakesProperty = ScheduleOneRuntimeAdapter.GetVehicleProperty("brakesApplied", "BrakesApplied");
                if (brakesProperty != null && brakesProperty.CanWrite)
                {
                    brakesProperty.SetValue(activeVehicle, true);
                }

                StopActiveVehicle();
            }
            catch (Exception ex)
            {
                Core.Instance.LoggerInstance.Error($"Failed to block vehicle input: {ex.Message}");
            }
        }

        private void DisableSkateboardInput()
        {
            if (activeSkateboard == null || !skateboardComponentsFound)
            {
                return;
            }

            activeSkateboard.enabled = false;

            if (skateboardCameraComponent != null)
            {
                skateboardCameraComponent.enabled = false;
            }
        }

        private void RestoreVehicleInput()
        {
            if (activeVehicle == null || !vehicleComponentsFound)
            {
                return;
            }

            PropertyInfo driverProperty = ScheduleOneRuntimeAdapter.GetVehicleProperty("localPlayerIsDriver", "LocalPlayerIsDriver");
            PropertyInfo isInVehicleProperty = ScheduleOneRuntimeAdapter.GetVehicleProperty("localPlayerIsInVehicle", "LocalPlayerIsInVehicle");

            if (driverProperty == null || isInVehicleProperty == null)
            {
                return;
            }

            try
            {
                MethodInfo driverSetMethod = driverProperty.GetSetMethod(true);
                MethodInfo inVehicleSetMethod = isInVehicleProperty.GetSetMethod(true);
                driverSetMethod?.Invoke(activeVehicle, new object[] { originalVehicleDriverState });
                inVehicleSetMethod?.Invoke(activeVehicle, new object[] { originalVehicleDriverState });
            }
            catch (Exception ex)
            {
                Core.Instance.LoggerInstance.Error($"Error setting property: {ex.Message}");
            }
        }

        private void RestoreSkateboardInput()
        {
            if (activeSkateboard != null && skateboardComponentsFound)
            {
                activeSkateboard.enabled = originalSkateboardCanMove;
            }
        }

        private void StopVehicle(LandVehicle vehicle)
        {
            if (vehicle == null || vehicle.Rb == null)
            {
                return;
            }

            try
            {
                vehicle.Rb.velocity = Vector3.zero;
                vehicle.Rb.angularVelocity = Vector3.zero;
                ScheduleOneRuntimeAdapter.ApplyVehicleHandbrake(vehicle);

                FieldInfo previousSpeedsField = typeof(LandVehicle).GetField(
                    "previousSpeeds",
                    BindingFlags.Instance | BindingFlags.NonPublic);

                if (previousSpeedsField != null)
                {
                    List<float> zeroSpeedList = new List<float>();
                    for (int i = 0; i < 20; i++)
                    {
                        zeroSpeedList.Add(0f);
                    }

                    previousSpeedsField.SetValue(vehicle, zeroSpeedList);
                }
            }
            catch (Exception ex)
            {
                Core.Instance.LoggerInstance.Error($"Error stopping vehicle: {ex.Message}");
            }
        }
    }
}
