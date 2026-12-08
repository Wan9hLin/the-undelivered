// Copies named blend shape weights from one renderer to another each frame (2026-11-06). The bag (Emilia_Bag) has its
// own Coat_Off key (11_new_bag.py: the bag and strap re-laid on the shirt) and follows the body's Coat_Off with this,
// so a clip or a Timeline track only keys the body. Put it on the follower (the bag); source = the body renderer.
// With the coat off the character carries no bag (user, 2026-11-06, docs/18 decision 15): the follower is switched off
// while the source's hideShape is at hideAt or more (its outline copies the enabled state, CharacterOutlineFollow).
using UnityEngine;
[DefaultExecutionOrder(9000)]
public sealed class CharacterBlendShapeFollow : MonoBehaviour
{
    public SkinnedMeshRenderer source;
    public string[] shapes = { "Coat_Off" };
    public string hideShape = "Coat_Off";
    public float hideAt = 50f;
    SkinnedMeshRenderer target;
    int[] from, to;
    int hide = -1;

    void Awake() { Bind(); }

    void Bind()
    {
        target = GetComponent<SkinnedMeshRenderer>();
        if (!source || !target || !source.sharedMesh || !target.sharedMesh) return;
        from = new int[shapes.Length]; to = new int[shapes.Length];
        for (int i = 0; i < shapes.Length; i++)
        {
            from[i] = source.sharedMesh.GetBlendShapeIndex(shapes[i]);
            to[i] = target.sharedMesh.GetBlendShapeIndex(shapes[i]);
        }
        hide = string.IsNullOrEmpty(hideShape) ? -1 : source.sharedMesh.GetBlendShapeIndex(hideShape);
    }

    void LateUpdate()
    {
        if (from == null || !target) Bind();
        if (from == null) return;
        for (int i = 0; i < from.Length; i++)
            if (from[i] >= 0 && to[i] >= 0) target.SetBlendShapeWeight(to[i], source.GetBlendShapeWeight(from[i]));
        if (hide >= 0) target.enabled = source.GetBlendShapeWeight(hide) < hideAt;
    }
}
