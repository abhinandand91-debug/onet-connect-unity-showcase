using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Onet.Runtime.UI
{
    /// <summary>
    /// Squash-on-press for any uGUI button, and a <see cref="Clicked"/> signal for whoever plays the click sound.
    /// Buttons know nothing about audio; the scene's SfxPlayer listens while it is enabled.
    /// </summary>
    public class ButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        /// <summary>Any feedback button was clicked.</summary>
        public static event Action Clicked;

        [SerializeField] float pressedScale = 0.92f;
        Vector3 _rest = Vector3.one;

        //--------- Unity Methods ------
        void Awake()
        {
            _rest = transform.localScale;
        }
        void OnDisable()
        {
            transform.localScale = _rest;
        }

        //--------- Unity Methods ------
        public void OnPointerDown(PointerEventData eventData) => transform.localScale = _rest * pressedScale;
        public void OnPointerUp(PointerEventData eventData) => transform.localScale = _rest;

        public void OnPointerClick(PointerEventData eventData) => Clicked?.Invoke();
    }
}
