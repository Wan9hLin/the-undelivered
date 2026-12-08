using System;
using System.Collections.Generic;
using ImPossible.Localization;
using ImPossible.Shared;
using TMPro;
using UnityEngine;

namespace ImPossible.Chapter3
{
    /// <summary>Generic cue-driven paper view. The scene owns input, completion and the chapter generation.</summary>
    [DisallowMultipleComponent]
    public sealed class Chapter3NoteView : MonoBehaviour
    {
        public Chapter3Foundation chapter;
        public CanvasGroup root;
        public UnityEngine.UI.RawImage paper;
        public TMP_Text title;
        public TMP_Text[] rows = Array.Empty<TMP_Text>();
        [Min(1f)] public float charactersPerSecond = 24f;
        [Header("Completed note docking")]
        [Min(.1f)] public float dockDuration = .6f;
        [Range(.1f, .9f)] public float dockScale = .625f;
        [Min(0f)] public float dockMargin = 24f;
        private Chapter3NoteDefinition definition;
        private int generation, completedCount, writing = -1;
        private float visibleCharacters;
        private AudioSource writingSource;
        private RectTransform dockedPaper;
        private TMP_Text dockedTitle;
        private TMP_Text[] dockedRows;
        private Chapter3NoteSnapshot dockedSnapshot;
        private float dockElapsed;
        public int WrittenCount => completedCount;
        public bool IsComplete => definition != null && completedCount == definition.entries.Length;
        public bool HasDockedNote => dockedPaper != null;
        /// <summary>The final comparison samples this visible paper before the writing presentation is released.</summary>
        public RectTransform DockedPaper => dockedPaper;
        public bool DockingComplete => HasDockedNote && dockElapsed >= Mathf.Max(.1f, dockDuration);
        public string BindingIssue => chapter == null || root == null || paper == null || paper.texture == null ||
            title == null || rows == null || rows.Length == 0 || Array.Exists(rows, r => r == null) ||
            paper.transform.parent != root.transform || !title.transform.IsChildOf(paper.transform) ||
            Array.Exists(rows, r => !r.transform.IsChildOf(paper.transform))
            ? "Bind the chapter, note CanvasGroup, Original Note.PNG and its child title / note rows." : null;

        private void OnEnable() => LocalizationManager.LanguageChanged += RefreshLanguage;
        private void OnDisable() { LocalizationManager.LanguageChanged -= RefreshLanguage; Clear(); }

        public void Begin(Chapter3NoteDefinition content, int expectedGeneration, bool keepDockedNote = false)
        {
            if (BindingIssue != null || content == null || content.entries == null || content.entries.Length == 0 ||
                content.entries.Length > rows.Length) throw new InvalidOperationException("Invalid note bindings or content.");
            var ids = new HashSet<string>(); var cues = new HashSet<string>();
            foreach (var entry in content.entries)
                if (entry == null || string.IsNullOrWhiteSpace(entry.id) || string.IsNullOrWhiteSpace(entry.cueId) ||
                    string.IsNullOrWhiteSpace(entry.textKey) || !ids.Add(entry.id) || !cues.Add(entry.cueId))
                    throw new InvalidOperationException("Note entries require unique IDs, cues and localized text keys.");
            if (!keepDockedNote) ClearDockedNote();
            ClearWriting(); definition = content; generation = expectedGeneration;
            RefreshLanguage(null); SetVisible(true);
        }

