using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using CineCam.UI.Components;
#if IL2CPP
using Il2CppInterop.Runtime;
#endif

namespace CineCam.UI.Timeline
{
    public sealed class TimelineClipView
    {
        private readonly GameObject rootObject;
        private readonly Text label;

        public TimelineClipView(GameObject parent, string displayName, System.Action onSelected = null)
        {
            rootObject = new GameObject("TimelineClipView");
            rootObject.transform.SetParent(parent.transform, false);

            RectTransform rect = rootObject.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.28f);
            rect.anchorMax = new Vector2(1f, 0.28f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(104f, -16f);
            rect.offsetMax = new Vector2(-104f, 16f);

            Image background = rootObject.AddComponent<Image>();
            background.color = new Color(0.09f, 0.1f, 0.11f, 0.98f);

            Button button = rootObject.AddComponent<Button>();
            button.targetGraphic = background;
            UIControls.ApplyButtonStyle(button, UIButtonStyle.Subtle);
            if (onSelected != null)
            {
#if IL2CPP
                button.onClick.AddListener(DelegateSupport.ConvertDelegate<UnityAction>(onSelected));
#else
                button.onClick.AddListener(new UnityAction(onSelected));
#endif
            }

            GameObject laneObject = new GameObject("Lane");
            laneObject.transform.SetParent(rootObject.transform, false);
            RectTransform laneRect = laneObject.AddComponent<RectTransform>();
            laneRect.anchorMin = Vector2.zero;
            laneRect.anchorMax = Vector2.one;
            laneRect.offsetMin = new Vector2(92f, 4f);
            laneRect.offsetMax = new Vector2(-4f, -4f);
            Image laneImage = laneObject.AddComponent<Image>();
            laneImage.color = new Color(0.13f, 0.28f, 0.44f, 0.96f);

            GameObject headerObject = new GameObject("TrackHeader");
            headerObject.transform.SetParent(rootObject.transform, false);
            RectTransform headerRect = headerObject.AddComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0f, 0f);
            headerRect.anchorMax = new Vector2(0f, 1f);
            headerRect.pivot = new Vector2(0f, 0.5f);
            headerRect.sizeDelta = new Vector2(88f, 0f);
            headerRect.anchoredPosition = Vector2.zero;
            Image headerImage = headerObject.AddComponent<Image>();
            headerImage.color = new Color(0.12f, 0.12f, 0.13f, 1f);

            GameObject labelObject = new GameObject("Label");
            labelObject.transform.SetParent(headerObject.transform, false);
            RectTransform labelRect = labelObject.AddComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(8f, 0f);
            labelRect.offsetMax = new Vector2(-8f, 0f);

            label = labelObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            label.fontSize = 11;
            label.color = UIControls.TextSecondary;
            label.alignment = TextAnchor.MiddleCenter;
            label.text = displayName.ToUpperInvariant();

            GameObject clipLabelObject = new GameObject("ClipLabel");
            clipLabelObject.transform.SetParent(laneObject.transform, false);
            RectTransform clipLabelRect = clipLabelObject.AddComponent<RectTransform>();
            clipLabelRect.anchorMin = Vector2.zero;
            clipLabelRect.anchorMax = Vector2.one;
            clipLabelRect.offsetMin = new Vector2(10f, 0f);
            clipLabelRect.offsetMax = new Vector2(-10f, 0f);
            Text clipLabel = clipLabelObject.AddComponent<Text>();
            clipLabel.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            clipLabel.fontSize = 11;
            clipLabel.color = new Color(0.88f, 0.94f, 1f, 0.88f);
            clipLabel.alignment = TextAnchor.MiddleLeft;
            clipLabel.text = "Camera angle";
        }

        public void SetDisplayName(string displayName)
        {
            label.text = displayName;
        }
    }
}
