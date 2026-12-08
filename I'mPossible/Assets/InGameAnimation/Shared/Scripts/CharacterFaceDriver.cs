// Drives CharacterFacial52 from CharacterFaceExpression assets in a 2D-animation style (docs/21_face_pipeline.md,
// 2026-11-06). An expression change snaps over a few held steps (12 per second by default) instead of a smooth blend;
// the auto blink steps half, closed, half; "talking" (text-only dialogue, no voice) flips the jaw between closed, half
// and open frames on top of the expression. It owns the Facial52 channels (previewSliders off) and calls Apply() every
// LateUpdate, so do not also key the face blend shapes in animation clips on the same character.
// Smile eyes (2026-11-07): an expression's smileEyes flag switches in the same held steps as the channels; Facial52
// shows the ^ ^ arcs only when it reaches 1, so the eyes close in steps and the arcs appear on the last one.
using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(CharacterFacial52))]
public sealed class CharacterFaceDriver : MonoBehaviour
{
    public CharacterFaceExpression expression;
    [Range(0, 1)] public float intensity = 1f;

    [Header("Switching")]
    [Tooltip("On: held steps like 2D animation. Off: a smooth blend.")] public bool stepped = true;
    [Range(4, 24)] public float stepsPerSecond = 12f;
    [Range(1, 6)] public int transitionSteps = 3;
    [Range(0.05f, 1f)] public float smoothSeconds = 0.25f;

    [Header("Blink")]
    public bool autoBlink = true;
    public Vector2 blinkInterval = new Vector2(2f, 5f);

    [Header("Talk (text only)")]
    public bool talking;
    [Range(4, 16)] public float talkFramesPerSecond = 8f;
    [Tooltip("jawOpen of the closed, half and open mouth frames.")] public Vector3 talkOpen = new Vector3(0.02f, 0.2f, 0.4f);

    static readonly float[] BlinkFrames = { 0.5f, 1f, 0.5f };

    CharacterFacial52 facial;
    float[] from, to, current;
    float fromSmile, toSmile, currentSmile;
    CharacterFaceExpression shown;
    float shownIntensity, transitionTime;
    float blinkTimer, nextBlink, blinkFrameTime;
    int blinkFrame = -1;
    float talkTime;
    int talkFrame;
    int blinkL, blinkR, jaw;

    void Awake()
    {
        facial = GetComponent<CharacterFacial52>();
        facial.previewSliders = false;
        int n = CharacterFacial52.Names.Length;
        from = new float[n]; to = new float[n]; current = new float[n];
        blinkL = System.Array.IndexOf(CharacterFacial52.Names, "eyeBlinkLeft");
        blinkR = System.Array.IndexOf(CharacterFacial52.Names, "eyeBlinkRight");
        jaw = System.Array.IndexOf(CharacterFacial52.Names, "jawOpen");
        nextBlink = Random.Range(blinkInterval.x, blinkInterval.y);
        Retarget();
        System.Array.Copy(to, current, n);
        currentSmile = toSmile;
        transitionTime = 999f;
    }

    void Retarget()
    {
        shown = expression;
        shownIntensity = intensity;
        System.Array.Copy(current, from, current.Length);
        for (int i = 0; i < to.Length; i++) to[i] = expression ? expression.Get(CharacterFacial52.Names[i]) * intensity : 0f;
        fromSmile = currentSmile;
        toSmile = expression && expression.smileEyes ? intensity : 0f;
        transitionTime = 0f;
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (expression != shown || !Mathf.Approximately(intensity, shownIntensity)) Retarget();

        // Expression: held steps (the first step shows at once) or a smooth blend.
        transitionTime += dt;
        float p;
        if (stepped) p = Mathf.Min(1f, (Mathf.Floor(transitionTime * stepsPerSecond) + 1f) / transitionSteps);
        else { p = Mathf.Clamp01(transitionTime / smoothSeconds); p = p * p * (3f - 2f * p); }
        for (int i = 0; i < current.Length; i++) current[i] = Mathf.Lerp(from[i], to[i], p);
        currentSmile = Mathf.Lerp(fromSmile, toSmile, p);

        // Blink: half, closed, half, one frame each at stepsPerSecond.
        float blink = 0f;
        bool canBlink = autoBlink && !(expression && expression.holdBlink);
        if (blinkFrame < 0)
        {
            blinkTimer += dt;
            if (canBlink && blinkTimer >= nextBlink)
            {
                blinkFrame = 0; blinkFrameTime = 0f; blinkTimer = 0f;
                nextBlink = Random.Range(blinkInterval.x, blinkInterval.y);
            }
        }
        if (blinkFrame >= 0)
        {
            blink = BlinkFrames[blinkFrame];
            blinkFrameTime += dt;
            if (blinkFrameTime >= 1f / stepsPerSecond)
            {
                blinkFrameTime = 0f;
                if (++blinkFrame >= BlinkFrames.Length) blinkFrame = -1;
            }
        }

        // Talk: a different one of the three mouth frames each time.
        float jawOut = current[jaw];
        if (talking)
        {
            talkTime += dt;
            if (talkTime >= 1f / talkFramesPerSecond)
            {
                talkTime = 0f;
                int next = Random.Range(0, 2);
                talkFrame = next >= talkFrame ? next + 1 : next;
            }
            float open = talkFrame == 0 ? talkOpen.x : talkFrame == 1 ? talkOpen.y : talkOpen.z;
            jawOut = Mathf.Max(open, current[jaw] * 0.5f);
        }
        else { talkFrame = 0; talkTime = 0f; }

        var ch = facial.channels;
        for (int i = 0; i < ch.Length && i < current.Length; i++) ch[i].value = current[i];
        if (blink > 0f)
        {
            ch[blinkL].value = Mathf.Max(ch[blinkL].value, blink);
            ch[blinkR].value = Mathf.Max(ch[blinkR].value, blink);
        }
        ch[jaw].value = jawOut;
        facial.smileEyes = currentSmile;
        facial.Apply();
    }
}
