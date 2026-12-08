using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using PostOfficeDemo;

[InitializeOnLoad]
public static class InstallWalkingDog {
    [Serializable] public class Palette { public Swatch[] materials; }
    [Serializable] public class Swatch { public string name; public float r,g,b,roughness,metallic; }
    const string AssetRoot="Assets/PostOffice/Dog";
    const string ProbeKey="PostOffice.Dog.PlayProbe";
    static string Reports => Path.GetFullPath(Path.Combine(Application.dataPath,"../../Reports/Dog"));
    static string Previews => Path.GetFullPath(Path.Combine(Application.dataPath,"../../Previews/Dog"));
    static double began;
    static Vector3 initialPosition;
    static Quaternion initialLeg,initialTail;
    static float maxMovement,maxLeg,maxTail,maxTime;
    static DogWalker walker;
    static Transform leg,tail;
    static InstallWalkingDog() {
        EditorApplication.update += PollRequest;
        EditorApplication.playModeStateChanged += OnPlayState;
    }
    static void PollRequest() {
        string stop=Path.Combine(Reports,"stop.request"); if(File.Exists(stop)){File.Delete(stop);EditorApplication.isPlaying=false;return;}
        if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        string request=Path.Combine(Reports,"install.request");
        if(!File.Exists(request))return;
        if(EditorSceneManager.GetActiveScene().path!="Assets/PostOffice/Scenes/PostOffice_Interior.unity")return;
        File.Delete(request);
        try { Install(); } catch(Exception ex) {
            File.WriteAllText(Path.Combine(Reports,"unity_install_error.txt"),ex.ToString());Debug.LogException(ex);
        }
    }
    [MenuItem("Post Office/Add or Update Walking Dog")]
    public static void Install() {
        string scenePath="Assets/PostOffice/Scenes/PostOffice_Interior.unity";
        if(EditorSceneManager.GetActiveScene().path!=scenePath) throw new Exception("Open the PostOffice_Interior scene before installing the dog; other scenes were left unchanged.");
        Directory.CreateDirectory(Reports);Directory.CreateDirectory(Previews);
        var backup="Assets/PostOffice/Scenes/Backups";Directory.CreateDirectory(backup);
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),backup+"/PostOffice_BeforeDog_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);
        foreach(var dir in new[]{"Materials","Animations","Prefabs"})Directory.CreateDirectory(AssetRoot+"/"+dir);
        AssetDatabase.Refresh();
        var importer=AssetImporter.GetAtPath(AssetRoot+"/Models/Postal_Corgi_Walk.fbx") as ModelImporter;
        if(importer==null)throw new Exception("Dog FBX missing");
        importer.importAnimation=true;importer.animationType=ModelImporterAnimationType.Generic;importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importCameras=false;importer.importLights=false;importer.globalScale=1;importer.useFileScale=true;
        importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
        var palette=JsonUtility.FromJson<Palette>(File.ReadAllText(AssetRoot+"/dog_materials.json"));
        foreach(var s in palette.materials){
            string path=AssetRoot+"/Materials/"+s.name+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!material){material=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(material,path);}
            material.color=new Color(s.r,s.g,s.b);material.SetFloat("_Glossiness",1-s.roughness);material.SetFloat("_Metallic",s.metallic);EditorUtility.SetDirty(material);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),s.name),material);
        }
        importer.SaveAndReimport();
        var clips=importer.defaultClipAnimations;
        if(clips.Length==0)throw new Exception("No FBX animation take found");
        foreach(var c in clips){c.name="Dog_Walk";c.loopTime=true;c.loopPose=true;c.lockRootRotation=true;c.lockRootHeightY=true;c.lockRootPositionXZ=true;c.keepOriginalPositionY=true;}
        importer.clipAnimations=clips;importer.SaveAndReimport();
        var imported=AssetDatabase.LoadAllAssetsAtPath(AssetRoot+"/Models/Postal_Corgi_Walk.fbx").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
        string clipPath=AssetRoot+"/Animations/Dog_Walk.anim";
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if(!clip){clip=UnityEngine.Object.Instantiate(imported);clip.name="Dog_Walk";AssetDatabase.CreateAsset(clip,clipPath);}
        else {EditorUtility.CopySerialized(imported,clip);clip.name="Dog_Walk";EditorUtility.SetDirty(clip);}
        var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=true;settings.loopBlend=true;AnimationUtility.SetAnimationClipSettings(clip,settings);
        string controllerPath=AssetRoot+"/Animations/Dog_Walk.controller";
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if(!controller)controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        var sm=controller.layers[0].stateMachine;
        var state=sm.states.Select(s=>s.state).FirstOrDefault(s=>s.name=="Walk") ?? sm.AddState("Walk");state.motion=clip;sm.defaultState=state;
        var old=GameObject.Find("Walking_Dog");if(old)UnityEngine.Object.DestroyImmediate(old);
        var root=new GameObject("Walking_Dog");
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(AssetRoot+"/Models/Postal_Corgi_Walk.fbx");
        var orientation=new GameObject("Dog_Orientation");orientation.transform.SetParent(root.transform,false);
        var visual=(GameObject)PrefabUtility.InstantiatePrefab(model,orientation.transform);visual.name="Postal_Corgi_Visual";
        var ts=visual.GetComponentsInChildren<Transform>();
        var forward=ts.First(t=>t.name=="Dog_Forward").position-ts.First(t=>t.name=="Dog_Origin").position;
        clip.SampleAnimation(visual,0);
        var anatomicalForward=ts.First(t=>t.name=="Head").position-ts.First(t=>t.name=="Body").position;anatomicalForward.y=0;
        orientation.transform.localRotation=Quaternion.FromToRotation(anatomicalForward.normalized,Vector3.forward);orientation.transform.localScale=Vector3.one*.82f;
        var animator=visual.GetComponent<Animator>() ?? visual.AddComponent<Animator>();
        animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        if(!animator.avatar || !animator.avatar.isValid)throw new Exception("Invalid Generic avatar");
        var skin=visual.GetComponentInChildren<SkinnedMeshRenderer>();
        if(!skin || skin.bones.Length<10)throw new Exception("Skin/bones missing");
        skin.updateWhenOffscreen=true;
        if(skin.sharedMaterials.Any(m=>!m || !AssetDatabase.GetAssetPath(m).StartsWith(AssetRoot+"/Materials/")))throw new Exception("Unmapped dog material");
        var environment=GameObject.Find("PostOffice_Interior");var sceneTransforms=environment.GetComponentsInChildren<Transform>();
        var plinth=sceneTransforms.First(t=>t.name=="Diorama_plinth");
        var origin=new Vector3(plinth.position.x,0,plinth.position.z);
        var left=sceneTransforms.First(t=>t.name=="Left_wall").position-origin;left.y=0;
        var rear=sceneTransforms.First(t=>t.name=="Back_wall").position-origin;rear.y=0;
        var sourceX=-left.normalized;var sourceY=rear.normalized;
        var floor=sceneTransforms.First(t=>t.name.StartsWith("Terrazzo_tile")).GetComponent<Renderer>().bounds.max.y;
        var route=root.AddComponent<DogWalker>();route.animator=animator;route.speed=.30f;route.turnSeconds=1.1f;
        route.pointA=origin+sourceX*(-.95f)+sourceY*(-.60f)+Vector3.up*(floor+.005f);
        route.pointB=origin+sourceX*(-.95f)+sourceY*(.25f)+Vector3.up*(floor+.005f);
        root.transform.position=route.pointA;root.transform.rotation=Quaternion.LookRotation(route.pointB-route.pointA);
        var capsule=root.AddComponent<CapsuleCollider>();capsule.height=.78f;capsule.radius=.20f;capsule.center=new Vector3(0,.39f,0);
        var body=root.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
        Physics.SyncTransforms();
        float total=2*(Vector3.Distance(route.pointA,route.pointB)/route.speed+route.turnSeconds);
        for(int i=0;i<=80;i++){
            route.Evaluate(total*i/80,out var position,out var rotation,out _);
            var collisions=Physics.OverlapBox(position+Vector3.up*.43f,new Vector3(.205f,.42f,.62f),rotation);
            if(collisions.Any(c=>c.transform.IsChildOf(environment.transform) && c.name!="Diorama_plinth"))throw new Exception("Dog route intersects furniture at sample "+i);
        }
        PrefabUtility.SaveAsPrefabAsset(root,AssetRoot+"/Prefabs/Walking_Postal_Corgi.prefab");
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        var legBone=ts.First(t=>t.name=="Front_L_Upper");
        clip.SampleAnimation(visual,0);var rotation0=legBone.localRotation;clip.SampleAnimation(visual,.2f);
        float poseDelta=Quaternion.Angle(rotation0,legBone.localRotation);
        if(poseDelta<5)throw new Exception("Imported clip does not move the front leg");
        var facing=ts.First(t=>t.name=="Head").position-ts.First(t=>t.name=="Body").position;facing.y=0;
        if(Vector3.Dot(facing.normalized,root.transform.forward)<.9f)throw new Exception("Dog faces away from travel direction");
        clip.SampleAnimation(visual,0);
        var vertices=new Mesh();skin.BakeMesh(vertices);var p0=vertices.vertices;
        clip.SampleAnimation(visual,clip.length);skin.BakeMesh(vertices);var p1=vertices.vertices;
        float loopError=p0.Zip(p1,(a,b)=>Vector3.Distance(a,b)).Max();UnityEngine.Object.DestroyImmediate(vertices);
        if(loopError>.005f)throw new Exception("Animation loop seam exceeds 5mm");
        clip.SampleAnimation(visual,.12f);
        Capture(Camera.main,Path.Combine(Previews,"PostOffice_WithDog_Unity.png"),1600,1400);
        var closeGO=new GameObject("Dog_Inspection_Camera");var close=closeGO.AddComponent<Camera>();close.CopyFrom(Camera.main);
        close.transform.position=root.transform.position-root.transform.forward*2.4f+root.transform.right*2f+Vector3.up*1.25f;
        close.transform.LookAt(root.transform.position+Vector3.up*.43f);close.orthographicSize=.8f;close.nearClipPlane=.05f;
        Capture(close,Path.Combine(Previews,"Dog_Unity_Closeup.png"),1000,1000);UnityEngine.Object.DestroyImmediate(closeGO);
        clip.SampleAnimation(visual,0);
        AssetDatabase.ExportPackage(AssetRoot,Path.GetFullPath(Path.Combine(Application.dataPath,"../../Exports/Dog/Walking_Dog_Unity64.unitypackage")),ExportPackageOptions.Recurse|ExportPackageOptions.IncludeDependencies);
        AssetDatabase.ExportPackage(new[]{"Assets/PostOffice/Models","Assets/PostOffice/Materials","Assets/PostOffice/Scenes/PostOffice_Interior.unity","Assets/PostOffice/Prefabs",AssetRoot},Path.GetFullPath(Path.Combine(Application.dataPath,"../../Exports/PostOffice_Unity64.unitypackage")),ExportPackageOptions.Recurse|ExportPackageOptions.IncludeDependencies);
        File.WriteAllText(Path.Combine(Reports,"unity_dog_import.json"),"{\"status\":\"passed\",\"clip\":\"Dog_Walk\",\"duration_seconds\":"+clip.length.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"skin_bones\":"+skin.bones.Length+",\"loop_vertex_error_m\":"+loopError.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"leg_pose_delta_deg\":"+poseDelta.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"route_collision_samples\":81}");
        Selection.activeGameObject=root;
        SessionState.SetBool(ProbeKey,true);EditorApplication.isPaused=false;EditorApplication.isPlaying=true;
    }
    static void Capture(Camera cam,string path,int width,int height) {
        var old=cam.targetTexture;var oldActive=RenderTexture.active;
        var rt=new RenderTexture(width,height,24){antiAliasing=4};cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
        var tex=new Texture2D(width,height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());
        cam.targetTexture=old;RenderTexture.active=oldActive;UnityEngine.Object.DestroyImmediate(tex);rt.Release();UnityEngine.Object.DestroyImmediate(rt);
    }
    static void OnPlayState(PlayModeStateChange state) {
        if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(ProbeKey,false)) {
            walker=UnityEngine.Object.FindFirstObjectByType<DogWalker>();
            if(!walker)return;
            leg=walker.GetComponentsInChildren<Transform>().First(t=>t.name=="Front_L_Upper");tail=walker.GetComponentsInChildren<Transform>().First(t=>t.name=="Tail");
            initialPosition=walker.transform.position;initialLeg=leg.localRotation;initialTail=tail.localRotation;
            began=EditorApplication.timeSinceStartup;maxMovement=maxLeg=maxTail=maxTime=0;
            EditorApplication.update-=PlayProbe;EditorApplication.update+=PlayProbe;
        }
        if(state==PlayModeStateChange.ExitingPlayMode)EditorApplication.update-=PlayProbe;
    }
    static void PlayProbe() {
        if(!EditorApplication.isPlaying || !walker)return;
        maxMovement=Mathf.Max(maxMovement,Vector3.Distance(initialPosition,walker.transform.position));
        maxLeg=Mathf.Max(maxLeg,Quaternion.Angle(initialLeg,leg.localRotation));maxTail=Mathf.Max(maxTail,Quaternion.Angle(initialTail,tail.localRotation));
        maxTime=Mathf.Max(maxTime,walker.animator.GetCurrentAnimatorStateInfo(0).normalizedTime);
        if(EditorApplication.timeSinceStartup-began<10)return;
        EditorApplication.update-=PlayProbe;SessionState.SetBool(ProbeKey,false);
        bool passed=maxMovement>.5f && maxLeg>10 && maxTail>10 && maxTime>1;
        File.WriteAllText(Path.Combine(Reports,"unity_dog_playmode.json"),"{\"status\":\""+(passed?"passed":"failed")+"\",\"test\":\"10 seconds actual Play Mode\",\"root_displacement_m\":"+maxMovement.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"max_leg_rotation_deg\":"+maxLeg.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"max_tail_rotation_deg\":"+maxTail.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"animator_normalized_time\":"+maxTime.ToString(System.Globalization.CultureInfo.InvariantCulture)+"}");
        Capture(Camera.main,Path.Combine(Previews,"PostOffice_Dog_PlayMode.png"),1600,1400);
        if(passed)Debug.Log("WALKING_DOG_PLAYMODE_VALIDATION_PASSED");else Debug.LogError("Dog play mode validation failed; see Reports/Dog");
    }
}


