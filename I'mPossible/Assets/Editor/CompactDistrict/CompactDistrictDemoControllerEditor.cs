using ImPossible.CompactDistrict;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace ImPossible.EditorTools
{
    [CustomEditor(typeof(CompactDistrictDemoController))]
    public sealed class CompactDistrictDemoControllerEditor : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            InspectorElement.FillDefaultInspector(root, serializedObject, this);
            var hint = new HelpBox(
                "Play Mode: finish the opening / Hub and close any inspection or dialogue, then preview the ending without completing deliveries.",
                HelpBoxMessageType.Info);
            root.Add(hint);
            var button = new Button(() =>
            {
                serializedObject.ApplyModifiedProperties();
                if (target is CompactDistrictDemoController controller) controller.PreviewEnding();
            })
            {
                name = "previewEndingButton",
                text = "Play Ending Now (102–111)",
                tooltip = "Starts the ten-picture ending immediately in Play Mode. Does not complete either delivery."
            };
            root.Add(button);
            void Refresh()
            {
                bool available = target is CompactDistrictDemoController controller && controller.CanPreviewEnding;
                button.SetEnabled(available);
                hint.text = !EditorApplication.isPlaying
                    ? "Enter Play Mode to preview the ending. No delivery completion is required."
                    : available
                        ? "Ready: play the ending now. Click again on the thank-you screen to quit (stops Play Mode in the Editor)."
                        : "Finish the opening / Hub and close inspections or dialogue first. Preview is unavailable during a scene load or an active ending.";
            }
            Refresh();
            root.schedule.Execute(Refresh).Every(200);
            return root;
        }
    }
}
