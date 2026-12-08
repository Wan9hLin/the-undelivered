// Ring and little fingers kept together with the middle finger, the way Synty's three-finger hands are (user
// 2026-11-06: "편안하게 좀 가까이 middle finger 랑 붙혀놔"; docs/18 §8). The new models' rest hands fan the fingers out
// (palm plane, from the middle: ring 11°, little 38°), and the Synty clips do not move the ring and little fingers, so
// they stayed fanned there while the middle finger bent: it read as a hand spread on purpose.
// After the animation, each hand's ring and little fingers take the middle finger's bend (each joint's turn from its
// rest, in its own frame) on top of their own rest, and their first joints turn towards the middle finger about the
// palm's normal by ringClose and littleClose (measured on Emilia in Blender: the three then lie side by side, a few
// mm apart, flat and bent, their skin never crossing; docs/checks/new_emilia_fingers.json). The rests are the bind
// poses (the skinned mesh's), so a scene saved in a pose does not shift them. Five-finger close-ups: weight 0 (or
// anything between, to blend) gives the clip's own fingers back. A frame the Animator did not pose again is left alone.
using UnityEngine;
[DisallowMultipleComponent, DefaultExecutionOrder(50)]
public sealed class CharacterFingerGroup : MonoBehaviour
{
    [Tooltip("1: ring and little follow the middle finger; 0: the clip's own fingers (five-finger close-ups).")]
    [Range(0f, 1f)] public float weight = 1f;
    [Tooltip("Degrees the ring finger's first joint turns towards the middle finger (palm plane).")] public float ringClose = 12f;
    [Tooltip("Degrees the little finger's first joint turns towards the middle finger (palm plane).")] public float littleClose = 38f;

    sealed class Hand
    {
        public Transform[] mid, ring, little;                  // proximal, intermediate, distal
        public Quaternion[] midRest, ringRest, littleRest;
        public Quaternion ringTurn, littleTurn;                // in the hand's frame, on the first joints
        public Quaternion[] written = new Quaternion[6];
        public bool wrote;
    }
    Hand[] hands;

    void Awake() { Bind(); }
    public void Rebind() { Bind(); }                           // edit-mode tools (CharacterClipBake) without Awake
    void OnEnable() { if (hands != null) foreach (var h in hands) if (h != null) h.wrote = false; }
    void OnValidate() { if (Application.isPlaying && hands != null) Bind(); }

    void Bind()
    {
        var anim = GetComponent<Animator>();
        hands = null;
        if (!anim || !anim.isHuman) return;
        SkinnedMeshRenderer smr = null;                        // the mesh that carries the hands (the most bones)
        foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if (r.sharedMesh && (!smr || r.bones.Length > smr.bones.Length)) smr = r;
        hands = new[] { MakeHand(anim, smr, true), MakeHand(anim, smr, false) };
    }

    Hand MakeHand(Animator anim, SkinnedMeshRenderer smr, bool left)
    {
        HumanBodyBones b(string n) => (HumanBodyBones)System.Enum.Parse(typeof(HumanBodyBones), (left ? "Left" : "Right") + n);
        Transform t(string n) => anim.GetBoneTransform(b(n));
        var h = new Hand
        {
            mid = new[] { t("MiddleProximal"), t("MiddleIntermediate"), t("MiddleDistal") },
            ring = new[] { t("RingProximal"), t("RingIntermediate"), t("RingDistal") },
            little = new[] { t("LittleProximal"), t("LittleIntermediate"), t("LittleDistal") },
        };
        Transform hand = t("Hand"), index = t("IndexProximal");
        foreach (var chain in new[] { h.mid, h.ring, h.little })
            foreach (var x in chain) if (!x) return null;
        if (!hand || !index) return null;
        h.midRest = Rests(smr, h.mid); h.ringRest = Rests(smr, h.ring); h.littleRest = Rests(smr, h.little);
        // the palm at the bind pose, in the hand's frame: along the middle finger, across from index to little
        Matrix4x4 toHand = BindWorld(smr, hand).inverse;
        Vector3 P(Transform x) => toHand.MultiplyPoint3x4(BindWorld(smr, x).MultiplyPoint3x4(Vector3.zero));
        Vector3 along = (P(h.mid[0]) - P(hand)).normalized;
        Vector3 across = Vector3.ProjectOnPlane(P(h.little[0]) - P(index), along).normalized;
        Vector3 normal = Vector3.Cross(along, across).normalized;
        Vector3 midDir = P(h.mid[2]) - P(h.mid[0]);
        h.ringTurn = Towards(normal, P(h.ring[2]) - P(h.ring[0]), midDir, ringClose);
        h.littleTurn = Towards(normal, P(h.little[2]) - P(h.little[0]), midDir, littleClose);
        return h;
    }

    // a turn about the palm's normal by deg, the way that brings dir closer to target
    static Quaternion Towards(Vector3 normal, Vector3 dir, Vector3 target, float deg)
    {
        Quaternion a = Quaternion.AngleAxis(deg, normal), b = Quaternion.AngleAxis(-deg, normal);
        return Vector3.Angle(a * dir, target) <= Vector3.Angle(b * dir, target) ? a : b;
    }

    // each bone's local rotation at the bind pose (its parent's bind pose to its own)
    Quaternion[] Rests(SkinnedMeshRenderer smr, Transform[] chain)
    {
        var q = new Quaternion[chain.Length];
        for (int i = 0; i < chain.Length; i++)
            q[i] = Quaternion.Inverse(Rot(BindWorld(smr, chain[i].parent))) * Rot(BindWorld(smr, chain[i]));
        return q;
    }

    static Quaternion Rot(Matrix4x4 m) => Quaternion.LookRotation(m.GetColumn(2), m.GetColumn(1));

    // a bone's matrix at the bind pose, in the root's frame (as CharacterGrounding)
    Matrix4x4 BindWorld(SkinnedMeshRenderer smr, Transform bone)
    {
        if (smr)
        {
            int i = System.Array.IndexOf(smr.bones, bone);
            if (i >= 0) return transform.worldToLocalMatrix * smr.transform.localToWorldMatrix * smr.sharedMesh.bindposes[i].inverse;
        }
        return transform.worldToLocalMatrix * bone.localToWorldMatrix;
    }

    void LateUpdate() { Apply(); }

    // the grouping on the current pose (LateUpdate, or a tool right after sampling a clip)
    public void Apply()
    {
        if (hands == null || weight <= 0f) return;
        foreach (var h in hands)
        {
            if (h == null) continue;
            if (h.wrote && Same(h)) continue;                  // the Animator did not pose it again
            for (int k = 0; k < 3; k++)
            {
                Quaternion bend = Quaternion.Inverse(h.midRest[k]) * h.mid[k].localRotation;
                Set(h, 0, k, h.ring[k], (k == 0 ? h.ringTurn : Quaternion.identity) * h.ringRest[k] * bend);
                Set(h, 1, k, h.little[k], (k == 0 ? h.littleTurn : Quaternion.identity) * h.littleRest[k] * bend);
            }
            h.wrote = true;
        }
    }

    void Set(Hand h, int finger, int k, Transform bone, Quaternion grouped)
    {
        bone.localRotation = weight >= 1f ? grouped : Quaternion.Slerp(bone.localRotation, grouped, weight);
        h.written[finger * 3 + k] = bone.localRotation;
    }

    static bool Same(Hand h)
    {
        for (int k = 0; k < 3; k++)
            if (h.ring[k].localRotation != h.written[k] || h.little[k].localRotation != h.written[3 + k]) return false;
        return true;
    }
}
