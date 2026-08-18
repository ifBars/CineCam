using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using System;
#if IL2CPP
using Il2CppInterop.Runtime;
#endif

namespace CineCam.UI.Components // Changed namespace to CineCam.UI.Components
{
    public enum UIButtonStyle
    {
        Default,
        Primary,
        Subtle
    }

    public static class UIControls
    {
        public const float CompactControlHeight = 28f;
        public const float StandardControlHeight = 30f;

        public static readonly Color PanelBackground = new Color(0.075f, 0.075f, 0.075f, 0.98f);
        public static readonly Color TrackBackground = new Color(0.055f, 0.055f, 0.055f, 0.96f);
        public static readonly Color RowSurface = new Color(0.09f, 0.09f, 0.09f, 0.72f);
        public static readonly Color ControlBackground = new Color(0.02f, 0.02f, 0.02f, 0.96f);
        public static readonly Color ControlBackgroundSubtle = new Color(0.14f, 0.14f, 0.14f, 0.96f);
        public static readonly Color ControlHighlight = new Color(0.3f, 0.7f, 1f, 0.95f);
        public static readonly Color TextPrimary = Color.white;
        public static readonly Color TextSecondary = new Color(0.74f, 0.78f, 0.84f, 1f);
        public static readonly Color TextMuted = new Color(0.58f, 0.6f, 0.64f, 0.86f);

        private static Font _defaultFont;

        private static Font GetDefaultFont()
        {
            if (_defaultFont == null)
            {
                _defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                if (_defaultFont == null)
                {
                    Debug.LogWarning("UIControls: Arial.ttf not found, UI text may not display correctly.");
                    // Fallback to Unity's default UI font if Arial isn't available for some reason
                    _defaultFont = Font.CreateDynamicFontFromOSFont("Arial", 14); // Or some other safe fallback
                }
            }
            return _defaultFont;
        }

        public static LayoutElement SetLayout(GameObject gameObject, float width = -1f, float height = -1f, float flexibleWidth = -1f)
        {
            LayoutElement layout = gameObject.GetComponent<LayoutElement>() ?? gameObject.AddComponent<LayoutElement>();
            if (width >= 0f)
            {
                layout.minWidth = width;
                layout.preferredWidth = width;
            }

            if (height >= 0f)
            {
                layout.minHeight = height;
                layout.preferredHeight = height;
            }

            if (flexibleWidth >= 0f)
            {
                layout.flexibleWidth = flexibleWidth;
            }

            return layout;
        }

        public static HorizontalLayoutGroup AddHorizontalLayout(
            GameObject gameObject,
            float spacing,
            TextAnchor alignment,
            bool forceExpandWidth = false)
        {
            HorizontalLayoutGroup layout = gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = alignment;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = forceExpandWidth;
            layout.childForceExpandHeight = true;
            return layout;
        }

        public static VerticalLayoutGroup AddVerticalLayout(
            GameObject gameObject,
            float spacing,
            TextAnchor alignment,
            RectOffset padding = null)
        {
            VerticalLayoutGroup layout = gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = alignment;
            layout.padding = padding ?? new RectOffset();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return layout;
        }

        public static Text CreateLabel(GameObject parent, string text, string gameObjectName = "Label")
        {
            GameObject labelObj = new GameObject(gameObjectName);
            labelObj.transform.SetParent(parent.transform, false);

            Text labelText = labelObj.AddComponent<Text>();
            labelText.text = text;
            labelText.font = GetDefaultFont();
            labelText.fontSize = 14;
            labelText.color = Color.white;
            labelText.alignment = TextAnchor.MiddleLeft;

            LayoutElement layoutElement = labelObj.AddComponent<LayoutElement>();
            layoutElement.minHeight = 20; // Default min height
            layoutElement.preferredHeight = 20; // Default preferred height

            return labelText;
        }

        public static Button CreateButton(
            GameObject parent,
            string buttonText,
            string gameObjectName,
            Action onClickAction,
            UIButtonStyle style = UIButtonStyle.Default)
        {
            GameObject buttonObj = new GameObject(gameObjectName);
            buttonObj.transform.SetParent(parent.transform, false);

            Image buttonImage = buttonObj.AddComponent<Image>();

            Button button = buttonObj.AddComponent<Button>();
            button.targetGraphic = buttonImage;
            ApplyButtonStyle(button, style);

            Text textComponent = CreateLabel(buttonObj, buttonText, "ButtonText");
            textComponent.alignment = TextAnchor.MiddleCenter;
            textComponent.fontSize = 13;
            RectTransform textRect = textComponent.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            
            SetLayout(buttonObj, height: StandardControlHeight);

            if (onClickAction != null)
            {
#if IL2CPP
                button.onClick.AddListener(DelegateSupport.ConvertDelegate<UnityAction>(onClickAction));
#else
                button.onClick.AddListener(new UnityAction(onClickAction));
#endif
            }

            return button;
        }

