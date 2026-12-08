// Timeline track for looking (docs/21_face_pipeline.md §10, 2026-11-08). Bind it to a CharacterLookAt and lay
// CharacterLookClip clips where the character should look at the target; the clips' ease in and out are how fast the
// head and the eyes turn there and back. Outside every clip the weight goes back to what it was when the Timeline
// started (0 in letter01: the clip's own head). Only in Play mode, like the face track: CharacterLookAt works in
// LateUpdate, and setting its fields while scrubbing in Edit mode would change the scene.
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

[TrackColor(0.45f, 0.75f, 0.95f)]
[TrackClipType(typeof(CharacterLookClip))]
[TrackBindingType(typeof(CharacterLookAt))]
public sealed class CharacterLookTrack : TrackAsset
{
    public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
    {
        return ScriptPlayable<CharacterLookMixer>.Create(graph, inputCount);
    }
}

public sealed class CharacterLookMixer : PlayableBehaviour
{
    CharacterLookAt look;
    float startWeight;
    Transform startTarget;
    bool captured;

    public override void ProcessFrame(Playable playable, FrameData info, object playerData)
    {
        if (!Application.isPlaying) return;
        look = playerData as CharacterLookAt;
        if (look == null) return;
        if (!captured) { startWeight = look.weight; startTarget = look.target; captured = true; }

        float sum = 0f, best = 0f;
        CharacterLookBehaviour active = null;
        int count = playable.GetInputCount();
        for (int i = 0; i < count; i++)
        {
            float weight = playable.GetInputWeight(i);
            if (weight <= 0f) continue;
            var behaviour = ((ScriptPlayable<CharacterLookBehaviour>)playable.GetInput(i)).GetBehaviour();
            sum += weight * behaviour.weight;
            if (weight > best) { best = weight; active = behaviour; }
        }
        if (active == null) { look.weight = startWeight; look.target = startTarget; return; }
        look.weight = Mathf.Clamp01(sum);
        look.target = active.target != null ? active.target : startTarget;
    }

    public override void OnPlayableDestroy(Playable playable)
    {
        if (!captured || look == null) return;
        look.weight = startWeight;
        look.target = startTarget;
    }
}
