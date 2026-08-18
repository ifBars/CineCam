using CineCam.Managers;
using CineCam.Models.Playback;
using CineCam.UI.Components;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
#if IL2CPP
using Il2CppInterop.Runtime;
#endif

namespace CineCam.UI.Timeline
{
    public sealed class TimelinePanel
    {
        private readonly GameObject rootObject;
        private readonly TransportBar transportBar;
        private readonly Text statusText;
        private readonly Slider scrubber;
        private readonly Dropdown dollyModeDropdown;
        private readonly Dropdown cameraRoleDropdown;
        private readonly Dropdown displayOutputDropdown;
        private readonly Dropdown savedTimelineDropdown;
        private readonly InputField timelineNameInput;
        private readonly Button newTimelineButton;
        private readonly Button saveTimelineButton;
        private readonly Button loadTimelineButton;
        private readonly Button refreshTimelineListButton;
        private readonly Button captureDollyPointButton;
        private readonly Button captureRoleKeyframeButton;
        private readonly Button deleteMarkerButton;
        private readonly Button attachLocalPlayerButton;
        private readonly Button attachTransformPathButton;
        private readonly InputField attachTransformPathInput;
        private readonly RectTransform rootRect;
        private readonly LayoutElement controlsBandLayout;
        private readonly GameObject trackArea;
        private readonly GameObject markerLayer;
        private readonly GameObject primaryControls;
        private readonly GameObject timelineFileControls;
        private readonly Text startTimeText;
        private readonly Text endTimeText;
        private readonly List<string> savedTimelineNames = new List<string>();
        private bool isUpdatingScrubber;
        private bool isUpdatingCameraRole;
        private bool isUpdatingDisplayOutput;
        private bool hasLoadedSavedTimelineOptions;
        private bool replayControlsVisible = true;
        private string markerSignature = string.Empty;
        private int lastDisplayOptionCount = -1;

        public TimelinePanel(GameObject parent, MelonLoader.MelonLogger.Instance loggerInstance)
        {
            rootObject = new GameObject("TimelinePanel");
            rootObject.transform.SetParent(parent.transform, false);

            rootRect = rootObject.AddComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0f, 0f);
            rootRect.anchorMax = new Vector2(1f, 0f);
            rootRect.pivot = new Vector2(0.5f, 0f);
            rootRect.sizeDelta = new Vector2(0f, 224f);
            rootRect.anchoredPosition = Vector2.zero;

            Image background = rootObject.AddComponent<Image>();
            background.color = UIControls.PanelBackground;

            UIControls.AddVerticalLayout(rootObject, 6f, TextAnchor.MiddleCenter, new RectOffset(18, 18, 8, 10));

            trackArea = new GameObject("TimelineTrackArea");
            trackArea.transform.SetParent(rootObject.transform, false);
            UIControls.SetLayout(trackArea, height: 78f, flexibleWidth: 1f);

            Image trackBackground = trackArea.AddComponent<Image>();
            trackBackground.color = UIControls.TrackBackground;

            GameObject rulerObject = CreateTimelineRuler(trackArea);
            markerLayer = new GameObject("TimelineMarkerLayer");
            markerLayer.transform.SetParent(rulerObject.transform, false);
            RectTransform markerLayerRect = markerLayer.AddComponent<RectTransform>();
            markerLayerRect.anchorMin = Vector2.zero;
            markerLayerRect.anchorMax = Vector2.one;
            markerLayerRect.offsetMin = Vector2.zero;
            markerLayerRect.offsetMax = Vector2.zero;

            statusText = UIControls.CreateLabel(trackArea, "No timeline loaded", "TimelineStatus");
            RectTransform statusRect = statusText.GetComponent<RectTransform>();
            statusRect.anchorMin = new Vector2(0f, 1f);
            statusRect.anchorMax = new Vector2(0f, 1f);
            statusRect.pivot = new Vector2(0f, 1f);
            statusRect.sizeDelta = new Vector2(520f, 18f);
            statusRect.anchoredPosition = new Vector2(12f, -2f);
            statusText.alignment = TextAnchor.MiddleLeft;
            statusText.fontSize = 11;
            statusText.color = new Color(0.86f, 0.88f, 0.9f, 1f);

            startTimeText = UIControls.CreateLabel(trackArea, "00:00.00", "TimelineStartTime");
            RectTransform startRect = startTimeText.GetComponent<RectTransform>();
            startRect.anchorMin = new Vector2(0f, 0f);
            startRect.anchorMax = new Vector2(0f, 0f);
            startRect.pivot = new Vector2(0f, 0f);
            startRect.sizeDelta = new Vector2(92f, 18f);
            startRect.anchoredPosition = new Vector2(12f, 4f);
            startTimeText.fontSize = 12;
            startTimeText.alignment = TextAnchor.MiddleLeft;