        public static void ApplyButtonStyle(Button button, UIButtonStyle style = UIButtonStyle.Default)
        {
            if (button == null)
            {
                return;
            }

            button.transition = Selectable.Transition.ColorTint;

            ColorBlock colors = button.colors;
            colors.normalColor = GetButtonNormalColor(style);
            colors.highlightedColor = GetButtonHighlightedColor(style);
            colors.pressedColor = GetButtonPressedColor(style);
            colors.selectedColor = GetButtonSelectedColor(style);
            colors.disabledColor = new Color(0.12f, 0.12f, 0.12f, 0.72f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            if (button.targetGraphic != null)
            {
                button.targetGraphic.color = colors.normalColor;
            }
        }

        public static Dropdown CreateDropdown(GameObject parent, string name, string initialText, float width)
        {
            GameObject dropdownObject = new GameObject(name);
            dropdownObject.transform.SetParent(parent.transform, false);
            RectTransform dropdownRect = dropdownObject.AddComponent<RectTransform>();
            dropdownRect.sizeDelta = new Vector2(width, StandardControlHeight);

            Image background = dropdownObject.AddComponent<Image>();
            background.color = ControlBackgroundSubtle;

            Dropdown dropdown = dropdownObject.AddComponent<Dropdown>();
            dropdown.targetGraphic = background;
            dropdown.options.Clear();
            dropdown.value = 0;

            Text label = CreateLabel(dropdownObject, initialText, "Label");
            Stretch(label.gameObject, new Vector2(8f, 0f), new Vector2(-8f, 0f));
            label.alignment = TextAnchor.MiddleCenter;
            label.fontSize = 13;
            dropdown.captionText = label;

            Text arrow = CreateLabel(dropdownObject, "v", "Arrow");
            RectTransform arrowRect = arrow.GetComponent<RectTransform>();
            arrowRect.anchorMin = new Vector2(1f, 0f);
            arrowRect.anchorMax = new Vector2(1f, 1f);
            arrowRect.pivot = new Vector2(1f, 0.5f);
            arrowRect.sizeDelta = new Vector2(18f, 0f);
            arrowRect.anchoredPosition = Vector2.zero;
            arrowRect.offsetMin = new Vector2(-22f, 0f);
            arrowRect.offsetMax = new Vector2(-4f, 0f);
            arrow.alignment = TextAnchor.MiddleCenter;
            arrow.fontSize = 12;
            arrow.color = TextSecondary;

            CreateDropdownTemplate(dropdownObject, dropdown, width);

            SetLayout(dropdownObject, width, StandardControlHeight);
            return dropdown;
        }

        private static void CreateDropdownTemplate(GameObject dropdownObject, Dropdown dropdown, float width)
        {
            GameObject template = new GameObject("Template");
            template.transform.SetParent(dropdownObject.transform, false);
            template.SetActive(false);

            RectTransform templateRect = template.AddComponent<RectTransform>();
            templateRect.anchorMin = new Vector2(0f, 0f);
            templateRect.anchorMax = new Vector2(1f, 0f);
            templateRect.pivot = new Vector2(0.5f, 1f);
            templateRect.anchoredPosition = new Vector2(0f, -2f);
            templateRect.sizeDelta = new Vector2(0f, 150f);

            Image templateImage = template.AddComponent<Image>();
            templateImage.color = new Color(0.045f, 0.045f, 0.045f, 0.98f);

            ScrollRect scrollRect = template.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.inertia = false;
            scrollRect.scrollSensitivity = 18f;

            GameObject viewport = new GameObject("Viewport");
            viewport.transform.SetParent(template.transform, false);
            RectTransform viewportRect = viewport.AddComponent<RectTransform>();
            Stretch(viewport, Vector2.zero, Vector2.zero);
            Image viewportImage = viewport.AddComponent<Image>();
            viewportImage.color = Color.white;
            Mask viewportMask = viewport.AddComponent<Mask>();
            viewportMask.showMaskGraphic = false;

            GameObject content = new GameObject("Content");
            content.transform.SetParent(viewport.transform, false);
            RectTransform contentRect = content.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.sizeDelta = new Vector2(0f, StandardControlHeight);

            VerticalLayoutGroup contentLayout = content.AddComponent<VerticalLayoutGroup>();
            contentLayout.childAlignment = TextAnchor.UpperCenter;
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;

            ContentSizeFitter contentFitter = content.AddComponent<ContentSizeFitter>();
            contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject item = new GameObject("Item");
            item.transform.SetParent(content.transform, false);
            RectTransform itemRect = item.AddComponent<RectTransform>();
            itemRect.sizeDelta = new Vector2(width, StandardControlHeight);
            SetLayout(item, height: StandardControlHeight);

            Toggle toggle = item.AddComponent<Toggle>();
            toggle.isOn = false;

            GameObject itemBackground = new GameObject("Item Background");
            itemBackground.transform.SetParent(item.transform, false);
            Image itemBackgroundImage = itemBackground.AddComponent<Image>();
            itemBackgroundImage.color = ControlBackgroundSubtle;
            Stretch(itemBackground, Vector2.zero, Vector2.zero);
            toggle.targetGraphic = itemBackgroundImage;

            GameObject checkmark = new GameObject("Item Checkmark");
            checkmark.transform.SetParent(item.transform, false);
            Image checkmarkImage = checkmark.AddComponent<Image>();
            checkmarkImage.color = ControlHighlight;
            RectTransform checkmarkRect = checkmark.GetComponent<RectTransform>();
            checkmarkRect.anchorMin = new Vector2(0f, 0.5f);
            checkmarkRect.anchorMax = new Vector2(0f, 0.5f);
            checkmarkRect.pivot = new Vector2(0f, 0.5f);
            checkmarkRect.sizeDelta = new Vector2(4f, 18f);
            checkmarkRect.anchoredPosition = new Vector2(6f, 0f);
            toggle.graphic = checkmarkImage;

            Text itemLabel = CreateLabel(item, string.Empty, "Item Label");
            RectTransform itemLabelRect = itemLabel.GetComponent<RectTransform>();
            itemLabelRect.anchorMin = Vector2.zero;
            itemLabelRect.anchorMax = Vector2.one;
            itemLabelRect.offsetMin = new Vector2(16f, 0f);
            itemLabelRect.offsetMax = new Vector2(-8f, 0f);
            itemLabel.alignment = TextAnchor.MiddleLeft;
            itemLabel.fontSize = 13;

            scrollRect.viewport = viewportRect;
            scrollRect.content = contentRect;
            dropdown.template = templateRect;
            dropdown.itemText = itemLabel;
        }

        public static InputField CreateInputField(GameObject parent, string placeholderText, string gameObjectName = "InputField")
        {
            GameObject inputObj = new GameObject(gameObjectName);
            inputObj.transform.SetParent(parent.transform, false);

            Image bgImage = inputObj.AddComponent<Image>();
            bgImage.color = new Color(0.1f, 0.1f, 0.1f, 1f);

            InputField inputField = inputObj.AddComponent<InputField>();
            inputField.targetGraphic = bgImage;

            Text textComponent = CreateLabel(inputObj, "", "Text");
            textComponent.color = Color.white;
            textComponent.supportRichText = false;
            inputField.textComponent = textComponent;
            RectTransform textRect = textComponent.GetComponent<RectTransform>();
            textRect.anchorMin = new Vector2(0, 0);
            textRect.anchorMax = new Vector2(1, 1);
            textRect.offsetMin = new Vector2(8, 2);
            textRect.offsetMax = new Vector2(-8, -2);
            textComponent.fontSize = 13;


            Text placeholder = CreateLabel(inputObj, placeholderText, "Placeholder");
            placeholder.color = TextMuted;
            placeholder.fontStyle = FontStyle.Italic;
            placeholder.fontSize = 13;
            inputField.placeholder = placeholder;
            RectTransform placeholderRect = placeholder.GetComponent<RectTransform>();
            placeholderRect.anchorMin = new Vector2(0, 0);
            placeholderRect.anchorMax = new Vector2(1, 1);
            placeholderRect.offsetMin = new Vector2(8, 2);
            placeholderRect.offsetMax = new Vector2(-8, -2);
            
            SetLayout(inputObj, height: StandardControlHeight);

            return inputField;
        }

        public static void Stretch(GameObject gameObject, Vector2 offsetMin, Vector2 offsetMax)
        {
            RectTransform rect = gameObject.GetComponent<RectTransform>() ?? gameObject.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        public static void StyleControlText(Text text, int fontSize = 13, TextAnchor alignment = TextAnchor.MiddleCenter, bool muted = false)
        {
            if (text == null)
            {
                return;
            }

            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = muted ? TextMuted : TextPrimary;
        }

        private static Color GetButtonNormalColor(UIButtonStyle style)
        {
            switch (style)
            {
                case UIButtonStyle.Primary:
                    return new Color(0.12f, 0.33f, 0.52f, 0.96f);
                case UIButtonStyle.Subtle:
                    return new Color(0.16f, 0.16f, 0.16f, 0.96f);
                default:
                    return new Color(0.18f, 0.18f, 0.18f, 0.96f);
            }
        }

        private static Color GetButtonHighlightedColor(UIButtonStyle style)
        {
            switch (style)
            {
                case UIButtonStyle.Primary:
                    return new Color(0.18f, 0.44f, 0.66f, 1f);
                case UIButtonStyle.Subtle:
                    return new Color(0.26f, 0.26f, 0.26f, 1f);
                default:
                    return new Color(0.28f, 0.28f, 0.28f, 1f);
            }
        }

        private static Color GetButtonPressedColor(UIButtonStyle style)
        {
            switch (style)
            {
                case UIButtonStyle.Primary:
                    return new Color(0.08f, 0.25f, 0.42f, 1f);
                case UIButtonStyle.Subtle:
                    return new Color(0.11f, 0.11f, 0.11f, 1f);
                default:
                    return new Color(0.12f, 0.12f, 0.12f, 1f);
            }
        }

        private static Color GetButtonSelectedColor(UIButtonStyle style)
        {
            switch (style)
            {
                case UIButtonStyle.Primary:
                    return new Color(0.22f, 0.5f, 0.72f, 1f);
                case UIButtonStyle.Subtle:
                    return new Color(0.24f, 0.24f, 0.24f, 1f);
                default:
                    return new Color(0.26f, 0.26f, 0.26f, 1f);
            }
        }
        
        public static GameObject CreateScrollView(GameObject parent, out GameObject contentContainer, string gameObjectName = "ScrollView")
        {
            GameObject scrollViewGO = new GameObject(gameObjectName);
            scrollViewGO.transform.SetParent(parent.transform, false);
            RectTransform scrollRectTransform = scrollViewGO.AddComponent<RectTransform>();

            ScrollRect scrollRect = scrollViewGO.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.inertia = false;
            scrollRect.scrollSensitivity = 20;

            GameObject viewport = new GameObject("Viewport");
            viewport.transform.SetParent(scrollViewGO.transform, false);
            RectTransform viewportRect = viewport.AddComponent<RectTransform>();
            Image viewportImage = viewport.AddComponent<Image>();
            viewportImage.color = new Color(0.1f, 0.1f, 0.1f, 0.5f); // Slightly transparent background for viewport
            Mask viewportMask = viewport.AddComponent<Mask>();
            viewportMask.showMaskGraphic = false;
            scrollRect.viewport = viewportRect;

            GameObject content = new GameObject("Content");
            content.transform.SetParent(viewport.transform, false);
            RectTransform contentRect = content.AddComponent<RectTransform>();
            VerticalLayoutGroup contentLayout = content.AddComponent<VerticalLayoutGroup>();
            contentLayout.childAlignment = TextAnchor.UpperCenter;
            contentLayout.padding = new RectOffset(5, 5, 5, 5);
            contentLayout.spacing = 5;
            contentLayout.childControlWidth = true;
            contentLayout.childForceExpandHeight = false; // Content should determine its height
            ContentSizeFitter sizeFitter = content.AddComponent<ContentSizeFitter>();
            sizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scrollRect.content = contentRect;
            
            // Assign out parameter
            contentContainer = content;

            // Default ScrollView to stretch within its parent by default
            // This can be overridden by adding a LayoutElement to the scrollViewGO outside this method if needed.
            scrollRectTransform.anchorMin = Vector2.zero;
            scrollRectTransform.anchorMax = Vector2.one;
            scrollRectTransform.offsetMin = Vector2.zero;
            scrollRectTransform.offsetMax = Vector2.zero;

            // Viewport also stretches within scroll view
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;

            // Content Rect settings
            contentRect.anchorMin = new Vector2(0, 1); // Anchor to top
            contentRect.anchorMax = new Vector2(1, 1);
            contentRect.pivot = new Vector2(0.5f, 1); // Pivot at top-center
            contentRect.sizeDelta = new Vector2(0, 0); // Width determined by parent, height by ContentSizeFitter

            return scrollViewGO;
        }
    }
}
