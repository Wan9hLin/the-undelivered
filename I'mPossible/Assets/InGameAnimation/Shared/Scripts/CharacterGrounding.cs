// Keeps the planted shoe on the floor when a clip made for another body plays on ours (2026-11-06, docs/18 §8).
// The new models have a big head and heeled loafers (ankle 14.4 cm, toe base 5.3 cm over the floor; Mixamo's 8.7 and 0),
// and Unity's Humanoid retarget places the body by its centre of mass, so a planted sole sinks: measured on Emilia,
// Mixamo Idle -2.0, Thinking -1.0 cm, Synty Idle -4.3, Synty walk -3.6 cm (Synty clips sink about 2.3 cm more: its
// avatar's Hips sit 2.8 cm above its model, docs/15 ch.2).
// After the animation, each foot's lowest point (its heel under the ankle, or its toe base) is measured: when both are
// under the floor, the hips go up until the shallower one is on it (on a push-off the deeper foot is the one pivoting
// on its long loafer); when one is, until that one is; when both are more than airborneHeight up (a jump) the last
// lift is kept; else there is no lift. Never down past the clip's own pose. The lift follows its target over
// smoothTime so it never pops. The toe tips are not used: the long tip dips under the floor on a push-off whatever the
// hips do, and lifting for it would float the other, planted foot by 5 cm (Synty walk). The floor is this object's
// height (the character's root). Clips made on the character itself (the Higgsfield ones retargeted in Blender) already touch the
// floor, so this does nothing for them. A frame the Animator did not pose again (disabled, culled) is left alone, so the
// lift never piles up.
using UnityEngine;
[DisallowMultipleComponent, DefaultExecutionOrder(100)]
public sealed class CharacterGrounding : MonoBehaviour
{
    [Tooltip("Lift the hips when a sole is under the floor.")] public bool liftSinkingFeet = true;
    [Tooltip("Both feet this far (m) over the floor: in the air, keep the lift.")] public float airborneHeight = 0.03f;
    [Tooltip("Seconds the lift takes to follow (0: at once).")] public float smoothTime = 0.12f;
    [Tooltip("Extra height on top (m), for a clip that needs it.")] public float extraOffset = 0f;
    public float lastLift;
    float target, velocity;
    Vector3 lastWritten; bool written;
    Transform hips;
    Transform[] bones;
    Vector3[] points;

    void Awake() { Bind(); }
    void OnEnable() { lastLift = target = velocity = 0f; written = false; }

    void Bind()
    {
        var anim = GetComponent<Animator>();
        if (!anim || !anim.isHuman) return;
        hips = anim.GetBoneTransform(HumanBodyBones.Hips);
        var lf = anim.GetBoneTransform(HumanBodyBones.LeftFoot); var rf = anim.GetBoneTransform(HumanBodyBones.RightFoot);
        var lt = anim.GetBoneTransform(HumanBodyBones.LeftToes); var rt = anim.GetBoneTransform(HumanBodyBones.RightToes);
        if (!hips || !lf || !rf || !lt || !rt) { hips = null; return; }
        var smr = GetComponentInChildren<SkinnedMeshRenderer>();
        bones = new[] { lf, lt, rf, rt };                      // left heel, left toe base, right heel, right toe base
        points = new Vector3[bones.Length];
        for (int i = 0; i < bones.Length; i++)
        {
            Matrix4x4 bone = BindWorld(smr, bones[i]);
            Vector3 p = bone.MultiplyPoint3x4(Vector3.zero); p.y = 0f;          // straight under the joint, on the floor
            points[i] = bone.inverse.MultiplyPoint3x4(p);
        }
    }

    // a bone's matrix at the bind pose, in the root's frame (the floor is y 0 there)
    Matrix4x4 BindWorld(SkinnedMeshRenderer smr, Transform bone)
    {
        if (smr)
        {
            int i = System.Array.IndexOf(smr.bones, bone);
            if (i >= 0) return transform.worldToLocalMatrix * smr.transform.localToWorldMatrix * smr.sharedMesh.bindposes[i].inverse;
        }
        return transform.worldToLocalMatrix * bone.localToWorldMatrix;
    }

    // the lift this pose needs (m, 0 or more), or NaN in the air (keep the last one)
    public float Measure()
    {
        float floor = transform.position.y;
        float l = Mathf.Min(bones[0].TransformPoint(points[0]).y, bones[1].TransformPoint(points[1]).y) - floor;
        float r = Mathf.Min(bones[2].TransformPoint(points[2]).y, bones[3].TransformPoint(points[3]).y) - floor;
        float deep = Mathf.Min(l, r), shallow = Mathf.Max(l, r);
        if (deep > airborneHeight) return float.NaN;
        if (shallow < 0f) return -shallow;
        return Mathf.Max(0f, -deep);
    }

    void LateUpdate()
    {
        if (!hips) return;
        if (written && (hips.position - lastWritten).sqrMagnitude < 1e-12f) return;   // the Animator did not pose it again
        float need = Measure();
        if (!float.IsNaN(need)) target = liftSinkingFeet ? need : 0f;
        float dt = Time.deltaTime;
        lastLift = smoothTime > 0f && dt > 0f ? Mathf.SmoothDamp(lastLift, target, ref velocity, smoothTime, Mathf.Infinity, dt) : target;
        float lift = lastLift + extraOffset;
        if (lift != 0f) hips.position += Vector3.up * lift;
        lastWritten = hips.position; written = lift != 0f;
    }
}
