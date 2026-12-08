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
using UnityEngine.UI;

namespace ImPossible.PostOffice.Editor
{
    /// <summary>
    /// Restyles the configured S02 and S04 phone reading UI in place with one shared set of values. Safe to re-run: it
    /// never renames, replaces or reparents bound objects and leaves body text, fonts, materials and active states alone.
    /// </summary>
    public static class H3PhoneReadingStyleSetup
    {
        private const string ScenePath = "Assets/Scenes/PostOffice.unity";
        private const string VignetteName = "Close-up Vignette", FrameName = "Slip Frame";
        // Shared values; see refine-postoffice-chapter-one-experience design.md and Docs/H3PhoneReadingStyle.md.
        private const PostOfficePhoneReadingView.Placement CardPlacement = PostOfficePhoneReadingView.Placement.BesidePhone;
        private const float CardWidth = 680f, BodySize = 34f, CloseSize = 36f, VignetteCentreAlpha = .1f, VignetteEdgeAlpha = .45f;
        // Fractions of the overlay height measured at the baked lift pose; re-measure after a pose, FOV or phone change.
        private const float LeftOfCentre = .2074f, TopAboveCentre = .18f, LowerBottomBelowCentre = .337f;
        private const float MinCardWidth = 480f, ScreenMargin = 40f, VignetteSeconds = .26f, CardDelay = .06f, CardSeconds = .2f;
        private const float VignetteInnerRadius = .3f, VignetteOuterRadius = 1.3f, VignetteVerticalWeight = .6f;
        private const int VignetteColumns = 32, VignetteRows = 18;
        private static readonly Vector2 ReferenceSize = new Vector2(1920f, 1080f);
        private static readonly Color Plate = Hex(0x1E1A16), Hairline = Hex(0x463E35), Ink = Hex(0xEFE6D3),
            CloseRest = Hex(0x9C9284), ClosePressed = Hex(0xF0D194), Shade = Hex(0x120E0B), Clear = new Color(1f, 1f, 1f, 0f);

