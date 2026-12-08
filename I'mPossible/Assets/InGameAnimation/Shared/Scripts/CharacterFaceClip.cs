// One face state on a CharacterFaceTrack (docs/21_face_pipeline.md, 2026-11-08): while the clip is active the track
// sets the bound CharacterFaceDriver's expression and talking flag. The driver still does the 2D-style switching
// (held steps), blinking and the mouth frames, so clips only say what the face should be, not how to get there.
// Leave expression empty to keep the expression of the clip before (for example a talking clip inside a smile).
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

[System.Serializable]
public sealed class CharacterFaceClip : PlayableAsset, ITimelineClipAsset
{
    [Tooltip("Expression to show. Empty: keep the expression that is already showing.")]
    public CharacterFaceExpression expression;
    [Range(0, 1)] public float intensity = 1f;
    [Tooltip("Flip the mouth frames (text-only dialogue) while this clip is active.")]
    public bool talking;

    public ClipCaps clipCaps => ClipCaps.None;

    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
    {
        var playable = ScriptPlayable<CharacterFaceBehaviour>.Create(graph);
        var behaviour = playable.GetBehaviour();
        behaviour.expression = expression;
        behaviour.intensity = intensity;
        behaviour.talking = talking;
        return playable;
    }
}

public sealed class CharacterFaceBehaviour : PlayableBehaviour
{
    public CharacterFaceExpression expression;
    public float intensity = 1f;
    public bool talking;
}
