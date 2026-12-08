// Head and eye look-at (docs/21_face_pipeline.md §10, 2026-11-08, letter01: "Emilia looks at the player while she
// talks"). Runs after the Animator, CharacterGrounding and CharacterFaceDriver (order 150) and before
// CharacterHairMotion (200), so the hair follows the turned head. weight 0 leaves the clip as it is; CharacterLookTrack
// clips set weight and target from a Timeline (Play mode). Only the neck, the head and the iris blend shapes change:
// the chest and the arms are untouched, so baked hand fixes stay valid.
// Head: the neck and the head turn together toward the target (neckShare to the neck), at most maxTurn degrees, and let
// go over the next releaseRange degrees when the target goes behind (a turn away). The turn is added on top of the
// clip: the clip's head direction in the chest frame is low-pass filtered (turnSmooth seconds) and only that slow part
// is swapped for the target, so quick moves (a head shake, a nod) stay, and a clip that keeps looking elsewhere (a
// glance at a pointed letter) comes back to the target within about turnSmooth.
// Eyes: the irises take what is left so they stay on the target (also during a head shake, as real eyes do), through
// the eyeLook blend shapes added to what the face driver set, on every renderer that has them (as
// CharacterFacial52.Apply does). They let go beyond eyeRelease degrees from the face forward.
// Calibration (head frame, unscaled): headForward/headUp = the face's forward and up in the Humanoid zero-muscle pose,
// leftEye/rightEye = the neutral iris centroids (where the gaze starts), degreesPerUnit = the iris angle of
// eyeLookUp/Down/In/Out at 1 around the sclera's fitted centre. Calibrate() measures them in Play mode; Start runs it
// when headForward is empty.
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent, DefaultExecutionOrder(150)]
[RequireComponent(typeof(Animator))]
public sealed class CharacterLookAt : MonoBehaviour
{
    [Range(0, 1)] public float weight;
    [Tooltip("Empty: the main camera (the player in a first-person scene).")] public Transform target;

    [Header("Head")]
    [Tooltip("Share of the turn done by the neck; the head does the rest.")] [Range(0, 1)] public float neckShare = 0.4f;
    [Range(0, 90)] public float maxTurn = 60f;
    [Range(1, 90)] public float releaseRange = 40f;
    [Tooltip("Seconds. The clip's head direction changing slower than this is replaced by the target; quicker moves stay.")]
    [Range(0.05f, 2f)] public float turnSmooth = 0.4f;

    [Header("Eyes")]
    public bool eyes = true;
    [Tooltip("Degrees per unit of eyeLookUp, eyeLookDown, eyeLookIn, eyeLookOut.")]
    public Vector4 degreesPerUnit = new Vector4(16f, 16f, 18f, 18f);
    [Range(0, 1)] public float maxEye = 1f;
    [Tooltip("Degrees from the face forward where the eyes start to let go (all gone 20 degrees later).")]
    [Range(5, 90)] public float eyeRelease = 35f;

    [Header("Calibration (head frame, Calibrate() in Play mode)")]
    public Vector3 headForward;
    public Vector3 headUp;
    public Vector3 leftEye;
    public Vector3 rightEye;
    public string leftIrisName = "Eye_Left_Iris", rightIrisName = "Eye_Right_Iris";
    public string leftScleraName = "Eye_Left_Sclera", rightScleraName = "Eye_Right_Sclera";

    static readonly string[] Keys = { "eyeLookUpLeft", "eyeLookDownLeft", "eyeLookInLeft", "eyeLookOutLeft", "eyeLookUpRight", "eyeLookDownRight", "eyeLookInRight", "eyeLookOutRight" };
    struct Binding { public SkinnedMeshRenderer renderer; public int shape, key, channel; }
    readonly List<Binding> bindings = new List<Binding>();
    readonly float[] gaze = new float[8];
    Animator animator;
    CharacterFacial52 facial;
    Transform chest, neck, head;
    Quaternion baseNeck, baseHead, outNeck, outHead;
    Vector3 slow;
    bool bound, written, slowSet;

