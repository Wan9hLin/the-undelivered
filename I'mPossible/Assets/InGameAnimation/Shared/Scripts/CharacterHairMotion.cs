// The new characters' hair sway (docs/18 decision 5, 2026-11-06): the user's previous FelixOldHairMotion
// (Unity_PREVIOUS_REFERENCE packages, the same code in both) with only its class name changed. The Hair_* bones lag
// the head's turns by a few degrees (the Blender rig's note: "max 3 degrees; roots fixed to Head").
using System;
using UnityEngine;

// Add once to the character root, after importing with Optimize Game Objects OFF.
[DisallowMultipleComponent, DefaultExecutionOrder(200)]
public sealed class CharacterHairMotion : MonoBehaviour
{
    [SerializeField] Transform head;
    [SerializeField, Range(0f, 3f)] float maximumAngle = 3f;
    [SerializeField, Range(0.05f, 0.4f)] float smoothTime = 0.16f;
    [SerializeField, Range(0f, 0.06f)] float inertia = 0.03f;
    Transform[] bones;
    Quaternion[] rest;
    Vector3[] offsets, velocities;
    Quaternion previousRotation;
    Vector3 previousPosition;
    bool ready;

    void OnEnable() { Initialize(); }

    public void Initialize()
    {
        Restore();
        Transform[] all = GetComponentsInChildren<Transform>(true);
        if (!head)
            foreach (Transform t in all)
                if (t.name == "mixamorig:Head" || t.name == "mixamorig_Head" || t.name == "Head")
                { head = t; break; }
        if (!head) { ready = false; return; }
        bones = Array.FindAll(all, t => t.name.StartsWith("Hair_", StringComparison.Ordinal));
        rest = new Quaternion[bones.Length];
        offsets = new Vector3[bones.Length]; velocities = new Vector3[bones.Length];
        for (int i = 0; i < bones.Length; i++) rest[i] = bones[i].localRotation;
        previousRotation = head.rotation; previousPosition = head.position;
        ready = true;
    }

    void LateUpdate() { Simulate(Time.deltaTime); }

    public void Simulate(float dt)
    {
        if (!ready || !head || dt <= 0f) return;
        Quaternion delta = head.rotation * Quaternion.Inverse(previousRotation);
        delta.ToAngleAxis(out float angle, out Vector3 axis);
        if (angle > 180f) angle -= 360f;
        bool reset = dt > 0.1f || Mathf.Abs(angle) > 75f ||
                     Vector3.Distance(head.position, previousPosition) > 1f;
        previousRotation = head.rotation; previousPosition = head.position;
        Vector3 angularVelocity = !reset && axis.sqrMagnitude > 0.000001f && Mathf.Abs(angle) > 0.00001f
            ? axis.normalized * (angle / dt) : Vector3.zero;
        for (int i = 0; i < bones.Length; i++)
        {
            if (!bones[i]) continue;
            float limit = bones[i].name.EndsWith("_01", StringComparison.Ordinal) ? maximumAngle * 0.4f : maximumAngle;
            Quaternion restWorld = bones[i].parent.rotation * rest[i];
            Vector3 target = Vector3.ClampMagnitude(Quaternion.Inverse(restWorld) * -angularVelocity * inertia, limit);
            if (reset) { offsets[i] = Vector3.zero; velocities[i] = Vector3.zero; }
            else offsets[i] = Vector3.SmoothDamp(offsets[i], target, ref velocities[i], smoothTime, Mathf.Infinity, dt);
            offsets[i] = Vector3.ClampMagnitude(offsets[i], limit);
            float magnitude = offsets[i].magnitude;
            Quaternion rotation = magnitude > 0.00001f ? Quaternion.AngleAxis(magnitude, offsets[i] / magnitude) : Quaternion.identity;
            bones[i].localRotation = rest[i] * rotation;
        }
    }

    void Restore()
    {
        if (bones != null && rest != null)
            for (int i = 0; i < bones.Length; i++) if (bones[i]) bones[i].localRotation = rest[i];
    }
    void OnDisable() { Restore(); ready = false; }
}
