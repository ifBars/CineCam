using UnityEngine;

namespace CineCam.Services.Cameras
{
    public sealed class MultiDisplayController
    {
        private readonly bool[] activatedDisplays = new bool[8];
        private bool activationAttempted;
        private string lastStatus = "Single display";

        public int AvailableDisplayCount => Display.displays != null ? Display.displays.Length : 1;

        public string GetStatus()
        {
            if (AvailableDisplayCount <= 1)
            {
                return activationAttempted ? "Display unavailable" : "Single display";
            }

            return lastStatus;
        }

        public string AssignRigToDisplay(CineCameraRig rig, int displayIndex)
        {
            if (rig == null)
            {
                lastStatus = "No camera rig";
                return lastStatus;
            }

            if (displayIndex <= 0)
            {
                rig.SetDisplayIndex(0);
                lastStatus = AvailableDisplayCount <= 1 ? "Single display" : "Main display";
                return lastStatus;
            }

            string status = ActivateDisplay(displayIndex);
            if (status.EndsWith("active"))
            {
                rig.SetDisplayIndex(displayIndex);
            }

            return status;
        }

        public string ActivateDisplay(int displayIndex)
        {
            activationAttempted = true;

            if (AvailableDisplayCount <= 1)
            {
                lastStatus = "Display unavailable";
                return lastStatus;
            }

            if (displayIndex <= 0 || displayIndex >= AvailableDisplayCount || displayIndex >= activatedDisplays.Length)
            {
                lastStatus = "Display unavailable";
                return lastStatus;
            }

            if (!activatedDisplays[displayIndex])
            {
                Display.displays[displayIndex].Activate();
                activatedDisplays[displayIndex] = true;
            }

            lastStatus = $"Display {displayIndex + 1} active";
            return lastStatus;
        }
    }
}