    public bool Calibrated { get { return headForward.sqrMagnitude > 0.5f && headUp.sqrMagnitude > 0.5f; } }
    /// <summary>The eyeLook amounts this frame (0-1): Up, Down, In, Out of the left eye, then of the right eye.</summary>
    public float[] Gaze { get { return gaze; } }

    void Awake() { Bind(); }
    void Start() { if (!Calibrated) Calibrate(); }
    void LateUpdate() { Apply(Time.deltaTime); }

    public void Bind()
    {
        animator = GetComponent<Animator>();
        facial = GetComponent<CharacterFacial52>();
        neck = animator.GetBoneTransform(HumanBodyBones.Neck);
        head = animator.GetBoneTransform(HumanBodyBones.Head);
        chest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
        if (chest == null) chest = animator.GetBoneTransform(HumanBodyBones.Chest);
        bindings.Clear();
        foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if (r.sharedMesh != null)
                for (int k = 0; k < Keys.Length; k++)
                {
                    int s = r.sharedMesh.GetBlendShapeIndex(Keys[k]);
                    if (s >= 0) bindings.Add(new Binding { renderer = r, shape = s, key = k, channel = System.Array.IndexOf(CharacterFacial52.Names, Keys[k]) });
                }
        written = false; slowSet = false;
        bound = neck != null && head != null && chest != null;
    }

    /// <summary>Forget the filtered head direction (after jumping in time).</summary>
    public void ResetSmoothing() { slowSet = false; }

    public Vector3 Goal()
    {
        if (target != null) return target.position;
        var cam = Camera.main;
        if (cam != null) return cam.transform.position;
        return head != null ? head.position + head.rotation * headForward : transform.position;
    }

    public void Apply(float dt)
    {
        if (!bound) Bind();
        if (!bound || !Calibrated) return;
        // A paused Timeline does not pose the bones again: start from the clip pose kept last time, not from our output.
        if (written && neck.localRotation == outNeck && head.localRotation == outHead) { neck.localRotation = baseNeck; head.localRotation = baseHead; }
        baseNeck = neck.localRotation; baseHead = head.localRotation;

        // The clip's head direction in the chest frame, and its slow part.
        Vector3 local = Quaternion.Inverse(chest.rotation) * (head.rotation * headForward.normalized);
        if (!slowSet) { slow = local; slowSet = true; }
        else if (dt > 0f) slow = Vector3.Slerp(slow, local, 1f - Mathf.Exp(-dt / turnSmooth));
        Vector3 slowWorld = chest.rotation * slow;

        float w = Mathf.Clamp01(weight);
        Vector3 goal = Goal();
        if (w > 0f)
        {
            Vector3 to = goal - (head.position + head.rotation * ((leftEye + rightEye) * 0.5f));
            Vector3 axis = Vector3.Cross(slowWorld, to);
            if (axis.sqrMagnitude > 1e-12f)
            {
                float angle = Vector3.Angle(slowWorld, to);
                float turn = Mathf.Min(angle, maxTurn) * w * (1f - Mathf.Clamp01((angle - maxTurn) / releaseRange));
                axis.Normalize();
                neck.rotation = Quaternion.AngleAxis(turn * neckShare, axis) * neck.rotation;
                head.rotation = Quaternion.AngleAxis(turn * (1f - neckShare), axis) * head.rotation;
            }
        }
        outNeck = neck.localRotation; outHead = head.localRotation; written = true;
        if (eyes) ApplyEyes(goal, w);
    }

    void ApplyEyes(Vector3 goal, float w)
    {
        for (int k = 0; k < gaze.Length; k++) gaze[k] = 0f;
        if (w > 0f) { AimEye(leftEye, goal, w, 0, true); AimEye(rightEye, goal, w, 4, false); }
        float off = facial != null ? Mathf.Clamp01(facial.faceOff) : 0f;
        foreach (var b in bindings)
        {
            if (b.renderer == null) continue;
            float expression = facial != null && b.channel >= 0 ? facial.channels[b.channel].value : 0f;
            b.renderer.SetBlendShapeWeight(b.shape, Mathf.Clamp01(expression + gaze[b.key]) * (1f - off) * 100f);
        }
    }

