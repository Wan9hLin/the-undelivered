// Caption text on screen for Anim01 (docs/shots/anim01.md §8-9, 2026-11-13): the time cards ("9:16 AM"), the sound
// captions ("[stamp thud]", English, like subtitles for the deaf: the scene has no sound yet, the captions mark where
// the sounds go) and the review shot labels. Bind the track to a TextMeshPro text (the game's caption font). One clip
// per caption; with the track's "fade" on, the clip's ease-in and ease-out are the fade (the text's alpha follows the
// clip weight), otherwise the text is on at full alpha for the whole clip. Clips on one track must not overlap: two
// sounds at once go on two tracks (two lines). Runs while scrubbing in Edit mode too.
// Game project copy of the CharacterTest track (that one binds a uGUI Text; this one TMP_Text).
using TMPro;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

[TrackColor(0.55f, 0.85f, 0.95f)]
[TrackClipType(typeof(CaptionTextClip))]
[TrackBindingType(typeof(TMP_Text))]
public sealed class CaptionTextTrack : TrackAsset
{
    [Tooltip("The text's alpha follows the clip weight (use the clip's ease in / ease out as the fade).")] public bool fade;

    public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
    {
        var playable = ScriptPlayable<CaptionTextMixer>.Create(graph, inputCount);
        playable.GetBehaviour().fade = fade;
        return playable;
    }
}

public sealed class CaptionTextBehaviour : PlayableBehaviour
{
    public string text;
}

public sealed class CaptionTextMixer : PlayableBehaviour
{
    public bool fade;
    TMP_Text target;

    public override void ProcessFrame(Playable playable, FrameData info, object playerData)
    {
        target = playerData as TMP_Text;
        if (target == null) return;
        CaptionTextBehaviour active = null;
        float best = 0f;
        int count = playable.GetInputCount();
        for (int i = 0; i < count; i++)
        {
            float weight = playable.GetInputWeight(i);
            if (weight <= best) continue;
            best = weight;
            active = ((ScriptPlayable<CaptionTextBehaviour>)playable.GetInput(i)).GetBehaviour();
        }
        string s = active != null && best > 0.001f ? active.text : "";
        if (target.text != s) target.text = s;
        float a = fade ? Mathf.Clamp01(best) : (s.Length > 0 ? 1f : 0f);
        if (!Mathf.Approximately(target.alpha, a)) target.alpha = a;
    }

    public override void OnPlayableDestroy(Playable playable)
    {
        if (target != null) target.text = "";
    }
}
