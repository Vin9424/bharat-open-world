using System;
using BharatOpenWorld.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BharatOpenWorld.UI
{
    /// <summary>
    /// Multi-touch virtual joystick tracking its own pointerId so movement, camera look,
    /// jump, and sprint can all be held simultaneously on Android touchscreens.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;
        [SerializeField] private float handleRangePx = 78f;
        [SerializeField] private float deadzone = 0.12f;

        private int _activePointerId = -1;
        public Vec2 Value { get; private set; }
        public bool IsPressed => _activePointerId != -1;

        public void Configure(RectTransform bg, RectTransform knob, float rangePx = 78f)
        {
            background = bg;
            handle = knob;
            handleRangePx = rangePx;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != -1) return;
            _activePointerId = eventData.pointerId;
            UpdateFromPointer(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            UpdateFromPointer(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            ResetStick();
        }

        private void OnDisable()
        {
            ResetStick();
        }

        private void ResetStick()
        {
            _activePointerId = -1;
            Value = Vec2.Zero;
            if (handle != null) handle.anchoredPosition = Vector2.zero;
        }

        private void UpdateFromPointer(PointerEventData eventData)
        {
            if (background == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(background, eventData.position, eventData.pressEventCamera, out Vector2 localPos);
            Value = TouchInputMath.ProcessJoystick(new Vec2(localPos.x, localPos.y), handleRangePx, deadzone);
            if (handle != null)
            {
                Vector2 clamped = Vector2.ClampMagnitude(localPos, handleRangePx);
                handle.anchoredPosition = clamped;
            }
        }
    }

    /// <summary>
    /// Full-area multi-touch camera rotation surface isolated by pointerId.
    /// </summary>
    public class TouchLookZone : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private int _activePointerId = -1;
        private Vector2 _lastPos;
        private Vec2 _accumulatedDelta;
        public float SensitivityScale { get; set; } = 1.0f;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != -1) return;
            _activePointerId = eventData.pointerId;
            _lastPos = eventData.position;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            Vector2 delta = eventData.position - _lastPos;
            _lastPos = eventData.position;
            Vec2 normalized = TouchInputMath.NormalizeLookDelta(new Vec2(delta.x, delta.y), Screen.dpi, SensitivityScale);
            _accumulatedDelta = _accumulatedDelta + normalized;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _activePointerId)
                _activePointerId = -1;
        }

        private void OnDisable()
        {
            _activePointerId = -1;
            _accumulatedDelta = Vec2.Zero;
        }

        public Vec2 ConsumeDelta()
        {
            var d = _accumulatedDelta;
            _accumulatedDelta = Vec2.Zero;
            return d;
        }
    }

    /// <summary>
    /// Multi-touch press-and-hold button for Gas, Brake/Reverse, Steering, Handbrake, Sprint, and Horn.
    /// </summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private int _activePointerId = -1;
        private Image _graphic;
        private Color _normalColor;
        private Color _pressedColor;

        public bool IsHeld { get; private set; }

        public void Configure(Image graphic, Color normalColor)
        {
            _graphic = graphic;
            _normalColor = normalColor;
            _pressedColor = new Color(
                Mathf.Clamp01(normalColor.r + 0.22f),
                Mathf.Clamp01(normalColor.g + 0.22f),
                Mathf.Clamp01(normalColor.b + 0.22f),
                Mathf.Clamp01(normalColor.a + 0.2f));
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != -1) return;
            _activePointerId = eventData.pointerId;
            IsHeld = true;
            if (_graphic != null) _graphic.color = _pressedColor;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _activePointerId) Release();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (eventData.pointerId == _activePointerId) Release();
        }

        private void OnDisable() => Release();

        private void Release()
        {
            _activePointerId = -1;
            IsHeld = false;
            if (_graphic != null) _graphic.color = _normalColor;
        }
    }

    /// <summary>
    /// One-shot tap trigger button queueing an action for the current gameplay tick.
    /// </summary>
    public class TapActionButton : MonoBehaviour, IPointerDownHandler
    {
        private Action _onTap;
        private bool _pending;

        public void Bind(Action onTap) => _onTap = onTap;

        public void OnPointerDown(PointerEventData eventData)
        {
            Trigger();
        }

        public void Trigger()
        {
            _pending = true;
            _onTap?.Invoke();
        }

        public bool ConsumePressed()
        {
            if (!_pending) return false;
            _pending = false;
            return true;
        }
    }
}