            endTimeText = UIControls.CreateLabel(trackArea, "00:00.00", "TimelineEndTime");
            RectTransform endRect = endTimeText.GetComponent<RectTransform>();
            endRect.anchorMin = new Vector2(1f, 0f);
            endRect.anchorMax = new Vector2(1f, 0f);
            endRect.pivot = new Vector2(1f, 0f);
            endRect.sizeDelta = new Vector2(92f, 18f);
            endRect.anchoredPosition = new Vector2(-12f, 4f);
            endTimeText.fontSize = 12;
            endTimeText.alignment = TextAnchor.MiddleRight;

            scrubber = CreateScrubber(trackArea);
            new TimelineClipView(trackArea, "Camera Track", () =>
            {
                if (statusText != null)
                {
                    statusText.text = "Camera track selected";
                }
            });

            GameObject controlsBand = new GameObject("TimelineControlsBand");
            controlsBand.transform.SetParent(rootObject.transform, false);
            controlsBandLayout = UIControls.SetLayout(controlsBand, height: 94f, flexibleWidth: 1f);
            UIControls.AddVerticalLayout(controlsBand, 6f, TextAnchor.MiddleCenter);

            primaryControls = new GameObject("PrimaryTimelineControls");
            primaryControls.transform.SetParent(controlsBand.transform, false);
            UIControls.SetLayout(primaryControls, height: 38f, flexibleWidth: 1f);
            Image primaryControlsSurface = primaryControls.AddComponent<Image>();
            primaryControlsSurface.color = UIControls.RowSurface;
            HorizontalLayoutGroup primaryControlsGroup = UIControls.AddHorizontalLayout(primaryControls, 10f, TextAnchor.MiddleCenter);
            primaryControlsGroup.padding = new RectOffset(8, 8, 4, 4);

            transportBar = new TransportBar(primaryControls);

            timelineFileControls = new GameObject("TimelineFileControls");
            timelineFileControls.transform.SetParent(primaryControls.transform, false);
            UIControls.SetLayout(timelineFileControls, 630f, 30f);
            UIControls.AddHorizontalLayout(timelineFileControls, 6f, TextAnchor.MiddleCenter);

            timelineNameInput = UIControls.CreateInputField(timelineFileControls, "Timeline name...", "TimelineNameInput");
            UIControls.SetLayout(timelineNameInput.gameObject, 160f, UIControls.StandardControlHeight);

            newTimelineButton = UIControls.CreateButton(timelineFileControls, "New", "NewTimelineButton", CreateNewTimeline, UIButtonStyle.Subtle);
            SetButtonWidth(newTimelineButton, 60f);

            saveTimelineButton = UIControls.CreateButton(timelineFileControls, "Save", "SaveTimelineButton", SaveTimeline, UIButtonStyle.Subtle);
            SetButtonWidth(saveTimelineButton, 64f);

            savedTimelineDropdown = CreateSavedTimelineDropdown(timelineFileControls);

            loadTimelineButton = UIControls.CreateButton(timelineFileControls, "Load", "LoadTimelineButton", LoadSelectedTimeline, UIButtonStyle.Subtle);
            SetButtonWidth(loadTimelineButton, 64f);

            refreshTimelineListButton = UIControls.CreateButton(timelineFileControls, "Refresh", "RefreshTimelineListButton", RefreshSavedTimelineOptions, UIButtonStyle.Subtle);
            SetButtonWidth(refreshTimelineListButton, 82f);

            GameObject cameraRoleControls = new GameObject("CameraRoleControls");
            cameraRoleControls.transform.SetParent(controlsBand.transform, false);
            UIControls.SetLayout(cameraRoleControls, height: 34f, flexibleWidth: 1f);
            Image cameraRoleSurface = cameraRoleControls.AddComponent<Image>();
            cameraRoleSurface.color = UIControls.RowSurface;
            HorizontalLayoutGroup cameraRoleControlLayout = UIControls.AddHorizontalLayout(cameraRoleControls, 6f, TextAnchor.MiddleCenter);
            cameraRoleControlLayout.padding = new RectOffset(8, 8, 2, 2);

            Text roleLabel = UIControls.CreateLabel(cameraRoleControls, "Camera", "CameraRoleLabel");
            UIControls.StyleControlText(roleLabel, 13, TextAnchor.MiddleRight);
            UIControls.SetLayout(roleLabel.gameObject, 58f, UIControls.StandardControlHeight);
            cameraRoleDropdown = CreateCameraRoleDropdown(cameraRoleControls);

