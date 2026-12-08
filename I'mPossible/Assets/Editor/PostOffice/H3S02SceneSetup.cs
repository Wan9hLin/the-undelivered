#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using ImPossible.PostOffice.H3;
using ImPossible.Shared;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ImPossible.PostOffice.Editor
{
    /// <summary>Configures S02 in the current checked-out scene; never reloads an art copy.</summary>
    public static class H3S02SceneSetup
    {
        private const string ScenePath = "Assets/Scenes/PostOffice.unity";
        private const string ResourcePath = "Assets/PostOffice/H3";
        [MenuItem("ImPossible/PostOffice/H3/Configure S02 evening and physical choice")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            if ((File.GetAttributes(ScenePath) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice.unity before scene setup.");
            var chapter = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<PostOfficeChapterOneController>(true)).Single();
            var root = chapter.gameObject;
            if (root.GetComponent<PostOfficeS02Controller>() != null)
                throw new InvalidOperationException("S02 is already configured. Inspect existing bindings instead of creating duplicates.");
            var presenter = chapter.sequencePresenter;
            var models = scene.GetRootGameObjects().Single(g => g.name == "PostalOffice_MODELS").transform;
            var authoredDoor = models.Find("Staff_Only_Door");
            var leaf = authoredDoor.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Wooden_Door");
            var knob = authoredDoor.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Door_Knob");
            var closedCollision = root.transform.Find("Walk Collisions/Closed Door").GetComponent<Collider>();
            var chairCollision = root.transform.Find("Walk Collisions/Office_Chair").GetComponent<Collider>();
            var sun = scene.GetRootGameObjects().Single(g => g.name == "Directional Light").GetComponent<Light>();
            var lamp = scene.GetRootGameObjects().Single(g => g.name == "Point Light").GetComponent<Light>();
            if (presenter == null || chapter.playerModes == null || presenter.panel == null || chapter.opening.videoFont == null)
                throw new InvalidOperationException("Configure batch 3 control/presentation references first.");
            if (AssetDatabase.LoadMainAssetAtPath(ResourcePath + "/V02.asset") != null ||
                AssetDatabase.LoadMainAssetAtPath(ResourcePath + "/V02Captions.asset") != null)
                throw new InvalidOperationException("S02 resources already exist; bind those resources manually rather than overwriting them.");

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Configure H3 S02 presentation and choice");
            Folder("Assets/PostOffice"); Folder(ResourcePath);
            var video = ScriptableObject.CreateInstance<SharedSequenceDefinition>();
            video.sequenceId = "V02"; video.titleText = "V02 / VIDEO PLACEHOLDER";
            video.duration = chapter.config.video02Seconds; video.fadeOutSeconds = 0f;
            AssetDatabase.CreateAsset(video, ResourcePath + "/V02.asset");
            var track = ScriptableObject.CreateInstance<PostOfficeCaptionTimeline>();
            track.sequenceId = "V02";
            track.captions = new[]
            {
                Cue(2f, 3.3f, "DLG_S02_01"), Cue(3.3f, 4.1f, "DLG_S02_02"), Cue(4.1f, 6f, "DLG_S02_03"),
                Cue(6f, 8.8f, "DLG_S02_04"), Cue(8.8f, 9.8f, "DLG_S02_05"),
                Cue(9.8f, 10.5f, "DLG_S02_06"), Cue(10.5f, 12f, "DLG_S02_07"),
                Cue(12f, 13.8f, "DLG_S02_08"), Cue(13.8f, 15f, "DLG_S02_09"), Cue(15f, 23f, "DLG_S02_10")
            };
            track.props = new[] { Cue(6f, 12f, "OST_S02_ENVELOPE") };
            AssetDatabase.CreateAsset(track, ResourcePath + "/V02Captions.asset");

            var runtime = Undo.AddComponent<PostOfficeS02Controller>(root);
            runtime.chapter = chapter; runtime.opening = chapter.opening; runtime.modes = chapter.playerModes;
            runtime.controlGate = chapter.controlGate; runtime.presenter = presenter;
            runtime.video02 = video; runtime.video02Captions = track;
            runtime.eveningSun = sun; runtime.eveningLamp = lamp;
            var door = Undo.AddComponent<PostOfficeDoorPresentation>(root);
            door.leaf = leaf; door.knob = knob; door.closedDoorCollision = closedCollision;
            var hinge = New("Door Hinge", root.transform.Find("Anchors")).transform;
            hinge.position = new Vector3(-5.8f, .056f, -4.975f);
            door.hinge = hinge; runtime.door = door;

            var targets = New("S02 Targets", root.transform).transform;
            var zoneObject = New("TRG_S02_DOOR", targets);
            zoneObject.transform.position = chapter.doorApproach.position + Vector3.up * .9f;
            var sphere = Undo.AddComponent<SphereCollider>(zoneObject);
            sphere.radius = 2f; sphere.isTrigger = true; sphere.enabled = false;
            var rigidbody = Undo.AddComponent<Rigidbody>(zoneObject);
            rigidbody.isKinematic = true; rigidbody.useGravity = false;
            var zone = Undo.AddComponent<InteractionZone>(zoneObject);
            zone.triggerId = "TRG_S02_DOOR"; zone.playerRoot = chapter.playerModes.PlayerRoot;
            zone.dwellSeconds = 0f; zone.oneShot = true; zone.triggerEnabled = false;
            var choice = Undo.AddComponent<PostOfficeS02Choice>(root);
            choice.chapter = chapter; choice.modes = chapter.playerModes; choice.controlGate = chapter.controlGate;
            choice.doorZone = zone; choice.doorTrigger = sphere; choice.doorApproach = chapter.doorApproach;
            choice.chairCollider = chairCollision; choice.chairTarget = chapter.chairTarget;
            // The stable chair target references the existing solid furniture proxy;
            // a second collider on the authored model would obscure or duplicate hits.
            var chairRoot = New("TRG_S02_CHAIR", targets).transform;
            chairRoot.position = chapter.chairTarget.position;
            choice.chairTarget = chairRoot;

            var font = chapter.opening.videoFont;
            var canvas = root.transform.Find("Presentation");
            Undo.RecordObject(canvas.GetComponent<Canvas>(), "Place H3 presentation above the runtime S01 canvas");
            canvas.GetComponent<Canvas>().sortingOrder = 80;
            canvas.GetComponent<CanvasScaler>().matchWidthOrHeight = .5f;
            Undo.RecordObject(presenter.title.rectTransform, "Position V02 title above prop");
            Anchors(presenter.title.rectTransform, new Vector2(.1f, .73f), new Vector2(.9f, .88f));
            runtime.videoCaption = Label("S02 Absolute Subtitle", presenter.panel.transform, font, 30f,
                new Vector2(.12f, .06f), new Vector2(.88f, .20f));
            var envelope = Panel("S02 Envelope Overlay", presenter.panel.transform, new Color(.84f, .79f, .67f),
                new Vector2(.28f, .34f), new Vector2(.72f, .65f));
            runtime.envelopeText = Label("Unknown Address", envelope.transform, font, 34f, new Vector2(.1f, .2f), new Vector2(.9f, .8f));
            runtime.envelopeText.color = new Color(.16f, .12f, .09f);
            runtime.envelopePanel = envelope; envelope.SetActive(false);
            runtime.timeCaption = Label("S02 Time", canvas, font, 38f, new Vector2(.25f, .08f), new Vector2(.75f, .18f));
            runtime.timeCaption.gameObject.SetActive(false);
            var message = Panel("S02 Message", canvas, new Color(.025f, .035f, .05f, .9f),
                new Vector2(.62f, .74f), new Vector2(.94f, .89f));
            runtime.messageText = Label("Message Text", message.transform, font, 28f, new Vector2(.06f, .08f), new Vector2(.94f, .92f));
            runtime.messagePanel = message; message.SetActive(false);
            var cover = Panel("S02 Transition Cover", canvas, new Color(.02f, .03f, .05f), Vector2.zero, Vector2.one);
            runtime.transitionCover = cover.GetComponent<Image>();
            runtime.boundaryTitle = Label("Boundary Video Title", cover.transform, font, 46f, new Vector2(.1f, .4f), new Vector2(.9f, .6f));
            cover.SetActive(false);
            foreach (var component in new UnityEngine.Object[] { runtime, door, choice, zone, presenter }) EditorUtility.SetDirty(component);
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("S02 scene setup remains unsaved; check checkout.");
            Selection.activeGameObject = root;
            Debug.Log("H3 S02 4.1–4.5 configured: 10s evening / 25s V02 / physical routes / 15s stay. V03/V04 timed playback belongs to batch 5.", root);
        }
        private static PostOfficeCaptionTimeline.Cue Cue(float start, float end, string key) => new PostOfficeCaptionTimeline.Cue(start, end, key);
        private static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
        }
        private static GameObject New(string name, Transform parent, params Type[] types)
        {
            var go = new GameObject(name, types); Undo.RegisterCreatedObjectUndo(go, name);
            go.transform.SetParent(parent, false); return go;
        }
        private static void Anchors(RectTransform rect, Vector2 min, Vector2 max)
        { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private static GameObject Panel(string name, Transform parent, Color color, Vector2 min, Vector2 max)
        {
            var go = New(name, parent, typeof(RectTransform)); Anchors((RectTransform)go.transform, min, max);
            var image = Undo.AddComponent<Image>(go); image.color = color; image.raycastTarget = false; return go;
        }
        private static TMP_Text Label(string name, Transform parent, TMP_FontAsset font, float size, Vector2 min, Vector2 max)
        {
            var go = New(name, parent, typeof(RectTransform)); Anchors((RectTransform)go.transform, min, max);
            var label = Undo.AddComponent<TextMeshProUGUI>(go);
            label.font = font; label.fontSize = size; label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white; label.raycastTarget = false; label.text = ""; return label;
        }
    }
}
#endif