    void AimEye(Vector3 centre, Vector3 goal, float w, int first, bool left)
    {
        Vector3 d = Quaternion.Inverse(head.rotation) * (goal - (head.position + head.rotation * centre));
        Vector3 f = headForward.normalized, r = Vector3.Cross(headUp, f).normalized, u = Vector3.Cross(f, r);
        float x = Vector3.Dot(d, r), y = Vector3.Dot(d, u), z = Vector3.Dot(d, f);
        float yaw = Mathf.Atan2(x, z) * Mathf.Rad2Deg, pitch = Mathf.Atan2(y, Mathf.Sqrt(x * x + z * z)) * Mathf.Rad2Deg;
        float let = w * (1f - Mathf.Clamp01((Vector3.Angle(f, d) - eyeRelease) / 20f));
        yaw *= let; pitch *= let;
        float toRight = Mathf.Max(0f, yaw), toLeft = Mathf.Max(0f, -yaw);
        gaze[first + 0] = Mathf.Min(maxEye, Mathf.Max(0f, pitch) / degreesPerUnit.x);
        gaze[first + 1] = Mathf.Min(maxEye, Mathf.Max(0f, -pitch) / degreesPerUnit.y);
        // To the character's right the left eye turns in and the right eye turns out.
        gaze[first + 2] = Mathf.Min(maxEye, (left ? toRight : toLeft) / degreesPerUnit.z);
        gaze[first + 3] = Mathf.Min(maxEye, (left ? toLeft : toRight) / degreesPerUnit.w);
    }

    [ContextMenu("Calibrate (Play mode)")]
    public void Calibrate()
    {
        if (!Application.isPlaying) { Debug.LogWarning("CharacterLookAt.Calibrate runs in Play mode (it poses the character)."); return; }
        Bind();
        if (!bound) return;
        var handler = new HumanPoseHandler(animator.avatar, transform);
        var pose = new HumanPose();
        handler.GetHumanPose(ref pose);
        var kept = (float[])pose.muscles.Clone();
        var zero = new HumanPose { bodyPosition = pose.bodyPosition, bodyRotation = Quaternion.identity, muscles = new float[kept.Length] };
        handler.SetHumanPose(ref zero);
        headForward = Quaternion.Inverse(head.rotation) * transform.forward;
        headUp = Quaternion.Inverse(head.rotation) * transform.up;
        pose.muscles = kept;
        handler.SetHumanPose(ref pose);
        handler.Dispose();
        var bake = new Mesh();
        Vector3 l, r;
        var dl = MeasureEye(Find(leftIrisName), Find(leftScleraName), "Left", bake, out l);
        var dr = MeasureEye(Find(rightIrisName), Find(rightScleraName), "Right", bake, out r);
        if (dl.x > 0f) leftEye = l;
        if (dr.x > 0f) rightEye = r;
        if (dl.x > 0f && dr.x > 0f) degreesPerUnit = (dl + dr) * 0.5f;
        Destroy(bake);
        written = false; slowSet = false;
        Debug.Log("CharacterLookAt.Calibrate " + name + ": headForward " + headForward.ToString("F4") + ", headUp " + headUp.ToString("F4")
                  + ", eyes " + leftEye.ToString("F4") + " " + rightEye.ToString("F4") + ", degrees per unit (up, down, in, out) " + degreesPerUnit.ToString("F1"));
    }

