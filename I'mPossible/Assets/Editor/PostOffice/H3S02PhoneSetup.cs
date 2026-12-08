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
    public static class H3S02PhoneSetup
    {
        private const string ScenePath = "Assets/Scenes/PostOffice.unity";

        [MenuItem("ImPossible/PostOffice/H3/Configure optional S02 phone message")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            if ((File.GetAttributes(ScenePath) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice.unity before setup.");
            var chapter = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<PostOfficeChapterOneController>(true)).Single();
            var s02 = chapter.GetComponent<PostOfficeS02Controller>();
            var week = chapter.GetComponent<PostOfficeWeekController>();
            if (s02 == null || week == null || week.phone == null || chapter.playerModes == null ||
                chapter.controlGate == null || s02.messagePanel == null || s02.messageText == null)
                throw new InvalidOperationException("Configure the existing S02 and S04 presentation first.");
            if (chapter.GetComponent<PostOfficeS02PhoneMessage>() != null || chapter.transform.Find("S02 Message Phone") != null)
                throw new InvalidOperationException("S02 phone is already configured; inspect the existing objects.");
            var presentation = s02.messagePanel.GetComponentInParent<Canvas>(true);
            var sourceVisuals = week.phone.Cast<Transform>()
                .Where(t => t.GetComponentsInChildren<Renderer>(true).Length > 0).ToArray();
            if (presentation == null || s02.messageText.font == null || sourceVisuals.Length == 0)
                throw new InvalidOperationException("S04 needs its current phone visual and the office needs a UI font/canvas.");

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configure optional S02 phone message");
            if (presentation.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null)
                Undo.AddComponent<UnityEngine.UI.GraphicRaycaster>(presentation.gameObject);
            var root = New("S02 Message Phone", chapter.transform);
            root.transform.SetPositionAndRotation(week.phone.position, week.phone.rotation);
            root.transform.localScale = Divide(week.phone.lossyScale, chapter.transform.lossyScale);
            foreach (var source in sourceVisuals)
            {
                var visual = UnityEngine.Object.Instantiate(source.gameObject, root.transform, false);
                Undo.RegisterCreatedObjectUndo(visual, "Reuse current S04 phone visual");
                visual.name = source.name;
                foreach (var collider in visual.GetComponentsInChildren<Collider>(true)) Undo.DestroyObjectImmediate(collider);
            }
            root.layer = 2;
            var bounds = LocalMeshBounds(root.transform);
            var hotspot = Undo.AddComponent<BoxCollider>(root);
            hotspot.center = bounds.center;
            hotspot.size = new Vector3(Mathf.Max(.035f, bounds.size.x * 1.12f),
                Mathf.Max(.024f, bounds.size.y * 1.12f), Mathf.Max(.055f, bounds.size.z * 1.12f));
            hotspot.isTrigger = true; hotspot.enabled = false;
            root.SetActive(false);

            var font = s02.messageText.font;
            var notice = Label("S02 Phone Notification", presentation.transform, TMP_Settings.defaultFontAsset, 26f);
            Anchors(notice.rectTransform, new Vector2(.12f, .035f), new Vector2(.88f, .13f));
            notice.alignment = TextAlignmentOptions.Center;
            notice.color = new Color(1f, .86f, .58f);
            notice.gameObject.SetActive(false);

            var overlay = NewUI("S02 Phone Reading Overlay", presentation.transform);
            Anchors((RectTransform)overlay.transform, Vector2.zero, Vector2.one);
            var interaction = Undo.AddComponent<CanvasGroup>(overlay);
            interaction.interactable = false; interaction.blocksRaycasts = true;
            var outside = Button("Outside Dismiss Area", overlay.transform, new Color(0f, 0f, 0f, .3f));
            Anchors((RectTransform)outside.transform, Vector2.zero, Vector2.one);
            Undo.SetTransformParent(s02.messagePanel.transform, overlay.transform, "Reuse S02 message panel for inspection");
            Undo.RecordObject(s02.messagePanel.GetComponent<RectTransform>(), "Center S02 message card");
            s02.messagePanel.transform.localScale = Vector3.one;
            Anchors((RectTransform)s02.messagePanel.transform, new Vector2(.23f, .33f), new Vector2(.77f, .67f));
            var cardImage = s02.messagePanel.GetComponent<UnityEngine.UI.Image>();
            Undo.RecordObject(cardImage, "Make message card intercept clicks");
            cardImage.color = new Color(.035f, .055f, .075f, .97f);
            cardImage.raycastTarget = true;
            Undo.RecordObject(s02.messageText, "Position existing Emilia message text");
            Undo.RecordObject(s02.messageText.rectTransform, "Position existing message body");
            Anchors(s02.messageText.rectTransform, new Vector2(.08f, .15f), new Vector2(.92f, .78f));
            s02.messageText.fontSize = 30f;
            s02.messageText.alignment = TextAlignmentOptions.MidlineLeft;
            s02.messageText.text = "";
            s02.messageText.raycastTarget = false;
            var close = Button("Close Message", s02.messagePanel.transform, new Color(.94f, .82f, .58f));
            var closeRect = (RectTransform)close.transform;
            closeRect.anchorMin = closeRect.anchorMax = closeRect.pivot = Vector2.one;
            closeRect.sizeDelta = new Vector2(44f, 44f); closeRect.anchoredPosition = new Vector2(-12f, -12f);
            var closeText = Label("X", close.transform, font, 27f);
            Anchors(closeText.rectTransform, Vector2.zero, Vector2.one);
            closeText.text = "X"; closeText.color = new Color(.08f, .08f, .08f);
            closeText.alignment = TextAlignmentOptions.Center;
            s02.messagePanel.SetActive(true);
            overlay.SetActive(false);

            var phone = Undo.AddComponent<PostOfficeS02PhoneMessage>(chapter.gameObject);
            phone.chapter = chapter; phone.s02 = s02; phone.controlGate = chapter.controlGate;
            phone.viewCamera = chapter.playerModes.viewCamera;
            phone.phone = root.transform; phone.hotspot = hotspot;
            phone.readingOverlay = overlay; phone.readingInteraction = interaction;
            phone.messageText = s02.messageText; phone.notificationText = notice;
            phone.closeButton = close; phone.outsideButton = outside;
            float length = Mathf.Max(bounds.size.x * root.transform.lossyScale.x, bounds.size.z * root.transform.lossyScale.z);
            float viewHeight = 2f * phone.inspectionDistance * Mathf.Tan(phone.viewCamera.fieldOfView * Mathf.Deg2Rad * .5f);
            phone.inspectionScale = Mathf.Clamp(viewHeight * .7f / Mathf.Max(.01f, length), .5f, 8f);
            Undo.RecordObject(s02, "Bind S02 optional phone message");
            s02.phoneMessage = phone;
            foreach (var item in new UnityEngine.Object[] {phone, s02, s02.messagePanel, s02.messageText, interaction, hotspot}) EditorUtility.SetDirty(item);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("PostOffice phone configuration did not save.");
            Undo.CollapseUndoOperations(group);
            Debug.Log("Configured optional S02 phone: existing S04 visual reused; work clock and S04 phone untouched.", chapter);
        }

        private static Vector3 Divide(Vector3 value, Vector3 divisor) => new Vector3(value.x / divisor.x, value.y / divisor.y, value.z / divisor.z);
        private static Bounds LocalMeshBounds(Transform root)
        {
            bool any = false; Bounds bounds = default;
            foreach (var mesh in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mesh.sharedMesh == null) continue;
                var source = mesh.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = source.center + Vector3.Scale(source.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var local = root.InverseTransformPoint(mesh.transform.TransformPoint(corner));
                    if (!any) { bounds = new Bounds(local, Vector3.zero); any = true; } else bounds.Encapsulate(local);
                }
            }
            if (!any) throw new InvalidOperationException("Current S04 phone visual has no mesh bounds.");
            return bounds;
        }
        private static GameObject New(string name, Transform parent)
        {
            var go = new GameObject(name); Undo.RegisterCreatedObjectUndo(go, name);
            go.transform.SetParent(parent, false); return go;
        }
        private static GameObject NewUI(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)); Undo.RegisterCreatedObjectUndo(go, name);
            go.transform.SetParent(parent, false); return go;
        }
        private static void Anchors(RectTransform rect, Vector2 min, Vector2 max)
        { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private static UnityEngine.UI.Button Button(string name, Transform parent, Color color)
        {
            var go = NewUI(name, parent);
            var image = Undo.AddComponent<UnityEngine.UI.Image>(go); image.color = color; image.raycastTarget = true;
            var button = Undo.AddComponent<UnityEngine.UI.Button>(go); button.targetGraphic = image;
            button.navigation = new UnityEngine.UI.Navigation {mode = UnityEngine.UI.Navigation.Mode.None};
            button.interactable = false; return button;
        }
        private static TMP_Text Label(string name, Transform parent, TMP_FontAsset font, float size)
        {
            var go = NewUI(name, parent); var text = Undo.AddComponent<TextMeshProUGUI>(go);
            text.font = font; text.fontSize = size; text.color = Color.white; text.raycastTarget = false; text.text = "";
            return text;
        }
    }
}
#endif
