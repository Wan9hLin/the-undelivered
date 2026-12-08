using System;
using System.IO;
using System.Linq;
using System.Reflection;
using ImPossible.CompactDistrict;
using ImPossible.Shared;
using ImPossible.Shared.Dialogue;
using ImPossible.Shared.Samples;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ImPossible.EditorTools
{
    /// <summary>Creates only new H1 assets; existing scenes and Kx files are never saved.</summary>
    public static class H1SampleAssetBuilder
    {
        private const string Root = "Assets/Shared/H1";
        private const string Main = "Assets/Scenes/H1SharedGameplaySample.unity";
        private const string Continuation = "Assets/Scenes/H1SharedGameplayContinuation.unity";
        private const BindingFlags PublicInstance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        private static TMP_FontAsset font;

        [MenuItem("Tools/ImPossible/H1/Create Sample Assets")]
        public static void Create()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Create H1 assets outside Play Mode.");
            // Refuse overwrites; no checkout or destructive operation is hidden in this menu.
            foreach (string path in new[] { Main, Continuation, Root + "/H1SharedAudio.mixer", Root + "/Conversation.asset", Root + "/Replay.asset", Root + "/Video.asset", Root + "/Still.asset", Root + "/Still.png", Root + "/Placeholder.mat" })
                if (File.Exists(path)) throw new IOException("H1 asset already exists; creation stopped: " + path);
            EnsureFolder("Assets/Shared"); EnsureFolder(Root);
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/NotoSansSC-S1-Dynamic.asset");
            if (font == null) font = TMP_Settings.defaultFontAsset;
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "H1 Placeholder" };
            material.SetColor("_BaseColor", new Color(.57f, .66f, .69f));
            AssetDatabase.CreateAsset(material, Root + "/Placeholder.mat");
            var stillTexture = CreateStill();
            var mixer = CreateMixer();
            var conversation = ScriptableObject.CreateInstance<SharedDialogueDefinition>();
            conversation.sequenceId = "H1_CONVERSATION";
            conversation.lines = new[] {
                new DialogueLine { textKey = "DLG_H1_SAMPLE_01", displaySeconds = 2f },
                new DialogueLine { textKey = "DLG_H1_SAMPLE_02", displaySeconds = 2f, afterSeconds = 3f },
                new DialogueLine { textKey = "DLG_H1_SAMPLE_03", displaySeconds = 2f }
            };
            AssetDatabase.CreateAsset(conversation, Root + "/Conversation.asset");
            var replay = ScriptableObject.CreateInstance<SharedDialogueDefinition>();
            replay.sequenceId = "H1_REPLAY";
            replay.lines = new[] { new DialogueLine { textKey = "DLG_H1_SAMPLE_REPLAY", displaySeconds = 4f } };
            AssetDatabase.CreateAsset(replay, Root + "/Replay.asset");
            var video = ScriptableObject.CreateInstance<SharedSequenceDefinition>();
            video.sequenceId = "H1 VIDEO PLACEHOLDER"; video.duration = 5f; video.fadeOutSeconds = 1f;
            video.subtitleKeys = new[] { "OST_H1_SAMPLE_VIDEO" };
            AssetDatabase.CreateAsset(video, Root + "/Video.asset");
            var still = ScriptableObject.CreateInstance<SharedSequenceDefinition>();
            still.sequenceId = "H1 STATIC FRAME"; still.duration = 4f; still.fadeOutSeconds = 1f; still.still = stillTexture;
            still.subtitleKeys = new[] { "OST_H1_SAMPLE_STILL" };
            AssetDatabase.CreateAsset(still, Root + "/Still.asset");
            Scene original = SceneManager.GetActiveScene();
            try
            {
                BuildScene(false, material, mixer, conversation, replay, video, still);
                BuildScene(true, material, mixer, conversation, replay, video, still);
            }
            finally { if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original); }
            Debug.Log("H1 assets created: two scenes, configs, empty five-bus Mixer. Existing scenes were preserved.");
        }
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
        }
        private static Texture2D CreateStill()
        {
            var texture = new Texture2D(320, 200, TextureFormat.RGB24, false);
            var pixels = new Color[320 * 200];
            for (int y = 0; y < 200; y++) for (int x = 0; x < 320; x++)
                pixels[y * 320 + x] = x > 100 && x < 220 && y > 40 && y < 160 ? new Color(.85f, .77f, .56f) : new Color(.15f, .27f, .33f);
            texture.SetPixels(pixels); texture.Apply();
            File.WriteAllBytes(Root + "/Still.png", texture.EncodeToPNG()); Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(Root + "/Still.png");
            return AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Still.png");
        }
        // Unity's mixer creation API is internal. The reflected members are validated
        // against the running 6000.3 Editor; no mixer YAML is written by hand.
        private static AudioMixer CreateMixer()
        {
            Type type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UnityEditor.Audio.AudioMixerController")).FirstOrDefault(t => t != null);
            if (type == null) throw new MissingMemberException("AudioMixerController unavailable in this Editor.");
            var mixer = (AudioMixer)type.GetMethod("CreateMixerControllerAtPath", BindingFlags.Static | BindingFlags.Public).Invoke(null, new object[] { Root + "/H1SharedAudio.mixer" });
            object master = type.GetProperty("masterGroup", PublicInstance).GetValue(mixer);
            var exposedProperty = type.GetProperty("exposedParameters", PublicInstance);
            Type exposedType = exposedProperty.PropertyType.GetElementType();
            var parameters = Array.CreateInstance(exposedType, 5);
            int index = 0;
            foreach (string bus in new[] { "MUSIC", "AMBIENT", "SFX", "VO", "PA" })
            {
                object group = type.GetMethod("CreateNewGroup", PublicInstance).Invoke(mixer, new object[] { bus, false });
                type.GetMethod("AddChildToParent", PublicInstance).Invoke(mixer, new[] { group, master });
                object guid = group.GetType().GetMethod("GetGUIDForVolume", PublicInstance).Invoke(group, null);
                object exposed = Activator.CreateInstance(exposedType);
                exposedType.GetField("guid", PublicInstance).SetValue(exposed, guid);
                exposedType.GetField("name", PublicInstance).SetValue(exposed, bus + "_Volume");
                parameters.SetValue(exposed, index++);
                var snapshots = (Array)type.GetProperty("snapshots", PublicInstance).GetValue(mixer);
                foreach (object snapshot in snapshots)
                    snapshot.GetType().GetMethod("SetValue", PublicInstance).Invoke(snapshot, new[] { guid, (object)(bus == "MUSIC" ? -80f : 0f) });
            }
            exposedProperty.SetValue(mixer, parameters);
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(Root + "/H1SharedAudio.mixer"))
            { EditorUtility.SetDirty(asset); AssetDatabase.SaveAssetIfDirty(asset); }
            return mixer;
        }
        private static void BuildScene(bool continuation, Material material, AudioMixer mixer,
            SharedDialogueDefinition conversation, SharedDialogueDefinition replay, SharedSequenceDefinition video, SharedSequenceDefinition still)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var light = new GameObject("H1 Directional Light").AddComponent<Light>(); light.type = LightType.Directional;
            light.intensity = 1.2f; light.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            Primitive("Ground", PrimitiveType.Plane, Vector3.zero, new Vector3(2f, 1f, 2f), material);
            var spawn = new GameObject("Sample Spawn").transform; spawn.position = new Vector3(0f, .02f, -5f);
            var player = new GameObject("Sample Player", typeof(CharacterController), typeof(CompactDistrictTestPlayer), typeof(PlayerControlGate));
            player.transform.position = spawn.position;
            var controller = player.GetComponent<CharacterController>(); controller.height = 1.8f; controller.center = new Vector3(0f, .9f, 0f); controller.radius = .3f;
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera"; camera.transform.SetParent(player.transform, false); camera.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.13f, .19f, .22f);
            var gate = player.GetComponent<PlayerControlGate>();
            var adapter = player.AddComponent<SharedPlayerAdapter>(); adapter.gate = gate; adapter.standingPlayer = player.GetComponent<CompactDistrictTestPlayer>();
            var canvas = new GameObject("H1 Development Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvas.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1280, 720);
            var hud = new GameObject("Development HUD", typeof(RectTransform), typeof(CanvasGroup)); hud.transform.SetParent(canvas.transform, false); Stretch((RectTransform)hud.transform);
            var status = Text(hud.transform, "Instructions and state", new Vector2(0f, 290f), new Vector2(1180f, 100f), 21);
            var dialogueText = Text(hud.transform, "Bottom subtitle", new Vector2(0f, -275f), new Vector2(1000f, 90f), 25);
            var service = new GameObject("H1 Sample Services");
            var driver = service.AddComponent<H1SampleDriver>(); driver.continuation = continuation;
            driver.gate = gate; driver.player = adapter.standingPlayer; driver.spawn = spawn; driver.stateText = status;
            new GameObject("H1 EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)).GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            if (!continuation)
            {
                var inspection = player.AddComponent<SharedInteractionController>(); inspection.view = camera; inspection.gate = gate;
                inspection.inspection = player.AddComponent<ImPossible.Shared.Interaction.ObjectInspectionPresenter>();
                var inspectPanel = Panel(canvas.transform, "Inspection overlay", Color.clear); inspectPanel.GetComponent<Image>().raycastTarget = false;
                inspection.inspectionPanel = inspectPanel;
                inspection.inspectionText = Text(inspectPanel.transform, "Inspection text", new Vector2(0f, -150f), new Vector2(950f, 110f), 24);
                inspection.stillImage = Raw(inspectPanel.transform, "Inspection still", new Vector2(450f, 280f)); inspectPanel.SetActive(false);
                var mailboxRoot = new GameObject("MailboxRoot"); mailboxRoot.transform.position = new Vector3(0f, 1.55f, -1f);
                var mailboxVisual = Primitive("Visual", PrimitiveType.Cube, Vector3.zero, new Vector3(.7f, .5f, .25f), material);
                mailboxVisual.transform.SetParent(mailboxRoot.transform, false);
                var mailbox = mailboxRoot.AddComponent<SharedInspectableTarget>(); mailbox.visual = mailboxVisual.transform; mailbox.targetId = "INSPECT_H1_MAILBOX";
                mailbox.textKey = "OST_H1_SAMPLE_MAILBOX"; mailbox.fixedObject = true;
                var stillRoot = new GameObject("StillInspectableRoot"); stillRoot.transform.position = new Vector3(-3f, 1.55f, -1f);
                var stillVisual = Primitive("Visual", PrimitiveType.Cube, Vector3.zero, new Vector3(.6f, .4f, .2f), material); stillVisual.transform.SetParent(stillRoot.transform, false);
                var stillTarget = stillRoot.AddComponent<SharedInspectableTarget>(); stillTarget.visual = stillVisual.transform; stillTarget.still = still.still; stillTarget.textKey = "OST_H1_SAMPLE_STILL"; stillTarget.targetId = "INSPECT_H1_STILL"; stillTarget.emphasize = false;
                var blockedRoot = new GameObject("BlockedInspectableRoot"); blockedRoot.transform.position = new Vector3(3f, 1.55f, -1f);
                var blockedVisual = Primitive("Visual", PrimitiveType.Cube, Vector3.zero, new Vector3(.6f, .4f, .2f), material); blockedVisual.transform.SetParent(blockedRoot.transform, false);
                var blocked = blockedRoot.AddComponent<SharedInspectableTarget>(); blocked.targetId = "INSPECT_H1_BLOCKED"; blocked.visual = blockedVisual.transform;
                Primitive("Occluding Wall", PrimitiveType.Cube, new Vector3(3f, 1.2f, -2.2f), new Vector3(1.5f, 2.4f, .3f), material);
                Primitive("Door cube", PrimitiveType.Cube, new Vector3(0f, 1f, 5f), new Vector3(1f, 2f, .25f), material);
                Primitive("NPC capsule", PrimitiveType.Capsule, new Vector3(0f, 1f, 2f), new Vector3(.7f, 1f, .7f), material);
                var search = Marker("SearchArea", new Vector3(0f, .03f, -1f), new Vector3(3f, .02f, 2f), material); search.expectedValue = false;
                Marker("DoorMarker", new Vector3(0f, 2.3f, 4.8f), new Vector3(.25f, .25f, .1f), material);
                var next = Marker("NextTarget", new Vector3(4f, 2f, 5f), new Vector3(.25f, .25f, .1f), material); next.stateId = "FLAG_Q1_COMPLETE";
                var zone = Zone("DialogueZone", "TRG_H1_DIALOGUE", new Vector3(0f, 1f, 2f), new Vector3(4f, 2f, 3f), player.transform);
                var dwell = Zone("DwellZone", "TRG_H1_DWELL", new Vector3(-5f, 1f, 2f), new Vector3(3f, 2f, 3f), player.transform);
                var router = service.AddComponent<SharedAudioRouter>(); router.mixer = mixer;
                foreach (var group in mixer.FindMatchingGroups(""))
                    switch (group.name) { case "MUSIC": router.music = group; break; case "AMBIENT": router.ambient = group; break; case "SFX": router.sfx = group; break; case "VO": router.vo = group; break; case "PA": router.pa = group; break; }
                var subtitleService = service.AddComponent<SubtitlePresenter>();
                var dialogue = service.AddComponent<SharedDialogueAdapter>(); dialogue.player = service.AddComponent<DialogueSequencePlayer>(); dialogue.subtitles = subtitleService;
                var presenter = service.AddComponent<SharedSequencePresenter>(); presenter.controlGate = gate; presenter.viewCamera = camera;
                var videoPanel = Panel(canvas.transform, "Full screen sequence", new Color(.02f, .03f, .05f));
                var title = Text(videoPanel.transform, "Sequence title", new Vector2(0f, 200f), new Vector2(1100f, 90f), 38);
                var caption = Text(videoPanel.transform, "Sequence subtitle", new Vector2(0f, -150f), new Vector2(1100f, 120f), 27);
                presenter.Bind(videoPanel, title, caption, null); presenter.stillImage = Raw(videoPanel.transform, "Still", new Vector2(800f, 470f));
                presenter.stillImage.transform.SetAsFirstSibling(); presenter.hiddenHUD = new[] { hud.GetComponent<CanvasGroup>() }; videoPanel.SetActive(false);
                var pose = new GameObject("Sequence Entry Camera Pose").transform; pose.position = new Vector3(0f, 2f, -6f); pose.rotation = Quaternion.Euler(5f, 0f, 0f); presenter.entryCameraPose = pose;
                driver.interaction = inspection; driver.mailbox = mailbox; driver.dialogueZone = zone; driver.dwellZone = dwell;
                driver.dialogue = dialogue; driver.subtitles = subtitleService; driver.dialogueText = dialogueText;
                driver.conversation = conversation; driver.replayConversation = replay; driver.nextTarget = next;
                driver.sequence = presenter; driver.video = video; driver.still = still; driver.audioRouter = router;
            }
            if (!EditorSceneManager.SaveScene(scene, continuation ? Continuation : Main)) throw new IOException("Could not save new H1 scene.");
            EditorSceneManager.CloseScene(scene, true);
        }
        private static GameObject Primitive(string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
        { var obj = GameObject.CreatePrimitive(type); obj.name = name; obj.transform.position = position; obj.transform.localScale = scale; obj.GetComponent<Renderer>().sharedMaterial = material; return obj; }
        private static ConditionalWorldMarker Marker(string name, Vector3 position, Vector3 scale, Material material)
        {
            var root = new GameObject(name); root.transform.position = position;
            var visual = Primitive("Visual", PrimitiveType.Cube, Vector3.zero, scale, material); visual.transform.SetParent(root.transform, false);
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            var marker = root.AddComponent<ConditionalWorldMarker>(); marker.visualRoot = visual; return marker;
        }
        private static InteractionZone Zone(string name, string id, Vector3 position, Vector3 size, Transform player)
        {
            var root = new GameObject(name); root.transform.position = position;
            var collider = root.AddComponent<BoxCollider>(); collider.size = size; collider.isTrigger = true;
            var zone = root.AddComponent<InteractionZone>(); zone.triggerId = id; zone.playerRoot = player; zone.dwellSeconds = 3f; return zone;
        }
        private static GameObject Panel(Transform parent, string name, Color color)
        { var obj = new GameObject(name, typeof(RectTransform), typeof(Image)); obj.transform.SetParent(parent, false); Stretch((RectTransform)obj.transform); obj.GetComponent<Image>().color = color; return obj; }
        private static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private static TMP_Text Text(Transform parent, string name, Vector2 position, Vector2 size, int fontSize)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)); obj.transform.SetParent(parent, false);
            var rect = (RectTransform)obj.transform; rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.sizeDelta = size; rect.anchoredPosition = position;
            var text = obj.GetComponent<TextMeshProUGUI>(); text.font = font; text.fontSize = fontSize; text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false; return text;
        }
        private static RawImage Raw(Transform parent, string name, Vector2 size)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(RawImage)); obj.transform.SetParent(parent, false);
            var rect = (RectTransform)obj.transform; rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.sizeDelta = size;
            var image = obj.GetComponent<RawImage>(); image.raycastTarget = false; return image;
        }
    }
}
