// V02 in the real room: lifts Emilia (and the letter in her hand) onto the real floor. The bake comes from CharacterTest,
// whose floor is y 0; the post office's tile floor is 7.5 mm higher and the big red rug in front of Bodhi's desk 18 mm
// (11-14 04:10 check: standing at the desk her soles were 19 mm into the rug). V02GameBuild reads the floor under her
// root path from the clip and keeps it here as a curve (0.3 s smoothed where she steps onto the rug and off it). In the
// desk inserts 03 and 09 the lift is 0: she is cheated up there anyway, out of view below the desk, and her hand must
// meet the desk letter exactly as baked. Those changes fall on the cuts. Runs after the Animator; never stacks a lift
// on a lift when nothing rewrote the transforms in between (an Edit-mode repaint).
using UnityEngine;
using UnityEngine.Playables;

[ExecuteAlways, DefaultExecutionOrder(105)]
public sealed class V02Ground : MonoBehaviour
{
    public PlayableDirector director;      // Timeline_V02
    public Transform[] lifted;             // Emilia, Props/PR_Letter_Hand
    public AnimationCurve lift = new AnimationCurve();
    public double[] zeroFrom, zeroTo;      // the insert shots, snapped like the Timeline's shot clips
    public float now;                      // the lift last applied (m)
    Vector3[] lastSet; float[] lastLift; bool[] has;

    public float LiftAt(double t)
    {
        if (zeroFrom != null && zeroTo != null)
            for (int i = 0; i < zeroFrom.Length && i < zeroTo.Length; i++) if (t >= zeroFrom[i] && t < zeroTo[i]) return 0f;
        return lift != null && lift.length > 0 ? lift.Evaluate((float)t) : 0f;
    }

    public void Apply()
    {
        if (director == null || lifted == null) return;
        if (lastSet == null || lastSet.Length != lifted.Length) { lastSet = new Vector3[lifted.Length]; lastLift = new float[lifted.Length]; has = new bool[lifted.Length]; }
        float l = LiftAt(director.time); now = l;
        for (int i = 0; i < lifted.Length; i++)
        {
            var t = lifted[i]; if (t == null) continue;
            var p = t.position;
            if (has[i] && (p - lastSet[i]).sqrMagnitude < 1e-12f) p.y -= lastLift[i];   // nothing rewrote it since our lift
            p.y += l; t.position = p; lastSet[i] = p; lastLift[i] = l; has[i] = true;
        }
    }

    void LateUpdate() { Apply(); }
    void OnDisable() { if (has != null) for (int i = 0; i < has.Length; i++) has[i] = false; }
}
