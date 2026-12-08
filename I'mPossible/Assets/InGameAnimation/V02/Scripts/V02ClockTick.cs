// V02 in the real room: the desk clock's second hand ticks while V02 runs. Shot 06 is a close-up of Bodhi's desk clock
// (user 11-14 02:10); Anim01Look sets its hour and minute hands to 5:48. Left at 12, the red second hand made one line
// through 12 and 6 with the hour hand (11-14 03:40 picture), so this steps it once a second from the Timeline's time: it
// stands off that line and moves once in the 1.2 s shot (22 s, then 23 s at 29.0). Same turn as the team's
// S1TimePassage hands: about local X, negative is clockwise, 12:00 is no turn. Put back on disable and by the tools.
using UnityEngine;
using UnityEngine.Playables;

[ExecuteAlways, DefaultExecutionOrder(110)]
public sealed class V02ClockTick : MonoBehaviour
{
    public Transform hand;                 // the team's SeecondArm
    public PlayableDirector director;      // Timeline_V02
    public int secondsAtZero = 54;         // the second hand at the Timeline's 0 s
    [SerializeField] Quaternion rest = Quaternion.identity;
    [SerializeField] bool captured;
    bool applied;

    public void Capture() { if (hand != null) { rest = hand.localRotation; captured = true; } }

    public void Apply()
    {
        if (!captured || hand == null || director == null) return;
        int s = ((secondsAtZero + Mathf.FloorToInt((float)director.time)) % 60 + 60) % 60;
        hand.localRotation = Quaternion.AngleAxis(-s * 6f, Vector3.right);
        applied = true;
    }

    public void Restore() { if (captured && hand != null) hand.localRotation = rest; applied = false; }

    void LateUpdate() { Apply(); }
    void OnDisable() { if (applied) Restore(); }
}
