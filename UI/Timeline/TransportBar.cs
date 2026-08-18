using CineCam.Managers;
using CineCam.UI.Components;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
#if IL2CPP
using Il2CppInterop.Runtime;
#endif

namespace CineCam.UI.Timeline
{
    public sealed class TransportBar
    {
        private readonly Button playButton;
        private readonly Button pauseButton;
        private readonly Button stopButton;
        private readonly Button previousFrameButton;
        private readonly Button nextFrameButton;
        private readonly Button loopButton;
        private readonly Dropdown speedDropdown;
        private readonly Text timeText;
        private bool loopEnabled;
        private readonly float[] speedOptions = { 0.25f, 0.5f, 1f, 2f, 4f };

        public TransportBar(GameObject parent)
        {
            GameObject root = new GameObject("TransportBar");
            root.transform.SetParent(parent.transform, false);
            RootObject = root;

            UIControls.SetLayout(root, 670f, 36f);

            UIControls.AddHorizontalLayout(root, 8f, TextAnchor.MiddleCenter);

            previousFrameButton = CreateTransportButton(root, "|<", "PreviousFrameButton", () => Core.Instance?.CameraManager?.StepTimelineFrame(-1), UIButtonStyle.Subtle);
            playButton = CreateTransportButton(root, "Play", "PlayTimelineButton", () => Core.Instance?.CameraManager?.PlayTimeline(), UIButtonStyle.Primary);
            pauseButton = CreateTransportButton(root, "Pause", "PauseTimelineButton", () => Core.Instance?.CameraManager?.PauseTimeline(), UIButtonStyle.Subtle);
            stopButton = CreateTransportButton(root, "Stop", "StopTimelineButton", () => Core.Instance?.CameraManager?.StopTimeline(), UIButtonStyle.Subtle);
            nextFrameButton = CreateTransportButton(root, ">|", "NextFrameButton", () => Core.Instance?.CameraManager?.StepTimelineFrame(1), UIButtonStyle.Subtle);
            loopButton = CreateTransportButton(root, "Loop", "LoopTimelineButton", ToggleLoop, UIButtonStyle.Subtle);
            speedDropdown = CreateSpeedDropdown(root);

            timeText = UIControls.CreateLabel(root, "00:00.00 / 00:00.00", "TimelineTimeText");
            UIControls.SetLayout(timeText.gameObject, 170f, UIControls.StandardControlHeight);
            UIControls.StyleControlText(timeText, 13, TextAnchor.MiddleLeft);
        }

        public GameObject RootObject { get; }

        public void UpdateCameraStatus(CinematicCameraManager cameraManager)
        {
            bool hasCamera = cameraManager != null;
            playButton.interactable = hasCamera;
            pauseButton.interactable = hasCamera;
            stopButton.interactable = hasCamera;
            previousFrameButton.interactable = hasCamera;
            nextFrameButton.interactable = hasCamera;
            loopButton.interactable = hasCamera;
            speedDropdown.interactable = hasCamera;

            if (timeText != null)
            {
                timeText.text = hasCamera
                    ? $"{FormatTime(cameraManager.TimelineCurrentTime)} / {FormatTime(cameraManager.TimelineDuration)}"
                    : "Waiting for camera";
            }
        }

        private void ToggleLoop()
        {
            loopEnabled = !loopEnabled;
            Core.Instance?.CameraManager?.SetTimelineLoop(loopEnabled);
        }

        private static Button CreateTransportButton(GameObject parent, string text, string name, System.Action action, UIButtonStyle style)
        {
            Button button = UIControls.CreateButton(parent, text, name, action, style);
            UIControls.SetLayout(button.gameObject, 58f, UIControls.StandardControlHeight);
            return button;
        }

        private Dropdown CreateSpeedDropdown(GameObject parent)
        {
            Dropdown dropdown = UIControls.CreateDropdown(parent, "TimelineSpeedDropdown", "1x", 84f);
            dropdown.options.Clear();
            dropdown.options.Add(new Dropdown.OptionData("0.25x"));
            dropdown.options.Add(new Dropdown.OptionData("0.5x"));
            dropdown.options.Add(new Dropdown.OptionData("1x"));
            dropdown.options.Add(new Dropdown.OptionData("2x"));
            dropdown.options.Add(new Dropdown.OptionData("4x"));
            dropdown.value = 2;

#if IL2CPP
            System.Action<int> onValueChanged = OnSpeedChanged;
            dropdown.onValueChanged.AddListener(DelegateSupport.ConvertDelegate<UnityAction<int>>(onValueChanged));
#else
            UnityAction<int> onValueChanged = OnSpeedChanged;
            dropdown.onValueChanged.AddListener(onValueChanged);
#endif
            return dropdown;
        }

        private void OnSpeedChanged(int selectedIndex)
        {
            if (selectedIndex < 0 || selectedIndex >= speedOptions.Length)
            {
                return;
            }

            Core.Instance?.CameraManager?.SetTimelinePlaybackSpeed(speedOptions[selectedIndex]);
        }

        private static string FormatTime(float seconds)
        {
            int minutes = Mathf.FloorToInt(seconds / 60f);
            float remainingSeconds = seconds - (minutes * 60f);
            return $"{minutes:00}:{remainingSeconds:00.00}";
        }
    }
}
