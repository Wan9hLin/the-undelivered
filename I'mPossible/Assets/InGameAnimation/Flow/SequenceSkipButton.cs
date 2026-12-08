// A small "skip" in the bottom-right corner of the screen while a cutscene or a video plays (user 2026-11-19 late:
// the "Skip video (DEV)" box at the top right goes; a small grey "skip" at the bottom right, white under the mouse,
// for our in-game animations V01, Anim01, V02 and for the team's videos too).
// - Ours (InGameFlowBridge playing V01, Anim01 or V02): InGameFlowBridge.Skip(), the same as F9.
// - The team's videos: the same public calls the team's PostOfficeDevelopmentVideoSkip makes (that component is switched
//   off in the scene with its own enableDevelopmentSkip, so only one button shows). The team's skip calls work only in
//   the Editor and Development Builds (#if in their scripts), so outside those the button shows only for ours.
// - While it shows, the cursor is free (the team's PlayerControlGate lease, as the team's button does).
// - V08 (user 2026-11-19 late: the video into Chapter 3 had no skip): it plays in the Chapter 2 street scene, made at
//   run time by the team's StreetChapterThreeHandoffController on the Q1DeliveryController, where no object of ours is.
//   So a button is added at run time to any loaded scene with a Q1DeliveryController (no scene file changes). Its click
//   moves the team's own V08 VideoPlayer to the last tenth of a second, so the team's normal "video ended" path loads
//   Chapter 3 (works in release builds too; the team's Enter skip stays off). Its canvas is above V08's (30000).
// - Island ending (user 2026-11-26: the video after choosing the ferry to the island had no skip): the team's
//   Chapter3PostOfficeTransfer plays it through its own S1VideoPlayback under a DontDestroyOnLoad cover (canvas 7000)
//   before loading PostOffice at S10. A button is added at run time to any loaded scene with a Chapter3Foundation; its
//   click moves that VideoPlayer to the last tenth of a second, so the team's normal "video ended" path goes on to the
//   PostOffice ending (release builds too). Hidden while the chapter's pause menu is open. If the run did not come
//   through PostOffice (an Editor start in Chapter 3), the label finds the same font asset by name.
// No team file is changed.
using System;
using ImPossible.Chapter3;
using ImPossible.CompactDistrict;
using ImPossible.CompactDistrict.Q1;
using ImPossible.PostOffice.H3;
using ImPossible.PostOffice.H4;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

[DisallowMultipleComponent]
public sealed class SequenceSkipButton : MonoBehaviour
{
    [Header("Ours")]
    public InGameFlowBridge bridge;
    [Header("The team's videos (scene objects; only public members are used)")]
    public S1OpeningController opening;
    public PostOfficeChapterOneController chapter;
    public PostOfficeS05V06Bridge chapterTwo;
    public PlayerControlGate controlGate;
    [Tooltip("Chapter 2 street (V08). Filled by the run-time setup; the handoff is found on it")]
    public Q1DeliveryController street;
    public StreetChapterThreeHandoffController chapterThree;
    [Tooltip("Chapter 3 (island ending video). Filled by the run-time setup")]
    public Chapter3Foundation chapterThreeScene;
    [Header("Look")]
    public string label = "skip";
    [Tooltip("Font of the label; empty = the opening's chapter font, else the one the PostOffice button used this run")]
    public TMP_FontAsset font;
    public Color normalColor = new Color(0.62f, 0.62f, 0.62f, 0.9f);
    public Color hoverColor = Color.white;
    public float fontSize = 20f;
    [Tooltip("From the bottom-right corner, in 1280 x 720 reference pixels")]
    public Vector2 margin = new Vector2(28f, 20f);
    [Tooltip("Canvas order; the street's V08 canvas is 30000, so the run-time street button uses 30010")]
    public int sortingOrder = 6000;

    static TMP_FontAsset carriedFont;   // the PostOffice button's font, kept for the street scene of the same run
    const string ChapterFontName = "AlegreyaSans-BoldItalic SDF";   // the opening's chapterTextFont (Ch3 scenes use it too)

    GameObject overlay;
    Button button;
    TextMeshProUGUI text;
    PlayerControlGate.Lease cursorLease;
    string shownFor;          // what the button skips now ("ours:V01", "team:V03", ...)
    string skipped;           // pressed for this one already: hidden until something else plays
    bool armed;               // the left button went down on it while this one was shown
    PostOfficeChapterOneController.PhaseTicket ticket;

