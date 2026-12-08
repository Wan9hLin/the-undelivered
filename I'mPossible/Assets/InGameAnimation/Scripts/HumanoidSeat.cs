// Seats a HumanoidPoseFollow NPC on the Synty character's chair (2026-11-19, user: OfficeWorker_1 / _2 at the desks
// scaled 1.1 sat above the seat in Play; the seated woman's hands should be on the keyboard).
// - Our NPCs at that size have longer shins than the chair is high, so with the copied seated pose CharacterGrounding
//   (100) lifts the body until the feet touch the floor, and the hips end up over the seat. After that lift, this puts
//   the hips down by hipsDown and brings each foot back to where it was on the floor (two-bone IK, the knee bends more).
// - leanToHands: when the hand targets (the Synty wrists + HumanoidPoseFollow.handOffset) are out of the arms' reach,
//   the spine leans forward, no more than needed and at most maxLean, so HumanoidHandReach (200, maxShift 0) can put
//   the hands on the keys without moving the hips off the chair.
// - Cart pushers (2026-11-19 late, user: the pusher's body was pressed into the handle): the same lean and knee bend
//   let the short arms reach the grips from behind the cart (lean up to 20 degrees, hips 0.07 m down, feet kept), and
//   headUp turns the neck back by part of the lean so he still looks ahead (or at Bodhi in V01 shot 13).
using UnityEngine;

[DefaultExecutionOrder(150)]
[DisallowMultipleComponent]
public sealed class HumanoidSeat : MonoBehaviour
{
    [Tooltip("Metres the hips go down after the floor lift, so the seat of the trousers is on the chair")]
    public float hipsDown = 0.06f;
    [Tooltip("Lean the spine forward when the hand targets are out of reach (needs matchHands)")]
    public bool leanToHands;
    [Range(0f, 40f)] public float maxLean = 25f;
    [Tooltip("Part of the arm's full length used when reaching (a straight arm looks stiff)")]
    [Range(0.8f, 1f)] public float reach = 0.95f;
    [Tooltip("Seconds the lean takes to follow")]
    public float smoothTime = 0.25f;
    [Tooltip("Part of the lean the neck turns back, so the face keeps looking where the clip had it (0 = the head leans with the back)")]
    [Range(0f, 1f)] public float headUp;
    [Tooltip("Degrees the back bends to his left (- right), to look past what he pushes; the neck takes half of it back")]
    [Range(-25f, 25f)] public float sideLean;

    public float LastLean { get; private set; }

    HumanoidPoseFollow pose;
    Animator anim;
    float leanVel;

    void OnEnable()
    {
        pose = GetComponent<HumanoidPoseFollow>();
        anim = GetComponent<Animator>();
        LastLean = leanVel = 0f;
    }

    void LateUpdate()
    {
        if (pose == null || anim == null || !pose.ShowsOurs) return;
        var hips = anim.GetBoneTransform(HumanBodyBones.Hips);
        if (hips == null) return;
        var up = transform.up;
        if (hipsDown != 0f)
        {
            Transform lf = anim.GetBoneTransform(HumanBodyBones.LeftFoot), rf = anim.GetBoneTransform(HumanBodyBones.RightFoot);
            if (lf != null && rf != null)
            {
                Vector3 l = lf.position, r = rf.position;
                Quaternion lr = lf.rotation, rr = rf.rotation;
                hips.position -= up * hipsDown;
                Leg(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, lf, l, lr, up);
                Leg(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, rf, r, rr, up);
            }
        }
        if (leanToHands && pose.matchHands && pose.source != null) Lean();
        if (sideLean != 0f) SideLean();
    }

    void SideLean()
    {
        var spine = anim.GetBoneTransform(HumanBodyBones.Spine);
        if (spine == null) return;
        var fwd = transform.forward;
        spine.rotation = Quaternion.AngleAxis(sideLean, fwd) * spine.rotation;
        var neck = anim.GetBoneTransform(HumanBodyBones.Neck);
        if (neck != null) neck.rotation = Quaternion.AngleAxis(-sideLean * 0.5f, fwd) * neck.rotation;
    }

    void Leg(HumanBodyBones upper, HumanBodyBones lower, Transform foot, Vector3 at, Quaternion rot, Vector3 up)
    {
        Transform a = anim.GetBoneTransform(upper), b = anim.GetBoneTransform(lower);
        if (a == null || b == null) return;
        HumanoidPoseFollow.TwoBone(a, b, foot, at, up);
        foot.rotation = rot;
    }

    void Lean()
    {
        var spine = anim.GetBoneTransform(HumanBodyBones.Spine);
        if (spine == null) return;
        Vector3 pivot = spine.position, axis = transform.right;
        float need = 0f;
        // The smallest forward lean (1 degree steps) with both wrists in reach.
        for (int step = 0; step <= Mathf.CeilToInt(maxLean); step++)
        {
            need = Mathf.Min(step, maxLean);
            var q = Quaternion.AngleAxis(need, axis);
            if (InReach(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, q, pivot) &&
                InReach(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, q, pivot))
                break;
        }
        LastLean = smoothTime > 0f && Time.deltaTime > 0f
            ? Mathf.SmoothDamp(LastLean, need, ref leanVel, smoothTime, Mathf.Infinity, Time.deltaTime)
            : need;
        if (LastLean <= 0.01f) return;
        spine.rotation = Quaternion.AngleAxis(LastLean, axis) * spine.rotation;
        if (headUp > 0f)
        {
            var neck = anim.GetBoneTransform(HumanBodyBones.Neck);
            if (neck == null) neck = anim.GetBoneTransform(HumanBodyBones.Head);
            if (neck != null) neck.rotation = Quaternion.AngleAxis(-LastLean * headUp, axis) * neck.rotation;
        }
    }

    bool InReach(HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones hand, Quaternion lean, Vector3 pivot)
    {
        Transform a = anim.GetBoneTransform(upper), b = anim.GetBoneTransform(lower), c = anim.GetBoneTransform(hand);
        Transform goal = pose.source.GetBoneTransform(hand);
        if (a == null || b == null || c == null || goal == null) return true;
        float len = ((b.position - a.position).magnitude + (c.position - b.position).magnitude) * reach;
        Vector3 shoulder = pivot + lean * (a.position - pivot);
        return (goal.position + pose.handOffset - shoulder).magnitude <= len;
    }
}
