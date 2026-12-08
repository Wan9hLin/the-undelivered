// V01 in the real room: the closed smile eyes (^ ^). The baked clip switches the arc mesh (Emilia_SmileEyes) on and off,
// but in CharacterTest CharacterFacial52 also stops drawing the lashes and paints the upper lids and eyeballs in flat skin
// colour while the arcs show; that part is not in a clip, so in r7b the closed lids and lashes showed under the arcs
// ("two faces over each other", user 11-13 22:50). This does the same as CharacterFacial52.ApplySmileEyes, keyed on the
// arc renderer the clip drives: after the animation (LateUpdate, also in Edit mode) and from the editor tools (Apply).
// Emilia's own CharacterFacial52 stays off (it would rewrite the baked face keys).
using UnityEngine;

[ExecuteAlways]
public sealed class V01SmileEyes : MonoBehaviour
{
    public Renderer arcs;
    public Renderer[] hide;      // lashes
    public Renderer[] skin;      // upper lids, sclera, iris, highlights
    public Color skinColor = new Color(0.9918f, 0.7355f, 0.5619f, 1f);
    public float skinShade = 0.06f;
    MaterialPropertyBlock block; int state = -1;

    public void Apply()
    {
        bool on = arcs != null && arcs.enabled && arcs.gameObject.activeInHierarchy;
        if ((on ? 1 : 0) == state) return;
        Set(on); state = on ? 1 : 0;
    }

    void Set(bool on)
    {
        if (hide != null) foreach (var r in hide) if (r) r.forceRenderingOff = on;
        if (block == null) block = new MaterialPropertyBlock();
        if (skin != null) foreach (var r in skin)
        {
            if (!r) continue;
            r.GetPropertyBlock(block);
            float off = block.GetFloat("_FaceOff");
            block.Clear(); block.SetFloat("_FaceOff", off);
            if (on) { block.SetTexture("_MainTex", Texture2D.whiteTexture); block.SetColor("_Color", skinColor); block.SetFloat("_ShadeStrength", skinShade); block.SetColor("_EmissionColor", Color.black); }
            r.SetPropertyBlock(block);
        }
    }

    void LateUpdate() { Apply(); }
    void OnDisable() { Set(false); state = -1; }
}
