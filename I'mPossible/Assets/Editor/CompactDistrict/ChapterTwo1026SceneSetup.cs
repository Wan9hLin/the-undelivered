using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using ImPossible.CompactDistrict;
using ImPossible.CompactDistrict.Q1;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImPossible.EditorTools
{
    /// <summary>Prepares shared services and the existing Hub; Q2 world/character references stay user-assigned.</summary>
    public static class ChapterTwo1026SceneSetup
    {
        public const string StreetPath = "Assets/Scenes/CompactDistrict_dev.unity";
        [MenuItem("Tools/ImPossible/CompactDistrict/1026 Prepare Two Stories For Manual Q2 Assignment")]
        public static void PrepareManualStreetBindings()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != StreetPath || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open CompactDistrict_dev in Edit mode.");
            RequireCheckout(scene.path);
            var q1 = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Q1DeliveryController>(true)).Single();
            var hub = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<DistrictDeliveryHub>(true)).Single();
            var controller = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Q2DeliveryController>(true)).SingleOrDefault();
            if (controller == null)
            {
                Transform world = scene.GetRootGameObjects().Single(r => r.name == "World").transform;
                Transform controllerRoot = world.Find("RoseBadgeDelivery_1026");
                GameObject owner = controllerRoot != null ? controllerRoot.gameObject : Child(world, "RoseBadgeDelivery_1026");
                controller = Undo.AddComponent<Q2DeliveryController>(owner);
            }
            var q1Data = new SerializedObject(q1);
            var data = new SerializedObject(controller);
            Undo.RecordObject(controller, "Prepare shared services for manual Q2 assignment");
            Ref(data, "player", q1Data.FindProperty("player").objectReferenceValue);
            Ref(data, "view", q1Data.FindProperty("worldCamera").objectReferenceValue);
            Ref(data, "q1", q1);
            // Do not find, assign, or clear reception NPC, collider, standing-point, motion or prop references.
            // New components retain their empty serialized fields; reruns preserve the user's assignments.
            data.ApplyModifiedProperties();

            ConfigureHub(hub);
            foreach (var legacy in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<DistrictDoorTask>(true)))
                if (legacy is Q3DeliveryController) legacy.enabled = false;
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Street scene save failed.");
            UnityEngine.Debug.Log("1026 shared services and dual-story Hub prepared. Assign Q2 reception NPC, NPC Collider, Standing Point, actor motion, letter and badge manually. No character or prop models were generated; both stories remain available.");
        }

        private static void ConfigureHub(DistrictDeliveryHub hub)
        {
            var data = new SerializedObject(hub);
            var content = (CanvasGroup)data.FindProperty("content").objectReferenceValue;
            Transform first = content.transform.Find("Q1Card"), second = content.transform.Find("Q2Card"), retired = content.transform.Find("Q3Card");
            if (first == null || second == null) throw new InvalidOperationException("The authored Q1Card/Q2Card must already exist; no replacement Hub was generated.");
            Undo.RecordObject(hub,"Bind two-story Hub");
            var cards = data.FindProperty("cards"); cards.arraySize = 2;
            Transform[] roots = { first, second };
            for (int i=0;i<roots.Length;i++)
            {
                var card = cards.GetArrayElementAtIndex(i);
                card.FindPropertyRelative("id").intValue = (int)DistrictDeliveryCatalog.Active[i];
                // Preserve the existing card references instead of rebuilding the UI.
                if (card.FindPropertyRelative("letterLabel").objectReferenceValue == null)
                    throw new InvalidOperationException("Existing card label binding is missing.");
                ((TMP_Text)card.FindPropertyRelative("letterLabel").objectReferenceValue).text = i==0 ? "Letter 1 · Old Central Theatre" : "Letter 2 · Rue Rose";
                ((TMP_Text)card.FindPropertyRelative("keyHint").objectReferenceValue).text = "Press \"" + (i + 1) + "\"";
            }
            data.ApplyModifiedProperties();
            if(retired!=null) { Undo.RecordObject(retired.gameObject,"Retire old third card"); retired.gameObject.SetActive(false); }
            hub.ShowBothCards();
        }

        private static GameObject Child(Transform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null) return existing.gameObject;
            var result = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(result, "Create independent Q2 controller object");
            result.transform.SetParent(parent, false);
            return result;
        }
        private static void Ref(SerializedObject data, string key, UnityEngine.Object value)
            => data.FindProperty(key).objectReferenceValue = value;
        private static void RequireCheckout(string path)
        {
            var start=new ProcessStartInfo("p4", "fstat -T action \""+Path.GetFullPath(Path.Combine(Directory.GetParent(Application.dataPath).FullName,path))+"\"")
            { UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=Directory.GetParent(Application.dataPath).FullName };
            start.EnvironmentVariables["P4CONFIG"]="p4config.txt";
            using(var process=Process.Start(start))
            {
                string output=process.StandardOutput.ReadToEnd(); string error=process.StandardError.ReadToEnd(); process.WaitForExit();
                if(process.ExitCode!=0||!output.Split('\n').Any(l=>l.Trim()=="... action edit"))
                    throw new InvalidOperationException("Checkout required before scene save: "+path+" "+error);
            }
        }
    }
}
