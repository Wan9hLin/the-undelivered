// Anim02 Later L4 (user 2026-11-26 r2): the coworker holds the hand-written envelope in his right hand and looks at it
// while he asks his question. The team's flow still moves him (its Synty body, copied onto our OfficeWorker_1 by
// HumanoidPoseFollow, order 10); this runs after it and changes only the right arm, the right hand's fingers, the neck
// and the head of our model, by the weights the Anim02 stage clip keys:
//   raise  0 the team's arm, 1 the reading pose (the envelope before his chest, its face turned up to his eyes)
//   grip   the fingers closed on the envelope
//   head   how much of the head's direction is ours
//   look   where the head looks: 0 the envelope, 1 Bodhi's eyes
// The envelope is not parented to him (he is a team object): it is put in the hand every frame.
using UnityEngine;

[DefaultExecutionOrder(300)]
[DisallowMultipleComponent]
public sealed class Anim02Hold : MonoBehaviour
{
    [Tooltip("The coworker's own model (the HumanoidPoseFollow target under the team's Synty character)")]
    public Animator model;
    public Transform letter;
    [Tooltip("World: Bodhi's eyes (the seated work camera)")]
    public Vector3 eyePoint;
    [Range(0f, 1f)] public float raise, grip, head, look;

    [Header("The reading pose: metres from his feet, x to his right, z in front of him")]
    public Vector3 letterCentre = new Vector3(0.06f, 1.42f, 0.30f);
    [Tooltip("Degrees the envelope leans back from upright; its face looks up at his eyes")]
    public float letterTilt = 58f;
    [Tooltip("Where the hand holds it: to his right and up from the envelope's middle")]
    public Vector2 gripOnLetter = new Vector2(0.098f, -0.055f);
    [Tooltip("Degrees the fingers point inwards from the envelope's upright")]
    public float fingerTurn = 24f;
    public float wristBack = 0.075f, wristBehind = 0.018f;
    [Tooltip("Degrees the elbow swings about the shoulder-wrist line in the reading pose")]
    public float elbowSwing;
    [Tooltip("Degrees each finger joint closes: small, the fingers lie flat behind the envelope and the thumb holds it from the front")]
    public float curl = 4f, thumbIn = 40f;
    [Tooltip("Metres (model scale 1) between the finger bones and the envelope's back: the envelope is moved off the fingers by what they would otherwise go through it")]
    public float fingerPad = 0.008f;
    [Range(0f, 80f)] public float maxHead = 34f;
    [Range(0f, 1f)] public float neckShare = 0.35f;

    [Header("Set by the builder: the face's forward in the head bone's frame")]
    public Vector3 faceLocal = Vector3.forward;
    [Tooltip("Set by the builder: the fingers' and the thumb's local rotations in the model's rest pose (open hand). The team's pose has the fingers half closed; the hold starts from the open hand")]
    public Quaternion[] fingerRest, thumbRest;

    [Header("The left arm (r3, user 2026-11-26: the team's talking gesture looked odd; it hangs relaxed at his side)")]
    [Tooltip("0 the team's left arm, 1 hanging relaxed")]
    [Range(0f, 1f)] public float idle;
    [Tooltip("Degrees the upper arm leaves the body sideways and backwards, and the elbow bends forward")]
    public float armOut = 9f, armBack = 4f, elbowBend = 16f;
    [Tooltip("Degrees the forearm turns the palm from the thigh towards the back (a hanging hand's natural turn)")]
    public float palmBack = 12f;
    [Tooltip("A slow breath: degrees the hanging arm swings forward and back, and the seconds of one swing")]
    public float swayDeg = 1.2f, swaySeconds = 4.2f;
    [Tooltip("Set by the builder: the left upper arm's, forearm's and hand's rotations in the rest pose (arms out, palms down), in the model root's frame")]
    public Quaternion[] leftArmRest;
    public static readonly HumanBodyBones[] LeftArm = { HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand };

    public static readonly HumanBodyBones[] ThumbBones = { HumanBodyBones.RightThumbProximal, HumanBodyBones.RightThumbIntermediate, HumanBodyBones.RightThumbDistal };
    public static readonly HumanBodyBones[] Fingers =
    {
        HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightIndexDistal,
        HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightMiddleDistal,
        HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightRingDistal,
        HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleIntermediate, HumanBodyBones.RightLittleDistal,
    };

    void LateUpdate() { Apply(); }

