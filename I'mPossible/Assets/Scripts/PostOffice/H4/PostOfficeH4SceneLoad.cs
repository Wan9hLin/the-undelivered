using System;
using System.Collections;
using ImPossible.CompactDistrict;
using ImPossible.PostOffice.H3;
using ImPossible.Shared;
using ImPossible.Shared.Session;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImPossible.PostOffice.H4
{
    /// <summary>A short-lived cover owns the irreversible scene-load request, including a concurrent new run.</summary>
    [DisallowMultipleComponent]
    public sealed class PostOfficeH4SceneLoad : MonoBehaviour
    {
        public static PostOfficeH4SceneLoad Active { get; private set; }
        public bool IsPending { get; private set; }
        public string Destination { get; private set; }
        public int Generation { get; private set; }
        public float CoverElapsed { get; private set; }
        public AsyncOperation Operation { get; private set; }
        public TMP_Text Label { get; private set; }
        private SharedGameSession session;
        private string restartScene;
        private bool returning, destinationAccepted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Active = null;

        public static PostOfficeH4SceneLoad Begin(string destination, string restart, int generation,
            TMP_FontAsset font, Material material, float minimumSeconds)
        {
            if (Active != null) return Active;
            var root = new GameObject("H4 Loading Cover", typeof(RectTransform), typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler), typeof(PostOfficeH4SceneLoad));
            DontDestroyOnLoad(root);
            var loader = root.GetComponent<PostOfficeH4SceneLoad>();
            Active = loader;
            loader.Destination = destination;
            loader.restartScene = restart;
            loader.Generation = generation;
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 7000;
            var scaler = root.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = .5f;
            var background = new GameObject("Black", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            background.transform.SetParent(root.transform, false);
            var rect = (RectTransform)background.transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = background.GetComponent<UnityEngine.UI.Image>();
            image.color = Color.black; image.raycastTarget = false;
            var textObject = new GameObject("Loading", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(root.transform, false);
            rect = (RectTransform)textObject.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(880f, 90f);
            var text = textObject.GetComponent<TextMeshProUGUI>();
            text.font = font != null ? font : TMP_Settings.defaultFontAsset;
            if (material != null) text.fontSharedMaterial = material;
            text.fontSize = 32f; text.color = new Color(.91f, .945f, 1f);
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false; text.text = "Loading...";
            loader.Label = text;
            loader.session = SharedGameSession.Ensure();
            loader.session.RunResetting += loader.NewRun;
            SceneManager.sceneLoaded += loader.SceneLoaded;
            if (string.IsNullOrWhiteSpace(destination) || !Application.CanStreamedLevelBeLoaded(destination))
            { loader.Fail("Street scene is unavailable."); return loader; }
            loader.IsPending = true;
            loader.StartCoroutine(loader.Load(Mathf.Max(0f, minimumSeconds)));
            return loader;
        }

        private void NewRun()
        {
            returning = true;
            if (Operation == null) Finish(); // No irreversible request exists; the current office already restarted.
        }

        private IEnumerator Load(float minimumSeconds)
        {
            yield return null; // The cover is rendered before loading can block or activate another scene.
            while (CoverElapsed < minimumSeconds)
            {
                if (returning || Generation != GameSessionState.Generation) { Finish(); yield break; }
                CoverElapsed += Mathf.Max(0f, Time.deltaTime);
                yield return null;
            }
            while (Time.timeScale <= 0f) yield return null;
            if (returning || Generation != GameSessionState.Generation) { Finish(); yield break; }
            // The current S06 uses the existing street entry. Its own standalone initialization
            // is retained; this call alone is not the later formal same-run/intro-bypass contract.
            DistrictDeliverySession.EnterFromS06();
            if (!RequestLoad(Destination)) yield break;
            Operation.allowSceneActivation = false;
            while (Operation.progress < .9f) yield return null;
            while (!returning && Time.timeScale <= 0f) yield return null;
            Operation.allowSceneActivation = true;
            while (!Operation.isDone) yield return null;
            if (returning || !destinationAccepted && Generation != GameSessionState.Generation)
            {
                if (!RequestLoad(restartScene)) yield break;
                while (!Operation.isDone) yield return null;
                // The saved Editor start may have prepared S04 in Awake before sceneLoaded.
                // Restart explicitly while still covered, after those startup consumers have run.
                yield return null;
                var restoredChapter = FindFirstObjectByType<PostOfficeChapterOneController>();
                if (restoredChapter != null) restoredChapter.RestartFromS01();
            }
            // Let the existing destination's intro own its first ready frame before removing this cover.
            yield return null;
            Finish();
        }

        private bool RequestLoad(string scene)
        {
            try
            {
                Operation = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
                if (Operation == null) throw new InvalidOperationException("No load operation was returned.");
                return true;
            }
            catch (Exception error) { Fail(error.Message); return false; }
        }

        private void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == Destination)
            {
                if (returning || Generation != GameSessionState.Generation)
                {
                    // OnEnable may have run, but Start must not open an old district or reset the new session.
                    foreach (var root in scene.GetRootGameObjects()) root.SetActive(false);
                }
                else
                {
                    // The existing standalone district may start its own development session in Start.
                    // It owns the game now; that initialization is not an office-side Restart request.
                    destinationAccepted = true;
                    if (session != null) session.RunResetting -= NewRun;
                }
            }
#if UNITY_EDITOR
            if (returning && scene.name == restartScene)
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var chapter in root.GetComponentsInChildren<PostOfficeChapterOneController>(true))
                        chapter.editorPlayStart = PostOfficeChapterOneController.EditorPlayStartPoint.FromBeginning;
#endif
        }

        private void Fail(string reason)
        {
            IsPending = false;
            if (Label != null) Label.text = "Street scene is unavailable.";
            Debug.LogError("H4 loading failed: " + reason, this);
        }

        private void Finish()
        {
            IsPending = false;
            if (Active == this) Active = null;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void OnDisable()
        {
            if (session != null) session.RunResetting -= NewRun;
            SceneManager.sceneLoaded -= SceneLoaded;
            if (Active == this) Active = null;
        }
    }
}
