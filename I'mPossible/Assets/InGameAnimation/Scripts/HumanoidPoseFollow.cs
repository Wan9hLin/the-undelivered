// Copies a Synty character's pose onto one of our NPCs every frame (ImPossible-Characters/docs/30_story_npc_swap.md,
// 2026-11-19: Chapter 1 / S04 / S10 people -> OfficeWorker_1 and OfficeWorker_2).
// - The team's code (Legacy Animation clips with Synty bone paths) and our Timelines keep animating the Synty
//   character, so team scripts, clips and Timeline bindings stay as they are. The Synty renderers are turned off in the
//   scene; this NPC sits under the Synty root as a child (world scale 1, our NPC's own size).
// - Late (after the Animation / Animator update, IK included), the Synty humanoid pose is read with HumanPoseHandler and
//   set on this NPC's own avatar. The NPC's Animator stays off, so nothing else writes its bones.
// - The child is inactive whenever the Synty root is, so outside its scenes the follow costs nothing.
// Visibility rules (user 2026-11-19):
// - hideDuringEnding: while the S10 ending runs, neither this NPC nor the Synty body shows (the desk worker is the
//   coworker who walked over).
// - syntyWhilePlaying: while one of these Timelines plays, the Synty body shows instead of this NPC (the seated woman
//   stays Synty while the OfficeWorker_2 cart pusher is on screen; she is seen from behind).
// - hideWhilePlaying: while one of these Timelines plays, neither shows (user 2026-11-19 late: the seated woman and
//   the desk OfficeWorker_1 are gone during V01 and Anim01).
// - syntyDuringS06: in S06 the Synty body shows while the OfficeWorker_2 supervisor is there, then neither shows.
using ImPossible.PostOffice.H4;
using ImPossible.PostOffice.H5;
using UnityEngine;
using UnityEngine.Playables;

// Before CharacterFingerGroup (50) and CharacterGrounding (100), which then work on the copied pose as on a clip.
[DefaultExecutionOrder(10)]
[DisallowMultipleComponent]
public sealed class HumanoidPoseFollow : MonoBehaviour
{
    [Tooltip("The Synty character the team's code or a Timeline animates (its Animator holds the humanoid avatar)")]
    public Animator source;
    [Tooltip("This NPC's Animator (avatar only; it stays disabled)")]
    public Animator target;
    [Tooltip("The Synty renderers turned off for this NPC (shown again only by syntyWhilePlaying)")]
    public Renderer[] sourceRenderers = new Renderer[0];
    public PostOfficeS10Controller hideDuringEnding;
    public PlayableDirector[] syntyWhilePlaying = new PlayableDirector[0];
    [Tooltip("While one of these Timelines plays, neither this NPC nor the Synty body shows")]
    public PlayableDirector[] hideWhilePlaying = new PlayableDirector[0];
    [Tooltip("S06: the Synty body shows while the supervisor (OfficeWorker_2) is there; from the stand-up on, neither shows")]
    public PostOfficeS06Controller syntyDuringS06;
    [Tooltip("Put our wrists where the Synty wrists are (two-bone IK), for hands that hold something (cart grips)")]
    public bool matchHands;
    [Tooltip("World offset added to the Synty wrists as the hand target (0 for cart grips; seated typists: onto the keyboard)")]
    public Vector3 handOffset;
    [Tooltip("Hold the cart handle: fingers curled, palm down on the bar across the two Synty wrists, fingers pointing " +
             "the way the Synty character faces (needs matchHands)")]
    public bool grabHands;
    [Tooltip("Finger muscle for the grab (-1 a full fist, 1 straight)")]
    [Range(-1f, 1f)] public float grabCurl = -0.55f;
    [Range(-1f, 1f)] public float grabThumb = -0.2f;
    [Tooltip("Degrees the fingers point down from level")]
    [Range(-30f, 60f)] public float grabPitch = 20f;
    [Tooltip("Metres the knuckles sit over the grip point (the bar's centre)")]
    public float grabLift = 0.025f;