            Text outputLabel = UIControls.CreateLabel(cameraRoleControls, "Output", "CameraOutputLabel");
            UIControls.StyleControlText(outputLabel, 13, TextAnchor.MiddleRight);
            UIControls.SetLayout(outputLabel.gameObject, 54f, UIControls.StandardControlHeight);
            displayOutputDropdown = CreateDisplayOutputDropdown(cameraRoleControls);

            captureRoleKeyframeButton = UIControls.CreateButton(cameraRoleControls, "Capture Key", "CaptureRoleKeyframeButton", () =>
            {
                CameraOutputRole role = GetSelectedCameraRole();
                Core.Instance?.CameraManager?.CaptureTimelineKeyframe(role);
            }, UIButtonStyle.Subtle);
            UIControls.SetLayout(captureRoleKeyframeButton.gameObject, 110f, UIControls.StandardControlHeight);

            deleteMarkerButton = UIControls.CreateButton(cameraRoleControls, "Delete Point", "DeleteTimelineMarkerButton", DeleteNearestTimelineMarker, UIButtonStyle.Subtle);
            UIControls.SetLayout(deleteMarkerButton.gameObject, 112f, UIControls.StandardControlHeight);

            attachLocalPlayerButton = UIControls.CreateButton(cameraRoleControls, "Attach Player", "AttachLocalPlayerButton", () =>
            {
                AttachCurrentCameraToLocalPlayer();
            }, UIButtonStyle.Subtle);
            SetButtonWidth(attachLocalPlayerButton, 120f);

            attachTransformPathInput = UIControls.CreateInputField(cameraRoleControls, "Target path...", "AttachTransformPathInput");
            UIControls.SetLayout(attachTransformPathInput.gameObject, 150f, UIControls.StandardControlHeight);

            attachTransformPathButton = UIControls.CreateButton(cameraRoleControls, "Attach Target", "AttachTransformPathButton", () =>
            {
                AttachCurrentCameraToTransformPath();
            }, UIButtonStyle.Subtle);
            SetButtonWidth(attachTransformPathButton, 122f);

            GameObject dollyControls = new GameObject("DollyControls");
            dollyControls.transform.SetParent(cameraRoleControls.transform, false);
            UIControls.SetLayout(dollyControls, 220f, UIControls.StandardControlHeight);
            UIControls.AddHorizontalLayout(dollyControls, 6f, TextAnchor.MiddleCenter);

            captureDollyPointButton = UIControls.CreateButton(dollyControls, "Dolly Point", "CaptureDollyPointButton", () =>
            {
                Core.Instance?.CameraManager?.CaptureDollyPoint();
            }, UIButtonStyle.Subtle);
            UIControls.SetLayout(captureDollyPointButton.gameObject, 110f, UIControls.StandardControlHeight);

            dollyModeDropdown = CreateDollyModeDropdown(dollyControls);

            loggerInstance?.Msg("CineCam timeline panel created.");
            SetReplayControlsVisible(false);
        }

        public void UpdateCameraStatus(CinematicCameraManager cameraManager)
        {
            transportBar.UpdateCameraStatus(cameraManager);
            bool hasCamera = cameraManager != null;
            if (hasCamera && !hasLoadedSavedTimelineOptions)
            {
                RefreshSavedTimelineOptions();
                hasLoadedSavedTimelineOptions = true;
            }

            SetTimelineFileControlsInteractable(hasCamera);

            if (captureDollyPointButton != null)
            {
                captureDollyPointButton.interactable = hasCamera && cameraManager.IsActive && !cameraManager.IsPlayerControlMode;
            }
            if (dollyModeDropdown != null)
            {
                dollyModeDropdown.interactable = hasCamera;
            }
            if (cameraRoleDropdown != null)
            {
                cameraRoleDropdown.interactable = hasCamera;
            }
            if (displayOutputDropdown != null)
            {
                RefreshDisplayOutputOptions(cameraManager);
                displayOutputDropdown.interactable = hasCamera;
            }
            if (captureRoleKeyframeButton != null)
            {
                captureRoleKeyframeButton.interactable = hasCamera && cameraManager.IsActive && !cameraManager.IsPlayerControlMode;
            }
            if (deleteMarkerButton != null)
            {
                deleteMarkerButton.interactable = hasCamera && cameraManager.TimelineMarkers.Count > 0;
            }
            if (attachLocalPlayerButton != null)
            {
                attachLocalPlayerButton.interactable = hasCamera && cameraManager.IsActive && !cameraManager.IsPlayerControlMode;
            }
            if (attachTransformPathInput != null)
            {
                attachTransformPathInput.interactable = hasCamera && cameraManager.IsActive && !cameraManager.IsPlayerControlMode;
            }
            if (attachTransformPathButton != null)
            {
                attachTransformPathButton.interactable = hasCamera && cameraManager.IsActive && !cameraManager.IsPlayerControlMode;
            }

            if (statusText == null)
            {
                return;
            }

            if (cameraManager == null)
            {
                statusText.text = "Waiting for camera";
                return;
            }

            UpdateCameraRole(cameraManager.ActiveCameraOutputRole);

            bool shouldShowReplayControls = cameraManager.InSequence || cameraManager.TimelineDuration > 0.01f;
            SetReplayControlsVisible(shouldShowReplayControls);

            statusText.text = cameraManager.InSequence
                ? $"Timeline playback active - {cameraManager.ActiveCameraOutputRole} - {cameraManager.MultiDisplayStatus}"
                : $"Timeline ready - {cameraManager.ActiveCameraOutputRole} - {cameraManager.MultiDisplayStatus}";

            UpdateScrubber(cameraManager);
            RenderTimelineMarkers(cameraManager);
        }

