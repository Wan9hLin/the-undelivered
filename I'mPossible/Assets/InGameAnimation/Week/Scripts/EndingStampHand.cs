// The S10 ending's automatic stamps, moved the way the tutorial and Review Week stamps move (StampHandMotion), without
// changing the team's code (user 2026-11-19: the ending still had the old stamp motion; use the newest one).
//
// Same method as TutorialStampHand: the team's S1OpeningController.AnimateStamp still runs as it is (it prints the mark
// and plays the sound when its stamp reaches the paper, 0.44 s in). Every frame this component
//   - early (before every other Update) puts the stamp back where the team's code last left it,
//   - late (after the team's coroutine) remembers the team's pose and shows our hand-like pose instead.
// Only the team's mode "AutoSort" while PostOfficeS10Controller is active is taken over (the tutorial is
// TutorialStampHand's, the stamping after V01 is Bodhi's arms, BodhiAutoStamp, which does not run AnimateStamp).
// Added at Play in the scenes named in Scenes, so no scene file changes. Team fields are only read (reflection).
using System.Reflection;
using ImPossible.PostOffice.H5;
using ImPossible.PostOffice.S1;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-30000)]
public sealed class EndingStampHand : MonoBehaviour
{
    public static readonly string[] Scenes = { "PostOffice", "PostOffice_FULL", "PostOffice_animate+game_v2" };
    const float TeamToPaper = 0.13f + 0.22f + 0.09f; // AnimateStamp: lift, across, down

    public S1OpeningController opening;
    public PostOfficeS10Controller ending;
    public bool log = true;

    static readonly BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static FieldInfo fStamp, fHome, fHomeRot, fMode, fRoutine;
    static PropertyInfo pLetter;

