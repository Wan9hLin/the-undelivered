using UnityEngine;
using UnityEngine.InputSystem;

namespace ImPossible.Shared.Interaction
{
    /// <summary>Classifies a left press as either a tap or a view drag. Sample once per frame, before consuming it.</summary>
    internal sealed class LeftDragGesture
    {
        private const float DragThreshold = 20f;
        private Mouse source;
        private int sampledFrame = -1;
        private bool armed, dragged;
        private Vector2 pressPosition, lastPosition;

        public bool ClickReleased { get; private set; }
        public Vector2 ClickPoint { get; private set; }
        public Vector2 DragDelta { get; private set; }

        public void Sample(Mouse mouse, bool allowed, bool canStart)
        {
            if (!allowed || mouse == null || Time.timeScale <= 0f)
            {
                Reset();
                return;
            }

            int frame = Time.frameCount;
            if (sampledFrame == frame) return;
            sampledFrame = frame;
            ClickReleased = false;
            DragDelta = Vector2.zero;

            if (source != mouse)
            {
                source = mouse;
                armed = dragged = false;
            }

            Vector2 position = mouse.position.ReadValue();
            bool began = mouse.leftButton.wasPressedThisFrame;
            bool held = mouse.leftButton.isPressed;
            bool released = mouse.leftButton.wasReleasedThisFrame;

            if (began)
            {
                armed = canStart;
                dragged = false;
                pressPosition = lastPosition = position;
            }

            if (!armed) return;
            if (!held && !released)
            {
                armed = dragged = false;
                return;
            }

            if (!began)
            {
                Vector2 delta = position - lastPosition;
                lastPosition = position;
                Vector2 displacement = position - pressPosition;

                // Capture at the threshold so an interaction press never gives the camera an initial kick.
                if (dragged && held && !released) DragDelta = delta;
                dragged |= displacement.sqrMagnitude > DragThreshold * DragThreshold;
            }

            if (!released) return;
            ClickReleased = !dragged;
            ClickPoint = pressPosition;
            armed = dragged = false;
        }

        public void Reset()
        {
            source = null;
            armed = dragged = ClickReleased = false;
            DragDelta = Vector2.zero;
            sampledFrame = Time.frameCount;
        }
    }
}
