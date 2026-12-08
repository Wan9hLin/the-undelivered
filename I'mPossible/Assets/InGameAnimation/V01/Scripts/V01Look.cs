// V01 in the real room: what is switched off in the scene while V01 runs (team objects that belong to other moments of the
// game, and the other cutscene's root). Nothing of the team's is changed on disk: Apply(true) switches the listed objects
// off and remembers how they were, Apply(false) puts them back. The editor tools call Apply(true) before sampling and
// reload the scene afterwards; in Play, OnEnable / OnDisable do it.
using UnityEngine;

public sealed class V01Look : MonoBehaviour
{
    public GameObject[] hide;
    bool[] was; bool applied;

    public void Apply(bool on)
    {
        if (hide == null || on == applied) return;
        if (on) { was = new bool[hide.Length]; for (int i = 0; i < hide.Length; i++) if (hide[i] != null) { was[i] = hide[i].activeSelf; hide[i].SetActive(false); } }
        else if (was != null) for (int i = 0; i < hide.Length; i++) if (hide[i] != null) hide[i].SetActive(was[i]);
        applied = on;
    }

    void OnEnable() { if (Application.isPlaying) Apply(true); }
    void OnDisable() { if (Application.isPlaying) Apply(false); }
}
