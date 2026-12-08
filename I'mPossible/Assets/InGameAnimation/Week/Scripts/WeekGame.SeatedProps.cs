using System.Collections;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using UnityEngine;

public sealed partial class WeekGame
{
    [Tooltip("Renderer of the player's existing desk lamp, shared by S01/S02 and the authored videos.")]
    [SerializeField] private Renderer seatedLampBody;

    private WeekGameTarget[] seatedPropTemplates;
    private Transform seatedProp;
    private Coroutine seatedMotion;
    private Pose seatedHome;
    private Vector3 seatedHomeScale;
    private bool seatedPropHeld, seatedDescriptionOwned;
    private Vector3 seatedCentre, seatedMiddle;
    private Quaternion seatedViewRotation;
    private float seatedViewSince;

    private GameObject seatedLampRoot;
    private Renderer seatedBulb;
    private Light seatedSpot, seatedGlow, seatedReadingLight;
    private bool seatedLampOn;
    private AudioSource seatedPropSource;

    public bool SeatedPropViewing => seatedMotion != null || seatedPropHeld;
    public bool SeatedPropCaptionVisible => !running && seatedDescriptionOwned && descriptionBand != null &&
        descriptionBand.isActiveAndEnabled;

    /// <summary>Call after the active desk handles mail, stamps, and UI for the short click.</summary>
    public bool TryClickSeatedProp(Ray ray)
    {
        if (running || !isActiveAndEnabled || viewCamera == null || propsRoot == null ||
            Time.timeScale <= 0f || SeatedPropViewing) return false;

        seatedPropTemplates ??= propsRoot.GetComponentsInChildren<WeekGameTarget>(true);
        Transform closest = null;
        Bounds closestBounds = default;
        WeekTargetKind kind = WeekTargetKind.None;
        float closestDistance = 20f;
        foreach (var template in seatedPropTemplates)
        {
            if (template == null) continue;
            var thing = ExistingSeatedProp(template.kind);
            if (thing == null || !thing.gameObject.activeInHierarchy ||
                !GetObjectBounds(thing, true, out var bounds, viewCamera.cullingMask) ||
                !TryHitSeatedProp(ray, template, bounds, out float distance) || distance >= closestDistance) continue;
            closest = thing;
            closestBounds = bounds;
            kind = template.kind;
            closestDistance = distance;
        }
        if (closest == null || SeatedPropOccluded(ray, closest, closestDistance)) return false;

        EnsureUi();
        ShowWeekCard(false);
        if (kind == WeekTargetKind.Lamp)
        {
            if (!ToggleSeatedLamp()) return false;
            DescribeSeatedProp(lampLine);
            return true;
        }

        seatedProp = closest;
        seatedHome = new Pose(closest.position, closest.rotation);
        seatedHomeScale = closest.localScale;
        ClearDescription();
        switch (kind)
        {
            case WeekTargetKind.Cup:
                seatedMotion = StartCoroutine(SipSeatedProp());
                DescribeSeatedProp(cupLine);
                break;
            case WeekTargetKind.Crane:
                seatedMotion = StartCoroutine(LiftSeatedProp(closestBounds, craneLine, CraneViewTilt, CraneViewTurn, CraneViewFill));
                break;
            case WeekTargetKind.Clock:
                seatedMotion = StartCoroutine(LiftSeatedProp(closestBounds, clockLine, -6f, 0f, ViewFill));
                break;
            case WeekTargetKind.Pen:
                seatedMotion = StartCoroutine(LiftSeatedProp(closestBounds, penLine, -62f, 0f, 1f));
                break;
        }
        return true;
    }

    public void CloseSeatedProp()
    {
        if (running || !seatedPropHeld || seatedMotion != null || Time.timeScale <= 0f) return;
        seatedPropHeld = false;
        ClearDescription();
        seatedMotion = StartCoroutine(ReturnSeatedProp());
    }

    public bool ClearSeatedProps()
    {
        bool hadPresentation = seatedProp != null || SeatedPropViewing || seatedDescriptionOwned ||
            seatedLampRoot != null && seatedLampRoot.activeSelf;
        if (!hadPresentation) return false;

        if (seatedMotion != null) StopCoroutine(seatedMotion);
        seatedMotion = null;
        seatedPropHeld = false;
        if (seatedProp != null)
        {
            seatedProp.SetPositionAndRotation(seatedHome.position, seatedHome.rotation);
            seatedProp.localScale = seatedHomeScale;
            seatedProp = null;
            Physics.SyncTransforms();
        }
        if (seatedDescriptionOwned && !running) ClearDescription();
        seatedDescriptionOwned = false;
        if (seatedLampRoot != null) seatedLampRoot.SetActive(false);
        seatedLampOn = false;
        if (seatedPropSource != null) seatedPropSource.Stop();
        return true;
    }

    private Transform ExistingSeatedProp(WeekTargetKind kind)
    {
        switch (kind)
        {
            case WeekTargetKind.Clock: return clockThing;
            case WeekTargetKind.Pen: return penThing;
            case WeekTargetKind.Cup: return coffeeCup != null ? coffeeCup.transform : null;
            case WeekTargetKind.Crane: return paperCrane != null ? paperCrane.transform : null;
            case WeekTargetKind.Lamp: return seatedLampBody != null ? seatedLampBody.transform : null;
            default: return null;
        }
    }

