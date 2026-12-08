using System;
using UnityEngine;
using UnityEngine.Events;

namespace ImPossible.Shared
{
    public sealed class SharedInspectableTarget : MonoBehaviour
    {
        public string targetId = "INSPECT_OBJECT";
        public Transform visual;
        public bool fixedObject = true;
        public Texture2D still;
        public string textKey;
        [Min(0.1f)] public float distance = 3f;
        [Range(0.1f, 45f)] public float viewAngle = 5f;
        [Min(0f)] public float minimumSeconds = 1f;
        [Min(0.1f)] public float inspectionDistance = 0.8f;
        public bool emphasize = true;
        public UnityEvent onCompleted = new UnityEvent();
        public event Action<SharedInspectableTarget> Completed;
        public event Action<SharedInspectableTarget> Cancelled;
        private Renderer[] renderers;
        private MaterialPropertyBlock[] previous;
        private bool highlighted;
        private void Awake()
        {
            if (visual == null) visual = transform.childCount > 0 ? transform.GetChild(0) : transform;
            renderers = visual.GetComponentsInChildren<Renderer>(true);
            if (GetComponentInChildren<Collider>() == null || string.IsNullOrWhiteSpace(targetId)) Debug.LogError("Inspection needs Collider, visual and stable ID: " + name, this);
        }
        public void Highlight(bool value)
        {
            value &= emphasize;
            if (value == highlighted || renderers == null) return;
            highlighted = value;
            if (value)
            {
                previous = new MaterialPropertyBlock[renderers.Length];
                for (int i = 0; i < renderers.Length; i++)
                {
                    previous[i] = new MaterialPropertyBlock(); renderers[i].GetPropertyBlock(previous[i]);
                    var block = new MaterialPropertyBlock(); renderers[i].GetPropertyBlock(block);
                    var material = renderers[i].sharedMaterial;
                    if (material == null) continue;
                    string property = material.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
                    if (material.HasProperty(property)) block.SetColor(property, Color.Lerp(material.GetColor(property), Color.white, 0.15f));
                    renderers[i].SetPropertyBlock(block);
                }
            }
            else if (previous != null)
                for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].SetPropertyBlock(previous[i]);
        }
        internal void Finish(bool completed) { Highlight(false); if (completed) { Completed?.Invoke(this); onCompleted.Invoke(); } else Cancelled?.Invoke(this); }
        private void OnDisable() => Highlight(false);
    }
}
