using ImPossible.Shared.Session;
using TMPro;
using UnityEngine;

namespace ImPossible.CompactDistrict
{
    /// <summary>Presentation only: the street's existing controllers still own interaction.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(100)]
    public sealed class DistrictInteractionReticle : MonoBehaviour
    {
        public DistrictPlayerViewMotion exploration;
        private GameObject canvasRoot;
        private TextMeshProUGUI dot;
        private TMP_FontAsset chapterOneFont;

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            GameSessionState.SessionReset += ResetRun;
            EnsureView();
            Hide();
        }

        private void EnsureView()
        {
            if (canvasRoot != null || exploration == null || !exploration.SupportsScene) return;
            canvasRoot = DistrictDeliveryUI.Canvas(transform, "Chapter One Style Interaction Reticle", 46);
            var scaler = canvasRoot.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = .5f;
            var rect = DistrictDeliveryUI.Rect(canvasRoot.transform, "Center Dot",
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(24f, 24f) * 1.5f, Vector2.zero);
            dot = rect.gameObject.AddComponent<TextMeshProUGUI>();
            chapterOneFont = TMP_Settings.defaultFontAsset;
            dot.font = chapterOneFont;
            dot.fontSize = 18f * 1.5f;
            dot.color = Color.white;
            dot.alignment = TextAlignmentOptions.Midline;
            dot.textWrappingMode = TextWrappingModes.NoWrap;
            dot.raycastTarget = false;
            dot.text = "\u2022";
        }

        private void LateUpdate()
        {
            EnsureView();
            if (dot == null || exploration == null) { Hide(); return; }
            // The scene font tool also operates in Play Mode; keep the exact Ch1 glyph/material.
            if (chapterOneFont != null)
            {
                if (dot.font != chapterOneFont) dot.font = chapterOneFont;
                if (dot.fontSharedMaterial != chapterOneFont.material) dot.fontSharedMaterial = chapterOneFont.material;
            }
            var viewport = exploration.viewCamera != null ? exploration.viewCamera.rect : new Rect(0f, 0f, 1f, 1f);
            dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = viewport.center;
            canvasRoot.SetActive(exploration.CanExplore);
        }

        private void ResetRun(int _) => Hide();
        private void Hide() { if (canvasRoot != null) canvasRoot.SetActive(false); }
        private void OnDisable()
        {
            GameSessionState.SessionReset -= ResetRun;
            Hide();
        }
        private void OnDestroy() { if (canvasRoot != null) Destroy(canvasRoot); }
    }

    internal static class DistrictFirstPersonStyle
    {
        // Same reference geometry and typography as PostOfficeS02Choice.CreateText.
        public static void ApplyPrompt(TextMeshProUGUI text, RectTransform layout)
        {
            if (text == null || layout == null) return;
            var canvas = text.GetComponentInParent<Canvas>();
            var scaler = canvas != null ? canvas.GetComponent<UnityEngine.UI.CanvasScaler>() : null;
            float scale = scaler != null ? Mathf.Max(.1f, scaler.referenceResolution.y / 720f) : 1f;
            if (scaler != null) scaler.matchWidthOrHeight = .5f;
            layout.anchorMin = layout.anchorMax = layout.pivot = new Vector2(.5f, .5f);
            layout.anchoredPosition = new Vector2(0f, -280f) * scale;
            layout.sizeDelta = new Vector2(1060f, 58f) * scale;
            if (text.rectTransform != layout)
            {
                text.rectTransform.anchorMin = Vector2.zero;
                text.rectTransform.anchorMax = Vector2.one;
                text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            }
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = 23f * scale;
            text.color = new Color(1f, .83f, .55f, 1f);
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
        }
    }
}
