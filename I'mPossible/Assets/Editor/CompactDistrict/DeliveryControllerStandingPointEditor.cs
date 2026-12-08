using System;
using System.Diagnostics;
using System.IO;
using ImPossible.CompactDistrict;
using ImPossible.CompactDistrict.Q1;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace ImPossible.EditorTools
{
    public abstract class DeliveryControllerStandingPointEditor : UnityEditor.Editor
    {
        protected sealed class StandingPair
        {
            public readonly string NpcField;
            public readonly string PointField;
            public UnityEngine.Object PreviousNpc;
            public UnityEngine.Object PreviousPoint;

            public StandingPair(string npcField, string pointField)
            {
                NpcField = npcField;
                PointField = pointField;
            }
        }

        protected abstract StandingPair[] Pairs { get; }
        private HelpBox feedback;

        private void OnEnable() => Undo.undoRedoPerformed += RememberAssignments;
        private void OnDisable() => Undo.undoRedoPerformed -= RememberAssignments;

        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            root.Add(new HelpBox("Assign an NPC and its Standing Point to align their world position and rotation in Edit Mode. Move the point, then use the button to align again. Supports Undo.", HelpBoxMessageType.Info));
            root.Add(new Button(AlignAll) { text = "Align Assigned NPCs to Standing Points" });
            feedback = new HelpBox(string.Empty, HelpBoxMessageType.Warning) { visible = false };
            root.Add(feedback);
            RememberAssignments();
            InspectorElement.FillDefaultInspector(root, serializedObject, this);
            root.RegisterCallback<SerializedPropertyChangeEvent>(OnPropertyChanged);
            return root;
        }

        private void RememberAssignments()
        {
            if (target == null) return;
            serializedObject.Update();
            foreach (var pair in Pairs)
            {
                if (!TryGetPairProperties(pair, out var npcProperty, out var pointProperty))
                {
                    pair.PreviousNpc = pair.PreviousPoint = null;
                    continue;
                }
                pair.PreviousNpc = npcProperty.objectReferenceValue;
                pair.PreviousPoint = pointProperty.objectReferenceValue;
            }
        }

        private bool TryGetPairProperties(StandingPair pair, out SerializedProperty npcProperty, out SerializedProperty pointProperty)
        {
            npcProperty = serializedObject.FindProperty(pair.NpcField);
            pointProperty = serializedObject.FindProperty(pair.PointField);
            if (npcProperty != null && pointProperty != null &&
                npcProperty.propertyType == SerializedPropertyType.ObjectReference &&
                pointProperty.propertyType == SerializedPropertyType.ObjectReference) return true;
            ShowWarning("Standing-point helper could not find object-reference fields " + pair.NpcField + " / " +
                pair.PointField + ". Update the helper's field names after renaming controller fields.");
            return false;
        }

        private void OnPropertyChanged(SerializedPropertyChangeEvent evt)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || target == null || evt.changedProperty == null) return;
            serializedObject.Update();
            foreach (var pair in Pairs)
            {
                if (evt.changedProperty.propertyPath != pair.NpcField &&
                    evt.changedProperty.propertyPath != pair.PointField) continue;
                if (!TryGetPairProperties(pair, out var npcProperty, out var pointProperty)) continue;
                var npc = npcProperty.objectReferenceValue;
                var point = pointProperty.objectReferenceValue;
                if (npc == pair.PreviousNpc && point == pair.PreviousPoint) continue;
                pair.PreviousNpc = npc;
                pair.PreviousPoint = point;
                Align(pair);
            }
        }

        private void AlignAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || target == null) return;
            serializedObject.Update();
            if (feedback != null) feedback.visible = false;
            foreach (var pair in Pairs) Align(pair);
        }

        private void Align(StandingPair pair)
        {
            if (!TryGetPairProperties(pair, out var npcProperty, out var pointProperty)) return;
            var npcObject = npcProperty.objectReferenceValue;
            var npc = npcObject is GameObject npcGameObject ? npcGameObject.transform : npcObject as Transform;
            var point = pointProperty.objectReferenceValue as Transform;
            if (npc == null || point == null) return;
            if (EditorUtility.IsPersistent(npc) || EditorUtility.IsPersistent(point) ||
                !npc.gameObject.scene.IsValid() || npc.gameObject.scene != point.gameObject.scene)
            {
                ShowWarning("Assign an NPC instance and Standing Point in the same scene or Prefab Mode, not prefab assets.");
                return;
            }
            if (point.IsChildOf(npc))
            {
                ShowWarning("Standing Point must be outside the NPC hierarchy so it does not move with the NPC.");
                return;
            }
            if (npc.position == point.position && npc.rotation == point.rotation) return;

            var stage = PrefabStageUtility.GetPrefabStage(npc.gameObject);
            string assetPath = stage != null ? stage.assetPath : npc.gameObject.scene.path;
            if (!CanEdit(assetPath, out string issue))
            {
                ShowWarning(issue);
                return;
            }

            Undo.RecordObject(npc, "Align NPC to Standing Point");
            npc.SetPositionAndRotation(point.position, point.rotation);
            if (PrefabUtility.IsPartOfPrefabInstance(npc))
                PrefabUtility.RecordPrefabInstancePropertyModifications(npc);
            EditorSceneManager.MarkSceneDirty(npc.gameObject.scene);
        }

        private void ShowWarning(string message)
        {
            if (feedback == null) return;
            feedback.text = message;
            feedback.visible = true;
        }

        private static bool CanEdit(string assetPath, out string issue)
        {
            issue = null;
            if (string.IsNullOrEmpty(assetPath)) return true;
            string projectPath = Directory.GetParent(Application.dataPath).FullName;
            var start = new ProcessStartInfo("p4", "fstat -T action \"" + Path.GetFullPath(Path.Combine(projectPath, assetPath)) + "\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                WorkingDirectory = projectPath
            };
            start.EnvironmentVariables["P4CONFIG"] = "p4config.txt";
            try
            {
                using (var process = Process.Start(start))
                {
                    string output = process.StandardOutput.ReadToEnd();
                    string error = process.StandardError.ReadToEnd();
                    process.WaitForExit();
                    if (process.ExitCode == 0)
                        foreach (string line in output.Split('\n'))
                            if (line.Trim() == "... action edit" || line.Trim() == "... action add") return true;
                    issue = "Checkout the NPC scene/prefab before aligning: " + assetPath + " " + error.Trim();
                }
            }
            catch (Exception exception)
            {
                issue = "Could not verify Perforce status: " + exception.Message;
            }
            return false;
        }
    }

    [CustomEditor(typeof(Q1DeliveryController))]
    public sealed class Q1DeliveryControllerEditor : DeliveryControllerStandingPointEditor
    {
        private readonly StandingPair[] pairs =
        {
            new StandingPair("q1LaundryBoss", "laundryStandingPoint"),
            new StandingPair("q1ConvStoreBoss", "convenienceStoreStandingPoint"),
            new StandingPair("q1OldMan", "apartmentStandingPoint")
        };
        protected override StandingPair[] Pairs => pairs;
    }

    [CustomEditor(typeof(Q2DeliveryController))]
    public sealed class Q2DeliveryControllerEditor : DeliveryControllerStandingPointEditor
    {
        private readonly StandingPair[] pairs = { new StandingPair("npcHotelOwner", "npcStandingPoint") };
        protected override StandingPair[] Pairs => pairs;
    }
}