        /// <summary>Copies only the existing paper and text, never the scene's controller or input owners.</summary>
        public bool BeginDocking(Chapter3NoteSnapshot snapshot, int expectedGeneration)
        {
            if (BindingIssue != null || snapshot == null || snapshot.Generation != expectedGeneration ||
                !chapter.IsCurrent(expectedGeneration) || snapshot.Entries.Count > rows.Length) return false;
            var sourceTexts = paper.GetComponentsInChildren<TMP_Text>(true);
            int titleIndex = Array.IndexOf(sourceTexts, title);
            if (titleIndex < 0 || Array.Exists(rows, row => Array.IndexOf(sourceTexts, row) < 0)) return false;
            ClearDockedNote();
            Canvas.ForceUpdateCanvases();
            dockedPaper = Instantiate(paper.gameObject, paper.transform.parent, false).GetComponent<RectTransform>();
            dockedPaper.name = "CompletedFerryNote";
            dockedPaper.SetAsLastSibling();
            var copiedTexts = dockedPaper.GetComponentsInChildren<TMP_Text>(true);
            dockedTitle = copiedTexts[titleIndex];
            dockedRows = new TMP_Text[rows.Length];
            for (int i = 0; i < rows.Length; i++) dockedRows[i] = copiedTexts[Array.IndexOf(sourceTexts, rows[i])];
            foreach (var graphic in dockedPaper.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                graphic.raycastTarget = false;
            dockedSnapshot = snapshot; generation = expectedGeneration; dockElapsed = 0f;
            RefreshDockedLanguage();
            paper.gameObject.SetActive(false);
            UpdateDockLayout(); SetVisible(true);
            return true;
        }

        public bool WriteCue(string cue, int expectedGeneration)
        {
            if (definition == null || generation != expectedGeneration || !chapter.IsCurrent(generation)) return false;
            int index = Array.FindIndex(definition.entries, e => e.cueId == cue);
            if (index < 0 || index > completedCount) return false;
            if (index < completedCount || writing == index) return true;
            writing = index; visibleCharacters = 0f;
            rows[index].gameObject.SetActive(true); rows[index].maxVisibleCharacters = 0;
            return true;
        }

        public bool IsEntryWritten(int index) => index >= 0 && index < completedCount;
        private void Update()
        {
            if (chapter == null || !chapter.IsCurrent(generation) || chapter.IsPaused || Time.timeScale <= 0f) return;
            if (HasDockedNote && !DockingComplete) dockElapsed += Time.deltaTime;
            if (writing < 0) return;
            if (writingSource == null) writingSource = SharedAudioOneShot.Create(this, "Audio Note Writing");
            if (!writingSource.isPlaying && SharedAudioManager.Prepare(writingSource, "ch3.write")) writingSource.Play();
            var row = rows[writing]; row.ForceMeshUpdate();
            visibleCharacters += Mathf.Max(1f, charactersPerSecond) * Time.deltaTime;
            row.maxVisibleCharacters = Mathf.FloorToInt(visibleCharacters);
            if (row.maxVisibleCharacters < row.textInfo.characterCount) return;
            row.maxVisibleCharacters = int.MaxValue; completedCount++; writing = -1;
            SharedAudioManager.Stop(writingSource);
        }

        private void LateUpdate() => UpdateDockLayout();

        private void UpdateDockLayout()
        {
            if (dockedPaper == null || paper == null || paper.transform.parent is not RectTransform parent) return;
            var source = paper.rectTransform;
            Vector3 originalScale = source.localScale;
            Vector2 size = Vector2.Scale(source.rect.size, new Vector2(Mathf.Abs(originalScale.x), Mathf.Abs(originalScale.y)));
            Vector2 anchor = parent.rect.min + Vector2.Scale(parent.rect.size, source.anchorMin);
            Vector2 center = anchor + source.anchoredPosition + Vector2.Scale(source.rect.center, (Vector2)originalScale);
            float margin = Mathf.Max(0f, dockMargin);
            // Reserve the central paper's full bounds plus a gap, including at 4:3 or after a window resize.
            float availableWidth = center.x - size.x * .5f - parent.rect.xMin - margin * 2f;
            float fit = Mathf.Min(Mathf.Max(1f, availableWidth) / Mathf.Max(1f, size.x),
                Mathf.Max(1f, parent.rect.height - margin * 2f) / Mathf.Max(1f, size.y));
            float scale = Mathf.Min(Mathf.Clamp(dockScale, .1f, .9f), fit);
            Vector3 targetScale = originalScale * scale;
            float halfHeight = size.y * scale * .5f;
            Vector2 targetCenter = new Vector2(parent.rect.xMin + margin + size.x * scale * .5f,
                Mathf.Clamp(center.y, parent.rect.yMin + margin + halfHeight, parent.rect.yMax - margin - halfHeight));
            Vector2 targetPosition = targetCenter - anchor - Vector2.Scale(source.rect.center, (Vector2)targetScale);
            // Same duration and easing as DistrictDeliveryHub's entry docking.
            float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(dockElapsed / Mathf.Max(.1f, dockDuration)));
            dockedPaper.anchoredPosition = Vector2.Lerp(source.anchoredPosition, targetPosition, progress);
            dockedPaper.localScale = Vector3.Lerp(originalScale, targetScale, progress);
        }

