// The new characters' outline follower (docs/18 decision 5, 2026-11-06): the user's previous FelixOldOutlineFollow
// with only its class name changed. On the outline renderer (CharacterOutlineBuilder's copy of the body mesh, same
// blend shape order): each frame it copies the body's blend shape weights and its enabled state.
using UnityEngine;
[DefaultExecutionOrder(10000)]
public sealed class CharacterOutlineFollow:MonoBehaviour {
 public SkinnedMeshRenderer source; SkinnedMeshRenderer target;
 void Awake(){target=GetComponent<SkinnedMeshRenderer>();}
 void LateUpdate(){if(!source)return;if(!target)target=GetComponent<SkinnedMeshRenderer>();target.enabled=source.enabled;for(int i=0;i<source.sharedMesh.blendShapeCount;i++)target.SetBlendShapeWeight(i,source.GetBlendShapeWeight(i));}
}
