using MelonLoader;

namespace CineCam.Configuration
{
    public sealed class CineCamSettings
    {
        public MelonPreferences_Category Category { get; }
        public MelonPreferences_Entry<float> CameraMovementSpeed { get; }
        public MelonPreferences_Entry<bool> ShowControlsOnStartup { get; }
        public MelonPreferences_Entry<float> CameraFollowSmoothness { get; }
        public MelonPreferences_Entry<bool> ShowGridOverlay { get; }
        public MelonPreferences_Entry<float> DefaultFov { get; }
        public MelonPreferences_Entry<float> CameraZoomSpeed { get; }
        public MelonPreferences_Entry<bool> DisableNPCEyeMovement { get; }
        public MelonPreferences_Entry<bool> DisableCameraEffectsInFreeCam { get; }

        private CineCamSettings(
            MelonPreferences_Category category,
            MelonPreferences_Entry<float> cameraMovementSpeed,
            MelonPreferences_Entry<bool> showControlsOnStartup,
            MelonPreferences_Entry<float> cameraFollowSmoothness,
            MelonPreferences_Entry<bool> showGridOverlay,
            MelonPreferences_Entry<float> defaultFov,
            MelonPreferences_Entry<float> cameraZoomSpeed,
            MelonPreferences_Entry<bool> disableNpcEyeMovement,
            MelonPreferences_Entry<bool> disableCameraEffectsInFreeCam)
        {
            Category = category;
            CameraMovementSpeed = cameraMovementSpeed;
            ShowControlsOnStartup = showControlsOnStartup;
            CameraFollowSmoothness = cameraFollowSmoothness;
            ShowGridOverlay = showGridOverlay;
            DefaultFov = defaultFov;
            CameraZoomSpeed = cameraZoomSpeed;
            DisableNPCEyeMovement = disableNpcEyeMovement;
            DisableCameraEffectsInFreeCam = disableCameraEffectsInFreeCam;
        }

        public static CineCamSettings Create()
        {
            MelonPreferences_Category category = MelonPreferences.CreateCategory("CineCam");
            MelonPreferences_Entry<bool> showControlsOnStartup = category.CreateEntry(
                "ShowControlsOnStartup",
                false,
                "Show Controls on Startup",
                "Show the controls help window when the game starts");
            MelonPreferences_Entry<bool> startupVisibilityMigrationApplied = category.CreateEntry(
                "StartupVisibilityDefaultMigrated",
                false,
                "Startup Visibility Default Migrated",
                "Tracks the one-time migration from the old visible-by-default editor startup behavior");

            if (!startupVisibilityMigrationApplied.Value)
            {
                showControlsOnStartup.Value = false;
                startupVisibilityMigrationApplied.Value = true;
                MelonPreferences.Save();
            }

            return new CineCamSettings(
                category,
                category.CreateEntry("CameraMovementSpeed", 10.0f, "Camera Movement Speed", "Controls how fast the camera moves in free cam mode"),
                showControlsOnStartup,
                category.CreateEntry("CameraFollowSmoothness", 0.1f, "Camera Follow Smoothness", "Controls how smoothly the camera follows the player in camera follow mode (lower = faster)"),
                category.CreateEntry("ShowGridOverlay", false, "Show Grid Overlay", "Show a grid overlay on the screen for composition"),
                category.CreateEntry("DefaultFOV", 60.0f, "Default FOV", "The default field of view for the camera"),
                category.CreateEntry("CameraZoomSpeed", 1.0f, "Camera Zoom Speed", "Controls how fast the camera zooms in and out"),
                category.CreateEntry("DisableNPCEyeMovement", true, "Disable NPC Eye Movement", "When enabled, NPCs won't look at the player when free cam is active, preventing NPCs from breaking the fourth wall in your shots"),
                category.CreateEntry("DisableCameraEffectsInFreeCam", true, "Disable Camera Effects in Free-Cam", "When enabled, disables camera bob and sprint FOV changes while in free-cam mode"));
        }
    }
}
