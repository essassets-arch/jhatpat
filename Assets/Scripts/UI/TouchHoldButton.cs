using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Jhatpat
{
    /// <summary>
    /// Immediate press/release button handler for mobile touch steering, braking, and bomb aiming.
    /// </summary>
    public class TouchHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Action<bool> OnHoldChanged;
        private bool _held;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_held) return;
            _held = true;
            OnHoldChanged?.Invoke(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Release();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            // Keep holding while dragged slightly unless released; only clear on pointer up or disable
        }

        private void OnDisable()
        {
            Release();
        }

        private void Release()
        {
            if (!_held) return;
            _held = false;
            OnHoldChanged?.Invoke(false);
        }
    }
}
