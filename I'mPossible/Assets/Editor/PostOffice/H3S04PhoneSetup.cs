#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using ImPossible.PostOffice.H3;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImPossible.PostOffice.Editor
{
    /// <summary>Copies the existing reading style without sharing S02's phone or UI state.</summary>
    public static class H3S04PhoneSetup
    {
        [MenuItem("ImPossible/PostOffice/H3/Configure optional S04 phone message")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/PostOffice.unity")
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            if ((File.GetAttributes(scene.path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice.unity first.");
            var chapter = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<PostOfficeChapterOneController>(true)).Single();
            var week = chapter.GetComponent<PostOfficeWeekController>();
            var source = chapter.GetComponent<PostOfficeS02PhoneMessage>();
            if (week == null || week.phone == null || source == null || source.readingOverlay == null ||
                source.s02 == null || source.s02.messagePanel == null || source.notificationText == null)
                throw new InvalidOperationException("The original S04 phone and configured S02 reading style are required.");
            if (week.phoneMessage != null || chapter.GetComponent<PostOfficeS04PhoneMessage>() != null ||
                week.phone.Find("S04 Phone Hotspot") != null)
                throw new InvalidOperationException("S04 phone is already configured; inspect the current presentation.");

            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configure optional Friday phone reading");
            var overlay = UnityEngine.Object.Instantiate(source.readingOverlay, source.readingOverlay.transform.parent, false);
            Undo.RegisterCreatedObjectUndo(overlay, "Reuse S02 reading UI style");
            overlay.name = "S04 Phone Reading Overlay";
            overlay.SetActive(false);
            overlay.transform.SetAsLastSibling();
            var card = Equivalent(source.s02.messagePanel.transform, source.readingOverlay.transform, overlay.transform).gameObject;
            var body = Equivalent(source.messageText.transform, source.readingOverlay.transform, overlay.transform).GetComponent<TMP_Text>();
            var close = Equivalent(source.closeButton.transform, source.readingOverlay.transform, overlay.transform).GetComponent<UnityEngine.UI.Button>();
            var outside = Equivalent(source.outsideButton.transform, source.readingOverlay.transform, overlay.transform).GetComponent<UnityEngine.UI.Button>();
            close.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            outside.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            body.text = ""; body.raycastTarget = false;
            card.name = "S04 Message Card"; card.SetActive(true);
            var interaction = overlay.GetComponent<CanvasGroup>();
            interaction.alpha = 1f; interaction.interactable = false; interaction.blocksRaycasts = true;
            var notice = UnityEngine.Object.Instantiate(source.notificationText, source.notificationText.transform.parent, false);
            Undo.RegisterCreatedObjectUndo(notice.gameObject, "Reuse S01 tutorial notification style");
            notice.name = "S04 Phone Notification"; notice.font = TMP_Settings.defaultFontAsset;
            notice.text = ""; notice.raycastTarget = false; notice.gameObject.SetActive(false);

            var clickObject = new GameObject("S04 Phone Hotspot");
            Undo.RegisterCreatedObjectUndo(clickObject, "Add phone click target");
            clickObject.transform.SetParent(week.phone, false); clickObject.layer = 2;
            var bounds = LocalMeshBounds(week.phone);
            var hotspot = Undo.AddComponent<BoxCollider>(clickObject);
            hotspot.center = bounds.center;
            hotspot.size = new Vector3(Mathf.Max(.035f, bounds.size.x * 1.12f),
                Mathf.Max(.024f, bounds.size.y * 1.12f), Mathf.Max(.055f, bounds.size.z * 1.12f));
            hotspot.isTrigger = true; hotspot.enabled = false;
            var phone = Undo.AddComponent<PostOfficeS04PhoneMessage>(chapter.gameObject);
            phone.chapter = chapter; phone.week = week; phone.controlGate = chapter.controlGate;
            phone.viewCamera = week.viewCamera; phone.phone = week.phone; phone.hotspot = hotspot;
            phone.readingOverlay = overlay; phone.messageCard = card; phone.readingInteraction = interaction;
            phone.messageText = body; phone.notificationText = notice;
            phone.closeButton = close; phone.outsideButton = outside;
            phone.pickupSeconds = source.pickupSeconds; phone.returnSeconds = source.returnSeconds;
            phone.inspectionDistance = source.inspectionDistance; phone.inspectionScale = source.inspectionScale;
            Undo.RecordObject(week, "Bind independent Friday reading");
            week.phoneMessage = phone;
            foreach (var value in new UnityEngine.Object[] {week, phone}) EditorUtility.SetDirty(value);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save S04 phone configuration.");
            Undo.CollapseUndoOperations(group);
            Debug.Log("Configured optional S04 phone; the original 30–38 second week window remains.", week);
        }

        private static Transform Equivalent(Transform original, Transform originalRoot, Transform copyRoot)
        {
            string path = AnimationUtility.CalculateTransformPath(original, originalRoot);
            var copy = string.IsNullOrEmpty(path) ? copyRoot : copyRoot.Find(path);
            if (copy == null) throw new InvalidOperationException("Missing copied reading UI: " + path);
            return copy;
        }

        private static Bounds LocalMeshBounds(Transform root)
        {
            bool hasPoint = false; var bounds = new Bounds();
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                var mesh = filter.sharedMesh.bounds;
                for (int x = -1; x <= 1; x += 2)
                    for (int y = -1; y <= 1; y += 2)
                        for (int z = -1; z <= 1; z += 2)
                        {
                            var local = mesh.center + Vector3.Scale(mesh.extents, new Vector3(x, y, z));
                            var point = root.InverseTransformPoint(filter.transform.TransformPoint(local));
                            if (!hasPoint) { bounds = new Bounds(point, Vector3.zero); hasPoint = true; }
                            else bounds.Encapsulate(point);
                        }
            }
            if (!hasPoint) throw new InvalidOperationException("The current phone has no mesh to size its click target.");
            return bounds;
        }
    }
}
#endif
