// Timeline track for faces (docs/21_face_pipeline.md, 2026-11-08). Bind it to a CharacterFaceDriver and lay
// CharacterFaceClip states end to end, for example "Neutral, talking" then "Smile". Only in Play mode: the driver
// itself runs only in Play mode, and setting its fields while scrubbing in Edit mode would change the scene.
// Outside every clip the face goes back to the expression it had when the Timeline started and stops talking.
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

[TrackColor(0.93f, 0.55f, 0.68f)]
[TrackClipType(typeof(CharacterFaceClip))]
[TrackBindingType(typeof(CharacterFaceDriver))]
public sealed class CharacterFaceTrack : TrackAsset
{
    public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
    {
        return ScriptPlayable<CharacterFaceMixer>.Create(graph, inputCount);
    }
}

public sealed class CharacterFaceMixer : PlayableBehaviour
{
    CharacterFaceDriver driver;
    CharacterFaceExpression startExpression;
    float startIntensity = 1f;
    bool captured;

    public override void ProcessFrame(Playable playable, FrameData info, object playerData)
    {
        if (!Application.isPlaying) return;
        driver = playerData as CharacterFaceDriver;
        if (driver == null) return;
        if (!captured)
        {
            startExpression = driver.expression;
            startIntensity = driver.intensity;
            captured = true;
        }

        CharacterFaceBehaviour active = null;
        float best = 0f;
        int count = playable.GetInputCount();
        for (int i = 0; i < count; i++)
        {
            float weight = playable.GetInputWeight(i);
            if (weight <= best) continue;
            best = weight;
            active = ((ScriptPlayable<CharacterFaceBehaviour>)playable.GetInput(i)).GetBehaviour();
        }

        if (active == null)
        {
            driver.expression = startExpression;
            driver.intensity = startIntensity;
            driver.talking = false;
            return;
        }
        if (active.expression != null)
        {
            driver.expression = active.expression;
            driver.intensity = active.intensity;
        }
        driver.talking = active.talking;
    }

    public override void OnPlayableDestroy(Playable playable)
    {
        if (!captured || driver == null) return;
        driver.expression = startExpression;
        driver.intensity = startIntensity;
        driver.talking = false;
    }
}