    private static bool TryHitSeatedProp(Ray ray, WeekGameTarget template, Bounds visible, out float distance)
    {
        if (template.TryGetComponent(out BoxCollider box))
        {
            var size = Vector3.Scale(box.size, box.transform.lossyScale);
            size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            // The cup and crane move between their authored chapter positions. Keep their hitbox sized
            // as in Review Week, but follow the actual mesh instead of its inactive hitbox position.
            if (template.kind == WeekTargetKind.Cup || template.kind == WeekTargetKind.Crane)
                visible.size = Vector3.Max(visible.size, size);
            else
            {
                var authored = new Bounds(box.transform.TransformPoint(box.center), size);
                if (visible.Intersects(authored)) visible.Encapsulate(authored);
            }
        }
        return visible.IntersectRay(ray, out distance);
    }

    private static bool SeatedPropOccluded(Ray ray, Transform prop, float distance)
    {
        foreach (var hit in Physics.RaycastAll(ray, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (!hit.transform.IsChildOf(prop) && !prop.IsChildOf(hit.transform)) return true;
        }
        return false;
    }

    private IEnumerator LiftSeatedProp(Bounds bounds, string line, float tilt, float turn, float fill)
    {
        TeamCue(S1AudioCue.LetterPickup);
        Vector3 seat = chapter != null && chapter.seatPose != null ? chapter.seatPose.position : viewCamera.transform.position;
        FrameViewedObject(seatedHome, bounds, viewCamera, seat, tilt, turn, fill,
            out seatedCentre, out seatedMiddle, out seatedViewRotation);
        var pose = new Pose(seatedCentre - seatedViewRotation * seatedMiddle, seatedViewRotation);
        yield return AnimateViewedObject(seatedProp, pose, seatedHomeScale, 0.34f);
        seatedMotion = null;
        if (seatedProp == null) yield break;
        seatedViewSince = Time.time;
        seatedPropHeld = true;
        seatedDescriptionOwned = true;
        DescribeViewedObject(line);
    }

    private IEnumerator ReturnSeatedProp()
    {
        yield return AnimateViewedObject(seatedProp, seatedHome, seatedHomeScale, 0.22f);
        if (seatedProp != null) TeamCue(S1AudioCue.LetterDrop);
        FinishSeatedMotion();
    }

    private IEnumerator SipSeatedProp()
    {
        yield return AnimateSip(seatedProp, viewCamera.transform, seatedHome, null, () => PlaySeatedPropSfx(sfxCupSip, 0.5f));
        FinishSeatedMotion();
    }

    private void FinishSeatedMotion()
    {
        seatedMotion = null;
        seatedProp = null;
        Physics.SyncTransforms();
    }

    private void UpdateSeatedPropView()
    {
        if (!SeatedPropViewing) return;
        if (seatedProp == null || viewCamera == null)
        {
            ClearSeatedProps();
            return;
        }
        if (seatedPropHeld)
            SwayViewedObject(seatedProp, viewCamera.transform.up, seatedViewSince, seatedCentre, seatedMiddle, seatedViewRotation);
    }

    private void DescribeSeatedProp(string line)
    {
        seatedDescriptionOwned = true;
        Describe(line, 4.5f);
    }

    private bool ToggleSeatedLamp()
    {
        if (lampLight == null) return false;
        if (seatedLampRoot == null)
        {
            seatedLampRoot = new GameObject("Seated desk lamp effects");
            seatedLampRoot.SetActive(false);
            seatedLampRoot.transform.SetParent(transform, false);
            seatedSpot = CloneLampPart(lampLight);
            seatedGlow = CloneLampPart(lampBulbLight);
            seatedReadingLight = CloneLampPart(readingLight);
            seatedBulb = CloneLampPart(lampBulb);
        }
        seatedLampOn = !seatedLampOn;
        seatedSpot.enabled = seatedLampOn;
        if (seatedGlow != null) seatedGlow.enabled = seatedLampOn;
        if (seatedReadingLight != null) seatedReadingLight.enabled = seatedLampOn;
        var glass = seatedLampOn ? lampBulbOn : lampBulbOff;
        if (seatedBulb != null && glass != null) seatedBulb.sharedMaterial = glass;
        seatedLampRoot.SetActive(true);
        PlaySeatedPropSfx(sfxLampSwitch, 0.8f);
        return true;
    }

    private T CloneLampPart<T>(T template) where T : Component
    {
        if (template == null) return null;
        var part = Instantiate(template, template.transform.position, template.transform.rotation, seatedLampRoot.transform);
        part.gameObject.SetActive(true);
        return part;
    }

    private void PlaySeatedPropSfx(AudioClip clip, float volume)
    {
        if (clip == null) return;
        if (seatedPropSource == null)
        {
            var sourceObject = new GameObject("Seated desk prop audio");
            sourceObject.transform.SetParent(transform, false);
            seatedPropSource = sourceObject.AddComponent<AudioSource>();
            seatedPropSource.playOnAwake = false;
            var router = opening != null && opening.audioFeedback != null ? opening.audioFeedback.router : null;
            if (router != null && router.IsConfigured) seatedPropSource.outputAudioMixerGroup = router.Group(SharedAudioBus.SFX);
            else if (sfxSource != null) seatedPropSource.outputAudioMixerGroup = sfxSource.outputAudioMixerGroup;
        }
        seatedPropSource.PlayOneShot(clip, volume);
    }
}
