// A named set of the Humanoid avatar settings that decide how other clips (Synty, Mixamo) play on a character: the
// muscle limits that differ from Unity's defaults, and the twist, stretch and feet values (docs/20 §00-12, user
// 2026-11-10: "Emilia's rigging stays Emilia's; other characters get their own, saved separately, so that each new
// NPC can use Emilia's, OfficeWorker_1's or a new one"). Assets: Assets/02_Characters/_shared/RigProfiles/RP_<Name>.
// CharacterNpcSetup applies the profile named in the NPC's recipe (unity.rig_profile, default Emilia) when it builds
// the NPC's avatar; CharacterRigProfiles (Editor) captures, applies and describes them. Bones are the same Mixamo rig
// on every character, so only the limits travel; each character keeps its own bone lengths and reference pose.
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "ImPossible/Character Rig Profile", fileName = "RP_New")]
public class CharacterRigProfile : ScriptableObject
{
    [System.Serializable]
    public class Limit
    {
        public string humanName;            // Unity's human bone name, e.g. "LeftUpperArm"
        public Vector3 min, max, center;    // degrees per muscle axis: x twist, y front-back, z down-up (arms)
    }

    [TextArea(3, 10)] public string notes;
    public float upperArmTwist = 0.5f, lowerArmTwist = 0.5f, upperLegTwist = 0.5f, lowerLegTwist = 0.5f;
    public float armStretch = 0.05f, legStretch = 0.05f, feetSpacing = 0f;
    public bool hasTranslationDoF;
    public List<Limit> limits = new List<Limit>();   // human bones not listed keep Unity's default limits
}