    HumanPoseHandler from, to;
    float hipRatio; // our bind-pose hips height / the Synty one (world), so any scale stands on the floor
    HumanPose pose;
    Renderer[] own;
    int shown = -1; // 0 none, 1 ours, 2 Synty

    void OnEnable()
    {
        if (target == null) target = GetComponent<Animator>();
        if (source == null || target == null || source.avatar == null || target.avatar == null ||
            !source.avatar.isHuman || !target.avatar.isHuman)
        {
            Debug.LogWarning("[HumanoidPoseFollow] needs a humanoid source and target", this);
            enabled = false;
            return;
        }
        target.enabled = false;
        from = new HumanPoseHandler(source.avatar, source.transform);
        to = new HumanPoseHandler(target.avatar, target.transform);
        own = GetComponentsInChildren<Renderer>(true);
        float hs = BindHipsHeight(source), ht = BindHipsHeight(target);
        hipRatio = hs > 0.01f && ht > 0.01f ? ht / hs : 0f;
        shown = -1;
        if (matchHands && GetComponent<HumanoidHandReach>() == null) gameObject.AddComponent<HumanoidHandReach>();
    }

    void OnDisable()
    {
        if (from != null) from.Dispose();
        if (to != null) to.Dispose();
        from = to = null;
        Show(1);
        shown = -1;
    }

    void LateUpdate()
    {
        if (from == null || to == null) return;
        int want = 1;
        if (hideDuringEnding != null && hideDuringEnding.IsActive) want = 0;
        foreach (var d in hideWhilePlaying)
            if (d != null && d.state == PlayState.Playing) { want = 0; break; }
        if (want == 1 && syntyDuringS06 != null) want = S06Show(syntyDuringS06);
        if (want == 1)
            foreach (var d in syntyWhilePlaying)
                if (d != null && d.state == PlayState.Playing) { want = 2; break; }
        if (want != shown) Show(want);
        if (want != 1) return;
        Copy(from, to, source, target, ref pose, hipRatio, matchHands && grabHands, grabCurl, grabThumb);
    }

    // S06 (user 2026-11-19 late): the supervisor is OfficeWorker_2, so the seated OfficeWorker_2 desk shows the Synty
    // woman (seen from behind) while he walks in and talks; the desk is empty once Bodhi stands (the stand-up hides
    // the supervisor under the black cover, and this follows that same frame).
    static int S06Show(PostOfficeS06Controller s06)
    {
        var st = s06.Stage;
        if (st == PostOfficeS06Controller.S06Stage.Waiting) return 1;
        bool supervisorThere = s06.supervisor != null && s06.supervisor.gameObject.activeInHierarchy;
        if (st == PostOfficeS06Controller.S06Stage.SupervisorArrival || st == PostOfficeS06Controller.S06Stage.SupervisorTalk ||
            (st == PostOfficeS06Controller.S06Stage.StandTransition && supervisorThere)) return 2;
        return 0;
    }

    // Hips height over the root at the bind pose, in world metres (the skin's bind pose, so it is the same whatever
    // pose the scene left the bones in).
    static float BindHipsHeight(Animator a)
    {
        var hips = a.GetBoneTransform(HumanBodyBones.Hips);
        if (hips == null) return 0f;
        foreach (var smr in a.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            int i = System.Array.IndexOf(smr.bones, hips);
            if (i < 0 || smr.sharedMesh == null || i >= smr.sharedMesh.bindposes.Length) continue;
            Vector3 w = smr.transform.localToWorldMatrix.MultiplyPoint3x4(smr.sharedMesh.bindposes[i].inverse.MultiplyPoint3x4(Vector3.zero));
            return Vector3.Dot(w - a.transform.position, a.transform.up);
        }
        return 0f;
    }

    public bool ShowsOurs => shown == 1 && from != null;