    static bool TeamSkipWorks
    {
        get
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return true;
#else
            return false;
#endif
        }
    }

    void OnDisable() { Hide(); }
    void OnDestroy() { if (overlay != null) Destroy(overlay); }

    void LateUpdate()
    {
        string id = Time.timeScale > 0f ? Current() : null;
        if (id != skipped) skipped = null;
        if (id == null || id == skipped) { Hide(); return; }
        if (id != shownFor)
        {
            shownFor = id; armed = false;
            if (id.StartsWith("team:") && chapter != null) ticket = chapter.CurrentTicket;
        }
        Ensure();
        if (!overlay.activeSelf) { overlay.SetActive(true); text.color = normalColor; }
        if (controlGate == null && street != null) controlGate = street.ControlGate;
        if (controlGate == null && chapterThreeScene != null) controlGate = chapterThreeScene.controlGate;
        if (cursorLease == null && controlGate != null) cursorLease = controlGate.Acquire(ControlChannels.None, SharedCursorPolicy.Free);
    }

    string Current()
    {
        if (bridge != null && bridge.isActiveAndEnabled && !string.IsNullOrEmpty(bridge.Playing)) return "ours:" + bridge.Playing;
        if (StreetV08Playing()) return "team:street:V08";
        if (IslandPlayer() != null) return "team:island:V10";
        if (!TeamSkipWorks) return null;
        if (chapter != null && chapter.Phase == PostOfficeChapterPhase.Cancelled) return null;
        string v = opening != null ? opening.DevelopmentVideoId : null;
        if (!string.IsNullOrEmpty(v)) return "team:opening:" + v;
        v = chapterTwo != null ? chapterTwo.DevelopmentVideoId : null;
        if (!string.IsNullOrEmpty(v)) return "team:two:" + v;
        if (chapter != null && chapter.IsActive && chapter.sequencePresenter != null && chapter.sequencePresenter.IsPlaying)
        {
            v = ChapterVideo(chapter.Phase);
            if (v != null) return "team:chapter:" + v;
        }
        return null;
    }

    bool StreetV08Playing()
    {
        if (chapterThree == null && street != null) chapterThree = street.GetComponent<StreetChapterThreeHandoffController>();
        return chapterThree != null && chapterThree.isActiveAndEnabled && chapterThree.IsBlocking &&
            chapterThree.State == StreetChapterThreeHandoffController.PlaybackState.Playing;
    }

    void SkipV08()
    {
        var player = chapterThree.GetComponentInChildren<VideoPlayer>();
        if (player == null || player.clip == null) return;
        player.time = Math.Max(0d, player.clip.length - 0.1d);
    }

    // The island ending's VideoPlayer while it plays (only from the Chapter 3 button, not paused).
    VideoPlayer IslandPlayer()
    {
        if (chapterThreeScene == null || chapterThreeScene.IsPaused) return null;
        var transfer = Chapter3PostOfficeTransfer.Active;
        if (transfer == null) return null;
        var playback = transfer.GetComponentInChildren<S1VideoPlayback>();
        var run = playback != null ? playback.Current : null;
        if (run == null || run.IsDone || run.Player == null || run.Player.clip == null || !run.Player.isPlaying) return null;
        return run.Player;
    }

    void SkipIsland()
    {
        var player = IslandPlayer();
        if (player == null) return;
        player.time = Math.Max(0d, player.clip.length - 0.1d);
    }

    static string ChapterVideo(PostOfficeChapterPhase phase)
    {
        switch (phase)
        {
            case PostOfficeChapterPhase.V02: return "V02";
            case PostOfficeChapterPhase.V03Follow: return "V03";
            case PostOfficeChapterPhase.V04Dinner: return "V04";
            case PostOfficeChapterPhase.V05: return "V05";
            default: return null;
        }
    }

    void Click()
    {
        if (!armed || shownFor == null || Time.timeScale <= 0f) return;
        string id = shownFor;
        if (Current() != id) return;
        skipped = id;
        Hide();
        if (controlGate != null) controlGate.ConsumeInput();
        if (id.StartsWith("ours:")) { bridge.Skip(); return; }
        if (id == "team:street:V08") { SkipV08(); return; }
        if (id == "team:island:V10") { SkipIsland(); return; }
        if (id.StartsWith("team:opening:")) { opening.TrySkipDevelopmentVideo(); return; }
        if (id.StartsWith("team:two:")) { chapterTwo.TrySkipDevelopmentVideo(); return; }
        if (chapter == null || !chapter.IsCurrent(ticket)) return;
        // the same order as the team's PostOfficeDevelopmentVideoSkip
        var finale = chapter.GetComponent<PostOfficeFinaleController>();
        var videos = chapter.GetComponent<PostOfficeChapterVideoController>();
        bool handled = ticket.Phase == PostOfficeChapterPhase.V05 && finale != null && finale.TrySkipDevelopmentVideo();
        if (!handled && (ticket.Phase == PostOfficeChapterPhase.V03Follow || ticket.Phase == PostOfficeChapterPhase.V04Dinner))
            handled = videos != null && videos.TrySkipDevelopmentVideo();
        if (!handled) chapter.sequencePresenter.AdvanceClock(3600f);
    }

    void Hide()
    {
        shownFor = null; armed = false;
        if (overlay != null) overlay.SetActive(false);
        if (cursorLease != null) { cursorLease.Dispose(); cursorLease = null; }
    }

    void Ensure()
    {
        if (overlay != null) return;
        // A child of this object: InGameFlowBridge counts canvases under its own object as ours and keeps them drawn.
        overlay = new GameObject("Sequence Skip", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        overlay.transform.SetParent(transform, false);
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = sortingOrder;
        var scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f); scaler.matchWidthOrHeight = 0.5f;

        var go = new GameObject("Skip", typeof(RectTransform), typeof(Image), typeof(Button), typeof(EventTrigger));
        go.transform.SetParent(overlay.transform, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-margin.x, margin.y);
        rect.sizeDelta = new Vector2(fontSize * 3.6f, fontSize * 1.7f);
        var hit = go.GetComponent<Image>(); hit.color = new Color(0f, 0f, 0f, 0f);   // only for the mouse
        button = go.GetComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.targetGraphic = hit;
        button.onClick.AddListener(Click);

        var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(go.transform, false);
        var lr = (RectTransform)label.transform;
        lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one; lr.offsetMin = lr.offsetMax = Vector2.zero;
        text = label.GetComponent<TextMeshProUGUI>();
        text.font = font != null ? font
            : opening != null && opening.chapterTextFont != null ? opening.chapterTextFont
            : opening != null && opening.videoFont != null ? opening.videoFont
            : carriedFont != null ? carriedFont : FontByName(ChapterFontName) ?? TMP_Settings.defaultFontAsset;
        if (opening != null || font != null) carriedFont = text.font;
        text.fontSize = fontSize; text.color = normalColor;
        text.alignment = TextAlignmentOptions.BottomRight; text.textWrappingMode = TextWrappingModes.NoWrap;
        text.text = string.IsNullOrEmpty(this.label) ? "skip" : this.label; text.raycastTarget = false;

        var trigger = go.GetComponent<EventTrigger>();
        Add(trigger, EventTriggerType.PointerEnter, d => text.color = hoverColor);
        Add(trigger, EventTriggerType.PointerExit, d => text.color = normalColor);
        Add(trigger, EventTriggerType.PointerDown, d =>
        {
            var p = d as PointerEventData;
            if (p != null && p.button == PointerEventData.InputButton.Left) armed = true;
        });
    }

    // The Chapter 2 street scene has no object of ours: add a button to any loaded scene with the team's Q1 owner.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= Loaded;
        SceneManager.sceneLoaded += Loaded;
        AddToStreet(SceneManager.GetActiveScene());
    }

    static void Loaded(Scene scene, LoadSceneMode mode) { AddToStreet(scene); }

    static void AddToStreet(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded) return;
        Q1DeliveryController owner = null;
        Chapter3Foundation chapter3 = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.GetComponentInChildren<SequenceSkipButton>(true) != null) return;
            if (owner == null) owner = root.GetComponentInChildren<Q1DeliveryController>(true);
            if (chapter3 == null) chapter3 = root.GetComponentInChildren<Chapter3Foundation>(true);
        }
        if (owner == null && chapter3 == null) return;
        var go = new GameObject("Sequence Skip (Runtime)");
        SceneManager.MoveGameObjectToScene(go, scene);
        var button = go.AddComponent<SequenceSkipButton>();
        button.street = owner;
        button.chapterThreeScene = chapter3;
        button.sortingOrder = 30010;
    }

    static TMP_FontAsset FontByName(string name)
    {
        foreach (var f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            if (f != null && f.name == name) return f;
        return null;
    }

    static void Add(EventTrigger trigger, EventTriggerType type, UnityEngine.Events.UnityAction<BaseEventData> call)
    {
        var e = new EventTrigger.Entry { eventID = type };
        e.callback.AddListener(call);
        trigger.triggers.Add(e);
    }
}
