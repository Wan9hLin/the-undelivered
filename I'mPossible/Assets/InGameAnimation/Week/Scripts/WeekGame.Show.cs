// SCENE 4 "Review Week": screen text, the week card, sound, light, the desk clock, pictures and the play record.
// See WeekGame.cs.
using System;
using System.Collections;
using System.Collections.Generic;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class WeekGame
{
    [Header("Friday evening light (multipliers on the scene's own daylight and ambient)")]
    public float fridaySun = 0.16f;
    public Color fridaySunTint = new Color(1f, 0.62f, 0.42f);
    public float fridayAmbient = 0.42f;
    [Tooltip("Written into the play record: \"play\" for a person, anything else for a test")] public string recordSource = "play";

    // ---------------------------------------------------------------- screen text (English, docs/27 section 3.9)

    private GameObject canvasObject;
    private Image cover;
    private TextMeshProUGUI captionText, hintText, subtitleText, overheardText, endText;
    // The week card: the planner picture in the corner of the screen, one face per stamped day (user 2026-11-16).
    private RectTransform weekCardRect, todayRect;
    private RawImage weekCard, markPop;
    private Coroutine captionRoutine, hintRoutine, subtitleRoutine, overheardRoutine, descriptionRoutine;
    // A line about a desk thing, on a soft dark band so it reads over whatever is behind it (user 2026-11-16).
    private const float DescriptionY = -252f;
    private const string PutBackLine = "<size=17><color=#CFC8B8>Click to put it back</color></size>";
    private Image descriptionBand;
    private TextMeshProUGUI descriptionText;

    private void EnsureUi()
    {
        if (canvasObject != null) return;
        canvasObject = new GameObject("WeekGame Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60; // above the team's S1 canvas (50)
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        BuildWeekCard(); // before the cover: the black between two days hides it too

        var coverObject = new GameObject("Cover", typeof(RectTransform), typeof(Image));
        coverObject.transform.SetParent(canvasObject.transform, false);
        var rect = (RectTransform)coverObject.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        cover = coverObject.GetComponent<Image>();
        cover.color = new Color(0f, 0f, 0f, 0f);
        cover.raycastTarget = false;

        var cardTemplate = opening != null ? opening.TimeCardTemplate : null;
        var promptTemplate = opening != null ? opening.SortingPromptTemplate : null;
        captionText = Text("Weekday", new Vector2(0f, -196f), new Vector2(800f, 80f), 46f, cardTemplate);
        captionText.color = Color.white;
        hintText = Text("Hint", new Vector2(0f, -258f), new Vector2(1060f, 58f), 25f, promptTemplate);
        if (opening != null) opening.ApplyChapterPromptStyle(hintText);
        subtitleText = Text("Subtitle", new Vector2(0f, -312f), new Vector2(1080f, 70f), 27f, promptTemplate);
        subtitleText.color = Color.white;
        overheardText = Text("Overheard", new Vector2(0f, 312f), new Vector2(1080f, 60f), 21f, promptTemplate);
        overheardText.fontStyle = FontStyles.Italic;
        endText = Text("End Card", new Vector2(0f, -200f), new Vector2(900f, 240f), 28f, promptTemplate);
        endText.color = Color.white;

        var bandObject = new GameObject("Description Band", typeof(RectTransform), typeof(Image));
        bandObject.transform.SetParent(canvasObject.transform, false);
        descriptionBand = bandObject.GetComponent<Image>();
        descriptionBand.color = new Color(0f, 0f, 0f, 0.55f);
        descriptionBand.raycastTarget = false;
        descriptionBand.rectTransform.anchoredPosition = new Vector2(0f, DescriptionY);
        descriptionText = Text("Description", new Vector2(0f, DescriptionY), new Vector2(900f, 110f), 24f, promptTemplate);
        descriptionText.color = new Color(0.97f, 0.94f, 0.86f);
        bandObject.SetActive(false);

        var popObject = new GameObject("Mark Pop", typeof(RectTransform), typeof(RawImage));
        popObject.transform.SetParent(canvasObject.transform, false);
        markPop = popObject.GetComponent<RawImage>();
        markPop.raycastTarget = false;
        popObject.SetActive(false);
        BuildLookUi(promptTemplate);
        ClearUi();
    }

    // ---------------------------------------------------------------- the week card

    private void BuildWeekCard()
    {
        var rootObject = new GameObject("Week Card", typeof(RectTransform));
        rootObject.transform.SetParent(canvasObject.transform, false);
        weekCardRect = (RectTransform)rootObject.transform;

        var shadow = new GameObject("Shadow", typeof(RectTransform), typeof(Image));
        shadow.transform.SetParent(rootObject.transform, false);
        var shadowRect = (RectTransform)shadow.transform;
        shadowRect.anchorMin = Vector2.zero;
        shadowRect.anchorMax = Vector2.one;
        shadowRect.offsetMin = new Vector2(4f, -6f);
        shadowRect.offsetMax = new Vector2(4f, -6f);
        var shadowImage = shadow.GetComponent<Image>();
        shadowImage.color = new Color(0f, 0f, 0f, 0.35f);
        shadowImage.raycastTarget = false;

        var face = new GameObject("Planner", typeof(RectTransform), typeof(RawImage));
        face.transform.SetParent(rootObject.transform, false);
        var faceRect = (RectTransform)face.transform;
        faceRect.anchorMin = Vector2.zero;
        faceRect.anchorMax = Vector2.one;
        faceRect.offsetMin = faceRect.offsetMax = Vector2.zero;
        weekCard = face.GetComponent<RawImage>();
        weekCard.raycastTarget = false;
        weekCard.texture = calendarWork != null ? (Texture)calendarWork : calendarTexture;

        // Today's column, as if gone over with a highlighter.
        var today = new GameObject("Today", typeof(RectTransform), typeof(Image));
        today.transform.SetParent(face.transform, false);
        todayRect = (RectTransform)today.transform;
        var todayImage = today.GetComponent<Image>();
        todayImage.color = new Color(1f, 0.8f, 0.1f, 0.5f);
        todayImage.raycastTarget = false;
        today.SetActive(false);
        LayoutWeekCard(false);
    }

    private void ShowWeekCard(bool show)
    {
        if (weekCardRect != null) weekCardRect.gameObject.SetActive(show);
        if (!show && markPop != null) markPop.gameObject.SetActive(false);
    }

    /// <summary>Small in the top left corner while the week is played, large in the middle on the end card.</summary>
    private void LayoutWeekCard(bool endOfWeek)
    {
        if (weekCardRect == null) return;
        if (endOfWeek)
        {
            weekCardRect.anchorMin = weekCardRect.anchorMax = weekCardRect.pivot = new Vector2(0.5f, 0.5f);
            weekCardRect.anchoredPosition = new Vector2(0f, 104f);
            weekCardRect.sizeDelta = new Vector2(570f, 380f);
            weekCardRect.localRotation = Quaternion.identity;
            weekCardRect.SetAsLastSibling(); // over the black
            if (endText != null) endText.transform.SetAsLastSibling();
        }
        else
        {
            weekCardRect.anchorMin = weekCardRect.anchorMax = weekCardRect.pivot = new Vector2(0f, 1f);
            weekCardRect.anchoredPosition = new Vector2(24f, -22f);
            weekCardRect.sizeDelta = new Vector2(258f, 172f);
            weekCardRect.localRotation = Quaternion.Euler(0f, 0f, 1.6f);
            weekCardRect.SetAsFirstSibling(); // under the black
        }
    }

    private void SetToday(int index)
    {
        if (todayRect == null) return;
        bool show = index >= 0 && index < dayResults.Length;
        todayRect.gameObject.SetActive(show);
        if (!show) return;
        float left = calendarDayBox.x + calendarStep.x * index;
        todayRect.anchorMin = new Vector2(left, 1f - calendarDayBox.y - calendarDayBox.height);
        todayRect.anchorMax = new Vector2(left + calendarDayBox.width, 1f - calendarDayBox.y);
        todayRect.offsetMin = todayRect.offsetMax = Vector2.zero;
    }

    /// <summary>A point of the planner picture (fractions from its top left) as a place on the screen.</summary>
    private Vector3 CardPoint(Vector2 fraction)
    {
        var rect = weekCard.rectTransform;
        var r = rect.rect;
        return rect.TransformPoint(new Vector3(r.xMin + fraction.x * r.width, r.yMax - fraction.y * r.height, 0f));
    }

    /// <summary>The day's face shows large in the middle of the screen, then goes to its box on the week card.</summary>
    private IEnumerator MarkPop(int index, bool right)
    {
        var texture = right ? happyMark : sadMark;
        if (markPop == null || weekCard == null || texture == null || canvasObject == null || !weekCardRect.gameObject.activeInHierarchy)
        {
            DrawCalendar();
            yield break;
        }
        PlaySfx(sfxPenTick, 0.45f);
        var rect = markPop.rectTransform;
        markPop.texture = texture;
        markPop.gameObject.SetActive(true);
        rect.SetAsLastSibling();
        var from = ((RectTransform)canvasObject.transform).TransformPoint(new Vector3(0f, 40f, 0f));
        const float big = 170f;
        rect.position = from;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.2f)
        {
            rect.sizeDelta = Vector2.one * big * (Mathf.SmoothStep(0.3f, 1f, t) + 0.16f * Mathf.Sin(Mathf.PI * t));
            yield return null;
        }
        rect.sizeDelta = Vector2.one * big;
        yield return new WaitForSeconds(0.4f);
        var to = CardPoint(calendarFirstBox + calendarStep * index);
        float small = calendarMarkSize * weekCard.rectTransform.rect.width;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.36f)
        {
            float e = Mathf.SmoothStep(0f, 1f, t);
            rect.position = Vector3.Lerp(from, to, e);
            rect.sizeDelta = Vector2.one * Mathf.Lerp(big, small, e);
            yield return null;
        }
        DrawCalendar();
        markPop.gameObject.SetActive(false);
    }

    private TextMeshProUGUI Text(string name, Vector2 position, Vector2 size, float fontSize, TMP_Text template)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(canvasObject.transform, false);
        var rect = (RectTransform)go.transform;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var text = go.GetComponent<TextMeshProUGUI>();
        if (template != null && template.font != null)
        {
            text.font = template.font;
            text.fontSharedMaterial = template.fontSharedMaterial;
        }
        text.fontSize = fontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.text = string.Empty;
        return text;
    }

    private void SetCover(float alpha)
    {
        if (cover == null) return;
        cover.color = new Color(0f, 0f, 0f, alpha);
        cover.gameObject.SetActive(alpha > 0f);
    }

    private IEnumerator FadeCover(float from, float to, float seconds)
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
        {
            SetCover(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)));
            yield return null;
        }
        SetCover(to);
    }

    private void ShowCaption(string text)
    {
        if (captionText == null) return;
        if (captionRoutine != null) StopCoroutine(captionRoutine);
        captionRoutine = StartCoroutine(CaptionRoutine(text));
    }

    /// <summary>The day's name: all at once, every day the same (user 2026-11-16; Thursday used to be typed out
    /// letter by letter).</summary>
    private IEnumerator CaptionRoutine(string text)
    {
        captionText.text = text;
        captionText.alpha = 1f;
        captionText.maxVisibleCharacters = 99999;
        yield return new WaitForSeconds(captionSeconds);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
        {
            captionText.alpha = 1f - t;
            yield return null;
        }
        captionText.text = string.Empty;
        captionRoutine = null;
    }

    private void HideCaption()
    {
        if (captionRoutine != null) StopCoroutine(captionRoutine);
        captionRoutine = null;
        if (captionText != null) captionText.text = string.Empty;
    }

    private void Hint(string text)
    {
        if (hintText == null) return;
        ClearDescription(); // the same place on the screen
        if (hintRoutine != null) StopCoroutine(hintRoutine);
        hintText.text = text;
        hintRoutine = StartCoroutine(ClearLater(hintText, 5f));
    }

    private void ClearHint()
    {
        if (hintRoutine != null) StopCoroutine(hintRoutine);
        hintRoutine = null;
        if (hintText != null) hintText.text = string.Empty;
    }

    /// <summary>A line about a desk thing. seconds 0 = it stays until ClearDescription (while the thing is held up).</summary>
    private void Describe(string text, float seconds)
    {
        if (descriptionText == null || string.IsNullOrEmpty(text)) return;
        if (descriptionRoutine != null) StopCoroutine(descriptionRoutine);
        descriptionRoutine = null;
        ClearHint();
        descriptionText.text = text;
        var size = descriptionText.GetPreferredValues(text, 900f, 0f);
        descriptionBand.rectTransform.sizeDelta = new Vector2(Mathf.Min(900f, size.x) + 56f, size.y + 22f);
        descriptionBand.gameObject.SetActive(true);
        if (seconds > 0f) descriptionRoutine = StartCoroutine(ClearDescriptionLater(seconds));
    }

    private void DescribeViewedObject(string line)
    {
        Describe(string.IsNullOrEmpty(line) ? PutBackLine : line + "\n" + PutBackLine, 0f);
    }

    private IEnumerator ClearDescriptionLater(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        descriptionRoutine = null;
        ClearDescription();
    }

    private void ClearDescription()
    {
        if (descriptionRoutine != null) StopCoroutine(descriptionRoutine);
        descriptionRoutine = null;
        if (descriptionText != null) descriptionText.text = string.Empty;
        if (descriptionBand != null) descriptionBand.gameObject.SetActive(false);
    }

    private void Say(string text, float seconds)
    {
        if (subtitleText == null) return;
        if (subtitleRoutine != null) StopCoroutine(subtitleRoutine);
        subtitleText.text = text;
        subtitleRoutine = StartCoroutine(ClearLater(subtitleText, seconds));
    }

    private void ShowOverheard(string text, int speaker, float seconds)
    {
        if (overheardText == null) return;
        if (overheardRoutine != null) StopCoroutine(overheardRoutine);
        overheardText.color = speaker == 0 ? new Color(0.93f, 0.90f, 0.82f, 0.92f) : new Color(0.80f, 0.88f, 0.95f, 0.92f);
        overheardText.text = "“" + text + "”";
        overheardRoutine = StartCoroutine(ClearLater(overheardText, seconds));
    }

    private static IEnumerator ClearLater(TMP_Text text, float seconds)
    {
        yield return new WaitForSeconds(seconds);
        text.text = string.Empty;
    }

    private void ClearSubtitles()
    {
        if (subtitleRoutine != null) StopCoroutine(subtitleRoutine);
        if (overheardRoutine != null) StopCoroutine(overheardRoutine);
        subtitleRoutine = overheardRoutine = null;
        if (subtitleText != null) subtitleText.text = string.Empty;
        if (overheardText != null) overheardText.text = string.Empty;
        ClearHint();
    }

    private void ClearUi()
    {
        HideCaption();
        ClearSubtitles();
        ClearDescription();
        HideEndCard();
        HideWalkLine();
        if (markPop != null) markPop.gameObject.SetActive(false);
        SetCover(0f);
    }

    /// <summary>The end of the week: the planner large, with how many days were stamped right.</summary>
    private void ShowEndCard(float total)
    {
        if (endText == null) return;
        int right = 0, wrong = 0;
        foreach (int result in dayResults) { if (result > 0) right++; else if (result < 0) wrong++; }
        SetToday(-1);
        DrawCalendar();
        LayoutWeekCard(true);
        int minutes = Mathf.FloorToInt(total / 60f);
        endText.text = "<size=42>" + right + " of " + (right + wrong) + " right</size>\n" +
            (wrong == 0 ? "Not one wrong stamp this week." :
                wrong + (wrong == 1 ? " pink note" : " pink notes") + " from Emilia in the pile.") + "\n" +
            "<size=22>Time: " + minutes + ":" +
            Mathf.FloorToInt(total - minutes * 60f).ToString("00") + "\n" +
            "\nClick or press Enter to go on          R: play the week again</size>";
    }

    private void HideEndCard()
    {
        if (endText != null) endText.text = string.Empty;
        LayoutWeekCard(false);
    }

    // ---------------------------------------------------------------- sound

    private void PlaySfx(AudioClip clip, float volume)
    {
        if (clip != null && sfxSource != null) sfxSource.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    private void TeamCue(S1AudioCue cue)
    {
        if (opening != null && opening.audioFeedback != null) opening.audioFeedback.Play(cue);
    }

    /// <summary>Our sources go through the team's mixer buses, so the game's volume settings also move them.</summary>
    private void RouteSound()
    {
        var feedback = opening != null ? opening.audioFeedback : null;
        var router = feedback != null ? feedback.router : null;
        if (router == null || !router.IsConfigured) return;
        if (sfxSource != null) sfxSource.outputAudioMixerGroup = router.Group(SharedAudioBus.SFX);
        if (buzzSource != null) buzzSource.outputAudioMixerGroup = router.Group(SharedAudioBus.SFX);
        if (voiceSource != null) voiceSource.outputAudioMixerGroup = router.Group(SharedAudioBus.AMBIENT);
        if (loopSource != null) loopSource.outputAudioMixerGroup = router.Group(SharedAudioBus.AMBIENT);
    }

    private void StopDaySound()
    {
        if (loopSource != null) loopSource.Stop();
        if (voiceSource != null) voiceSource.Stop();
        if (phoneRinging && originalEventAudio != null) StopBuzz();
        else
        {
            if (buzzSource != null) buzzSource.Stop();
            phoneRinging = false;
        }
    }

    // ---------------------------------------------------------------- light and weather

    private bool lightOwned;
    private Light daylight;
    private Color baseSun, baseSky, baseEquator, baseGround;
    private float baseSunIntensity;

    private void BeginLight()
    {
        lightOwned = false;
        if (environment == null) return;
        environment.BeginWeek(); // the team's own capture: it also puts everything back in ResetPresentation
        lightOwned = environment.OwnsEnvironment;
        daylight = environment.daylight;
        if (!lightOwned || daylight == null) return;
        baseSun = daylight.color;
        baseSunIntensity = daylight.intensity;
        baseSky = RenderSettings.ambientSkyColor;
        baseEquator = RenderSettings.ambientEquatorColor;
        baseGround = RenderSettings.ambientGroundColor;
    }

    private void ApplyLight(int index)
    {
        var d = Days[index];
        if (windowRain != null) windowRain.SetActive(d.rain);
        if (lightOwned)
        {
            environment.ApplyDay(index); // Wednesday's rain look is the team's
            if (d.dark && daylight != null)
            {
                daylight.color = baseSun * fridaySunTint;
                daylight.intensity = baseSunIntensity * fridaySun;
                RenderSettings.ambientSkyColor = baseSky * fridayAmbient;
                RenderSettings.ambientEquatorColor = baseEquator * fridayAmbient;
                RenderSettings.ambientGroundColor = baseGround * fridayAmbient;
                foreach (var volume in environment.sunlightVolumes) if (volume != null) volume.SetActive(false);
            }
            else if (!d.rain && daylight != null)
            {
                daylight.color = baseSun;
                daylight.intensity = baseSunIntensity;
                RenderSettings.ambientSkyColor = baseSky;
                RenderSettings.ambientEquatorColor = baseEquator;
                RenderSettings.ambientGroundColor = baseGround;
            }
        }
        if (d.rain && loopSource != null && teamAudio != null && teamAudio.rainThunder != null)
        {
            loopSource.clip = teamAudio.rainThunder;
            loopSource.loop = true;
            loopSource.volume = originalEventAudio != null ? teamAudio.rainVolume : 0.6f;
            if (originalEventAudio != null)
                loopSource.time = Mathf.Repeat(teamAudio.rainStartOffsetSeconds, teamAudio.rainThunder.length);
            loopSource.Play();
        }
    }

    private void EndLight()
    {
        if (windowRain != null) windowRain.SetActive(false);
        SetLamp(false, false);
        if (environment != null && lightOwned) environment.ResetPresentation();
        lightOwned = false;
    }

    // ---------------------------------------------------------------- the desk clock

    private float clockMinutes;

    private void AdvanceClock()
    {
        if (mode == Mode.Off || mode == Mode.Cut || mode == Mode.End) return;
        clockMinutes += Time.deltaTime * (Holding ? clockMinutesPerSecondHolding : clockMinutesPerSecond);
    }

    private void ApplyClockHands()
    {
        if (clock == null) return;
        var axis = clock.handAxis.sqrMagnitude > 0.0001f ? clock.handAxis.normalized : Vector3.right;
        float sign = clock.negativeIsClockwise ? -1f : 1f;
        if (clock.hourHand != null)
            clock.hourHand.localRotation = Quaternion.AngleAxis(sign * clockMinutes * 0.5f, axis) * Quaternion.Euler(clock.hourZeroEuler);
        if (clock.minuteHand != null)
            clock.minuteHand.localRotation = Quaternion.AngleAxis(sign * clockMinutes * 6f, axis) * Quaternion.Euler(clock.minuteZeroEuler);
    }

    // ---------------------------------------------------------------- pictures

    private Texture2D letterWork, memoWork, calendarWork;
    private Color32[] letterPixels, memoPixels, calendarPixels;
    private readonly Dictionary<Texture2D, Color32[]> markPixels = new Dictionary<Texture2D, Color32[]>();
    private readonly Dictionary<Renderer, Material[]> ownMaterials = new Dictionary<Renderer, Material[]>();
    private bool warnedUnreadable;

    private Renderer ActiveLetterRenderer()
    {
        if (letter == null) return null;
        foreach (var renderer in letter.GetComponentsInChildren<Renderer>())
            if (renderer.enabled) return renderer;
        return null;
    }

    private void SetPicture(Transform thing, Texture texture)
    {
        if (thing == null || texture == null) return;
        foreach (var renderer in thing.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials;
            if (!ownMaterials.TryGetValue(renderer, out materials))
            {
                materials = renderer.materials;
                ownMaterials.Add(renderer, materials);
            }
            foreach (var material in materials)
            {
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
                if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
            }
        }
    }

    /// <summary>A copy of the picture that marks can be printed on, or the picture itself when it cannot be read.</summary>
    private Texture Workable(Texture2D source, ref Texture2D work, ref Color32[] pixels, string name)
    {
        pixels = null;
        if (source == null) return null;
        if (!source.isReadable)
        {
            if (!warnedUnreadable) Debug.LogWarning("[WeekGame] " + source.name + " is not readable: marks will not be printed on it. Run WeekGameSetup.", this);
            warnedUnreadable = true;
            return source;
        }
        if (work == null || work.width != source.width || work.height != source.height)
        {
            if (work != null) Destroy(work);
            work = new Texture2D(source.width, source.height, TextureFormat.RGBA32, true);
            work.name = name;
            work.wrapMode = TextureWrapMode.Clamp;
            work.anisoLevel = 4;
        }
        pixels = source.GetPixels32();
        work.SetPixels32(pixels);
        work.Apply(true);
        return work;
    }

    private void PrepareLetter(int index)
    {
        Texture2D source = index < letterTextures.Length ? letterTextures[index] : null;
        if (source == null) foreach (var candidate in letterTextures) if (candidate != null) { source = candidate; break; }
        SetPicture(letter, Workable(source, ref letterWork, ref letterPixels, "WeekGame Letter (Runtime)"));
    }

    private void Imprint(MailCategory category)
    {
        int index = (int)category;
        if (letterWork == null || index >= markTextures.Length) return;
        float scale = letterWork.width / 2048f;
        Blend(letterWork, letterPixels, markTextures[index], markCentres[index] * scale, markSizes[index] * scale);
    }

    private void ImprintVoid()
    {
        if (letterWork == null) return;
        float scale = letterWork.width / 2048f;
        Blend(letterWork, letterPixels, voidMark, voidCentre * scale, voidSize * scale);
    }

    private void ResetMemo()
    {
        SetPicture(memo, Workable(memoTexture, ref memoWork, ref memoPixels, "WeekGame Memo (Runtime)"));
    }

    private void AddMemoTick(int count)
    {
        if (memoWork == null || memoPixels == null) return;
        var centre = memoTickStart + memoTickStep * (count - 1);
        float size = memoTickSize * memoWork.width;
        Blend(memoWork, memoPixels, tickMark, new Vector2(centre.x * memoWork.width, centre.y * memoWork.height), new Vector2(size, size));
    }

    /// <summary>The planner as the week card on the screen (until 2026-11-16 it also stood on the desk): a happy face in
    /// the box of every day stamped right, a sad one for every day stamped wrong. Sunday stays circled at the end of the row.</summary>
    private void DrawCalendar()
    {
        var picture = Workable(calendarTexture, ref calendarWork, ref calendarPixels, "WeekGame Calendar (Runtime)");
        if (weekCard != null) weekCard.texture = picture;
        if (calendarWork == null || calendarPixels == null) return;
        float size = calendarMarkSize * calendarWork.width;
        bool any = false;
        for (int i = 0; i < dayResults.Length; i++)
        {
            if (dayResults[i] == 0) continue;
            var centre = calendarFirstBox + calendarStep * i;
            Blend(calendarWork, calendarPixels, dayResults[i] > 0 ? happyMark : sadMark,
                new Vector2(centre.x * calendarWork.width, centre.y * calendarWork.height), new Vector2(size, size), false);
            any = true;
        }
        if (!any) return;
        calendarWork.SetPixels32(calendarPixels);
        calendarWork.Apply(true);
    }

    private void Blend(Texture2D target, Color32[] pixels, Texture2D mark, Vector2 centre, Vector2 size, bool upload = true)
    {
        if (target == null || pixels == null || mark == null) return;
        Color32[] source;
        if (!markPixels.TryGetValue(mark, out source))
        {
            if (!mark.isReadable)
            {
                if (!warnedUnreadable) Debug.LogWarning("[WeekGame] " + mark.name + " is not readable: it cannot be printed. Run WeekGameSetup.", this);
                warnedUnreadable = true;
                return;
            }
            source = mark.GetPixels32();
            markPixels.Add(mark, source);
        }
        int width = target.width, height = target.height, markWidth = mark.width, markHeight = mark.height;
        int x0 = Mathf.RoundToInt(centre.x - size.x * 0.5f), x1 = Mathf.RoundToInt(centre.x + size.x * 0.5f);
        int y0 = Mathf.RoundToInt(centre.y - size.y * 0.5f), y1 = Mathf.RoundToInt(centre.y + size.y * 0.5f);
        if (x1 <= x0 || y1 <= y0) return;
        for (int y = y0; y < y1; y++)
        {
            int row = height - 1 - y; // pictures are measured from the top, textures are stored from the bottom
            if (row < 0 || row >= height) continue;
            int sourceRow = Mathf.Clamp((int)((1f - (y - y0 + 0.5f) / (y1 - y0)) * markHeight), 0, markHeight - 1);
            for (int x = x0; x < x1; x++)
            {
                if (x < 0 || x >= width) continue;
                int sourceColumn = Mathf.Clamp((int)((x - x0 + 0.5f) / (x1 - x0) * markWidth), 0, markWidth - 1);
                var ink = source[sourceRow * markWidth + sourceColumn];
                if (ink.a < 2) continue;
                int i = row * width + x;
                var paper = pixels[i];
                int a = ink.a;
                pixels[i] = new Color32(
                    (byte)(paper.r + (ink.r - paper.r) * a / 255),
                    (byte)(paper.g + (ink.g - paper.g) * a / 255),
                    (byte)(paper.b + (ink.b - paper.b) * a / 255), 255);
            }
        }
        if (!upload) return;
        target.SetPixels32(pixels);
        target.Apply(true);
    }

    private void SetCounter(int value)
    {
        if (counterText != null) counterText.text = Mathf.Clamp(value, 0, 999).ToString("000");
    }

    private void OnDestroy()
    {
        if (letterWork != null) Destroy(letterWork);
        if (memoWork != null) Destroy(memoWork);
        if (calendarWork != null) Destroy(calendarWork);
        foreach (var materials in ownMaterials.Values)
            foreach (var material in materials) if (material != null) Destroy(material);
    }

    // ---------------------------------------------------------------- play record (docs/27 section 1.4)

    [Serializable]
    private sealed class PlayRun
    {
        public string when, source;
        public float totalSeconds;
        public int lettersLeft, errors;
        public bool voicemailHeard, craneInBasket, sippedMonday;
        public List<DayRecord> days = new List<DayRecord>();
    }

    [Serializable]
    private sealed class PlayLog
    {
        public string note;
        public List<PlayRun> runs = new List<PlayRun>();
    }

    private void WritePlayRecord(float total)
    {
#if UNITY_EDITOR
        try
        {
            // Editor only, relative to the project: <repo>/ImPossible-Characters/docs/checks/ingame/week_playtime.json
            string path = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,
                "../../../ImPossible-Characters/docs/checks/ingame/week_playtime.json"));
            if (!System.IO.Directory.Exists(System.IO.Path.GetDirectoryName(path))) return;
            var log = System.IO.File.Exists(path) ? JsonUtility.FromJson<PlayLog>(System.IO.File.ReadAllText(path)) : null;
            if (log == null) log = new PlayLog();
            log.note = "SCENE 4 Review Week play records, written by WeekGame at the end of a week in the Editor " +
                "(docs/27_week_gameplay.md 1.4). seconds = from the day's first frame to its stamp, readSeconds = from the " +
                "first pick-up of the letter to its stamp, change = letters added to the pile (negative = taken off).";
            var run = new PlayRun
            {
                when = DateTime.Now.ToString("yyyy-MM-dd HH:mm"), source = recordSource, totalSeconds = total,
                lettersLeft = remaining, errors = errors, voicemailHeard = voicemailHeard, craneInBasket = craneInBasket,
                sippedMonday = sippedMonday
            };
            run.days.AddRange(records);
            log.runs.Add(run);
            while (log.runs.Count > 40) log.runs.RemoveAt(0);
            System.IO.File.WriteAllText(path, JsonUtility.ToJson(log, true));
        }
        catch (Exception e)
        {
            Debug.LogWarning("[WeekGame] play record not written: " + e.Message, this);
        }
#endif
    }
}
