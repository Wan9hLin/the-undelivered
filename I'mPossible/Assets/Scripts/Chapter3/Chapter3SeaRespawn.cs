using ImPossible.Localization;
using ImPossible.Shared;
using TMPro;
using UnityEngine;

namespace ImPossible.Chapter3
{
    /// <summary>Sea contact returns the player to the chapter entry pose without clearing story progress.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-250)]
    public sealed class Chapter3SeaRespawn : MonoBehaviour
    {
        public Chapter3Foundation chapter;
        public Renderer[] seaSurfaces;
        public CanvasGroup deathScreen;
        public TMP_Text deathLabel;
        [Min(.1f)] public float deathSeconds = 2f;
        [Min(0f)] public float surfaceTolerance = .15f;

        private CharacterController controller;
        private Transform spawn;
        private Vector3 cameraLocalPosition;
        private Quaternion cameraLocalRotation;
        private Chapter3Foundation.PresentationLease deathLease;
        private float elapsed;
        public bool IsDead => deathLease != null;

        private void Awake()
        {
            if (chapter == null || chapter.Player == null || chapter.ViewCamera == null) return;
            controller = chapter.Player.GetComponent<CharacterController>();
            var marker = new GameObject("Ch3 Sea Respawn Pose");
            marker.hideFlags = HideFlags.HideAndDontSave;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(marker, gameObject.scene);
            spawn = marker.transform;
            spawn.SetPositionAndRotation(chapter.Player.transform.position, chapter.Player.transform.rotation);
            cameraLocalPosition = chapter.ViewCamera.transform.localPosition;
            cameraLocalRotation = chapter.ViewCamera.transform.localRotation;
        }

        private void OnEnable()
        {
            if (chapter != null) chapter.ChapterResetting += OnChapterResetting;
            LocalizationManager.LanguageChanged += RefreshLanguage;
            RefreshLanguage(null);
            ShowDeath(false);
        }

        private void Update()
        {
            if (chapter == null || !chapter.IsReady || chapter.IsPaused || chapter.SceneHandoffPending) return;
            if (IsDead)
            {
                if (!deathLease.IsCurrent) { CancelDeath(); return; }
                elapsed += Time.deltaTime;
                if (elapsed >= Mathf.Max(.1f, deathSeconds)) Respawn();
                return;
            }

            if (spawn == null || controller == null || !controller.enabled || deathScreen == null ||
                chapter.Player == null || !chapter.Player.isActiveAndEnabled ||
                chapter.IsLetterInstructionActive || chapter.OwnedPresentationCount > 0 || Time.timeScale <= 0f) return;

            // Use rendered sea height rather than trigger entry: the capsule can overlap a
            // water volume while the player is still safely standing on the quay or a boat.
            Vector3 feet = controller.bounds.center;
            feet.y = controller.bounds.min.y;
            if (seaSurfaces == null) return;
            foreach (var sea in seaSurfaces)
            {
                if (sea == null || !sea.enabled || !sea.gameObject.activeInHierarchy) continue;
                Bounds bounds = sea.bounds;
                if (feet.x < bounds.min.x || feet.x > bounds.max.x ||
                    feet.z < bounds.min.z || feet.z > bounds.max.z ||
                    feet.y > bounds.max.y + surfaceTolerance) continue;

                deathLease = chapter.AcquirePresentation(chapter.Generation, SharedCursorPolicy.Locked);
                if (deathLease == null) return;
                elapsed = 0f;
                ShowDeath(true);
                return;
            }
        }

        private void Respawn()
        {
            if (spawn == null || chapter.Player == null || chapter.ViewCamera == null)
            { CancelDeath(); return; }
            // ResetPose also clears accumulated gravity, pitch and movement feedback.
            chapter.Player.ResetPose(spawn);
            chapter.ViewCamera.transform.localPosition = cameraLocalPosition;
            chapter.Player.SetViewRotation(spawn.rotation * cameraLocalRotation);
            chapter.Player.transform.rotation = spawn.rotation;
            chapter.ViewCamera.transform.localRotation = cameraLocalRotation;
            CancelDeath();
        }

        private void RefreshLanguage(string language)
        {
            if (deathLabel == null) return;
            bool chinese = LocalizationManager.CurrentLanguage.StartsWith("zh");
            deathLabel.text = chinese ? "你已死亡\n<size=45%>正在返回第三章起点…</size>"
                : "YOU DIED\n<size=45%>Returning to the Chapter 3 starting point...</size>";
        }

        private void ShowDeath(bool visible)
        {
            if (deathScreen == null) return;
            deathScreen.alpha = visible ? 1f : 0f;
            deathScreen.interactable = false;
            deathScreen.blocksRaycasts = visible;
        }

        private void CancelDeath()
        {
            deathLease?.Dispose();
            deathLease = null;
            elapsed = 0f;
            ShowDeath(false);
        }

        private void OnChapterResetting(int generation) => CancelDeath();

        private void OnDisable()
        {
            if (chapter != null) chapter.ChapterResetting -= OnChapterResetting;
            LocalizationManager.LanguageChanged -= RefreshLanguage;
            CancelDeath();
        }

        private void OnDestroy()
        {
            if (spawn != null) Destroy(spawn.gameObject);
        }
    }
}
