using CineCam.Models.Playback;
using System.Collections.Generic;
using UnityEngine;
#if MONO
using ScheduleOne.PlayerScripts;
#else
using Il2CppScheduleOne.PlayerScripts;
#endif

namespace CineCam.Services.Cameras
{
    public sealed class CameraRigManager
    {
        private readonly PlayerCamera sourcePlayerCamera;
        private readonly Dictionary<CameraOutputRole, CineCameraRig> rigs = new Dictionary<CameraOutputRole, CineCameraRig>();
        private readonly MultiDisplayController multiDisplayController = new MultiDisplayController();

        public CameraRigManager(PlayerCamera sourcePlayerCamera)
        {
            this.sourcePlayerCamera = sourcePlayerCamera;
        }

        public CineCameraRig MainRig => GetOrCreateRig(CameraOutputRole.Main);
        public string MultiDisplayStatus => multiDisplayController.GetStatus();
        public int AvailableDisplayCount => multiDisplayController.AvailableDisplayCount;

        public CineCameraRig GetOrCreateRig(CameraOutputRole role)
        {
            if (rigs.TryGetValue(role, out CineCameraRig existingRig) && existingRig?.RootObject != null)
            {
                return existingRig;
            }

            CineCameraRig rig = CreateRig(role);
            rigs[role] = rig;
            return rig;
        }

        public void SetOnlyActive(CameraOutputRole role)
        {
            foreach (KeyValuePair<CameraOutputRole, CineCameraRig> pair in rigs)
            {
                pair.Value.SetActive(pair.Key == role);
            }

            GetOrCreateRig(role).SetActive(true);
        }

        public void DisableAll()
        {
            foreach (CineCameraRig rig in rigs.Values)
            {
                rig.SetActive(false);
            }
        }

        public string AssignRigToDisplay(CameraOutputRole role, int displayIndex)
        {
            return multiDisplayController.AssignRigToDisplay(GetOrCreateRig(role), displayIndex);
        }

        public void DestroyAll()
        {
            foreach (CineCameraRig rig in rigs.Values)
            {
                if (rig.RootObject != null)
                {
                    UnityEngine.Object.Destroy(rig.RootObject);
                }
            }

            rigs.Clear();
        }

        private CineCameraRig CreateRig(CameraOutputRole role)
        {
            GameObject root = new GameObject($"CineCamRig_{role}");
            UnityEngine.Object.DontDestroyOnLoad(root);

            Camera camera = root.AddComponent<Camera>();
            CopySourceCamera(camera);
            camera.enabled = false;

            var rig = new CineCameraRig(root, camera, role);
            rig.SetDisplayIndex(0);
            return rig;
        }

        private void CopySourceCamera(Camera targetCamera)
        {
            Camera sourceCamera = sourcePlayerCamera != null ? sourcePlayerCamera.Camera : Camera.main;
            if (sourceCamera != null)
            {
                targetCamera.CopyFrom(sourceCamera);
            }
        }
    }
}
