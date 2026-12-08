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
    /// <summary>One-time, guarded authoring of S04's own visuals and timed data.</summary>
    public static class H3WeekSceneSetup
    {
        private const string ScenePath = "Assets/Scenes/PostOffice.unity";
        private const string AssetDir = "Assets/PostOffice/H3/";
        private const string WeekPath = AssetDir + "S04WeekTimeline.asset";

        [MenuItem("ImPossible/PostOffice/H3/Configure S04 weekdays and peripheral events")]
        public static void Configure()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            if ((File.GetAttributes(ScenePath) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice.unity before S04 setup.");
            var chapter = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<PostOfficeChapterOneController>(true)).Single();
            if (chapter.GetComponent<PostOfficeWeekController>() != null || AssetDatabase.LoadMainAssetAtPath(WeekPath) != null)
                throw new InvalidOperationException("S04 already has a controller or timeline; inspect the existing setup.");
            var videos = chapter.GetComponent<PostOfficeChapterVideoController>();
            var presentation = chapter.transform.Find("Presentation");
            var font = chapter.opening != null ? chapter.opening.videoFont : null;
            var rainPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/POLYGONS/PolygonCity/FX/FX_Rain.prefab");
            var phonePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/POLYGONS/PolygonCity/Prefabs/Props/SM_Prop_SmartPhone_01.prefab");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (videos == null || presentation == null || font == null || rainPrefab == null || phonePrefab == null || shader == null ||
                chapter.sequencePresenter == null || chapter.controlGate == null || chapter.playerModes == null ||
                !AssetDatabase.IsValidFolder(AssetDir.TrimEnd('/')))
                throw new InvalidOperationException("Configure V04, office controls, URP art and presentation first.");
            foreach (string file in new[] { "S04ColleagueBlue.mat", "S04ColleagueBrown.mat" })
                if (AssetDatabase.LoadMainAssetAtPath(AssetDir + file) != null)
                    throw new InvalidOperationException("S04 material already exists; refuse to overwrite " + file);

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configure H3 S04 timed week");

            var timeline = ScriptableObject.CreateInstance<PostOfficeWeekTimeline>();
            timeline.days = new[] {
                Cue("OST_S04_MON", 0f, 7f), Cue("OST_S04_TUE", 7f, 14f),
                Cue("OST_S04_WED", 14f, 21f), Cue("OST_S04_THU", 21f, 28f),
                Cue("OST_S04_FRI", 28f, 35f)
            };
            timeline.events = new[] {
                Cue("TUE", 7f, 11f), Cue("WED", 14f, 21f), Cue("THU", 21f, 24f),
                Cue("FRI", 28f, 33f), Cue("VIBRATION", 28f, 30f), Cue("VOICEMAIL", 30f, 38f)
            };
            timeline.duration = 38f; timeline.exitCoverSeconds = .25f;
            AssetDatabase.CreateAsset(timeline, WeekPath);
            var blue = Material("S04ColleagueBlue.mat", shader, new Color(.16f, .32f, .42f));
            var brown = Material("S04ColleagueBrown.mat", shader, new Color(.43f, .32f, .22f));

            var world = New("S04 Peripheral Events", chapter.transform);
            var a = Colleague("Colleague A", world.transform, new Vector3(-4.5f, 0f, 3.12f), blue);
            var b = Colleague("Colleague B", world.transform, new Vector3(-4.6f, 0f, 2.18f), brown);
            var staffAim = Anchor("Tuesday Colleagues Sightline", world.transform, new Vector3(-4.55f, 1.4f, 2.65f));
            var fridayAim = Anchor("Friday Departure Sightline", world.transform, new Vector3(-4.55f, 1.4f, -1.2f));
            var emptyCorridor = Anchor("Thursday Empty Corridor Sightline", world.transform, new Vector3(-4.9f, 1.4f, 3.22f));
            var windowAim = Anchor("Wednesday Window Sightline", world.transform, new Vector3(5.42f, 2.3f, 1.72f));
            var phone = New("Desk Phone", world.transform);
            phone.transform.position = new Vector3(-2.9f, .808f, 3.18f);
            var phoneVisual = (GameObject)PrefabUtility.InstantiatePrefab(phonePrefab, scene);
            Undo.RegisterCreatedObjectUndo(phoneVisual, "Add S04 phone visual");
            phoneVisual.name = "Visual - SmartPhone";
            phoneVisual.transform.SetParent(phone.transform, false);
            phoneVisual.transform.localPosition = Vector3.zero;
            phoneVisual.transform.localRotation = Quaternion.identity;
            foreach (var hitbox in phoneVisual.GetComponentsInChildren<Collider>(true)) Undo.DestroyObjectImmediate(hitbox);
            var phoneAim = Anchor("Phone Sightline", phone.transform, phone.transform.position + Vector3.up * .035f);
            phoneAim.SetParent(phone.transform, true);
            var rain = (GameObject)PrefabUtility.InstantiatePrefab(rainPrefab, scene);
            Undo.RegisterCreatedObjectUndo(rain, "Add S04 window rain");
            rain.name = "Window Rain - FX_Rain";
            rain.transform.SetParent(world.transform, true);
            rain.transform.position = new Vector3(5.57f, 4.12f, 1.72f);
            rain.transform.rotation = Quaternion.identity;
            rain.transform.localScale = Vector3.one;
            foreach (var particle in rain.GetComponentsInChildren<ParticleSystem>(true))
            {
                particle.transform.localPosition = Vector3.zero;
                particle.transform.localRotation = Quaternion.identity;
                particle.transform.localScale = Vector3.one;
                var main = particle.main;
                main.loop = true;
                main.startSpeed = 0f;
                main.gravityModifier = 0f;
                main.startLifetime = .9f;
                main.startSize = .025f;
                var emission = particle.emission;
                emission.rateOverTime = 75f;
                var shape = particle.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(.025f, .02f, 1.3f);
                var velocity = particle.velocityOverLifetime;
                velocity.enabled = true;
                velocity.space = ParticleSystemSimulationSpace.World;
                velocity.y = new ParticleSystem.MinMaxCurve(-3.5f);
            }
            rain.SetActive(false);
            a.gameObject.SetActive(false); b.gameObject.SetActive(false); phone.SetActive(false);

            var coverObject = NewUI("S04 Exit Cover", presentation);
            coverObject.transform.SetSiblingIndex(0);
            var coverRect = (RectTransform)coverObject.transform;
            Rect(coverRect, Vector2.zero, Vector2.one);
            var cover = Undo.AddComponent<Image>(coverObject);
            cover.color = new Color(0f, 0f, 0f, 0f); cover.raycastTarget = false;
            coverObject.SetActive(false);
            var boundary = Label("V05 Boundary Title", coverObject.transform, font, 42f, new Vector2(.22f, .43f), new Vector2(.78f, .57f));
            boundary.gameObject.SetActive(false);
            var weekday = Label("S04 Weekday", presentation, font, 40f, new Vector2(.33f, .83f), new Vector2(.67f, .95f));
            var message = Label("S04 Voicemail Subtitle", presentation, font, 27f, new Vector2(.12f, .035f), new Vector2(.88f, .215f));
            var phonePanel = NewUI("S04 Phone Voicemail UI", presentation);
            var panelRect = (RectTransform)phonePanel.transform;
            Rect(panelRect, new Vector2(.69f, .64f), new Vector2(.94f, .81f));
            var panelBackground = Undo.AddComponent<Image>(phonePanel);
            panelBackground.color = new Color(.08f, .16f, .22f, .94f); panelBackground.raycastTarget = false;
            var phoneText = Label("Sender and Playback", phonePanel.transform, font, 25f, new Vector2(.06f, .34f), new Vector2(.94f, .91f));
            var progressObject = NewUI("Voicemail Progress", phonePanel.transform);
            var progressRect = (RectTransform)progressObject.transform;
            Rect(progressRect, new Vector2(.10f, .14f), new Vector2(.90f, .25f));
            var progress = Undo.AddComponent<Image>(progressObject);
            progress.color = new Color(.8f, .86f, .7f);
            progress.type = Image.Type.Filled;
            progress.fillMethod = Image.FillMethod.Horizontal;
            progress.fillAmount = 0f; progress.raycastTarget = false;
            phonePanel.SetActive(false);

            var runtime = Undo.AddComponent<PostOfficeWeekController>(chapter.gameObject);
            runtime.chapter = chapter; runtime.chapterVideos = videos; runtime.opening = chapter.opening;
            runtime.controlGate = chapter.controlGate; runtime.presenter = chapter.sequencePresenter;
            runtime.viewCamera = chapter.playerModes.viewCamera; runtime.timeline = timeline;
            runtime.exitCover = cover; runtime.weekdayText = weekday; runtime.voicemailText = message;
            runtime.videoBoundaryText = boundary; runtime.phonePanel = phonePanel;
            runtime.phoneText = phoneText; runtime.phoneProgress = progress;
            runtime.phone = phone.transform; runtime.phoneAim = phoneAim;
            runtime.staffA = a; runtime.staffB = b; runtime.staffAim = staffAim;
            runtime.fridayAim = fridayAim; runtime.windowAim = windowAim; runtime.corridorAim = emptyCorridor;
            runtime.windowRain = rain;
            EditorUtility.SetDirty(runtime);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("PostOffice scene did not save after S04 setup.");
            Undo.CollapseUndoOperations(group);
            Debug.Log("Configured S04 38-second week, colleagues, URP rain, phone UI and protected V05 boundary.");
        }

        private static PostOfficeWeekCue Cue(string key, float from, float to) => new PostOfficeWeekCue { key = key, start = from, end = to };
        private static Material Material(string file, Shader shader, Color color)
        {
            var material = new Material(shader) { name = Path.GetFileNameWithoutExtension(file) };
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, AssetDir + file);
            return material;
        }
        private static Transform Colleague(string name, Transform parent, Vector3 position, Material coat)
        {
            var root = New(name, parent);
            root.transform.position = position;
            var visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Undo.RegisterCreatedObjectUndo(visual, "Add S04 colleague visual");
            visual.name = "Visual - coat capsule";
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = Vector3.up * .88f;
            visual.transform.localScale = new Vector3(.33f, .84f, .33f);
            visual.GetComponent<Renderer>().sharedMaterial = coat;
            Undo.DestroyObjectImmediate(visual.GetComponent<Collider>());
            return root.transform;
        }
        private static Transform Anchor(string name, Transform parent, Vector3 worldPosition)
        {
            var go = New(name, parent);
            go.transform.position = worldPosition;
            return go.transform;
        }
        private static GameObject New(string name, Transform parent)
        {
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Add " + name);
            go.transform.SetParent(parent, false);
            return go;
        }
        private static GameObject NewUI(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Add " + name);
            go.transform.SetParent(parent, false);
            return go;
        }
        private static TMP_Text Label(string name, Transform parent, TMP_FontAsset font, float size, Vector2 min, Vector2 max)
        {
            var go = NewUI(name, parent);
            var rect = (RectTransform)go.transform;
            Rect(rect, min, max);
            var label = Undo.AddComponent<TextMeshProUGUI>(go);
            label.font = font; label.fontSize = size;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(.96f, .91f, .77f);
            label.raycastTarget = false; label.text = "";
            return label;
        }
        private static void Rect(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
#endif
