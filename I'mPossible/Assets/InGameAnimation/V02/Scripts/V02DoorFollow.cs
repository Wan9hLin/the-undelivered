// V02 in the real room: Emilia pushes the staff door open with her left hand (user 11-14 02:10). The push was planned in
// CharacterTest on a stand-in leaf; the baked clip (A_V02_Bake) keys only the stand-in hinge's turn ("Door/PR_DoorHinge",
// a turn about its local y). This turns the team's own door leaf (Wooden_Door, its knob is a child) by the same angle,
// the way the team's PostOfficeDoorPresentation.Open() does it: about a world-up axis through the team's "Door Hinge"
// anchor. So at 90 deg the leaf is exactly where the game's own Open() puts it (after V02 the game flow opens the door
// and sits at DoorView). Nothing is changed on disk: the leaf's pose is remembered by the build (Capture) and put back
// on disable and by the editor tools (Restore).
using UnityEngine;

[ExecuteAlways, DefaultExecutionOrder(100)]
public sealed class V02DoorFollow : MonoBehaviour
{
    public Transform bakedHinge;   // V02/Door/PR_DoorHinge (the clip turns it)
    public Transform leaf;         // the team's Wooden_Door
    public Transform hinge;        // the team's Door Hinge anchor
    [SerializeField] Vector3 leafPos0;
    [SerializeField] Quaternion leafRot0 = Quaternion.identity;
    [SerializeField] bool captured;
    public float angle;            // the last turn applied (degrees, read only)
    bool applied;

    public void Capture()
    {
        if (leaf == null) return;
        leafPos0 = leaf.localPosition; leafRot0 = leaf.localRotation; captured = true;
    }

    public void Apply()
    {
        if (!captured || leaf == null || hinge == null || bakedHinge == null) return;
        float a = bakedHinge.localEulerAngles.y; if (a > 180f) a -= 360f; angle = a;
        leaf.localPosition = leafPos0; leaf.localRotation = leafRot0;
        if (Mathf.Abs(a) > 1e-4f)
        {
            var turn = Quaternion.AngleAxis(a, Vector3.up);
            leaf.SetPositionAndRotation(hinge.position + turn * (leaf.position - hinge.position), turn * leaf.rotation);
        }
        applied = true;
    }

    public void Restore()
    {
        if (!captured || leaf == null) return;
        leaf.localPosition = leafPos0; leaf.localRotation = leafRot0; applied = false; angle = 0f;
    }

    void LateUpdate() { Apply(); }
    void OnDisable() { if (applied) Restore(); }
}