        [MenuItem("ImPossible/PostOffice/H3/Apply phone reading style (S02+S04)")]
        public static void Apply()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            if ((File.GetAttributes(ScenePath) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice.unity before styling.");
            var chapter = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<PostOfficeChapterOneController>(true)).Single();
            var s02 = chapter.GetComponent<PostOfficeS02PhoneMessage>();
            var s04 = chapter.GetComponent<PostOfficeS04PhoneMessage>();
            if (s02 == null || s02.s02 == null || s02.s02.messagePanel == null || s02.readingOverlay == null ||
                s02.messageText == null || s02.closeButton == null || s02.outsideButton == null || s04 == null ||
                s04.readingOverlay == null || s04.messageCard == null || s04.messageText == null ||
                s04.closeButton == null || s04.outsideButton == null)
                throw new InvalidOperationException("Configure the S02 and S04 phone messages before styling them.");
            // The menu saves the whole scene, so an Edit-mode preview has to be switched off first.
            var presentation = s02.readingOverlay.GetComponentInParent<Canvas>(true);
            if ((presentation != null && presentation.gameObject.activeSelf) || s02.readingOverlay.activeSelf || s04.readingOverlay.activeSelf)
                throw new InvalidOperationException("Deactivate Presentation and both reading overlays after previewing; this menu saves PostOffice.");
            Check(s02.readingOverlay, s02.s02.messagePanel, s02.messageText, s02.closeButton, s02.outsideButton);
            Check(s04.readingOverlay, s04.messageCard, s04.messageText, s04.closeButton, s04.outsideButton);
            if (scene.isDirty && !EditorUtility.DisplayDialog("Apply phone reading style",
                    "PostOffice has unsaved changes. This menu saves the whole scene, so they would be saved with the style.", "Continue", "Cancel"))
                return;
            bool hadUnsavedChanges = scene.isDirty;

            string before = Snapshot(s02.readingOverlay) + Snapshot(s04.readingOverlay);
            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Apply phone reading style");
            Style(s02.readingOverlay, s02.s02.messagePanel, s02.messageText, s02.closeButton, s02.outsideButton);
            Style(s04.readingOverlay, s04.messageCard, s04.messageText, s04.closeButton, s04.outsideButton);
            Undo.CollapseUndoOperations(group);
            if (Snapshot(s02.readingOverlay) + Snapshot(s04.readingOverlay) == before)
            {
                if (hadUnsavedChanges) Debug.LogWarning("Phone reading style is already applied; PostOffice was not saved and still has unsaved changes.", chapter);
                else Debug.Log("Phone reading style is already applied; PostOffice was not modified.", chapter);
                return;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Phone reading style did not save.");
            Debug.Log("Applied the shared phone reading style to S02 and S04; bindings, body text and active states untouched.", chapter);
        }

        /// <summary>Validates both trees before anything is touched, so a mismatch never leaves S02 half styled.</summary>
        private static void Check(GameObject overlay, GameObject card, TMP_Text body, Button close, Button outside)
        {
            bool configured = card.transform.parent == overlay.transform && outside.transform.parent == overlay.transform &&
                body.transform.parent == card.transform && close.transform.parent == card.transform &&
                card.transform.Cast<Transform>().All(c => c == body.transform || c == close.transform || c.name == FrameName);
            if (!configured || close.GetComponentsInChildren<TMP_Text>(true).Length != 1 || card.GetComponent<Image>() == null ||
                outside.GetComponent<Image>() == null || close.GetComponent<Image>() == null)
                throw new InvalidOperationException(overlay.name + " no longer matches the configured reading card layout.");
        }

        private static void Style(GameObject overlay, GameObject card, TMP_Text body, Button close, Button outside)
        {
            var mark = close.GetComponentInChildren<TMP_Text>(true);
            var plate = card.GetComponent<Image>();
            var outsideImage = outside.GetComponent<Image>();
            var hit = close.GetComponent<Image>();

            // Close-up vignette replaces the flat dim and sits under the outside area and the card.
            var vignette = Child(overlay.transform, VignetteName, typeof(PostOfficePhoneReadingVignette))
                .GetComponent<PostOfficePhoneReadingVignette>();
            Stretch(vignette.rectTransform);
            Order(vignette.transform, 0, "Order close-up vignette");
            Undo.RecordObject(vignette, "Style close-up vignette");
            vignette.color = Shade; vignette.raycastTarget = false;
            vignette.centreAlpha = VignetteCentreAlpha; vignette.edgeAlpha = VignetteEdgeAlpha;
            vignette.innerRadius = VignetteInnerRadius; vignette.outerRadius = VignetteOuterRadius;
            vignette.verticalWeight = VignetteVerticalWeight; vignette.columns = VignetteColumns; vignette.rows = VignetteRows;

            // Outside area stays the same full-screen Button, now an untinted transparent hit target.
            Undo.RecordObject(outsideImage, "Clear outside dismiss area");
            outsideImage.sprite = null; outsideImage.color = Clear; outsideImage.raycastTarget = true;
            Undo.RecordObject(outsideImage.canvasRenderer, "Keep outside clicks on a transparent area");
            outsideImage.canvasRenderer.cullTransparentMesh = false;
            Undo.RecordObject(outside, "Remove outside dismiss tint");
            outside.transition = Selectable.Transition.None;

            // Opaque square plate; its height follows the body text.
            Undo.RecordObject(plate, "Style reading card plate");
            plate.sprite = null; plate.type = Image.Type.Simple; plate.color = Plate; plate.raycastTarget = true;
            Undo.RecordObject(plate.canvasRenderer, "Keep in-card clicks while fading");
            plate.canvasRenderer.cullTransparentMesh = false;
            var cardGroup = Component<CanvasGroup>(card);
            Undo.RecordObject(cardGroup, "Fade reading card");
            cardGroup.alpha = 1f; cardGroup.interactable = true; cardGroup.blocksRaycasts = true; cardGroup.ignoreParentGroups = false;
            var layout = Component<VerticalLayoutGroup>(card);
            Undo.RecordObject(layout, "Pad reading card");
            layout.padding = new RectOffset(46, 46, 68, 52); layout.spacing = 0f; layout.childAlignment = TextAnchor.UpperLeft;
            layout.reverseArrangement = false; layout.childControlWidth = layout.childControlHeight = true;
            layout.childScaleWidth = layout.childScaleHeight = false;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            var fitter = Component<ContentSizeFitter>(card);
            Undo.RecordObject(fitter, "Fit reading card to text");
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var cardRect = (RectTransform)card.transform;
            Undo.RecordObject(cardRect, "Place reading card beside phone");
            cardRect.localScale = Vector3.one; cardRect.localRotation = Quaternion.identity;
            // Preview height only; ContentSizeFitter sets the real height at runtime.
            if (cardRect.sizeDelta.y <= 1f) cardRect.sizeDelta = new Vector2(cardRect.sizeDelta.x, 161f);

            var frame = (RectTransform)Child(card.transform, FrameName, typeof(LayoutElement)).transform;
            Stretch(frame);
            Order(frame, 0, "Order reading card frame");
            Ignore(frame.gameObject);
            Line(frame, "Top", new Vector2(0f, 1f), Vector2.one, new Vector2(10f, -12f), new Vector2(-10f, -10f));
            Line(frame, "Bottom", Vector2.zero, new Vector2(1f, 0f), new Vector2(10f, 10f), new Vector2(-10f, 12f));
            Line(frame, "Left", Vector2.zero, new Vector2(0f, 1f), new Vector2(10f, 10f), new Vector2(12f, -10f));
            Line(frame, "Right", new Vector2(1f, 0f), Vector2.one, new Vector2(-12f, 10f), new Vector2(-10f, -10f));

            // Same Noto asset and material; synthetic bold lifts the Thin face and -7 spacing cancels its bold spacing.
            Undo.RecordObject(body, "Style reading card text");
            body.fontSize = BodySize; body.enableAutoSizing = false; body.fontStyle = FontStyles.Bold;
            body.characterSpacing = -7f; body.wordSpacing = 0f; body.lineSpacing = 30f; body.paragraphSpacing = 0f;
            body.color = Ink; body.alignment = TextAlignmentOptions.TopLeft; body.textWrappingMode = TextWrappingModes.Normal;
            body.overflowMode = TextOverflowModes.Overflow; body.margin = Vector4.zero; body.raycastTarget = false;
            Undo.RecordObject(body.rectTransform, "Let the card lay out its text");
            body.rectTransform.anchorMin = body.rectTransform.anchorMax = Vector2.up; body.rectTransform.localScale = Vector3.one;

            var closeRect = (RectTransform)close.transform;
            Ignore(close.gameObject);
            Undo.RecordObject(closeRect, "Place close mark");
            closeRect.anchorMin = closeRect.anchorMax = closeRect.pivot = Vector2.one;
            closeRect.sizeDelta = new Vector2(56f, 56f); closeRect.anchoredPosition = new Vector2(-12f, -12f);
            closeRect.localScale = Vector3.one;
            Order(closeRect, card.transform.childCount - 1, "Keep close mark on top");
            Undo.RecordObject(hit, "Clear close square");
            hit.sprite = null; hit.color = Clear; hit.raycastTarget = true;
            Undo.RecordObject(hit.canvasRenderer, "Keep close clicks on a transparent area");
            hit.canvasRenderer.cullTransparentMesh = false;
            // Disabled equals rest: the card opens non-interactable, so this removes the grey flash.
            Undo.RecordObject(close, "Tint close mark");
            close.transition = Selectable.Transition.ColorTint; close.targetGraphic = mark;
            close.colors = new ColorBlock
            {
                normalColor = CloseRest, highlightedColor = Ink, pressedColor = ClosePressed,
                selectedColor = CloseRest, disabledColor = CloseRest, colorMultiplier = 1f, fadeDuration = .1f
            };
            Undo.RecordObject(mark, "Style close mark");
            mark.text = "x"; mark.fontSize = CloseSize; mark.enableAutoSizing = false; mark.fontStyle = FontStyles.Bold;
            mark.color = Color.white; mark.horizontalAlignment = HorizontalAlignmentOptions.Center;
            mark.verticalAlignment = VerticalAlignmentOptions.Geometry; mark.textWrappingMode = TextWrappingModes.NoWrap;
            mark.margin = Vector4.zero; mark.raycastTarget = false;
            Stretch(mark.rectTransform);

            var view = Component<PostOfficePhoneReadingView>(overlay);
            Undo.RecordObject(view, "Bind reading card view");
            view.card = cardRect; view.cardGroup = cardGroup; view.vignette = vignette; view.placement = CardPlacement;
            view.leftOfCentre = LeftOfCentre; view.topAboveCentre = TopAboveCentre; view.lowerBottomBelowCentre = LowerBottomBelowCentre;
            view.maxWidth = CardWidth; view.minWidth = MinCardWidth; view.screenMargin = ScreenMargin;
            view.vignetteSeconds = VignetteSeconds; view.cardDelay = CardDelay; view.cardSeconds = CardSeconds;
            Undo.RecordObject(cardRect, "Place reading card beside phone");
            view.Place(ReferenceSize);
        }

        private static string Snapshot(GameObject root) => string.Join("\n", root.GetComponentsInChildren<Transform>(true)
            .Select(t => t.name + "|" + t.gameObject.activeSelf + "|" + t.gameObject.layer + "|" + string.Join("|",
                t.GetComponents<Component>().Where(c => c != null).Select(c => c.GetType().Name + EditorJsonUtility.ToJson(c)))));

        private static T Component<T>(GameObject go) where T : Component
        {
            var existing = go.GetComponent<T>();
            return existing != null ? existing : Undo.AddComponent<T>(go);
        }

        private static GameObject Child(Transform parent, string name, Type component)
        {
            var existing = parent.Find(name);
            if (existing != null) return existing.gameObject;
            var go = new GameObject(name, typeof(RectTransform)); Undo.RegisterCreatedObjectUndo(go, name);
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            Undo.AddComponent(go, component);
            return go;
        }

        // Writes only a real move, so a re-run leaves the scene clean.
        private static void Order(Transform child, int index, string undoName)
        {
            if (child.GetSiblingIndex() != index) Undo.SetSiblingIndex(child, index, undoName);
        }

        private static void Ignore(GameObject go)
        {
            var element = Component<LayoutElement>(go);
            Undo.RecordObject(element, "Keep out of card layout");
            element.ignoreLayout = true;
        }

        private static void Stretch(RectTransform rect)
        {
            Undo.RecordObject(rect, "Stretch " + rect.name);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.pivot = new Vector2(.5f, .5f);
            rect.offsetMin = rect.offsetMax = Vector2.zero; rect.localScale = Vector3.one; rect.localRotation = Quaternion.identity;
        }

        private static void Line(Transform frame, string name, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            var image = Child(frame, name, typeof(Image)).GetComponent<Image>();
            var rect = image.rectTransform;
            Undo.RecordObject(rect, "Place hairline");
            rect.anchorMin = min; rect.anchorMax = max; rect.pivot = new Vector2(.5f, .5f);
            rect.offsetMin = offsetMin; rect.offsetMax = offsetMax; rect.localScale = Vector3.one;
            Undo.RecordObject(image, "Style hairline");
            image.sprite = null; image.color = Hairline; image.raycastTarget = false;
        }

        private static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)((rgb >> 8) & 0xFF), (byte)(rgb & 0xFF), 255);
    }
}
#endif
