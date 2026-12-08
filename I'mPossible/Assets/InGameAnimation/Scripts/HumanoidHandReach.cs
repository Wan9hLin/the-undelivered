// Hands on the cart grips for a HumanoidPoseFollow NPC (matchHands; added at Play by HumanoidPoseFollow, 2026-11-19).
// Runs after CharacterGrounding (100) and HumanoidSeat (150). Our NPCs' arms are about half the Synty arm
// (OfficeWorker_2: 0.17 + 0.18 m, Synty at 1.1: 0.37 + 0.30 m), so the grips can be out of reach from where the Synty
// body stands: the wrists go as far as they can (two-bone IK), and the flat part of what is left moves our whole body
// towards the grips, a little each frame (kept as an offset of our root under the Synty root, at most maxShift).
// 2026-11-19 late (user: the cart pusher's body was pressed into the handle): at scale 1.1 the shoulders are 0.47 m over
// the grips and the arm is 0.43 m, so the shift alone ran to 0.34 m with the chest at the bar. The pushers now lean
// (HumanoidSeat.leanToHands) and bend the knees first. The shift is kept in the Synty root's frame (it turns with him),
// and while the hands are in reach it drifts back at settle m/s, so it stays only as large as this moment needs
// (before, it kept the largest value of the whole walk).
using UnityEngine;

[DefaultExecutionOrder(200)]
[DisallowMultipleComponent]
public sealed class HumanoidHandReach : MonoBehaviour
{
    public float maxShift = 0.45f;
    [Range(0f, 1f)] public float follow = 0.35f;
    [Tooltip("Metres per second the body goes back towards where the Synty body stands while both hands are in reach")]
    public float settle = 0.1f;
    [Tooltip("Metres our body stands to the side of the Synty body (+ his right), with the hands still on the grips. " +
             "V01 shot 13 (user 2026-11-19 late): the face must show beside the tall mail stack from Bodhi's desk")]
    public float sideStep;

    HumanoidPoseFollow pose;
    Vector3 home;      // our root's local position under the Synty root, without the shift
    Vector3 shift;     // flat, in metres, in the parent's rotation frame (not its scale)
    public float LastLeft { get; private set; }
    public float LastRight { get; private set; }
    public float LastShift { get { return shift.magnitude; } }

    void OnEnable()
    {
        pose = GetComponent<HumanoidPoseFollow>();
        home = transform.localPosition;
        shift = Vector3.zero;
    }

    void OnDisable() { transform.localPosition = home; shift = Vector3.zero; }

    void LateUpdate()
    {
        if (pose == null || !pose.matchHands || !pose.ShowsOurs) return;
        Vector3 l = pose.ReachHand(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
        Vector3 r = pose.ReachHand(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
        LastLeft = l.magnitude;
        LastRight = r.magnitude;
        var parent = transform.parent;
        Quaternion frame = parent != null ? parent.rotation : Quaternion.identity;
        Vector3 left = (l + r) * 0.5f;
        left.y = 0f;
        left = Quaternion.Inverse(frame) * left;
        if (LastLeft < 0.002f && LastRight < 0.002f && settle > 0f)
            shift = Vector3.MoveTowards(shift, Vector3.zero, settle * Time.deltaTime);
        shift = Vector3.ClampMagnitude(shift + left * follow, maxShift);
        Vector3 world = frame * (shift + Vector3.right * sideStep);
        transform.localPosition = home + (parent != null ? parent.InverseTransformVector(world) : world);
    }
}
