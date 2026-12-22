using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FullCount
{
    // Only timing-sensitive actions use press input. Button still owns its visual state.
    [DisallowMultipleComponent, RequireComponent(typeof(Button))]
    public sealed class PressAction : MonoBehaviour, IPointerDownHandler, ISubmitHandler
    {
        private Button button;
        private Action pressed;

        internal static PressAction Bind(Button target, Action callback)
        {
            if (!target.TryGetComponent<PressAction>(out var input))
                input = target.gameObject.AddComponent<PressAction>();
            input.button = target;
            input.pressed = callback;
            return input;
        }

        internal void Unbind() => pressed = null;

        public void OnPointerDown(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left) InvokePress();
        }

        public void OnSubmit(BaseEventData data) => InvokePress();

        private void InvokePress()
        {
            if (!isActiveAndEnabled || !button || !button.isActiveAndEnabled || !button.IsInteractable()
                || PauseMenuUI.IsPaused || (NetworkGameSession.IsActive && NetworkGameSession.Instance.MatchPaused)) return;
            pressed?.Invoke();
        }
    }
}
