using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
public static class BuildPostOffice {
 [Serializable] public class Palette { public Swatch[] materials; }
 [Serializable] public class Swatch { public string name; public float r,g,b,roughness,metallic; }
 [MenuItem("Post Office/Rebuild Scene")]
 public static void Build() {
  try {
   string data="Assets/PostOffice";
   Directory.CreateDirectory(data+"/Materials");Directory.CreateDirectory(data+"/Prefabs");Directory.CreateDirectory(data+"/Scenes");
   AssetDatabase.Refresh();
   var palette=JsonUtility.FromJson<Palette>(File.ReadAllText(data+"/materials.json"));
   var shader=Shader.Find("Standard"); if(shader==null)throw new Exception("Standard shader unavailable");
   string path=data+"/Models/PostOffice_Interior.fbx";
   var importer=(ModelImporter)AssetImporter.GetAtPath(path);
   importer.globalScale=1;importer.useFileScale=true;importer.importCameras=false;importer.importLights=false;importer.importAnimation=false;
   importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
   importer.isReadable=false;
   foreach(var s in palette.materials) {
    string mp=data+"/Materials/"+s.name+".mat";
    var m=AssetDatabase.LoadAssetAtPath<Material>(mp);
    if(m==null){m=new Material(shader);AssetDatabase.CreateAsset(m,mp);}
    m.color=new Color(s.r,s.g,s.b,1);m.SetFloat("_Glossiness",1-s.roughness);m.SetFloat("_Metallic",s.metallic);
    if(s.name=="CRT_Glass"){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",new Color(s.r,s.g,s.b)*.25f);}
    EditorUtility.SetDirty(m);
    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),s.name),m);
   }
   importer.SaveAndReimport();AssetDatabase.SaveAssets();
   EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
   var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
   if(!model)throw new Exception("FBX failed to import");
   var root=(GameObject)PrefabUtility.InstantiatePrefab(model);root.name="PostOffice_Interior";
   var renderers=root.GetComponentsInChildren<MeshRenderer>();
   var filters=root.GetComponentsInChildren<MeshFilter>();
   if(filters.Length<600)throw new Exception("Scene mesh count unexpectedly low");
   if(renderers.Any(r=>r.sharedMaterials.Any(m=>m==null || m.shader!=shader)))throw new Exception("Missing or incorrect material");
   foreach(var r in renderers) {
    if(r.sharedMaterials.Any(m=>!AssetDatabase.GetAssetPath(m).StartsWith(data+"/Materials/")))throw new Exception("Unmapped material on "+r.name);
    GameObjectUtility.SetStaticEditorFlags(r.gameObject,StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccluderStatic|StaticEditorFlags.OccludeeStatic);
    string n=r.name;
    if(n=="Back_wall"||n=="Left_wall"||n=="Diorama_plinth"||n.StartsWith("Desktop")||n.StartsWith("Counter_body")||n.StartsWith("Cabinet_lower")||n.StartsWith("Carton")||n.StartsWith("Cooler_body"))r.gameObject.AddComponent<BoxCollider>();
   }
   var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
   if(Mathf.Abs(bounds.size.x-8.4f)>.25f || Mathf.Abs(bounds.size.z-6.5f)>.25f)throw new Exception("Unexpected model footprint "+bounds.size);
   var transforms=root.GetComponentsInChildren<Transform>();
   var pos=transforms.First(t=>t.name=="View_Hero_Position").position;
   var target=transforms.First(t=>t.name=="View_Hero_Target").position;
   PrefabUtility.SaveAsPrefabAsset(root,data+"/Prefabs/PostOffice_Interior.prefab");
   var cam=new GameObject("Camera_Hero").AddComponent<Camera>();cam.tag="MainCamera";cam.transform.position=pos;cam.transform.LookAt(target);cam.orthographic=true;cam.orthographicSize=6.4f;cam.nearClipPlane=.1f;cam.farClipPlane=80;cam.backgroundColor=new Color(.25f,.29f,.30f);cam.clearFlags=CameraClearFlags.SolidColor;cam.allowHDR=true;cam.allowMSAA=true;
   Light key=new GameObject("Warm_Key").AddComponent<Light>();key.type=LightType.Directional;key.transform.position=pos+Vector3.up*7;key.transform.LookAt(target);key.color=new Color(1,.88f,.73f);key.intensity=1.2f;key.shadows=LightShadows.Soft;key.shadowStrength=.85f;key.shadowBias=.025f;key.shadowNormalBias=.15f;
   Light fill=new GameObject("Cool_Fill").AddComponent<Light>();fill.type=LightType.Directional;fill.transform.rotation=Quaternion.Euler(42,135,0);fill.color=new Color(.67f,.79f,1);fill.intensity=.4f;fill.shadows=LightShadows.None;
   RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.47f,.50f,.53f);RenderSettings.ambientEquatorColor=new Color(.36f,.34f,.29f);RenderSettings.ambientGroundColor=new Color(.18f,.17f,.15f);RenderSettings.sun=key;
   QualitySettings.shadows=ShadowQuality.All;QualitySettings.shadowResolution=ShadowResolution.VeryHigh;QualitySettings.shadowDistance=40;QualitySettings.shadowCascades=4;QualitySettings.antiAliasing=4;
   Lightmapping.giWorkflowMode=Lightmapping.GIWorkflowMode.OnDemand;
   EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),data+"/Scenes/PostOffice_Interior.unity");
   EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(data+"/Scenes/PostOffice_Interior.unity",true)};
   string report=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Reports"));
   string preview=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Previews"));
   long tris=filters.Sum(f=>(long)f.sharedMesh.triangles.Length/3);
   File.WriteAllText(report+"/unity_scene_validation.json","{\"status\":\"passed\",\"unity\":\""+Application.unityVersion+"\",\"mesh_objects\":"+filters.Length+",\"triangles\":"+tris+",\"materials\":"+palette.materials.Length+",\"colliders\":"+root.GetComponentsInChildren<Collider>().Length+",\"bounds\":\""+bounds.size+"\"}");
   var rt=new RenderTexture(1600,1400,24);rt.antiAliasing=4;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
   var image=new Texture2D(1600,1400,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1600,1400),0,0);image.Apply();File.WriteAllBytes(preview+"/PostOffice_Unity.png",image.EncodeToPNG());
   cam.targetTexture=null;RenderTexture.active=null;UnityEngine.Object.DestroyImmediate(image);rt.Release();UnityEngine.Object.DestroyImmediate(rt);
   AssetDatabase.ExportPackage("Assets/PostOffice",Path.GetFullPath(Path.Combine(Application.dataPath,"../../Exports/PostOffice_Unity64.unitypackage")),ExportPackageOptions.Recurse|ExportPackageOptions.IncludeDependencies);
   Selection.activeGameObject=root;
   Debug.Log("POST_OFFICE_UNITY_VALIDATION_PASSED "+bounds.size);
   if(Application.isBatchMode)EditorApplication.Exit(0);
   else EditorApplication.delayCall+=()=>{var view=EditorWindow.GetWindow<SceneView>();view.LookAt(target,cam.transform.rotation,11);};
  } catch(Exception ex) { Debug.LogException(ex);if(Application.isBatchMode)EditorApplication.Exit(1); }
 }
 public static void Open() {
  EditorSceneManager.OpenScene("Assets/PostOffice/Scenes/PostOffice_Interior.unity");
  var cam=Camera.main;
  Selection.activeGameObject=GameObject.Find("PostOffice_Interior");
  EditorApplication.delayCall+=()=>{var v=EditorWindow.GetWindow<SceneView>();v.LookAt(new Vector3(0,1,0),cam.transform.rotation,11);};
 }
}

