// Read-only authoring audit. Run from this Unity project root through unity command eval_file.
// Writes only Library/TownColliderAudit-latest.json; does not save scenes or enter Play Mode.
if(UnityEditor.EditorApplication.isPlaying)throw new Exception("Run the audit in Edit Mode.");
var assetPath="Assets/Prefabs/TownEnviroment.prefab";
var asset=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(assetPath);
if(asset==null)throw new Exception("TownEnviroment prefab is missing.");
System.Func<UnityEngine.Collider,long> triangles=c=>{var m=(c as UnityEngine.MeshCollider);if(m==null||m.sharedMesh==null)return 0;long n=0;for(int i=0;i<m.sharedMesh.subMeshCount;i++)n+=(long)m.sharedMesh.GetIndexCount(i)/3;return n;};
System.Func<UnityEngine.GameObject,object> counts=g=>{
 var cs=g.GetComponentsInChildren<UnityEngine.Collider>(true);
 System.Func<UnityEngine.Collider,bool> active=c=>{if(!c.enabled)return false;var t=c.transform;while(t!=null){if(!t.gameObject.activeSelf)return false;if(t==g.transform)break;t=t.parent;}return true;};
 System.Func<UnityEngine.Collider,string> group=c=>{var t=c.transform;while(t.parent!=null&&t.parent!=g.transform&&t.parent.name!="Environment")t=t.parent;return t.name;};
 return new{components=cs.Length,enabled=cs.Count(c=>c.enabled),effective=cs.Count(active),meshTriangleInstances=cs.Sum(triangles),effectiveMeshTriangleInstances=cs.Where(active).Sum(triangles),types=cs.GroupBy(c=>c.GetType().Name).Select(x=>new{type=x.Key,total=x.Count(),effective=x.Count(active)}).ToArray(),groups=cs.GroupBy(group).Select(x=>new{name=x.Key,total=x.Count(),effective=x.Count(active)}).ToArray()};
};
var sourceBuildings=asset.transform.Find("Environment/Buildings");
var scenes=new System.Collections.Generic.List<object>();
foreach(var sp in new[]{"Assets/Scenes/CompactDistrict_dev.unity","Assets/Scenes/FPS-dev.unity","Assets/Scenes/TownArt3.unity","Assets/Scenes/SeashoreArt 1.unity"}){
 var s=UnityEditor.SceneManagement.EditorSceneManager.OpenPreviewScene(sp);
 try{
 var town=s.GetRootGameObjects().FirstOrDefault(g=>UnityEditor.PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(g)==assetPath);
 if(town==null){scenes.Add(new{scene=sp,error="No root Town instance found; inspect hierarchy manually."});continue;}
 var bs=town.transform.Find("Environment/Buildings");var collision=town.transform.Find("Collision/Buildings");var placement=new System.Collections.Generic.List<object>();
 if(collision!=null&&bs!=null)foreach(UnityEngine.Transform g in collision){
  int ix;if(!g.name.StartsWith("Building_")||!int.TryParse(g.name.Substring(9),out ix)||ix>=sourceBuildings.childCount)continue;
  var source=bs.Cast<UnityEngine.Transform>().FirstOrDefault(t=>UnityEditor.PrefabUtility.GetCorrespondingObjectFromSource(t)==sourceBuildings.GetChild(ix));float error=0;
  if(source!=null){var m=source.worldToLocalMatrix*g.localToWorldMatrix;for(int j=0;j<16;j++)error=Math.Max(error,Math.Abs(m[j]-UnityEngine.Matrix4x4.identity[j]));}
  bool expected=source!=null&&source.gameObject.activeInHierarchy;
  placement.Add(new{group=g.name,source=source!=null?source.name:null,matrixError=error,activationMatches=expected==g.gameObject.activeInHierarchy,needsReview=(source==null&&g.gameObject.activeInHierarchy)||error>.0001f||expected!=g.gameObject.activeInHierarchy});
 }
 var targetRoot=s.GetRootGameObjects().FirstOrDefault(g=>UnityEditor.PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(g)=="Assets/Prefabs/TargetBuildings.prefab");scenes.Add(new{scene=sp,counts=counts(town),buildingMeshColliders=town.transform.Find("Environment/Buildings").GetComponentsInChildren<UnityEngine.MeshCollider>(true).Length,targetBuildings=targetRoot!=null?counts(targetRoot):null,targetBuildingMeshColliders=targetRoot!=null?targetRoot.GetComponentsInChildren<UnityEngine.MeshCollider>(true).Length:0,placement});
 }finally{UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(s);}
}
var targetAsset=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/TargetBuildings.prefab");var report=new{targetBuildingsPrefab=targetAsset!=null?counts(targetAsset):null,buildingMeshColliders=asset.transform.Find("Environment/Buildings").GetComponentsInChildren<UnityEngine.MeshCollider>(true).Length,unityVersion=UnityEngine.Application.unityVersion,timestampUtc=DateTime.UtcNow.ToString("O"),prefab=counts(asset),scenes};
System.IO.File.WriteAllText("Library/TownColliderAudit-latest.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));
return report;