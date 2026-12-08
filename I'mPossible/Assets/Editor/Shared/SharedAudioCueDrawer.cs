using ImPossible.Shared;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace ImPossible.EditorTools
{
    [CustomPropertyDrawer(typeof(SharedAudioProfile.Cue))]
    public sealed class SharedAudioCueDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var foldout = new Foldout { text = property.FindPropertyRelative("id").stringValue, value = property.isExpanded };
            foldout.RegisterValueChangedCallback(e => { if (e.target == foldout) property.isExpanded = e.newValue; });
            foreach (string name in new[] { "id", "description", "scenes", "bus", "volume", "muted" })
            {
                var field = new PropertyField(property.FindPropertyRelative(name));
                if (name == "id") field.SetEnabled(!Application.isPlaying);
                foldout.Add(field);
            }
            bool media = property.FindPropertyRelative("externalTransport").boolValue;
            bool retain = property.FindPropertyRelative("retainClip").boolValue;
            if (media) foldout.Add(new HelpBox("Video transport keeps its original clip, timing, pitch and loop. Only gain, mute and output are adjustable.", HelpBoxMessageType.Info));
            var settings = new VisualElement();
            foreach (string name in new[] { "clip", "pitch", "loop", "fadeIn", "fadeOut", "spatialBlend", "minDistance", "maxDistance", "rolloff" })
            {
                var field = new PropertyField(property.FindPropertyRelative(name));
                field.SetEnabled(!media && !(name == "clip" && retain)); settings.Add(field);
            }
            foldout.Add(settings);
            return foldout;
        }
    }
}