        private void SetReplayControlsVisible(bool visible)
        {
            if (replayControlsVisible == visible)
            {
                return;
            }

            replayControlsVisible = visible;
            if (trackArea != null)
            {
                trackArea.SetActive(visible);
            }

            if (transportBar?.RootObject != null)
            {
                transportBar.RootObject.SetActive(visible);
            }

            if (controlsBandLayout != null)
            {
                controlsBandLayout.minHeight = visible ? 94f : 78f;
                controlsBandLayout.preferredHeight = visible ? 94f : 78f;
            }

            if (rootRect != null)
            {
                rootRect.sizeDelta = new Vector2(0f, visible ? 224f : 112f);
            }
        }

        private static void SetButtonWidth(Button button, float width)
        {
            UIControls.SetLayout(button.gameObject, width, UIControls.StandardControlHeight);
        }

        private void SetTimelineFileControlsInteractable(bool hasCamera)
        {
            if (timelineNameInput != null)
            {
                timelineNameInput.interactable = hasCamera;
            }
            if (newTimelineButton != null)
            {
                newTimelineButton.interactable = hasCamera;
            }
            if (saveTimelineButton != null)
            {
                saveTimelineButton.interactable = hasCamera;
            }
            if (loadTimelineButton != null)
            {
                loadTimelineButton.interactable = hasCamera && savedTimelineNames.Count > 0;
            }
            if (refreshTimelineListButton != null)
            {
                refreshTimelineListButton.interactable = hasCamera;
            }
            if (savedTimelineDropdown != null)
            {
                savedTimelineDropdown.interactable = hasCamera && savedTimelineNames.Count > 0;
            }
        }

        private Dropdown CreateSavedTimelineDropdown(GameObject parent)
        {
            Dropdown dropdown = UIControls.CreateDropdown(parent, "SavedTimelineDropdown", "No saved timelines", 170f);
            dropdown.options.Clear();
            dropdown.options.Add(new Dropdown.OptionData("No saved timelines"));
            dropdown.value = 0;
            return dropdown;
        }

        private static GameObject CreateTimelineRuler(GameObject parent)
        {
            GameObject rulerObject = new GameObject("TimelineRuler");
            rulerObject.transform.SetParent(parent.transform, false);
            RectTransform rulerRect = rulerObject.AddComponent<RectTransform>();
            rulerRect.anchorMin = new Vector2(0f, 0.6f);
            rulerRect.anchorMax = new Vector2(1f, 0.6f);
            rulerRect.pivot = new Vector2(0.5f, 0.5f);
            rulerRect.offsetMin = new Vector2(104f, -4f);
            rulerRect.offsetMax = new Vector2(-104f, 4f);

            Image rulerBackground = rulerObject.AddComponent<Image>();
            rulerBackground.color = new Color(0.16f, 0.17f, 0.18f, 1f);

            for (int i = 0; i <= 20; i++)
            {
                CreateRulerTick(rulerObject, i / 20f, i % 5 == 0 ? 10f : 6f, new Color(0.8f, 0.82f, 0.86f, 0.86f));
            }

            return rulerObject;
        }

        private static void CreateRulerTick(GameObject parent, float normalizedPosition, float height, Color color)
        {
            GameObject tickObject = new GameObject("Tick");
            tickObject.transform.SetParent(parent.transform, false);
            RectTransform tickRect = tickObject.AddComponent<RectTransform>();
            tickRect.anchorMin = new Vector2(normalizedPosition, 0.5f);
            tickRect.anchorMax = new Vector2(normalizedPosition, 0.5f);
            tickRect.pivot = new Vector2(0.5f, 0.5f);
            tickRect.sizeDelta = new Vector2(2f, height);
            tickRect.anchoredPosition = Vector2.zero;

            Image tickImage = tickObject.AddComponent<Image>();
            tickImage.color = color;
        }

