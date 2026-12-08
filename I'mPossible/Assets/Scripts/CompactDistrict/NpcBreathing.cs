using System;
using UnityEngine;

namespace ImPossible.CompactDistrict
{
    /// <summary>A small, shared breathing curve applied inside each NPC's existing pose writer.</summary>
    public static class NpcBreathing
    {
        public const float DefaultAmplitude = 0.25f;
        public const float DefaultPeriod = 5.6f;

        public static float PhaseFromSeed(int seed)
        {
            uint value = unchecked((uint)seed * 747796405u + 2891336453u);
            value = ((value >> (int)((value >> 28) + 4)) ^ value) * 277803737u;
            value = (value >> 22) ^ value;
            return value / (float)uint.MaxValue * Mathf.PI * 2f;
        }

        public static void Apply(Transform frame, Transform spine, Transform chest, Transform head,
            double clock, float phase = 0f, float amplitude = DefaultAmplitude,
            float period = DefaultPeriod, float weight = 1f)
        {
            if (frame == null || spine == null || weight <= 0f) return;
            float angle = Mathf.Sin((float)(clock * Math.PI * 2d / Mathf.Clamp(period, 3f, 10f)) + phase) *
                Mathf.Clamp(amplitude, 0f, 0.6f) * Mathf.Clamp01(weight);
            Offset(frame, spine, angle * (chest == null ? 1f : 0.4f));
            if (chest != spine) Offset(frame, chest, angle * 0.6f);
            Offset(frame, head, -angle * 0.15f);
        }

        private static void Offset(Transform frame, Transform bone, float degrees)
        {
            if (bone == null) return;
            Quaternion axes = frame.rotation;
            bone.rotation = axes * Quaternion.AngleAxis(degrees, Vector3.right) * Quaternion.Inverse(axes) * bone.rotation;
        }
    }
}
