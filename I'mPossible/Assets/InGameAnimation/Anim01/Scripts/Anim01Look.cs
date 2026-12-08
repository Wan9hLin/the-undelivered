// Anim01 (docs/shots/anim01.md §14-§16, 2026-11-13): the time of day for the 40 s time passage in PostOffice_animate3. The
// Timeline's stage clip keys the fields below; this component writes them to the team's sun and lamp, the painting
// outside the windows (tint) and a glare sprite in front of it, the desk clock's hands (the team's S1TimePassage
// calibration) and the light shafts through the windows (Anim01Shafts), and hides what Anim01 must not show (the
// team's letter pile and resting Return stamp: Bodhi's arms carry their own; the scene's standing people; later
// chapters' things). r3 (user 11-13 20:00): the letters lying all over Bodhi's desk and the tall pile (both thin out
// with deskLevel / towerLevel), and the desk lamp's bulb. With "drive" off it puts back what the scene had (captured
// by the build) and turns Anim01's own desk things off, so the scene keeps the team's look outside the Timeline.
using UnityEngine;

[ExecuteAlways]
public sealed class Anim01Look : MonoBehaviour
{
    [Header("Keyed by the Timeline")]
    public float drive;                       // > 0.5 while the Timeline runs
    public float sunPitch = 27f, sunYaw = 245.1f, sunIntensity = 11f;
    public Color sunColor = Color.white;
    public float lampIntensity = 2.1f;
    public Color lampColor = new Color(1f, 0.758f, 0.431f);
    public Color backdropTint = Color.white;
    public float hazeAlpha;
    public Color hazeColor = new Color(0.93f, 0.95f, 1f);
    [Tooltip("Minutes after midnight on the desk clock (9:16 = 556, 17:47 = 1067).")] public float clockMinutes = 556f;
    [Tooltip("Strength of the light shafts through the windows (0 = none).")] public float shaftAlpha;
    [Tooltip("How much of the mail lying on the desk is still there (1 = all of it, 0 = a clean desk).")] public float deskLevel;
    [Tooltip("How much of the tall pile is left (1 = the whole pile, 0 = gone).")] public float towerLevel;
    [Tooltip("The desk lamp's bulb: above 0.5 it is lit.")] public float bulb;
    [Tooltip("Which of the side stamps' spots is shown (0 = where the scene has them; 1.. = rows of sideStampMoves).")] public float stampStep;

    [Header("Scene objects")]
    public Light sun;
    public Light lamp;
    public SpriteRenderer backdrop;
    public SpriteRenderer haze;               // a flat white sprite just in front of the painting (daylight glare)
    public Renderer[] hideWhileDriven;
    [Tooltip("The desk clock's hands. Same as the team's S1TimePassage: they turn about local X, negative is clockwise, 12:00 is no turn.")]
    public Transform hourHand, minuteHand;
    public Anim01Shafts shafts;
    [Tooltip("Anim01's own desk things (on only while driven). deskLetters: child 0 leaves last. tower: child 0 is the bottom.")]
    public GameObject deskRoot;
    public Transform deskLetters, tower;
    [Tooltip("The desk lamp: the renderer, the bulb's material slot, and the lit / unlit bulb materials.")]
    public Renderer bulbRenderer;
    public int bulbSlot;
    public Material bulbOn, bulbOff;
    [Tooltip("The bulb itself (user 11-16): a sphere over the lamp's yellow ball (the Review Week's SM_WK_LampBulb and its two materials, only referenced) and a small light at it. Shown only while driven; lit with bulb.")]
    public Renderer ball;
    public Material ballOn, ballOff;
    public Light ballGlow;
    [Tooltip("The other stamps on the desk (user 11-13 21:35: in the fast shots they shift a little, as if all of them were in use). sideStampMoves[stamp * sideStampSteps + step - 1] = (x shift, turn about the vertical in degrees, z shift), about sideStampCentre (world).")]
    public Transform[] sideStamps;
    public Vector3[] sideStampCentre;
    public Vector3[] sideStampMoves;
    public int sideStampSteps;

    [Header("What the scene had (captured by the build)")]
    [SerializeField] Quaternion sunRot0 = Quaternion.identity;
    [SerializeField] float sunInt0 = 11f, lampInt0 = 2.1f;
    [SerializeField] Color sunCol0 = Color.white, lampCol0 = Color.white, backdrop0 = Color.white;
    [SerializeField] bool[] hidden0;
    [SerializeField] Quaternion hour0 = Quaternion.identity, minute0 = Quaternion.identity;
    [SerializeField] Material bulb0;
    [SerializeField] Vector3[] stampPos0;
    [SerializeField] Quaternion[] stampRot0;

    bool applied;

    public void Capture()
    {
        if (sun != null) { sunRot0 = sun.transform.rotation; sunInt0 = sun.intensity; sunCol0 = sun.color; }
        if (lamp != null) { lampInt0 = lamp.intensity; lampCol0 = lamp.color; }
        if (backdrop != null) backdrop0 = backdrop.color;
        if (hourHand != null) hour0 = hourHand.localRotation;
        if (minuteHand != null) minute0 = minuteHand.localRotation;
        hidden0 = new bool[hideWhileDriven != null ? hideWhileDriven.Length : 0];
        for (int i = 0; i < hidden0.Length; i++) hidden0[i] = hideWhileDriven[i] != null && hideWhileDriven[i].enabled;
        if (bulbRenderer != null) { var m = bulbRenderer.sharedMaterials; if (bulbSlot >= 0 && bulbSlot < m.Length) bulb0 = m[bulbSlot]; }
        int ns = sideStamps != null ? sideStamps.Length : 0; stampPos0 = new Vector3[ns]; stampRot0 = new Quaternion[ns];
        for (int i = 0; i < ns; i++) if (sideStamps[i] != null) { stampPos0[i] = sideStamps[i].position; stampRot0[i] = sideStamps[i].rotation; }
    }

