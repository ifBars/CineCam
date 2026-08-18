namespace CineCam.Models.Playback
{
    public enum TimelineTrackType
    {
        Camera,
        EntityAttachment,
        Animation,
        Marker
    }

    public enum PlaybackState
    {
        Stopped,
        Playing,
        Paused,
        Scrubbing
    }

    public enum InterpolationMode
    {
        Hold,
        Linear,
        SmoothStep,
        EaseInOut
    }

    public enum DollyPathMode
    {
        Keyframes,
        Linear,
        CatmullRom
    }

    public enum EntityBindingKind
    {
        None,
        LocalPlayer,
        Npc,
        Vehicle,
        SceneObject,
        TransformPath
    }

    public enum CameraOutputRole
    {
        Main,
        Preview,
        Aux
    }
}