    /// <summary>Once per frame after the pose copy (also called by the edit-mode pictures).</summary>
    public void Apply()
    {
        if (model == null || letter == null || model.avatar == null || !model.avatar.isHuman) return;
        Transform ua = model.GetBoneTransform(HumanBodyBones.RightUpperArm), la = model.GetBoneTransform(HumanBodyBones.RightLowerArm), h = model.GetBoneTransform(HumanBodyBones.RightHand);
        Transform mid = model.GetBoneTransform(HumanBodyBones.RightMiddleProximal), idx = model.GetBoneTransform(HumanBodyBones.RightIndexProximal), lit = model.GetBoneTransform(HumanBodyBones.RightLittleProximal);
        if (ua == null || la == null || h == null || mid == null || idx == null || lit == null) return;
        Transform t = model.transform; Quaternion q = t.rotation;
        Relax(q);

        // the envelope in the reading pose
        float tilt = letterTilt * Mathf.Deg2Rad;
        Vector3 n = q * new Vector3(0f, Mathf.Sin(tilt), -Mathf.Cos(tilt));      // its face: up and back to his eyes
        Vector3 u = q * new Vector3(0f, Mathf.Cos(tilt), Mathf.Sin(tilt));       // its upright
        Vector3 right = q * Vector3.right;
        Vector3 centre = t.position + q * letterCentre;      // world metres from his feet (the model is scaled 1.21 in the game)
        Quaternion letterRot = Quaternion.LookRotation(n, u);
        float turn = fingerTurn * Mathf.Deg2Rad;
        Vector3 fingers = (u * Mathf.Cos(turn) - right * Mathf.Sin(turn)).normalized;
        float s = t.lossyScale.y;
        Vector3 wristT = centre + (right * gripOnLetter.x + u * gripOnLetter.y - fingers * wristBack - n * wristBehind) * s;
        // the hand's own frame: wrist -> middle knuckle, and the palm's outward normal (right hand: little x index)
        Vector3 fl = h.InverseTransformDirection(mid.position - h.position), pl = h.InverseTransformDirection(Vector3.Cross(lit.position - h.position, idx.position - h.position));
        Quaternion handT = Quaternion.LookRotation(fingers, n) * Quaternion.Inverse(Quaternion.LookRotation(fl, pl));

        // the arm: from the team's pose to the reading pose, the wrist swinging out in front of the body on the way
        Vector3 w0 = h.position; Quaternion h0 = h.rotation;
        float k = Mathf.SmoothStep(0f, 1f, raise);
        if (k > 0f)
        {
            Vector3 wrist = Vector3.Lerp(w0, wristT, k) + q * Vector3.forward * (0.10f * s * Mathf.Sin(Mathf.PI * k));
            HumanoidPoseFollow.TwoBone(ua, la, h, wrist, Vector3.up);
            if (Mathf.Abs(elbowSwing) > 0.01f) ua.rotation = Quaternion.AngleAxis(elbowSwing * k, (wrist - ua.position).normalized) * ua.rotation;
            h.rotation = Quaternion.Slerp(h0, handT, k);
        }
        // the fingers close round the envelope's edge (towards the palm), the thumb comes over its face
        if (grip > 0f)
        {
            Vector3 fw = h.TransformDirection(fl).normalized, pw = h.TransformDirection(pl).normalized;
            Vector3 axis = Vector3.Cross(fw, pw).normalized;
            bool open = fingerRest != null && fingerRest.Length == Fingers.Length;
            if (thumbRest != null && thumbRest.Length == ThumbBones.Length)
                for (int i = 0; i < ThumbBones.Length; i++) { var b = model.GetBoneTransform(ThumbBones[i]); if (b != null) b.localRotation = Quaternion.Slerp(b.localRotation, thumbRest[i], grip); }
            for (int i = 0; i < Fingers.Length; i++)
            {
                var b = model.GetBoneTransform(Fingers[i]); if (b == null) continue;
                if (open) b.localRotation = Quaternion.Slerp(b.localRotation, fingerRest[i], grip);
                b.rotation = Quaternion.AngleAxis(curl * grip * (i % 3 == 2 ? 0.7f : 1f), axis) * b.rotation;
            }
            Transform th = model.GetBoneTransform(HumanBodyBones.RightThumbProximal), th2 = model.GetBoneTransform(HumanBodyBones.RightThumbIntermediate);
            if (th != null && th2 != null)
            {
                Vector3 ta = Vector3.Cross((th2.position - th.position).normalized, pw);
                if (ta.sqrMagnitude > 1e-6f) th.rotation = Quaternion.AngleAxis(thumbIn * grip, ta.normalized) * th.rotation;
            }
        }
        // the envelope lies in the hand as in the reading pose
        Vector3 inHand = Quaternion.Inverse(handT) * (centre - wristT);
        Vector3 lp = h.position + h.rotation * inHand; Quaternion lr = h.rotation * (Quaternion.Inverse(handT) * letterRot);
        // the fingers stay behind it: the envelope rests on whichever finger joint is highest
        Vector3 ln = lr * Vector3.forward; float through = -1f;
        for (int i = 0; i < Fingers.Length; i++)
        {
            var b = model.GetBoneTransform(Fingers[i]); if (b == null) continue;
            through = Mathf.Max(through, Vector3.Dot(b.position - lp, ln));
            if (i % 3 == 2 && b.childCount > 0) through = Mathf.Max(through, Vector3.Dot(b.GetChild(0).position - lp, ln));
        }
        float push = through + fingerPad * s;
        if (push > 0f) lp += ln * (push * Mathf.SmoothStep(0f, 1f, grip));
        letter.SetPositionAndRotation(lp, lr);
        // the thumb comes over the envelope's edge until its tip is on the face
        if (grip > 0f)
        {
            Transform th = model.GetBoneTransform(HumanBodyBones.RightThumbProximal), td = model.GetBoneTransform(HumanBodyBones.RightThumbDistal);
            if (th != null && td != null)
            {
                Transform tip = td.childCount > 0 ? td.GetChild(0) : td;
                for (int j = 0; j < 12 && Vector3.Dot(tip.position - lp, ln) < fingerPad * s; j++)
                {
                    Vector3 ta = Vector3.Cross((tip.position - th.position).normalized, ln);
                    if (ta.sqrMagnitude < 1e-6f) break;
                    th.rotation = Quaternion.AngleAxis(5f * grip, ta.normalized) * th.rotation;
                }
            }
        }

        // the head: at the envelope, or up at Bodhi
        if (head > 0f)
        {
            Transform hd = model.GetBoneTransform(HumanBodyBones.Head), nk = model.GetBoneTransform(HumanBodyBones.Neck);
            if (hd != null)
            {
                Vector3 target = Vector3.Lerp(letter.position, eyePoint, Mathf.SmoothStep(0f, 1f, look));
                // the direction the face may reach (maxHead from where the team's pose has it; the eyes do the rest)
                Vector3 cur = hd.TransformDirection(faceLocal), want = (target - hd.position).normalized;
                float all = Vector3.Angle(cur, want);
                if (all > 0.01f)
                {
                    want = Vector3.Slerp(cur, want, Mathf.Min(1f, maxHead / all) * head);
                    if (nk != null) Turn(nk, hd, want, neckShare);
                    Turn(hd, hd, want, 1f);
                }
            }
        }
    }

