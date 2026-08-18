using CineCam.Models.Playback;
using UnityEngine;

namespace CineCam.Services.Cameras
{
    public sealed class CineCameraRig
    {
        public CineCameraRig(GameObject rootObject, Camera camera, CameraOutputRole role)
        {
            RootObject = rootObject;
            Camera = camera;
            Role = role;
        }

        public GameObject RootObject { get; }
        public Camera Camera { get; }
        public CameraOutputRole Role { get; }
        public int DisplayIndex { get; private set; }
        public Transform TransformSource { get; private set; }
        public bool IsActive => RootObject != null && RootObject.activeSelf;

        public void SetActive(bool active)
        {
            if (RootObject != null)
            {
                RootObject.SetActive(active);
            }

            if (Camera != null)
            {
                Camera.enabled = active;
            }
        }

        public void SetDisplayIndex(int displayIndex)
        {
            DisplayIndex = Mathf.Max(0, displayIndex);
            if (Camera != null)
            {
                Camera.targetDisplay = DisplayIndex;
            }
        }

        public void SetTransformSource(Transform source)
        {
            TransformSource = source;
        }

        public void ApplyTransform(Vector3 position, Quaternion rotation, float fieldOfView)
        {
            if (RootObject != null)
            {
                RootObject.transform.position = position;
                RootObject.transform.rotation = rotation;
            }

            if (Camera != null)
            {
                Camera.fieldOfView = fieldOfView;
            }
        }
    }
}
