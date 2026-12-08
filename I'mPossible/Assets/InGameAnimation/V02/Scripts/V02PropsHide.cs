// V02: the team's top letter and Return stamp are not drawn while V02 runs (hands chat, board V->H-07, 11-14 04:14).
// Bodhi's resting hands in 03, 07 and 09 bring copies of them, where the game's Stop set the stamp down under his right
// hand, while the team's stand at their own place (the stamp 25 cm away), so both would show. No other V02 shot sees that
// part of the desk (V02GameCheck "bodhi"). Only Renderer.forceRenderingOff is touched, as the game arms'
// BodhiFPArms.hideWhileShown does: it is not saved with the scene, and the team's objects, colliders and scripts keep
// working underneath. In Play it follows this object (on with V02's root); in Edit mode V02GameBuild.PoseAt applies it.
using UnityEngine;

public sealed class V02PropsHide : MonoBehaviour
{
    public Renderer[] renderers;
    bool applied;

    public void Apply(bool on)
    {
        if (renderers == null || on == applied) return;
        foreach (var r in renderers) if (r) r.forceRenderingOff = on;
        applied = on;
    }

    void OnEnable() { if (Application.isPlaying) Apply(true); }
    void OnDisable() { Apply(false); }
}
