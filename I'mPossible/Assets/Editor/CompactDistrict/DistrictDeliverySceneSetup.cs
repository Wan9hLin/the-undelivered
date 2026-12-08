using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using ImPossible.CompactDistrict.Q1;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImPossible.EditorTools
{
    public static class DistrictDeliverySceneSetup
    {
        [MenuItem("Tools/ImPossible/CompactDistrict/Bind Existing HOLD Artwork")]
        public static void Setup()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/CompactDistrict_dev.unity" || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open CompactDistrict_dev in Edit mode before setting up deliveries.");
            RequireCheckout(scene.path);
            var owners = UnityEngine.Object.FindObjectsByType<Q1DeliveryController>(FindObjectsSortMode.None)
                .Where(item => item.gameObject.scene == scene).ToArray();
            if (owners.Length != 1) throw new InvalidOperationException("Scene needs exactly one existing Q1DeliveryController.");
            var owner = owners[0];
            var data = new SerializedObject(owner);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PostalOfficeART/Textures/hold.png");
            if (texture == null) throw new InvalidOperationException("The existing S01 HOLD texture is missing.");
            Undo.RecordObject(owner, "Bind existing HOLD artwork");
            data.FindProperty("q2HoldStamp").objectReferenceValue = texture;
            data.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("The delivery scene could not be saved.");
            UnityEngine.Debug.Log("Existing HOLD artwork bound for letter inspection. Place models and attach Q2/Q3 controllers manually; no anchors or models were generated.", owner);
        }

        private static void RequireCheckout(string assetPath)
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string path = Path.GetFullPath(Path.Combine(projectRoot, assetPath));
            var start = new ProcessStartInfo("p4", "fstat -T action \"" + path + "\"")
            {
                WorkingDirectory = projectRoot, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
            // Unity may not inherit the shell's registry-backed P4CONFIG setting.
            // Select the existing workspace configuration for this child process only.
            if (string.IsNullOrEmpty(start.EnvironmentVariables["P4CONFIG"]))
            {
                for (var directory = new DirectoryInfo(projectRoot); directory != null; directory = directory.Parent)
                {
                    if (!File.Exists(Path.Combine(directory.FullName, "p4config.txt"))) continue;
                    start.EnvironmentVariables["P4CONFIG"] = "p4config.txt";
                    break;
                }
            }
            using (var process = Process.Start(start))
            {
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd(); process.WaitForExit();
                if (process.ExitCode != 0 || !output.Split('\n').Any(line => line.Trim() == "... action edit"))
                    throw new InvalidOperationException("Scene must already be checked out with p4 edit. " + error);
            }
        }
    }
}
