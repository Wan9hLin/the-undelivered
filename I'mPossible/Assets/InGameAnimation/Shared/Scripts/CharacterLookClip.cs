// One look on a CharacterLookTrack (docs/21_face_pipeline.md §10, 2026-11-08): while the clip is active the bound
// CharacterLookAt looks at the target (empty: the main camera, the player) by weight; the clip's ease in and out blend
// it in and out.
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

[System.Serializable]
public sealed class CharacterLookClip : PlayableAsset, ITimelineClipAsset
{
    [Tooltip("What to look at. Empty: the main camera (the player).")] public ExposedReference<Transform> target;
    [Range(0, 1)] public float weight = 1f;

    public ClipCaps clipCaps => ClipCaps.Blending;

    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
    {
        var playable = ScriptPlayable<CharacterLookBehaviour>.Create(graph);
        var behaviour = playable.GetBehaviour();
        behaviour.target = target.Resolve(graph.GetResolver());
        behaviour.weight = weight;
        return playable;
    }
}

public sealed class CharacterLookBehaviour : PlayableBehaviour
{
    public Transform target;
    public float weight = 1f;
}