    enum Phase { Idle, Approach, Press, Leave }
    Phase phase;
    Transform stamp;
    Vector3 home, contact, towardHand, grip;
    Quaternion homeRot;
    float t;
    object routine;
    bool haveTeamPose;
    Vector3 teamPos;
    Quaternion teamRot;
    public int Taken { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnLoaded(Scene scene, LoadSceneMode loadMode)
    {
        if (System.Array.IndexOf(Scenes, scene.name) < 0) return;
        PostOfficeS10Controller s10 = null;
        foreach (var c in Object.FindObjectsByType<PostOfficeS10Controller>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.gameObject.scene == scene) { s10 = c; break; }
        if (s10 == null) return;
        foreach (var o in Object.FindObjectsByType<S1OpeningController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (o.gameObject.scene != scene || o.GetComponent<EndingStampHand>() != null) continue;
            var hand = o.gameObject.AddComponent<EndingStampHand>();
            hand.opening = o;
            hand.ending = s10;
        }
    }

    void Awake()
    {
        if (opening == null) opening = GetComponent<S1OpeningController>();
        var type = typeof(S1OpeningController);
        fStamp = type.GetField("activeStamp", Any);
        fHome = type.GetField("stampHomePosition", Any);
        fHomeRot = type.GetField("stampHomeRotation", Any);
        fMode = type.GetField("mode", Any);
        fRoutine = type.GetField("stampRoutine", Any);
        pLetter = type.GetProperty("CurrentDeskVisual", Any);
        if (fStamp == null || fHome == null || fHomeRot == null || fMode == null || fRoutine == null || pLetter == null)
        {
            Debug.LogWarning("[EndingStampHand] the team's stamp fields were not found; the team's own stamp motion stays.");
            enabled = false;
        }
    }

    // Before every other Update: the team's code sees its own pose.
    void Update()
    {
        if (phase != Phase.Idle && haveTeamPose && stamp != null) stamp.SetPositionAndRotation(teamPos, teamRot);
    }

    void LateUpdate()
    {
        if (opening == null) return;
        var teamStamp = fStamp.GetValue(opening) as Transform;
        bool stamping = ending != null && ending.IsActive && fMode.GetValue(opening).ToString() == "AutoSort";

        if (phase == Phase.Idle)
        {
            if (!stamping || teamStamp == null) return;
            var hr = (Quaternion)fHomeRot.GetValue(opening);
            // AnimateStamp tilts from its first frame; a stamp standing at home has not started.
            if (Quaternion.Angle(teamStamp.rotation, hr) < 0.05f) return;
            if (!Begin(teamStamp, (Vector3)fHome.GetValue(opening), hr)) return;
        }
        if (stamp == null) { phase = Phase.Idle; return; }

        teamPos = stamp.position;
        teamRot = stamp.rotation;
        haveTeamPose = true;

        // The team stopped this stamp before it reached the paper (the ending was cancelled): let it be.
        if (phase == Phase.Approach && (teamStamp != stamp || !stamping)) { End(); return; }

        float dt = Time.timeScale <= 0f ? 0f : Time.deltaTime;
        Vector3 p;
        Quaternion r;
        switch (phase)
        {
            case Phase.Approach:
                t += dt;
                bool teamOnPaper = (teamPos - contact).sqrMagnitude < 0.000004f && Quaternion.Angle(teamRot, homeRot) < 0.05f;
                if (teamOnPaper) { phase = Phase.Press; t = 0f; goto case Phase.Press; }
                StampHandMotion.Approach(Mathf.Min(t / TeamToPaper, 0.995f), home, homeRot, contact, towardHand, out p, out r);
                Show(p, r);
                break;
            case Phase.Press:
                StampHandMotion.Press(t / StampHandMotion.PressSeconds, home, homeRot, contact, out p, out r);
                Show(p, r);
                t += dt;
                if (t >= StampHandMotion.PressSeconds) { phase = Phase.Leave; t = 0f; }
                break;
            case Phase.Leave:
                // The next automatic letter's stamp starts: hand it back to the team (Begin takes it again).
                if (teamStamp != stamp && teamStamp != null && Quaternion.Angle(teamStamp.rotation, (Quaternion)fHomeRot.GetValue(opening)) >= 0.05f)
                { End(); return; }
                t += dt;
                if (t >= StampHandMotion.LeaveSeconds) { End(); return; }
                StampHandMotion.Leave(t / StampHandMotion.LeaveSeconds, home, homeRot, contact, towardHand, out p, out r);
                Show(p, r);
                break;
        }
    }

    bool Begin(Transform s, Vector3 h, Quaternion hr)
    {
        var letter = pLetter.GetValue(opening, null) as Transform;
        if (letter == null) return false;
        stamp = s;
        home = h;
        homeRot = hr;
        // The team's own contact point (AnimateStamp), worked out with the stamp standing at home.
        var nowPos = s.position;
        var nowRot = s.rotation;
        s.SetPositionAndRotation(h, hr);
        var letterRenderer = letter.GetComponentInChildren<Renderer>();
        var stampRenderer = s.GetComponentInChildren<Renderer>();
        var paperCenter = letterRenderer == null ? letter.position : letterRenderer.bounds.center;
        float paperTop = letterRenderer == null ? letter.position.y : letterRenderer.bounds.max.y;
        var centre = stampRenderer == null ? h : stampRenderer.bounds.center;
        float bottom = stampRenderer == null ? h.y - 0.075f : stampRenderer.bounds.min.y;
        float height = stampRenderer == null ? 0.1f : stampRenderer.bounds.size.y;
        s.SetPositionAndRotation(nowPos, nowRot);
        contact = h + new Vector3(paperCenter.x - centre.x, paperTop - bottom + 0.003f, paperCenter.z - centre.z);
        // The hand that is not drawn comes from the camera (the seat) and holds the handle.
        var cam = Camera.main;
        towardHand = (cam != null ? cam.transform.position : h + Vector3.back) - h;
        towardHand.y = 0f;
        grip = Quaternion.Inverse(hr) * (new Vector3(centre.x, bottom + height * 0.62f, centre.z) - h);
        phase = Phase.Approach;
        t = 0f;
        haveTeamPose = false;
        routine = fRoutine.GetValue(opening);
        Taken++;
        if (log) Debug.Log("[EndingStampHand] stamp " + s.name + " taken over (" + Taken + ")");
        return true;
    }

    void Show(Vector3 p, Quaternion r)
    {
        stamp.SetPositionAndRotation(StampHandMotion.AboutGrip(p, r, home, homeRot, grip), r);
    }

    void End()
    {
        if (stamp != null && haveTeamPose) stamp.SetPositionAndRotation(teamPos, teamRot);
        phase = Phase.Idle;
        stamp = null;
        haveTeamPose = false;
        routine = null;
        t = 0f;
    }

    void OnDisable() { End(); }
}