    /// <summary>The left arm hangs at his side: the rest pose's straight arm turned as a whole until the upper arm points
    /// down (a little out and back), the palm then faces the thigh; the elbow bends forward; the fingers keep the team's
    /// relaxed half-closed pose.</summary>
    void Relax(Quaternion q)
    {
        if (idle <= 0f || leftArmRest == null || leftArmRest.Length != 3) return;
        Transform ua = model.GetBoneTransform(LeftArm[0]), la = model.GetBoneTransform(LeftArm[1]), h = model.GetBoneTransform(LeftArm[2]);
        if (ua == null || la == null || h == null) return;
        float k = Mathf.SmoothStep(0f, 1f, idle);
        float sway = Application.isPlaying && swaySeconds > 0.1f ? Mathf.Sin(Time.time * 2f * Mathf.PI / swaySeconds) : 0f;
        Vector3 down = q * Vector3.down, fwd = q * Vector3.forward, outw = q * Vector3.left;   // his left
        float o = armOut * Mathf.Deg2Rad, b = (armBack + swayDeg * sway) * Mathf.Deg2Rad, e = (elbowBend + 0.5f * swayDeg * sway) * Mathf.Deg2Rad;
        Vector3 dUA = (down * (Mathf.Cos(o) * Mathf.Cos(b)) + outw * Mathf.Sin(o) - fwd * (Mathf.Cos(o) * Mathf.Sin(b))).normalized;
        Vector3 ahead = (fwd - dUA * Vector3.Dot(fwd, dUA)).normalized;
        Vector3 dLA = (dUA * Mathf.Cos(e) + ahead * Mathf.Sin(e)).normalized;
        Quaternion rUA = q * leftArmRest[0], rLA = q * leftArmRest[1], rH = q * leftArmRest[2];
        Quaternion swing = Quaternion.FromToRotation(rUA * la.localPosition.normalized, dUA);
        Quaternion bend = Quaternion.FromToRotation(swing * (rLA * h.localPosition.normalized), dLA);
        Quaternion twist = Quaternion.AngleAxis(palmBack, -dLA);
        Quaternion tUA = swing * rUA, tLA = twist * bend * swing * rLA, tH = twist * bend * swing * rH;
        Quaternion la0 = la.rotation, h0 = h.rotation;
        ua.rotation = Quaternion.Slerp(ua.rotation, tUA, k);
        la.rotation = Quaternion.Slerp(la0, tLA, k);
        h.rotation = Quaternion.Slerp(h0, tH, k);
    }

    void Turn(Transform bone, Transform headBone, Vector3 want, float share)
    {
        float angle; Vector3 axis; Quaternion.FromToRotation(headBone.TransformDirection(faceLocal), want).ToAngleAxis(out angle, out axis);
        if (angle > 180f) angle -= 360f;
        if (float.IsNaN(axis.x) || Mathf.Abs(angle) < 0.01f) return;
        bone.rotation = Quaternion.AngleAxis(angle * share, axis) * bone.rotation;
    }
}
