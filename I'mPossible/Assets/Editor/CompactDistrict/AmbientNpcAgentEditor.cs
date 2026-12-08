using ImPossible.CompactDistrict.Ambient;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace ImPossible.EditorTools
{
    [CustomEditor(typeof(AmbientNpcAgent)), CanEditMultipleObjects]
    public sealed class AmbientNpcAgentEditor : UnityEditor.Editor
    {
        private readonly BoxBoundsHandle bounds = new BoxBoundsHandle
        {
            axes = PrimitiveBoundsHandle.Axes.X | PrimitiveBoundsHandle.Axes.Z
        };

        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            root.Add(new HelpBox("Scene view: drag the cyan area edges to resize, or its center handle to move it. " +
                "Activity Area Yaw rotates the region. Keep the starting NPC inside with body clearance. " +
                "Edit outside Play mode, then save the scene.", HelpBoxMessageType.Info));
            InspectorElement.FillDefaultInspector(root, serializedObject, this);
            return root;
        }

        private void OnSceneGUI()
        {
                // Unity invokes OnSceneGUI for each selected target; querying targets here logs an error.
                var actor = (AmbientNpcAgent)target;
                Vector3 center = new Vector3(actor.activityAreaCenter.x, 0.04f, actor.activityAreaCenter.y);
                Vector3 half = new Vector3(actor.activityAreaSize.x, 0f, actor.activityAreaSize.y) * 0.5f;
                using (new Handles.DrawingScope(new Color(0.15f, 0.8f, 1f), actor.ActivityAreaMatrix))
                {
                    Handles.DrawSolidRectangleWithOutline(new[]
                    {
                        center + new Vector3(-half.x,0,-half.z), center + new Vector3(-half.x,0,half.z),
                        center + new Vector3(half.x,0,half.z), center + new Vector3(half.x,0,-half.z)
                    }, new Color(0.15f,0.8f,1f,0.08f), new Color(0.15f,0.8f,1f,0.9f));
                    Handles.Label(center + Vector3.up * 0.15f, actor.name + " activity area");
                    if (Application.isPlaying) return;
                    string scenePath = actor.gameObject.scene.path;
                    if (!string.IsNullOrEmpty(scenePath) && !AssetDatabase.IsOpenForEdit(scenePath))
                    {
                        Handles.Label(center + Vector3.up * 0.4f, "Checkout the scene before editing the area.");
                        return;
                    }
                    bounds.center = center;
                    bounds.size = new Vector3(actor.activityAreaSize.x, 0f, actor.activityAreaSize.y);
                    bounds.SetColor(new Color(0.15f,0.8f,1f));
                    EditorGUI.BeginChangeCheck();
                    bounds.DrawHandle();
                    Vector3 movedCenter = Handles.PositionHandle(bounds.center, Quaternion.identity);
                    if (!EditorGUI.EndChangeCheck()) return;
                    Undo.RecordObject(actor, "Edit NPC activity area");
                    actor.activityAreaCenter = new Vector2(movedCenter.x, movedCenter.z);
                    actor.activityAreaSize = new Vector2(Mathf.Max(0.6f,bounds.size.x), Mathf.Max(0.6f,bounds.size.z));
                    PrefabUtility.RecordPrefabInstancePropertyModifications(actor);
                    EditorUtility.SetDirty(actor);
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(actor.gameObject.scene);
                }
        }
    }
}
