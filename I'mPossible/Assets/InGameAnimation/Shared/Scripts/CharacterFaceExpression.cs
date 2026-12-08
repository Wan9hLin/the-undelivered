// A face expression for the new characters (docs/21_face_pipeline.md, 2026-11-06): a named mix of CharacterFacial52
// channels (the ARKit 52 names). CharacterFaceDriver switches between these in a 2D-animation style. Channels that are
// not listed stay at 0. Make or update the Emilia set with CharacterFaceShots.SaveExpression so the numbers stay in docs.
using System;
using UnityEngine;

[CreateAssetMenu(menuName = "ImPossible/Face Expression", fileName = "FE_Name_Expression")]
public sealed class CharacterFaceExpression : ScriptableObject
{
    [Serializable] public struct Weight { public string name; [Range(0, 1)] public float value; }

    [Tooltip("Shown in the test panel, for example '미소 Smile'.")] public string displayName;
    public Weight[] weights = new Weight[0];
    [Tooltip("The eyes are closed or nearly closed in this expression, so the auto blink pauses.")] public bool holdBlink;
    [Tooltip("Closed smile eyes (^ ^, docs/21 §3): the arc meshes replace the lashes once the switch is done. Also set eyeBlinkLeft/Right to 1 and holdBlink.")]
    public bool smileEyes;

    public float Get(string channel)
    {
        foreach (var w in weights) if (w.name == channel) return w.value;
        return 0f;
    }
}
