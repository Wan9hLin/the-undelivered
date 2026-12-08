#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using ImPossible.CompactDistrict;
using ImPossible.PostOffice.H3;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ImPossible.PostOffice.Editor
{
    /// <summary>Creates only this batch's H3 objects in an already checked-out PostOffice scene.</summary>
    public static class H3SceneSetup
    {
        private const string ScenePath = "Assets/Scenes/PostOffice.unity";
        [MenuItem("ImPossible/PostOffice/H3/Configure entry and seated-standing controls")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            // Work on the current scene in memory, including existing local art edits.
            // Never reload a disk copy or discard the Editor's unsaved changes.
            if ((File.GetAttributes(ScenePath) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("PostOffice.unity is ReadOnly; confirm p4 edit before using this menu.");
            if (scene.GetRootGameObjects().Any(g => g.name == "H3 Chapter Flow"))
                throw new InvalidOperationException("H3 Chapter Flow already exists. Inspect its references rather than running setup twice.");
            var opening = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<S1OpeningController>(true)).Single();
            if (opening.deskCamera == null || opening.letterPile == null || opening.videoFont == null)
                throw new InvalidOperationException("S01 camera, letter pile and font must be configured first.");
            var models = scene.GetRootGameObjects().Single(g => g.name == "PostalOffice_MODELS").transform;
            var door = models.Find("Staff_Only_Door");
            var chair = models.Find("Office_Chair");
            var desk = scene.GetRootGameObjects().Single(g => g.name == "Desk");
            if (door == null || chair == null) throw new InvalidOperationException("Keep the authored door and player chair available.");

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configure H3 entry and office control references");
            var root = New("H3 Chapter Flow", null);
            var poses = New("Anchors", root.transform).transform;
            var seat = Pose("SeatPose", poses, opening.deskCamera.transform.position, opening.deskCamera.transform.rotation);
            var stand = Pose("StandPose", poses, new Vector3(-2.25f, .045f, 3.8f), Quaternion.Euler(0f, 180f, 0f));
            var doorView = Pose("DoorView", poses, seat.position,
                Quaternion.LookRotation(new Vector3(door.position.x, seat.position.y, door.position.z) - seat.position, Vector3.up));
            var finalView = Pose("FinalStampView", poses, seat.position, seat.rotation);
            var approach = Pose("DoorApproach", poses, new Vector3(door.position.x, .045f, -4.65f), Quaternion.identity);
            var chairTarget = Pose("ChairTarget", poses, BoundsOf(chair.gameObject).center, Quaternion.identity);

            var gate = opening.GetComponent<PlayerControlGate>();
            if (gate == null) gate = Undo.AddComponent<PlayerControlGate>(opening.gameObject);
            var modes = Undo.AddComponent<PostOfficePlayerModeAdapter>(root);
            var chapter = Undo.AddComponent<PostOfficeChapterOneController>(root);
            var bodyRoot = New("Standing Player", root.transform);
            bodyRoot.transform.SetPositionAndRotation(stand.position, stand.rotation);
            var body = Undo.AddComponent<CharacterController>(bodyRoot);
            body.height = 1.8f; body.radius = .28f; body.center = Vector3.up * .9f;
            body.stepOffset = .25f; body.skinWidth = .04f; body.minMoveDistance = 0f;
            body.enabled = false;
            var view = New("Standing View", bodyRoot.transform).transform;
            view.localPosition = Vector3.up * 1.85f;
            var player = Undo.AddComponent<CompactDistrictTestPlayer>(bodyRoot);
            player.enabled = false;
            // Consume its existing serialized view setting; do not edit Kx's source.
            var playerData = new SerializedObject(player);
            playerData.FindProperty("view").objectReferenceValue = view;
            playerData.ApplyModifiedProperties();
            modes.opening = opening; modes.controlGate = gate; modes.viewCamera = opening.deskCamera;
            modes.seatPose = seat; modes.standPose = stand; modes.standingView = view;
            modes.standingPlayer = player; modes.standingBody = body;
            chapter.opening = opening; chapter.controlGate = gate; chapter.playerModes = modes;
            chapter.seatPose = seat; chapter.doorViewPose = doorView; chapter.finalStampViewPose = finalView;
            chapter.doorApproach = approach; chapter.chairTarget = chairTarget;
            chapter.config.entryMode = PostOfficeEntryMode.ContinuousChapterOne;
            Undo.RecordObject(opening, "Configure continuous S01 exit");
            opening.SetContinuousChapterExit(true);

            var collisionRoot = New("Walk Collisions", root.transform).transform;
            Box("Floor", collisionRoot, new Vector3(-.726f, -.09f, 0f), new Vector3(12.74f, .2f, 10.3f));
            Box("Back Boundary", collisionRoot, new Vector3(-.7f, 2.55f, -5.1f), new Vector3(12.8f, 5.1f, .22f));
            Box("Front Boundary", collisionRoot, new Vector3(-.7f, 2.55f, 5.15f), new Vector3(12.8f, 5.1f, .27f));
            Box("Left Boundary", collisionRoot, new Vector3(-7.012f, 2.55f, 0f), new Vector3(.21f, 5.1f, 10.3f));
            Box("Right Boundary", collisionRoot, new Vector3(5.628f, 2.55f, 0f), new Vector3(.19f, 5.1f, 10.3f));
            var deskBounds = BoundsOf(desk);
            Box("Main Desk", collisionRoot, deskBounds.center, deskBounds.size);
            foreach (Transform model in models)
            {
                bool furniture = model.name.Contains("Chair") || model.name.Contains("Table") ||
                    model.name.Contains("Sorting_Bay") || model.name.Contains("Cabinet") ||
                    model.name.Contains("Bookcase") || model.name.Contains("Stool") ||
                    model.name.Contains("Coat_Rack") || model.name.Contains("Tea_Shelf") || model.name.Contains("Plant_");
                if (!furniture) continue;
                var bounds = BoundsOf(model.gameObject);
                if (bounds.min.y > .15f || bounds.size.y < .3f) continue;
                Box(model.name, collisionRoot, bounds.center, bounds.size);
            }
            var doorBounds = BoundsOf(door.gameObject);
            Box("Closed Door", collisionRoot, doorBounds.center, doorBounds.size);

            chapter.sequencePresenter = CreatePresenter(root.transform, gate, opening.deskCamera, opening.videoFont, seat);
            EditorUtility.SetDirty(opening);
            EditorUtility.SetDirty(chapter);
            EditorUtility.SetDirty(modes);
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("H3 scene changes remain unsaved; check Perforce checkout status.");
            Selection.activeGameObject = root;
            Debug.Log("H3 entry/control setup saved. S01 -> S02 phase is connected; S02 story playback is the next batch.", root);
        }

        private static SharedSequencePresenter CreatePresenter(Transform parent, PlayerControlGate gate, Camera camera, TMP_FontAsset font, Transform seat)
        {
            var canvasObject = New("Presentation", parent, typeof(RectTransform));
            var canvas = Undo.AddComponent<Canvas>(canvasObject);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 50;
            var scaler = Undo.AddComponent<CanvasScaler>(canvasObject);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            var panel = New("Video Cover", canvasObject.transform, typeof(RectTransform));
            Stretch((RectTransform)panel.transform);
            var image = Undo.AddComponent<Image>(panel);
            image.color = new Color(.02f, .03f, .05f, 1f); image.raycastTarget = false;
            var title = Label("Video Title", panel.transform, font, 46f, new Vector2(.1f, .48f), new Vector2(.9f, .64f));
            var subtitle = Label("Video Subtitle", panel.transform, font, 28f, new Vector2(.12f, .06f), new Vector2(.88f, .20f));
            var presenter = Undo.AddComponent<SharedSequencePresenter>(parent.gameObject);
            presenter.controlGate = gate; presenter.viewCamera = camera;
            presenter.Bind(panel, title, subtitle, null);
            presenter.entryCameraPose = seat; presenter.exitCameraPose = seat;
            panel.SetActive(false);
            return presenter;
        }
        private static TMP_Text Label(string name, Transform parent, TMP_FontAsset font, float size, Vector2 min, Vector2 max)
        {
            var go = New(name, parent, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var label = Undo.AddComponent<TextMeshProUGUI>(go);
            label.font = font; label.fontSize = size; label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white; label.raycastTarget = false; label.text = "";
            return label;
        }
        private static void Stretch(RectTransform rect)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private static Transform Pose(string name, Transform parent, Vector3 position, Quaternion rotation)
        { var t = New(name, parent).transform; t.SetPositionAndRotation(position, rotation); return t; }
        private static void Box(string name, Transform parent, Vector3 center, Vector3 size)
        {
            var go = New(name, parent); go.transform.position = center;
            var box = Undo.AddComponent<BoxCollider>(go);
            box.size = new Vector3(Mathf.Max(.04f, size.x), Mathf.Max(.04f, size.y), Mathf.Max(.04f, size.z));
        }
        private static GameObject New(string name, Transform parent, params Type[] types)
        {
            var go = new GameObject(name, types); Undo.RegisterCreatedObjectUndo(go, name);
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }
        private static Bounds BoundsOf(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) throw new InvalidOperationException("Missing visual bounds: " + go.name);
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }
    }
}
#endif
