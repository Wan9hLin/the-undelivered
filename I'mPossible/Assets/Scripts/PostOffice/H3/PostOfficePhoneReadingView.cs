using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ImPossible.PostOffice.H3
{
    /// <summary>
    /// Places the phone reading card beside the lifted phone and fades it in. Showing, closing and input stay with the
    /// S02/S04 phone scripts; this view never writes the overlay CanvasGroup that S04 fades with its week exit.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PostOfficePhoneReadingView : UIBehaviour
    {
        public enum Placement { BesidePhone, LowerCentre }
        public RectTransform card;
        public CanvasGroup cardGroup;
        public Graphic vignette;
        public Placement placement = Placement.BesidePhone;
        // Fractions of the overlay height, measured from the baked lift pose (0.48 m, scale 1.4251264, FOV 60).
        public float leftOfCentre = .2074f, topAboveCentre = .18f, lowerBottomBelowCentre = .337f;
        [Min(0f)] public float maxWidth = 680f, minWidth = 480f, screenMargin = 40f;
        [Min(.01f)] public float vignetteSeconds = .26f, cardSeconds = .2f;
        [Min(0f)] public float cardDelay = .06f;

        private float elapsed;

        protected override void OnEnable()
        {
            base.OnEnable();
            elapsed = 0f;
            ApplyAlpha();
            Place(((RectTransform)transform).rect.size);
        }

        protected override void OnDisable()
        {
            elapsed = 0f;
            base.OnDisable();
        }

        private void Update()
        {
            if (elapsed >= Mathf.Max(vignetteSeconds, cardDelay + cardSeconds)) return;
            // Scaled time, like the lift: a paused game holds the fade and never closes the card.
            elapsed += Time.deltaTime;
            ApplyAlpha();
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            if (IsActive()) Place(((RectTransform)transform).rect.size);
        }

        /// <summary>Lays the card out for an overlay of the given size; the style tool previews at 1920x1080.</summary>
        public void Place(Vector2 overlaySize)
        {
            if (card == null || overlaySize.x <= 0f || overlaySize.y <= 0f) return;
            float left = overlaySize.y * leftOfCentre;
            float width = Mathf.Min(maxWidth, overlaySize.x * .5f - screenMargin - left);
            card.anchorMin = card.anchorMax = new Vector2(.5f, .5f);
            if (placement == Placement.BesidePhone && width >= minWidth)
            {
                card.pivot = new Vector2(0f, 1f);
                card.anchoredPosition = new Vector2(left, overlaySize.y * topAboveCentre);
            }
            else
            {
                // Lower-centre fallback grows upwards; its bottom clears S1's Temporary Status text down to about 3:2.
                width = Mathf.Min(maxWidth, overlaySize.x - 2f * screenMargin);
                card.pivot = new Vector2(.5f, 0f);
                card.anchoredPosition = new Vector2(0f, -overlaySize.y * lowerBottomBelowCentre);
            }
            card.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        }

        private void ApplyAlpha()
        {
            if (vignette != null) vignette.canvasRenderer.SetAlpha(Ease(elapsed / Mathf.Max(.01f, vignetteSeconds)));
            if (cardGroup != null) cardGroup.alpha = Ease((elapsed - cardDelay) / Mathf.Max(.01f, cardSeconds));
        }

        private static float Ease(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
    }
}
