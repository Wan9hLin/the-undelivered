using System;
using UnityEngine;

namespace ImPossible.Shared.Interaction
{
    /// <summary>Scene-owned input policy with idempotent release and one-frame Escape consumption.</summary>
    public sealed class InspectionInputAdapter
    {
        private Action restore;
        private static int consumedEscapeFrame = -1;
        public bool IsHeld => restore != null;

        public void Acquire(Action suspendInput, Action restoreInput)
        {
            Release();
            restore = restoreInput ?? throw new ArgumentNullException(nameof(restoreInput));
            suspendInput?.Invoke();
        }

        public void ConsumeEscape() { consumedEscapeFrame = Time.frameCount; }
        public static bool EscapeConsumedThisFrame => consumedEscapeFrame == Time.frameCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlaySession() { consumedEscapeFrame = -1; }

        public void Release()
        {
            Action action = restore;
            restore = null;
            action?.Invoke();
        }
    }
}