    SkinnedMeshRenderer Find(string part)
    {
        foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.name.Contains(part)) return r;
        return null;
    }

    Vector4 MeasureEye(SkinnedMeshRenderer iris, SkinnedMeshRenderer sclera, string side, Mesh bake, out Vector3 centre)
    {
        centre = Vector3.zero;
        if (iris == null || sclera == null) return Vector4.zero;
        // Measure on the neutral face: every key of both meshes at 0 while measuring (a smile's cheekSquint moves the
        // sclera, so the result depended on the expression at that moment), and put back afterwards.
        var keptIris = Weights(iris); var keptSclera = Weights(sclera);
        SetAll(iris, 0f); SetAll(sclera, 0f);
        Vector3 pivot = SphereCentre(sclera, bake);
        string[] names = { "eyeLookUp", "eyeLookDown", "eyeLookIn", "eyeLookOut" };
        var degrees = new float[4];
        centre = Centroid(iris, bake);
        for (int k = 0; k < 4; k++)
        {
            int index = iris.sharedMesh.GetBlendShapeIndex(names[k] + side);
            if (index < 0) continue;
            iris.SetBlendShapeWeight(index, 100f);
            degrees[k] = Vector3.Angle(centre - pivot, Centroid(iris, bake) - pivot);
            iris.SetBlendShapeWeight(index, 0f);
        }
        Restore(iris, keptIris); Restore(sclera, keptSclera);
        return new Vector4(degrees[0], degrees[1], degrees[2], degrees[3]);
    }

    static float[] Weights(SkinnedMeshRenderer r)
    {
        var w = new float[r.sharedMesh.blendShapeCount];
        for (int i = 0; i < w.Length; i++) w[i] = r.GetBlendShapeWeight(i);
        return w;
    }

    static void SetAll(SkinnedMeshRenderer r, float value)
    {
        for (int i = 0; i < r.sharedMesh.blendShapeCount; i++) r.SetBlendShapeWeight(i, value);
    }

    static void Restore(SkinnedMeshRenderer r, float[] w)
    {
        for (int i = 0; i < w.Length; i++) r.SetBlendShapeWeight(i, w[i]);
    }

    Vector3[] HeadPoints(SkinnedMeshRenderer r, Mesh bake)
    {
        r.BakeMesh(bake, true);
        var m = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one);
        var inverse = Quaternion.Inverse(head.rotation);
        var v = bake.vertices;
        var p = new Vector3[v.Length];
        for (int i = 0; i < v.Length; i++) p[i] = inverse * (m.MultiplyPoint3x4(v[i]) - head.position);
        return p;
    }

    Vector3 Centroid(SkinnedMeshRenderer r, Mesh bake)
    {
        var p = HeadPoints(r, bake);
        Vector3 c = Vector3.zero;
        foreach (var q in p) c += q;
        return p.Length > 0 ? c / p.Length : c;
    }

    // Least-squares sphere through the points: |p|^2 = 2 p.c + k, around their mean for a well-conditioned system.
    Vector3 SphereCentre(SkinnedMeshRenderer r, Mesh bake)
    {
        var p = HeadPoints(r, bake);
        Vector3 mean = Vector3.zero;
        foreach (var q in p) mean += q;
        mean /= Mathf.Max(1, p.Length);
        var a = new double[4, 5];
        foreach (var q in p)
        {
            Vector3 d = q - mean;
            double[] row = { 2 * d.x, 2 * d.y, 2 * d.z, 1 };
            double rhs = d.x * d.x + d.y * d.y + d.z * d.z;
            for (int i = 0; i < 4; i++) { for (int j = 0; j < 4; j++) a[i, j] += row[i] * row[j]; a[i, 4] += row[i] * rhs; }
        }
        for (int i = 0; i < 4; i++)
        {
            int pivot = i;
            for (int k = i + 1; k < 4; k++) if (System.Math.Abs(a[k, i]) > System.Math.Abs(a[pivot, i])) pivot = k;
            for (int j = 0; j < 5; j++) { double t = a[i, j]; a[i, j] = a[pivot, j]; a[pivot, j] = t; }
            if (System.Math.Abs(a[i, i]) < 1e-15) return mean;
            for (int k = 0; k < 4; k++)
            {
                if (k == i) continue;
                double f = a[k, i] / a[i, i];
                for (int j = i; j < 5; j++) a[k, j] -= f * a[i, j];
            }
        }
        return mean + new Vector3((float)(a[0, 4] / a[0, 0]), (float)(a[1, 4] / a[1, 1]), (float)(a[2, 4] / a[2, 2]));
    }
}
