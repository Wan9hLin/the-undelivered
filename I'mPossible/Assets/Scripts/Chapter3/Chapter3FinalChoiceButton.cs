using UnityEngine;
using UnityEngine.EventSystems;

namespace ImPossible.Chapter3
{
    /// <summary>A new, short left-pointer click only; UI Submit and held input never choose a route.</summary>
    public sealed class Chapter3FinalChoiceButton : UnityEngine.UI.Button
    {
        public Chapter3FinalChoice owner;
        private int pointer = int.MinValue, pressedFrame;
        private float pressedAt;
        public void Disarm() => pointer = int.MinValue;
        public override void OnPointerDown(PointerEventData data)
        {
            Disarm();
            if (data.button != PointerEventData.InputButton.Left || owner == null || !owner.CanSelect) return;
            pointer = data.pointerId; pressedFrame = Time.frameCount; pressedAt = Time.unscaledTime;
            base.OnPointerDown(data);
        }
        public override void OnPointerClick(PointerEventData data)
        {
            bool valid = data.button == PointerEventData.InputButton.Left && pointer == data.pointerId &&
                Time.frameCount > pressedFrame && Time.unscaledTime - pressedAt <= .65f &&
                !data.dragging && owner != null && owner.CanSelect;
            Disarm();
            if (valid) base.OnPointerClick(data);
        }
        public override void OnSubmit(BaseEventData data) { }
    }
}