    public void Apply()
    {
        if (drive > 0.5f)
        {
            var sunRot = Quaternion.Euler(sunPitch, sunYaw, 0f);
            if (sun != null) { sun.transform.rotation = sunRot; sun.intensity = sunIntensity; sun.color = sunColor; }
            if (lamp != null) { lamp.intensity = lampIntensity; lamp.color = lampColor; }
            if (backdrop != null) backdrop.color = new Color(backdropTint.r, backdropTint.g, backdropTint.b, 1f);
            SetHaze(hazeAlpha);
            if (hideWhileDriven != null) foreach (var r in hideWhileDriven) if (r != null) r.enabled = false;
            if (hourHand != null) hourHand.localRotation = Quaternion.AngleAxis(-clockMinutes * 0.5f, Vector3.right);
            if (minuteHand != null) minuteHand.localRotation = Quaternion.AngleAxis(-clockMinutes * 6f, Vector3.right);
            if (shafts != null) shafts.Set(sunRot * Vector3.forward, sunColor, shaftAlpha);
            if (deskRoot != null && !deskRoot.activeSelf) deskRoot.SetActive(true);
            Show(deskLetters, deskLevel); Show(tower, towerLevel);
            SetBulb(bulb > 0.5f ? bulbOn : bulbOff); SetBall(true, bulb > 0.5f);
            SetStamps(Mathf.RoundToInt(stampStep));
            applied = true;
        }
        else if (applied) Restore();
    }

    public void Restore()
    {
        if (sun != null) { sun.transform.rotation = sunRot0; sun.intensity = sunInt0; sun.color = sunCol0; }
        if (lamp != null) { lamp.intensity = lampInt0; lamp.color = lampCol0; }
        if (backdrop != null) backdrop.color = backdrop0;
        SetHaze(0f);
        if (hideWhileDriven != null && hidden0 != null)
            for (int i = 0; i < hideWhileDriven.Length && i < hidden0.Length; i++) if (hideWhileDriven[i] != null) hideWhileDriven[i].enabled = hidden0[i];
        if (hourHand != null) hourHand.localRotation = hour0;
        if (minuteHand != null) minuteHand.localRotation = minute0;
        if (shafts != null) shafts.Set(Vector3.down, Color.black, 0f);
        if (deskRoot != null && deskRoot.activeSelf) deskRoot.SetActive(false);
        SetBulb(bulb0); SetBall(false, false);
        SetStamps(0);
        applied = false;
    }

    /// <summary>Shows the first round(level * n) children of a group (the rest are off).</summary>
    static void Show(Transform group, float level)
    {
        if (group == null) return;
        int n = group.childCount, on = Mathf.Clamp(Mathf.RoundToInt(level * n), 0, n);
        for (int i = 0; i < n; i++) { var g = group.GetChild(i).gameObject; bool want = i < on; if (g.activeSelf != want) g.SetActive(want); }
    }

    void SetStamps(int step)
    {
        if (sideStamps == null || stampPos0 == null || stampPos0.Length != sideStamps.Length) return;
        for (int i = 0; i < sideStamps.Length; i++)
        {
            var t = sideStamps[i]; if (t == null) continue;
            int k = i * sideStampSteps + step - 1;
            if (step <= 0 || step > sideStampSteps || sideStampMoves == null || k >= sideStampMoves.Length || sideStampCentre == null || i >= sideStampCentre.Length)
            { if (t.position != stampPos0[i] || t.rotation != stampRot0[i]) t.SetPositionAndRotation(stampPos0[i], stampRot0[i]); continue; }
            var m = sideStampMoves[k]; var q = Quaternion.AngleAxis(m.y, Vector3.up); var c = sideStampCentre[i];
            t.SetPositionAndRotation(c + new Vector3(m.x, 0f, m.z) + q * (stampPos0[i] - c), q * stampRot0[i]);
        }
    }

    void SetBulb(Material m)
    {
        if (bulbRenderer == null || m == null) return;
        var mats = bulbRenderer.sharedMaterials;
        if (bulbSlot < 0 || bulbSlot >= mats.Length || mats[bulbSlot] == m) return;
        mats[bulbSlot] = m; bulbRenderer.sharedMaterials = mats;
    }

    void SetBall(bool show, bool lit)
    {
        if (ball != null)
        {
            if (ball.enabled != show) ball.enabled = show;
            var m = lit ? ballOn : ballOff; if (show && m != null && ball.sharedMaterial != m) ball.sharedMaterial = m;
        }
        if (ballGlow != null && ballGlow.enabled != (show && lit)) ballGlow.enabled = show && lit;
    }

    void SetHaze(float a)
    {
        if (haze == null) return;
        haze.color = new Color(hazeColor.r, hazeColor.g, hazeColor.b, Mathf.Clamp01(a));
        haze.enabled = a > 0.002f;
    }

    void LateUpdate() { Apply(); }
    void OnDidApplyAnimationProperties() { Apply(); }
    void OnDisable() { if (applied) Restore(); }
}
