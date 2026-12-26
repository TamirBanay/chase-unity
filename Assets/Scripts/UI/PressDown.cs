using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Chase
{
    /// <summary>
    /// Fires the moment a finger touches down, not when it lifts. A Unity Button fires on release and cancels if the
    /// thumb slides off, which made the power bar feel unresponsive mid-chase (Tamir: "hard to press").
    /// Touches on child graphics (the button's wider hit area) bubble up to this handler too.
    /// </summary>
    public class PressDown : MonoBehaviour, IPointerDownHandler
    {
        public Action OnDown;
        public void OnPointerDown(PointerEventData e) => OnDown?.Invoke();
    }
}