        public Chapter3NoteSnapshot CaptureSnapshot(int sessionGeneration) => IsComplete
            ? new Chapter3NoteSnapshot(definition, generation, sessionGeneration) : null;
        public void SetVisible(bool visible)
        {
            if (root == null) return;
            root.alpha = visible ? 1f : 0f; root.interactable = root.blocksRaycasts = visible;
        }
        public void Clear()
        {
            ClearDockedNote(); ClearWriting();
        }
        private void ClearWriting()
        {
            SharedAudioManager.Stop(writingSource);
            definition = null; writing = -1; completedCount = 0; visibleCharacters = 0f;
            if (paper != null) paper.gameObject.SetActive(true);
            if (title != null) title.text = "";
            if (rows != null) foreach (var row in rows) if (row != null)
            { row.text = ""; row.maxVisibleCharacters = 0; row.gameObject.SetActive(false); }
            SetVisible(false);
        }
        private void ClearDockedNote()
        {
            if (dockedPaper != null)
            {
                dockedPaper.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(dockedPaper.gameObject); else DestroyImmediate(dockedPaper.gameObject);
            }
            dockedPaper = null; dockedTitle = null; dockedRows = null; dockedSnapshot = null; dockElapsed = 0f;
            if (paper != null) paper.gameObject.SetActive(true);
        }
        private void RefreshDockedLanguage()
        {
            if (dockedPaper == null || dockedSnapshot == null) return;
            dockedTitle.text = LocalizationManager.Get(dockedSnapshot.TitleKey);
            dockedTitle.maxVisibleCharacters = int.MaxValue;
            for (int i = 0; i < dockedRows.Length; i++)
            {
                bool visible = i < dockedSnapshot.Entries.Count;
                dockedRows[i].gameObject.SetActive(visible);
                if (visible) dockedRows[i].text = "•  " + LocalizationManager.Get(dockedSnapshot.Entries[i].TextKey);
                dockedRows[i].maxVisibleCharacters = int.MaxValue;
            }
        }
        private void RefreshLanguage(string _)
        {
            RefreshDockedLanguage();
            if (definition == null) return;
            float progress = writing >= 0 && rows[writing].textInfo.characterCount > 0
                ? visibleCharacters / rows[writing].textInfo.characterCount : 0f;
            title.text = LocalizationManager.Get(definition.titleKey);
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].gameObject.SetActive(i < definition.entries.Length && (i < completedCount || i == writing));
                if (i >= definition.entries.Length) continue;
                rows[i].text = "•  " + LocalizationManager.Get(definition.entries[i].textKey);
                rows[i].ForceMeshUpdate(true);
                rows[i].maxVisibleCharacters = i < completedCount ? int.MaxValue : 0;
            }
            if (writing >= 0)
            {
                visibleCharacters = progress * rows[writing].textInfo.characterCount;
                rows[writing].maxVisibleCharacters = Mathf.FloorToInt(visibleCharacters);
            }
        }
    }
}