        private void RenderTimelineMarkers(CinematicCameraManager cameraManager)
        {
            if (markerLayer == null)
            {
                return;
            }

            IReadOnlyList<TimelineMarkerSnapshot> markers = cameraManager?.TimelineMarkers ?? new List<TimelineMarkerSnapshot>();
            float duration = cameraManager?.TimelineDuration ?? 0f;
            string nextSignature = BuildMarkerSignature(markers, duration);
            if (markerSignature == nextSignature)
            {
                return;
            }

            markerSignature = nextSignature;
            ClearMarkerLayer();

            if (duration <= 0.01f || markers.Count == 0)
            {
                return;
            }

            foreach (TimelineMarkerSnapshot marker in markers)
            {
                float normalizedPosition = Mathf.Clamp01(marker.Time / duration);
                Color color = marker.Kind == TimelineMarkerKind.DollyPoint
                    ? new Color(0.12f, 0.85f, 0.28f, 1f)
                    : new Color(0.95f, 0.22f, 0.18f, 1f);
                string label = marker.IsAttached
                    ? "A"
                    : marker.Kind == TimelineMarkerKind.DollyPoint ? "D" : "K";
                CreateTimelineMarker(markerLayer, normalizedPosition, color, label);
            }
        }

        private void ClearMarkerLayer()
        {
            for (int i = markerLayer.transform.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(markerLayer.transform.GetChild(i).gameObject);
            }
        }

        private static string BuildMarkerSignature(IReadOnlyList<TimelineMarkerSnapshot> markers, float duration)
        {
            if (markers == null || markers.Count == 0)
            {
                return $"{duration:0.000}|empty";
            }

            var parts = new List<string> { duration.ToString("0.000") };
            foreach (TimelineMarkerSnapshot marker in markers)
            {
                parts.Add($"{marker.Kind}:{marker.Time:0.000}:{marker.IsAttached}:{marker.AttachedEntityName}");
            }

            return string.Join("|", parts);
        }

        private static void CreateTimelineMarker(GameObject parent, float normalizedPosition, Color color, string label)
        {
            GameObject markerObject = new GameObject("Marker");
            markerObject.transform.SetParent(parent.transform, false);
            RectTransform markerRect = markerObject.AddComponent<RectTransform>();
            markerRect.anchorMin = new Vector2(normalizedPosition, 0.5f);
            markerRect.anchorMax = new Vector2(normalizedPosition, 0.5f);
            markerRect.pivot = new Vector2(0.5f, 0.5f);
            markerRect.sizeDelta = new Vector2(2f, 11f);
            markerRect.anchoredPosition = Vector2.zero;

            Image markerImage = markerObject.AddComponent<Image>();
            markerImage.color = color;

            GameObject labelObject = new GameObject("MarkerLabel");
            labelObject.transform.SetParent(markerObject.transform, false);
            RectTransform labelRect = labelObject.AddComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0.5f, 1f);
            labelRect.anchorMax = new Vector2(0.5f, 1f);
            labelRect.pivot = new Vector2(0.5f, 0f);
            labelRect.sizeDelta = new Vector2(18f, 12f);
            labelRect.anchoredPosition = new Vector2(0f, 2f);

