// Anim01 r3 (docs/shots/anim01.md §16, user 2026-11-13 20:00 "a coworker pushes the Service_Cart: empty in, full out"):
// puts a walking Humanoid's two hands on the cart's push handle. The walk clip (Timeline) moves the whole body; after
// it, this bends each arm with a two-bone solve so the hand sits on its grip point, and leans the chest a little
// forward. Runs in LateUpdate (after the Timeline) and is also called by the Edit-mode sampler (Anim01GameBuild).
using UnityEngine;

[ExecuteAlways]
public sealed class Anim01Pusher : MonoBehaviour
{
    public Animator animator;
    public Transform gripLeft, gripRight;      // on the cart's handle
    [Range(0f, 1f)] public float weight = 1f;
    public float lean = 6f;                    // degrees, chest forward
    public float elbowOut = 0.22f, elbowDown = 0.30f, elbowBack = 0.10f;   // where the elbows point (m, from the shoulder)
    // V01 shot 13 (user 2026-11-14: the coworker looks at Bodhi while he wheels the cart in): the head turns to a point.
    // look is keyed by the Timeline (0 = the walk clip's own head); the turn is shared by the chest, the neck and the head.
    public Transform lookTarget;
    [Range(0f, 1f)] public float look;
    public float lookMax = 72f;                // degrees, the most the head turns away from the walking direction

    /// <summary>fresh: the Animator has just written this frame's pose (Play mode, or the sampler right after Evaluate).
    /// The arm solve gives the same pose however often it runs; the lean adds up, so it runs only on a fresh pose.</summary>
    public void Apply(bool fresh)
    {
        if (animator == null || !animator.isHuman || weight <= 0f || gripLeft == null || gripRight == null) return;
        if (fresh && lean != 0f)
        {
            var chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            if (chest == null) chest = animator.GetBoneTransform(HumanBodyBones.Spine);
            if (chest != null) chest.rotation = Quaternion.AngleAxis(lean * weight, transform.right) * chest.rotation;
        }
        if (fresh && look > 0.001f && lookTarget != null)
        {
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (head != null)
            {
                // from the walking direction to the target, as one turn about one axis; the arms are solved after it
                Vector3 to = lookTarget.position - head.position;
                float ang; Vector3 axis; Quaternion.FromToRotation(transform.forward, to.normalized).ToAngleAxis(out ang, out axis);
                ang = Mathf.Min(ang, lookMax) * look;
                var chest = animator.GetBoneTransform(HumanBodyBones.Chest); var neck = animator.GetBoneTransform(HumanBodyBones.Neck);
                float c = chest != null ? 0.15f : 0f, n = neck != null ? 0.30f : 0f;
                if (chest != null) chest.rotation = Quaternion.AngleAxis(ang * c, axis) * chest.rotation;
                if (neck != null) neck.rotation = Quaternion.AngleAxis(ang * n, axis) * neck.rotation;
                head.rotation = Quaternion.AngleAxis(ang * (1f - c - n), axis) * head.rotation;
            }
        }
        Arm(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, gripLeft, -1f);
        Arm(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, gripRight, 1f);
    }

    void Arm(HumanBodyBones u, HumanBodyBones l, HumanBodyBones h, Transform grip, float side)
    {
        Transform upper = animator.GetBoneTransform(u), lower = animator.GetBoneTransform(l), hand = animator.GetBoneTransform(h);
        if (upper == null || lower == null || hand == null) return;
        Quaternion u0 = upper.rotation, l0 = lower.rotation;
        float a = Vector3.Distance(upper.position, lower.position), b = Vector3.Distance(lower.position, hand.position);
        Vector3 to = grip.position - upper.position;
        float d = Mathf.Clamp(to.magnitude, 0.05f, (a + b) * 0.995f);
        Vector3 n = to.normalized;
        Vector3 hint = transform.right * (side * elbowOut) - transform.up * elbowDown - transform.forward * elbowBack;
        Vector3 bend = Vector3.ProjectOnPlane(hint, n).normalized;
        float x = (d * d + a * a - b * b) / (2f * d), y = Mathf.Sqrt(Mathf.Max(0f, a * a - x * x));
        Vector3 elbow = upper.position + n * x + bend * y;
        upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, elbow - upper.position) * upper.rotation;
        lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, upper.position + n * d - lower.position) * lower.rotation;
        // (the hand keeps the walk clip's relaxed wrist on the end of the forearm)
        if (weight < 1f) { upper.rotation = Quaternion.Slerp(u0, upper.rotation, weight); lower.rotation = Quaternion.Slerp(l0, lower.rotation, weight); }
    }

    void LateUpdate() { Apply(Application.isPlaying); }
}
