// The opening sorting tutorial's stamp, moved the way the Review Week stamp moves (StampHandMotion), without changing
// the team's code (user 2026-11-17: "1번 방법으로 가자").
//
// How: the team's S1OpeningController.AnimateStamp still runs as it is (it prints the mark and plays the sound at the
// moment its stamp reaches the paper, 0.44 s in). Every frame this component
//   - early (before every other Update) puts the stamp back where the team's code last left it, so the team's input and
//     maths never see our pose,
//   - late (after the team's coroutine) remembers the team's pose and shows our hand-like pose instead.
// Our approach is timed to end when the team's stamp reaches the paper; then the press (0.16 s) and the way back
// (0.5 s) run on their own, a little past the team's own return (about 0.2 s).
// Only player stamping (team mode "Stamping" with the stamp tilting at once) is taken over. The wrong-stamp bounce
// (no tilt) and the automatic stamping (mode AutoSort, Bodhi's arms) are left alone.
//
// It is added at Play only in the scenes named in Scenes, so no scene file changes and PostOffice_FULL can be rebuilt
// by InGameFlowSetup.Full() without losing it. Team fields are only read (reflection), never written.
// 2026-11-18: also PostOffice_animate+game_v2, the team project's scene this was migrated into. If that scene
// replaces PostOffice.unity, add "PostOffice" here (left out for now so the team's own PostOffice scene is unchanged).
using System.Reflection;
using ImPossible.PostOffice.S1;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-30000)]
public sealed class TutorialStampHand : MonoBehaviour
{
    public static readonly string[] Scenes = { "PostOffice_FULL", "PostOffice_animate+game_v2" };
    const float TeamToPaper = 0.13f + 0.22f + 0.09f; // AnimateStamp: lift, across, down

    public S1OpeningController opening;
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
        foreach (var o in Object.FindObjectsByType<S1OpeningController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (o.gameObject.scene != scene || o.GetComponent<TutorialStampHand>() != null) continue;
            o.gameObject.AddComponent<TutorialStampHand>().opening = o;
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
            Debug.LogWarning("[TutorialStampHand] the team's stamp fields were not found; the team's own stamp motion stays.");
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
        bool stamping = fMode.GetValue(opening).ToString() == "Stamping";

        if (phase == Phase.Idle)
        {
            if (!stamping || teamStamp == null) return;
            var hr = (Quaternion)fHomeRot.GetValue(opening);
            // AnimateStamp tilts on its first frame; the wrong-stamp bounce never turns.
            if (Quaternion.Angle(teamStamp.rotation, hr) < 0.05f) return;
            if (!Begin(teamStamp, (Vector3)fHome.GetValue(opening), hr)) return;
        }
        if (stamp == null) { phase = Phase.Idle; return; }

        teamPos = stamp.position;
        teamRot = stamp.rotation;
        haveTeamPose = true;

        // The team stopped this stamp before it reached the paper (letter put down, another stamp): let it be.
        if (phase == Phase.Approach && (teamStamp != stamp || !stamping)) { End(); return; }
        // The team started another stamp motion (a new stamp, or the wrong-stamp bounce) during our way back.
        var nowRoutine = fRoutine.GetValue(opening);
        if (phase != Phase.Approach && nowRoutine != null && !ReferenceEquals(nowRoutine, routine)) { End(); return; }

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
        if (log) Debug.Log("[TutorialStampHand] stamp " + s.name + " taken over (" + Taken + ")");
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