            Text labelText = labelObject.AddComponent<Text>();
            labelText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            labelText.fontSize = 9;
            labelText.alignment = TextAnchor.MiddleCenter;
            labelText.color = new Color(0.92f, 0.94f, 0.98f, 0.92f);
            labelText.text = label;
        }

        private Dropdown CreateCameraRoleDropdown(GameObject parent)
        {
            Dropdown dropdown = UIControls.CreateDropdown(parent, "CameraRoleDropdown", "Main", 110f);
            dropdown.options.Clear();
            dropdown.options.Add(new Dropdown.OptionData("Main"));
            dropdown.options.Add(new Dropdown.OptionData("Preview"));
            dropdown.options.Add(new Dropdown.OptionData("Aux"));
            dropdown.value = 0;

#if IL2CPP
            System.Action<int> onValueChanged = OnCameraRoleChanged;
            dropdown.onValueChanged.AddListener(DelegateSupport.ConvertDelegate<UnityAction<int>>(onValueChanged));
#else
            UnityAction<int> onValueChanged = OnCameraRoleChanged;
            dropdown.onValueChanged.AddListener(onValueChanged);
#endif
            return dropdown;
        }

        private Dropdown CreateDisplayOutputDropdown(GameObject parent)
        {
            Dropdown dropdown = UIControls.CreateDropdown(parent, "DisplayOutputDropdown", "Main", 118f);
            dropdown.options.Clear();
            dropdown.options.Add(new Dropdown.OptionData("Main"));
            dropdown.value = 0;

#if IL2CPP
            System.Action<int> onValueChanged = OnDisplayOutputChanged;
            dropdown.onValueChanged.AddListener(DelegateSupport.ConvertDelegate<UnityAction<int>>(onValueChanged));
#else
            UnityAction<int> onValueChanged = OnDisplayOutputChanged;
            dropdown.onValueChanged.AddListener(onValueChanged);
#endif
            return dropdown;
        }

        private Dropdown CreateDollyModeDropdown(GameObject parent)
        {
            Dropdown dropdown = UIControls.CreateDropdown(parent, "DollyModeDropdown", "Smoothing", 120f);
            dropdown.options.Clear();
            dropdown.options.Add(new Dropdown.OptionData("Smoothing"));
            dropdown.options.Add(new Dropdown.OptionData("Linear"));
            dropdown.value = 0;

#if IL2CPP
            System.Action<int> onValueChanged = OnDollyModeChanged;
            dropdown.onValueChanged.AddListener(DelegateSupport.ConvertDelegate<UnityAction<int>>(onValueChanged));
#else
            UnityAction<int> onValueChanged = OnDollyModeChanged;
            dropdown.onValueChanged.AddListener(onValueChanged);
#endif
            return dropdown;
        }

        private void OnDollyModeChanged(int selectedIndex)
        {
            Core.Instance?.CameraManager?.SetDollyPathMode(selectedIndex == 1
                ? DollyPathMode.Linear
                : DollyPathMode.CatmullRom);
        }

        private void RefreshDisplayOutputOptions(CinematicCameraManager cameraManager)
        {
            if (displayOutputDropdown == null)
            {
                return;
            }

            int availableDisplays = Mathf.Clamp(cameraManager?.AvailableDisplayCount ?? 1, 1, 8);
            int optionCount = Mathf.Max(availableDisplays, 2);
            if (optionCount == lastDisplayOptionCount)
            {
                return;
            }

            int previousValue = displayOutputDropdown.value;
            isUpdatingDisplayOutput = true;
            displayOutputDropdown.options.Clear();
            displayOutputDropdown.options.Add(new Dropdown.OptionData("Main"));
            for (int displayIndex = 1; displayIndex < optionCount; displayIndex++)
            {
                displayOutputDropdown.options.Add(new Dropdown.OptionData($"Display {displayIndex + 1}"));
            }

            displayOutputDropdown.value = Mathf.Clamp(previousValue, 0, displayOutputDropdown.options.Count - 1);
            displayOutputDropdown.RefreshShownValue();
            lastDisplayOptionCount = optionCount;
            isUpdatingDisplayOutput = false;
        }

        private void OnDisplayOutputChanged(int selectedIndex)
        {
            if (isUpdatingDisplayOutput)
            {
                return;
            }

            CameraOutputRole role = GetSelectedCameraRole();
            string status = Core.Instance?.CameraManager?.AssignCameraRigToDisplay(role, selectedIndex) ?? "Waiting for camera";
            if (statusText != null)
            {
                statusText.text = $"{role} output - {status}";
            }

            Core.Instance?.LoggerInstance.Msg($"Assigned {role} camera output: {status}");
        }

        private void DeleteNearestTimelineMarker()
        {
            if (Core.Instance?.CameraManager == null)
            {
                return;
            }

            bool deleted = Core.Instance.CameraManager.DeleteNearestTimelineMarker(out TimelineMarkerSnapshot marker);
            if (statusText != null)
            {
                statusText.text = deleted
                    ? $"Deleted {FormatMarkerKind(marker.Kind)} at {FormatTime(marker.Time)}"
                    : "No point near playhead";
            }

            Core.Instance.LoggerInstance.Msg(deleted
                ? $"Deleted timeline marker: {marker.Kind} at {marker.Time:0.00}s"
                : "No timeline marker close enough to delete.");
        }

        private void AttachCurrentCameraToLocalPlayer()
        {
            if (Core.Instance?.CameraManager == null)
            {
                return;
            }

            bool attached = Core.Instance.CameraManager.AttachCurrentCameraToLocalPlayer();
            if (statusText != null)
            {
                statusText.text = attached
                    ? "Attached nearest point to player"
                    : "Could not attach at playhead";
            }

            Core.Instance.LoggerInstance.Msg(attached
                ? "Attached nearest timeline point to player."
                : "Could not attach current timeline point to player.");
        }

        private void AttachCurrentCameraToTransformPath()
        {
            if (Core.Instance?.CameraManager == null)
            {
                return;
            }

            string transformPath = attachTransformPathInput?.text;
            if (string.IsNullOrWhiteSpace(transformPath))
            {
                if (statusText != null)
                {
                    statusText.text = "Enter a target path first";
                }

                Core.Instance.LoggerInstance.Warning("Cannot attach timeline point: target path is empty.");
                return;
            }

            bool attached = Core.Instance.CameraManager.AttachCurrentCameraToTransformPath(transformPath, transformPath.Trim());
            if (statusText != null)
            {
                statusText.text = attached
                    ? "Attached nearest point to target"
                    : "Target path not found";
            }

            Core.Instance.LoggerInstance.Msg(attached
                ? $"Attached nearest timeline point to target path: {transformPath.Trim()}"
                : $"Could not attach current timeline point to target path: {transformPath.Trim()}");
        }

        private static string FormatMarkerKind(TimelineMarkerKind kind)
        {
            return kind == TimelineMarkerKind.DollyPoint ? "dolly point" : "keyframe";
        }

        private void CreateNewTimeline()
        {
            string name = string.IsNullOrWhiteSpace(timelineNameInput?.text)
                ? "Untitled"
                : timelineNameInput.text;
            Core.Instance?.CameraManager?.CreateNewTimeline(name);
            Core.Instance?.LoggerInstance.Msg($"Created timeline: {name}");
        }

        private void SaveTimeline()
        {
            if (!string.IsNullOrWhiteSpace(timelineNameInput?.text))
            {
                Core.Instance?.CameraManager?.RenameCurrentTimeline(timelineNameInput.text);
            }

            Core.Instance?.CameraManager?.SaveCurrentTimeline();
            RefreshSavedTimelineOptions();
            Core.Instance?.LoggerInstance.Msg("Saved current timeline");
        }

        private void LoadSelectedTimeline()
        {
            if (savedTimelineDropdown == null || savedTimelineNames.Count == 0)
            {
                return;
            }

            int selectedIndex = Mathf.Clamp(savedTimelineDropdown.value, 0, savedTimelineNames.Count - 1);
            string timelineName = savedTimelineNames[selectedIndex];
            Core.Instance?.CameraManager?.LoadSavedTimeline(timelineName);
            if (timelineNameInput != null)
            {
                timelineNameInput.text = timelineName;
            }
            Core.Instance?.LoggerInstance.Msg($"Loaded timeline: {timelineName}");
        }

        private void RefreshSavedTimelineOptions()
        {
            if (savedTimelineDropdown == null)
            {
                return;
            }

            savedTimelineNames.Clear();
            if (Core.Instance?.CameraManager != null)
            {
                IReadOnlyList<string> names = Core.Instance.CameraManager.ListSavedTimelineNames();
                foreach (string name in names)
                {
                    savedTimelineNames.Add(name);
                }
            }

            savedTimelineDropdown.options.Clear();
            if (savedTimelineNames.Count == 0)
            {
                savedTimelineDropdown.options.Add(new Dropdown.OptionData("No saved timelines"));
                savedTimelineDropdown.value = 0;
                SetTimelineFileControlsInteractable(Core.Instance?.CameraManager != null);
                return;
            }

            foreach (string name in savedTimelineNames)
            {
                savedTimelineDropdown.options.Add(new Dropdown.OptionData(name));
            }

            savedTimelineDropdown.value = Mathf.Clamp(savedTimelineDropdown.value, 0, savedTimelineNames.Count - 1);
            savedTimelineDropdown.RefreshShownValue();
            SetTimelineFileControlsInteractable(Core.Instance?.CameraManager != null);
        }

        private CameraOutputRole GetSelectedCameraRole()
        {
            return cameraRoleDropdown == null
                ? CameraOutputRole.Main
                : ToCameraRole(cameraRoleDropdown.value);
        }

        private static CameraOutputRole ToCameraRole(int selectedIndex)
        {
            switch (selectedIndex)
            {
                case 1:
                    return CameraOutputRole.Preview;
                case 2:
                    return CameraOutputRole.Aux;
                default:
                    return CameraOutputRole.Main;
            }
        }

        private static int ToCameraRoleIndex(CameraOutputRole role)
        {
            switch (role)
            {
                case CameraOutputRole.Preview:
                    return 1;
                case CameraOutputRole.Aux:
                    return 2;
                default:
                    return 0;
            }
        }

        private void UpdateCameraRole(CameraOutputRole role)
        {
            if (cameraRoleDropdown == null)
            {
                return;
            }

            int selectedIndex = ToCameraRoleIndex(role);
            if (cameraRoleDropdown.value == selectedIndex)
            {
                return;
            }

            isUpdatingCameraRole = true;
            cameraRoleDropdown.value = selectedIndex;
            isUpdatingCameraRole = false;
        }

        private void OnCameraRoleChanged(int selectedIndex)
        {
            if (isUpdatingCameraRole)
            {
                return;
            }

            Core.Instance?.CameraManager?.SetActiveCameraOutputRole(ToCameraRole(selectedIndex));
        }

        private Slider CreateScrubber(GameObject parent)
        {
            GameObject scrubberObject = new GameObject("TimelineScrubber");
            scrubberObject.transform.SetParent(parent.transform, false);
            RectTransform scrubberRect = scrubberObject.AddComponent<RectTransform>();
            scrubberRect.anchorMin = new Vector2(0f, 0.42f);
            scrubberRect.anchorMax = new Vector2(1f, 0.42f);
            scrubberRect.pivot = new Vector2(0.5f, 0.5f);
            scrubberRect.offsetMin = new Vector2(104f, -26f);
            scrubberRect.offsetMax = new Vector2(-104f, 18f);

            Slider slider = scrubberObject.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;

            GameObject backgroundObject = new GameObject("Background");
            backgroundObject.transform.SetParent(scrubberObject.transform, false);
            RectTransform backgroundRect = backgroundObject.AddComponent<RectTransform>();
            backgroundRect.anchorMin = Vector2.zero;
            backgroundRect.anchorMax = Vector2.one;
            backgroundRect.offsetMin = Vector2.zero;
            backgroundRect.offsetMax = Vector2.zero;
            Image background = backgroundObject.AddComponent<Image>();
            background.color = new Color(0f, 0f, 0f, 0f);

            GameObject fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(scrubberObject.transform, false);
            RectTransform fillAreaRect = fillArea.AddComponent<RectTransform>();
            fillAreaRect.anchorMin = Vector2.zero;
            fillAreaRect.anchorMax = Vector2.one;
            fillAreaRect.offsetMin = Vector2.zero;
            fillAreaRect.offsetMax = Vector2.zero;

            GameObject fillObject = new GameObject("Fill");
            fillObject.transform.SetParent(fillArea.transform, false);
            RectTransform fillRect = fillObject.AddComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            Image fill = fillObject.AddComponent<Image>();
            fill.color = new Color(0f, 0f, 0f, 0f);

            GameObject handleArea = new GameObject("HandleArea");
            handleArea.transform.SetParent(scrubberObject.transform, false);
            RectTransform handleAreaRect = handleArea.AddComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = Vector2.zero;
            handleAreaRect.offsetMax = Vector2.zero;

            GameObject handleObject = new GameObject("Handle");
            handleObject.transform.SetParent(handleArea.transform, false);
            RectTransform handleRect = handleObject.AddComponent<RectTransform>();
            handleRect.anchorMin = new Vector2(0.5f, 0.5f);
            handleRect.anchorMax = new Vector2(0.5f, 0.5f);
            handleRect.pivot = new Vector2(0.5f, 0.5f);
            handleRect.sizeDelta = new Vector2(2f, 42f);
            Image handle = handleObject.AddComponent<Image>();
            handle.color = new Color(1f, 1f, 1f, 0.92f);

            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = handle;

#if IL2CPP
            System.Action<float> onValueChanged = OnScrubberChanged;
            slider.onValueChanged.AddListener(DelegateSupport.ConvertDelegate<UnityAction<float>>(onValueChanged));
#else
            UnityAction<float> onValueChanged = OnScrubberChanged;
            slider.onValueChanged.AddListener(onValueChanged);
#endif
            return slider;
        }

        private void UpdateScrubber(CinematicCameraManager cameraManager)
        {
            if (scrubber == null || cameraManager == null)
            {
                return;
            }

            isUpdatingScrubber = true;
            scrubber.maxValue = Mathf.Max(0.01f, cameraManager.TimelineDuration);
            scrubber.value = Mathf.Clamp(cameraManager.TimelineCurrentTime, 0f, scrubber.maxValue);
            if (startTimeText != null)
            {
                startTimeText.text = FormatTime(cameraManager.TimelineCurrentTime);
            }
            if (endTimeText != null)
            {
                endTimeText.text = FormatTime(cameraManager.TimelineDuration);
            }
            isUpdatingScrubber = false;
        }

        private void OnScrubberChanged(float value)
        {
            if (isUpdatingScrubber)
            {
                return;
            }

            Core.Instance?.CameraManager?.ScrubTimelineTo(value);
        }

        private static string FormatTime(float seconds)
        {
            int minutes = Mathf.FloorToInt(seconds / 60f);
            float remainingSeconds = seconds - (minutes * 60f);
            return $"{minutes:00}:{remainingSeconds:00.00}";
        }
    }
}
