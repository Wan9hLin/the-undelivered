// Anim02, the S10 epilogue as an in-game animation (ImPossible-Characters/docs/shots/anim02.md, 2026-11-26).
// On the Anim02 root. While the root is on (Anim02Bridge switches it on for the length of the ending):
// the team's desk things that its S10 flow keeps moving underneath are not drawn. These are the letters and the four
// stamps under "S1 Opening" (the flow makes letters at run time, so they are looked up again every frame) and the
// letters the flow drops into the fifth basket. Anim02 shows its own instead: Bodhi's hands with their letter and
// stamp, still copies of the other stamps, its own pile and the envelope the hands put into the basket.
// Only Renderer.forceRenderingOff is touched, and it is put back when the root goes off, so the team's objects,
// colliders and scripts keep working underneath. No team file is changed.
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent, DefaultExecutionOrder(900)]
public sealed class Anim02Stage : MonoBehaviour
{
    [Tooltip("The team's \"S1 Opening\": its direct children whose name holds one of nameParts are not drawn")]
    public Transform searchRoot;
    public string[] nameParts = { "Letter", "Envelope", "Stamp" };
    [Tooltip("Other team objects that are not drawn (the letters the S10 flow shows in the fifth basket)")]
    public GameObject[] hide = new GameObject[0];
    [Tooltip("While this object of ours is on (Emilia's bag, Worth Delivering only) ...")]
    public GameObject whenOn;
    [Tooltip("... these team objects are not drawn (the book stack that lies where the bag is put)")]
    public GameObject[] hideWhenOn = new GameObject[0];

    readonly Dictionary<Renderer, bool> was = new Dictionary<Renderer, bool>();
    readonly List<Renderer> found = new List<Renderer>();

    void OnEnable() { Apply(); }
    void LateUpdate() { Apply(); }
    void OnDisable() { Restore(); }

    /// <summary>Also called by the Edit-mode pictures (Anim02GameBuild.Sheet), which then call Restore().</summary>
    public void Apply()
    {
        if (searchRoot != null)
            foreach (Transform child in searchRoot)
            {
                bool match = false;
                foreach (var part in nameParts) if (child.name.Contains(part)) { match = true; break; }
                if (match) Hide(child);
            }
        foreach (var go in hide) if (go != null) Hide(go.transform);
        bool on = whenOn != null && whenOn.activeInHierarchy;
        foreach (var go in hideWhenOn)
        {
            if (go == null) continue;
            if (on) Hide(go.transform); else Show(go.transform);
        }
    }

    void Show(Transform t)
    {
        t.GetComponentsInChildren(true, found);
        foreach (var r in found)
        {
            bool before;
            if (!was.TryGetValue(r, out before)) continue;
            r.forceRenderingOff = before;
            was.Remove(r);
        }
    }

    void Hide(Transform t)
    {
        t.GetComponentsInChildren(true, found);
        foreach (var r in found)
        {
            if (!was.ContainsKey(r)) was.Add(r, r.forceRenderingOff);
            if (!r.forceRenderingOff) r.forceRenderingOff = true;
        }
    }

    public void Restore()
    {
        foreach (var w in was) if (w.Key != null) w.Key.forceRenderingOff = w.Value;
        was.Clear();
    }
}
