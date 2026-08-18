using MelonLoader;
using UnityEngine;
using UnityEngine.EventSystems;
#if IL2CPP
using Il2CppInterop.Runtime;
#endif

namespace CineCam.UI.Components
{
    public static class UnifiedResizeHandler
    {
#if IL2CPP
        public static void InitializeResizing(GameObject handleObject, BasePanel panel, RectTransform panelRect, Canvas canvas)
        {
            if (handleObject == null || panel == null || panelRect == null || canvas == null)
            {
                MelonLogger.Warning("Cannot initialize resize handler because one or more references are null.");
                return;
            }

            EventTrigger trigger = handleObject.AddComponent<EventTrigger>();
            if (trigger == null)
            {
                MelonLogger.Error("Failed to add EventTrigger component to resize handle.");
                return;
            }

            RectTransform canvasRectTransform = null;
            try
            {
                canvasRectTransform = canvas.transform.Cast<RectTransform>();
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Failed to get canvas RectTransform for resize handler: {ex.Message}");
            }

            EventTrigger.Entry pointerDownEntry = new EventTrigger.Entry();
            pointerDownEntry.eventID = EventTriggerType.PointerDown;
            pointerDownEntry.callback.AddListener(
                DelegateSupport.ConvertDelegate<UnityEngine.Events.UnityAction<BaseEventData>>(
                    (BaseEventData data) =>
                    {
                        try
                        {
                            IL2CPP_OnPointerDown(panel, panelRect, canvas, canvasRectTransform, data?.Cast<PointerEventData>());
                        }
                        catch (Exception ex)
                        {
                            MelonLogger.Error($"Error in resize PointerDown: {ex.Message}");
                        }
                    }));
            trigger.triggers.Add(pointerDownEntry);

            EventTrigger.Entry dragEntry = new EventTrigger.Entry();
            dragEntry.eventID = EventTriggerType.Drag;
            dragEntry.callback.AddListener(
                DelegateSupport.ConvertDelegate<UnityEngine.Events.UnityAction<BaseEventData>>(
                    (BaseEventData data) =>
                    {
                        try
                        {
                            IL2CPP_OnDrag(data?.Cast<PointerEventData>());
                        }
                        catch (Exception ex)
                        {
                            MelonLogger.Error($"Error in resize Drag: {ex.Message}");
                        }
                    }));
            trigger.triggers.Add(dragEntry);

            EventTrigger.Entry pointerUpEntry = new EventTrigger.Entry();
            pointerUpEntry.eventID = EventTriggerType.PointerUp;
            pointerUpEntry.callback.AddListener(
                DelegateSupport.ConvertDelegate<UnityEngine.Events.UnityAction<BaseEventData>>((BaseEventData _) => IL2CPP_OnPointerUp()));
            trigger.triggers.Add(pointerUpEntry);
        }

        private static BasePanel _resizePanel;
        private static RectTransform _resizePanelRect;
        private static Canvas _resizeCanvas;
        private static RectTransform _resizeCanvasRect;
        private static Camera _resizeCamera;
        private static Vector2 _startPointer;
        private static Vector2 _startSize;
        private static bool _isResizing;

        private static void IL2CPP_OnPointerDown(BasePanel panel, RectTransform panelRect, Canvas canvas, RectTransform canvasRect, PointerEventData eventData)
        {
            if (panel == null || panelRect == null || canvas == null || canvasRect == null || eventData == null)
            {
                return;
            }

            _resizePanel = panel;
            _resizePanelRect = panelRect;
            _resizeCanvas = canvas;
            _resizeCanvasRect = canvasRect;
            _resizeCamera = canvas.worldCamera;
            _startSize = panelRect.sizeDelta;
            _isResizing = RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _resizeCanvasRect,
                eventData.position,
                _resizeCamera,
                out _startPointer);

            if (_isResizing)
            {
                _resizePanel.BringToFront();
            }
        }

        private static void IL2CPP_OnDrag(PointerEventData eventData)
        {
            if (!_isResizing || _resizePanel == null || _resizeCanvasRect == null || eventData == null)
            {
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _resizeCanvasRect,
                eventData.position,
                _resizeCamera,
                out Vector2 pointer))
            {
                Vector2 delta = pointer - _startPointer;
                _resizePanel.ResizePanel(_startSize + new Vector2(delta.x, -delta.y));
            }
        }

        private static void IL2CPP_OnPointerUp()
        {
            _resizePanel = null;
            _resizePanelRect = null;
            _resizeCanvas = null;
            _resizeCanvasRect = null;
            _resizeCamera = null;
            _isResizing = false;
        }
#else
        public static void InitializeResizing(GameObject handleObject, BasePanel panel, RectTransform panelRect, Canvas canvas)
        {
            if (handleObject == null || panel == null || panelRect == null || canvas == null)
            {
                return;
            }

            PanelResizeHandler resizeHandler = handleObject.AddComponent<PanelResizeHandler>();
            resizeHandler.Initialize(panel, panelRect, canvas);
        }
#endif
    }

#if !IL2CPP
    public sealed class PanelResizeHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private BasePanel _panel;
        private RectTransform _panelRect;
        private Canvas _canvas;
        private Vector2 _startPointer;
        private Vector2 _startSize;

        public void Initialize(BasePanel panel, RectTransform panelRect, Canvas canvas)
        {
            _panel = panel;
            _panelRect = panelRect;
            _canvas = canvas;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_panel == null || _panelRect == null || _canvas == null)
            {
                return;
            }

            _panel.BringToFront();
            _startSize = _panelRect.sizeDelta;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _canvas.transform as RectTransform,
                eventData.position,
                eventData.pressEventCamera,
                out _startPointer);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_panel == null || _canvas == null)
            {
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _canvas.transform as RectTransform,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 pointer))
            {
                Vector2 delta = pointer - _startPointer;
                _panel.ResizePanel(_startSize + new Vector2(delta.x, -delta.y));
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
        }
    }
#endif
}
