// Hides the team's one-stamp desk moment between V05 and V06 (user 2026-11-19 late: before Chapter 2 there are two
// videos, and between them the office shows for a moment with one stamp, still the old stamp motion; it should not show).
// The team's flow is kept as it is (PostOfficeFinaleController: V05 -> FinalStamp -> Blackout -> Completed -> V06);
// while the chapter is in FinalStamp a black screen of ours covers it and the sound is off, so V05 cuts to black and
// the team's own Blackout follows. The team's config.finalStampSeconds (a scene value) is set short in the scene so the
// black lasts only the stamp's own motion plus the team's blackout second. No team file is changed.
using ImPossible.PostOffice.H3;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent, DefaultExecutionOrder(2000)]
public sealed class ChapterOneFinalStampCover : MonoBehaviour
{
    public PostOfficeChapterOneController chapter;
    [Tooltip("Silence everything while the cover is on (the stamp's thud would still be heard)")]
    public bool muteSound = true;

    GameObject overlay;
    bool covering;
    float volumeBefore = 1f;

    // The chapter's own event turns the cover on in the very call that enters FinalStamp, before anything renders.
    void OnEnable() { if (chapter != null) chapter.PhaseEntered += Entered; }
    void OnDisable() { if (chapter != null) chapter.PhaseEntered -= Entered; Set(false); }
    void Entered(PostOfficeChapterOneController.PhaseTicket ticket) { if (ticket.Phase == PostOfficeChapterPhase.FinalStamp) Set(true); }
    void OnDestroy() { if (overlay != null) Destroy(overlay); }

    void LateUpdate()
    {
        bool want = chapter != null && chapter.IsActive && chapter.Phase == PostOfficeChapterPhase.FinalStamp;
        if (want != covering) Set(want);
    }

    void Set(bool on)
    {
        if (on == covering) return;
        covering = on;
        if (on && overlay == null) Build();
        if (overlay != null) overlay.SetActive(on);
        if (!muteSound) return;
        if (on) { volumeBefore = AudioListener.volume; AudioListener.volume = 0f; }
        else AudioListener.volume = volumeBefore;
    }

    void Build()
    {
        overlay = new GameObject("Final Stamp Cover", typeof(RectTransform), typeof(Canvas), typeof(Image));
        overlay.transform.SetParent(transform, false);
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5900;
        var image = overlay.GetComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = false;
    }
}
