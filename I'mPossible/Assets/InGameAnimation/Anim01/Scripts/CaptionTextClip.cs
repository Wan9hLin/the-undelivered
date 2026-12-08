using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

// Keep this serialized PlayableAsset in a matching file so Timeline clips have a
// valid MonoScript reference in both the Editor and player builds.
[System.Serializable]
public sealed class CaptionTextClip : PlayableAsset, ITimelineClipAsset
{
    [TextArea(1, 2)] public string text;

    public ClipCaps clipCaps => ClipCaps.Blending;

    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
    {
        var playable = ScriptPlayable<CaptionTextBehaviour>.Create(graph);
        playable.GetBehaviour().text = text;
        return playable;
    }
}
