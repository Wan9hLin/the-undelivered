// A 3D "?" floating over a Chapter 2 NPC the player should talk to (user 2026-11-19 late: over NPC_LaudryBoss, the first
// one to talk to, and NPC_RossHotelBoss; about half the head's size, bobbing and slowly turning 360 degrees; gone once
// the player has talked to them).
// - Follows the NPC's head (Animator head bone, or a child named like "Head") from outside the NPC, so the NPC's own
//   animation does not tilt it; stays upright and turns about the world up axis.
// - Hidden while that NPC's conversation or any story moment of the team's controller runs, and for good once the
//   team's own flag says the talk is done (Laundry: GameSessionState.Q1TalkedLaundry; Hotel: RoseBadgeComplete).
// - Mailbox (user 2026-11-19 late: over TargetBuildings > Apart > MailBox once NPC_ConvStoreBoss has given directions, gone
//   once the mailbox is checked): shown when the team's Q1TalkedLaundry and Q1TalkedConvenience flags are on and
//   Q1SawMailbox is off (the same moment the team lets the mailbox be inspected). A target with no head bone uses the
//   top centre of its renderers.
// Play only (no ExecuteAlways, so nothing is moved or saved in the scene while editing).
// Only public members of the team's controllers are read. No team file is changed.
using ImPossible.CompactDistrict;
using ImPossible.CompactDistrict.Q1;
using ImPossible.Shared.Session;
using UnityEngine;

[DisallowMultipleComponent, DefaultExecutionOrder(3000)]
public sealed class QuestMarkFloat : MonoBehaviour
{
    public enum Talk { Laundry, Hotel, Mailbox }

    public Talk talk;
    [Tooltip("The NPC (head bone) or any object (top of its renderers)")]
    public Transform npc;
    public Q1DeliveryController laundry;
    public Q2DeliveryController hotel;
    [Tooltip("The mark itself (child with the mesh); shown and hidden, moved and turned")]
    public Transform mark;
    [Tooltip("Metres from the head bone (or the object's top) up to the mark's centre")]
    public float above = 0.42f;
    [Tooltip("Metres the mark bobs up and down")]
    public float bob = 0.035f;
    public float bobSeconds = 2.2f;
    [Tooltip("Seconds for one full turn")]
    public float turnSeconds = 6f;

    Transform head;
    Animator anim;
    bool topResolved;
    Vector3 top;      // the object's top centre, relative to npc (no head bone)
    float phase;

    void OnEnable() { phase = Random.value * 10f; Resolve(); }

    void Resolve()
    {
        if (npc == null) return;
        if (anim == null) anim = npc.GetComponentInChildren<Animator>();
        if (head == null && anim != null && anim.isHuman) head = anim.GetBoneTransform(HumanBodyBones.Head);
        if (head == null)
            foreach (var t in npc.GetComponentsInChildren<Transform>(true))
                if (t.name.EndsWith("Head") || t.name.Contains("Head_")) { head = t; break; }
        if (head == null && !topResolved)
        {
            topResolved = true;
            bool any = false; Bounds b = default(Bounds);
            foreach (var r in npc.GetComponentsInChildren<Renderer>())
            {
                if (r.transform.IsChildOf(transform)) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (any) top = new Vector3(b.center.x, b.max.y, b.center.z) - npc.position;
        }
    }

    public bool Done
    {
        get
        {
            if (talk == Talk.Laundry) return GameSessionState.GetFlag(GameSessionState.Q1TalkedLaundry);
            if (talk == Talk.Mailbox)
                return !GameSessionState.GetFlag(GameSessionState.Q1TalkedLaundry) ||
                       !GameSessionState.GetFlag(GameSessionState.Q1TalkedConvenience) ||
                       GameSessionState.GetFlag(GameSessionState.Q1SawMailbox);
            return DistrictDeliverySession.Get(DistrictDeliverySession.RoseBadgeComplete);
        }
    }

    bool Busy
    {
        get
        {
            if (laundry != null && laundry.isActiveAndEnabled && laundry.BlocksExplorationFeedback) return true;
            if (hotel != null && hotel.isActiveAndEnabled && hotel.IsStoryBusy) return true;
            return false;
        }
    }

    void LateUpdate()
    {
        if (mark == null) return;
        bool show = npc != null && npc.gameObject.activeInHierarchy && !Done && !Busy;
        if (show) Resolve();
        if (show && head == null && !topResolved) show = false;
        if (mark.gameObject.activeSelf != show) mark.gameObject.SetActive(show);
        if (!show) return;
        float t = Time.time + phase;
        float y = bobSeconds > 0f ? Mathf.Sin(t * 2f * Mathf.PI / bobSeconds) * bob : 0f;
        Vector3 at = head != null ? head.position : npc.position + top;
        mark.position = at + Vector3.up * (above + y);
        mark.rotation = Quaternion.Euler(0f, turnSeconds > 0f ? t * 360f / turnSeconds : 0f, 0f);
    }
}