    // Two-bone IK: our wrist goes where the Synty wrist is (the cart pushers' hands are on the grips through the
    // Synty IK; our arms are shorter, 0.25 m off without this, 2026-11-19). The hand keeps its copied rotation.
    // Run by HumanoidHandReach after CharacterGrounding. Returns what is left from the wrist to the Synty wrist.
    public Vector3 ReachHand(HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones handBone)
    {
        Transform a = target.GetBoneTransform(upper), b = target.GetBoneTransform(lower), c = target.GetBoneTransform(handBone);
        Transform goal = source.GetBoneTransform(handBone);
        if (a == null || b == null || c == null || goal == null) return Vector3.zero;
        Vector3 T = goal.position + handOffset;
        if (grabHands)
        {
            bool left = handBone == HumanBodyBones.LeftHand;
            Transform other = source.GetBoneTransform(left ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            Transform knuckle = target.GetBoneTransform(left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
            Transform tip = target.GetBoneTransform(left ? HumanBodyBones.LeftMiddleDistal : HumanBodyBones.RightMiddleDistal);
            if (other != null && knuckle != null && tip != null)
            {
                // The bar runs between the two Synty wrists (they are on the grips); the fingers point across it,
                // the way the Synty body faces, tipped down by grabPitch; the palm (the side the curled fingers
                // bend to) faces down onto the bar.
                Vector3 up = Vector3.up, bar = other.position - goal.position;
                Vector3 fwd = Vector3.ProjectOnPlane(Vector3.ProjectOnPlane(source.transform.forward, up), bar).normalized;
                if (fwd.sqrMagnitude > 0.5f)
                {
                    Vector3 side = Vector3.Cross(up, fwd);
                    Vector3 along = Quaternion.AngleAxis(grabPitch, side) * fwd;
                    Vector3 palm = Vector3.ProjectOnPlane(-up, along).normalized;
                    Vector3 nowAlong = (knuckle.position - c.position).normalized;
                    Vector3 nowPalm = Vector3.ProjectOnPlane(tip.position - knuckle.position, nowAlong);
                    if (nowPalm.sqrMagnitude > 1e-6f)
                    {
                        c.rotation = Quaternion.LookRotation(along, -palm) *
                                     Quaternion.Inverse(Quaternion.LookRotation(nowAlong, -nowPalm.normalized)) * c.rotation;
                        // The knuckles go just over the bar; the wrist follows from the hand's own size.
                        T = T + up * grabLift - (knuckle.position - c.position);
                    }
                }
            }
        }
        return TwoBone(a, b, c, T, target.transform.up);
    }

    static int[] fingerMuscles, thumbMuscles;

    // The "Stretched" muscles of the four fingers and of the thumb, both hands (spread left as the clip has it).
    static void FindFingerMuscles()
    {
        if (fingerMuscles != null) return;
        var f = new System.Collections.Generic.List<int>();
        var th = new System.Collections.Generic.List<int>();
        for (int i = 0; i < HumanTrait.MuscleCount; i++)
        {
            string n = HumanTrait.MuscleName[i];
            if (!n.Contains("Stretched") || !(n.StartsWith("Left ") || n.StartsWith("Right "))) continue;
            if (n.Contains("Thumb")) th.Add(i);
            else if (n.Contains("Index") || n.Contains("Middle") || n.Contains("Ring") || n.Contains("Little")) f.Add(i);
        }
        fingerMuscles = f.ToArray();
        thumbMuscles = th.ToArray();
    }

    /// <summary>Two-bone IK (upper a, lower b, end c) towards T, bending in the limb's own plane; c keeps its
    /// rotation. Returns what is left from c to T.</summary>
    public static Vector3 TwoBone(Transform a, Transform b, Transform c, Vector3 T, Vector3 up)
    {
        Vector3 A = a.position, B = b.position, C = c.position;
        if ((C - T).sqrMagnitude < 0.0001f) return T - C;
        Quaternion handRot = c.rotation;
        float lab = (B - A).magnitude, lcb = (C - B).magnitude;
        float lat = Mathf.Clamp((T - A).magnitude, 0.01f, lab + lcb - 0.001f);
        float acab0 = Mathf.Acos(Mathf.Clamp(Vector3.Dot((C - A).normalized, (B - A).normalized), -1f, 1f));
        float babc0 = Mathf.Acos(Mathf.Clamp(Vector3.Dot((A - B).normalized, (C - B).normalized), -1f, 1f));
        float acat0 = Mathf.Acos(Mathf.Clamp(Vector3.Dot((C - A).normalized, (T - A).normalized), -1f, 1f));
        float acab1 = Mathf.Acos(Mathf.Clamp((lcb * lcb - lab * lab - lat * lat) / (-2f * lab * lat), -1f, 1f));
        float babc1 = Mathf.Acos(Mathf.Clamp((lat * lat - lab * lab - lcb * lcb) / (-2f * lab * lcb), -1f, 1f));
        Vector3 axis0 = Vector3.Cross(C - A, B - A);
        if (axis0.sqrMagnitude < 1e-8f) axis0 = Vector3.Cross(C - A, up);
        axis0.Normalize();
        Vector3 axis1 = Vector3.Cross(C - A, T - A);
        b.rotation = Quaternion.AngleAxis((babc1 - babc0) * Mathf.Rad2Deg, axis0) * b.rotation;
        a.rotation = Quaternion.AngleAxis((acab1 - acab0) * Mathf.Rad2Deg, axis0) * a.rotation;
        if (axis1.sqrMagnitude > 1e-8f) a.rotation = Quaternion.AngleAxis(acat0 * Mathf.Rad2Deg, axis1.normalized) * a.rotation;
        c.rotation = handRot;
        return T - c.position;
    }

    /// <summary>One copy (also used by the edit-mode checks).</summary>
    public static void Copy(HumanPoseHandler from, HumanPoseHandler to, Animator source, Animator target, ref HumanPose pose,
        float hipRatio = 0f, bool grab = false, float curl = 0f, float thumb = 0f)
    {
        from.GetHumanPose(ref pose);
        if (grab)
        {
            FindFingerMuscles();
            foreach (int i in fingerMuscles) pose.muscles[i] = curl;
            foreach (int i in thumbMuscles) pose.muscles[i] = thumb;
        }
        // HumanPose body position / rotation are in the root's PARENT space, divided by humanScale (measured
        // 2026-11-19). The two roots have different parents (this NPC is the Synty root's child), so the body is
        // carried through world space: offset from the Synty root in its own frame, sized to this body, from our root.
        Transform s = source.transform, t = target.transform, ps = s.parent, pt = t.parent;
        float hs = source.humanScale, ht = target.humanScale;
        Vector3 comS = ps != null ? ps.TransformPoint(pose.bodyPosition * hs) : pose.bodyPosition * hs;
        Vector3 n = Quaternion.Inverse(s.rotation) * (comS - s.position) / hs;
        Vector3 comT = t.position + t.rotation * (n * ht);
        pose.bodyPosition = (pt != null ? pt.InverseTransformPoint(comT) : comT) / ht;
        Quaternion rotS = (ps != null ? ps.rotation : Quaternion.identity) * pose.bodyRotation;
        Quaternion rotT = t.rotation * Quaternion.Inverse(s.rotation) * rotS;
        pose.bodyRotation = (pt != null ? Quaternion.Inverse(pt.rotation) : Quaternion.identity) * rotT;
        to.SetHumanPose(ref pose);
        // The pose's body placement leaves out this NPC's own transform scale (2026-11-19: at scale 1.1 the seated
        // people floated 0.3 m). The hips are put back where the Synty hips are, from our root, sized by the
        // bind-pose hips heights, so the feet stand on the floor at any scale.
        if (hipRatio <= 0f) return;
        Transform sh = source.GetBoneTransform(HumanBodyBones.Hips), th = target.GetBoneTransform(HumanBodyBones.Hips);
        if (sh == null || th == null) return;
        th.position = t.position + t.rotation * (Quaternion.Inverse(s.rotation) * (sh.position - s.position)) * hipRatio;
    }

    void Show(int which)
    {
        shown = which;
        if (own != null) foreach (var r in own) if (r != null) r.enabled = which == 1;
        foreach (var r in sourceRenderers) if (r != null) r.enabled = which == 2;
    }
}
