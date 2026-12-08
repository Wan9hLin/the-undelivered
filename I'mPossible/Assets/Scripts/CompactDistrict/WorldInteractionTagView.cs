using ImPossible.Localization;
using TMPro;
using UnityEngine;

namespace ImPossible.CompactDistrict
{
    /// <summary>Projects a world anchor onto a non-interactive overlay owned by a chapter selector.</summary>
    [DisallowMultipleComponent]
    public sealed class WorldInteractionTagView : MonoBehaviour
    {
        [SerializeField] private Canvas worldCanvas;
        [SerializeField] private TextMeshProUGUI keyLabel;
        [SerializeField] private TextMeshProUGUI actionLabel;
        [SerializeField] private RectTransform tagContent;
        [SerializeField] private CanvasGroup visibility;
        [SerializeField] private UnityEngine.UI.CanvasScaler canvasScaler;
        [SerializeField] private Vector2 minimumSize = new Vector2(300f, 56f);
        [SerializeField] private Vector2 screenOffset = new Vector2(0f, 24f);
        [SerializeField, Min(0f)] private float safeMargin = 12f;
        private Transform anchor;
        private Camera viewCamera;
        private string actionKey;
        private bool layoutDirty = true;
        private Vector2 measuredMinimumSize;
        private RectTransform keycap;
        private bool measuredRow;
        private float keyToActionGap, labelVerticalInset;

        // Keep the serialized worldCanvas field and component identity for existing scene references.
        public bool IsConfigured
        {
            get
            {
                CacheView();
                return worldCanvas != null && worldCanvas.transform == transform &&
                    worldCanvas.renderMode == RenderMode.ScreenSpaceOverlay &&
                    canvasScaler != null && canvasScaler.gameObject == gameObject &&
                    canvasScaler.uiScaleMode == UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize &&
                    tagContent != null && tagContent.parent == transform && visibility != null &&
                    visibility.transform == tagContent && keyLabel != null && actionLabel != null &&
                    keycap != null && keycap.parent == tagContent &&
                    keyLabel.transform.IsChildOf(tagContent) && actionLabel.transform.IsChildOf(tagContent);
            }
        }

        public bool IsVisible => isActiveAndEnabled && worldCanvas != null && worldCanvas.isActiveAndEnabled &&
            tagContent != null && tagContent.gameObject.activeInHierarchy && visibility != null && visibility.alpha > 0f;

        private void Awake() { CacheView(); SetVisible(false); }
        private void OnDisable() => Hide();

        private void OnValidate() => layoutDirty = true;

        private void CacheView()
        {
            // The migrated prefab has one explicit TagContent child. This also supports migration
            // through an Editor that has not yet imported the new serialized reference fields.
            if (tagContent == null) tagContent = transform.Find("TagContent") as RectTransform;
            if (visibility == null && tagContent != null) visibility = tagContent.GetComponent<CanvasGroup>();
            if (canvasScaler == null) canvasScaler = GetComponent<UnityEngine.UI.CanvasScaler>();
            if (keycap == null && keyLabel != null) keycap = keyLabel.transform.parent as RectTransform;
        }

        public void Show(Transform targetAnchor, Camera camera, string localizedActionKey)
        {
            anchor = targetAnchor;
            viewCamera = camera;
            if (!IsConfigured || anchor == null || viewCamera == null)
            {
                Hide();
                return;
            }
            gameObject.SetActive(true);
            worldCanvas.targetDisplay = camera.targetDisplay;
            keyLabel.text = "E";
            if (actionKey != localizedActionKey)
            {
                actionKey = localizedActionKey;
                RefreshLanguage();
            }
            FollowAnchor();
        }

        public void RefreshLanguage()
        {
            if (actionLabel != null && !string.IsNullOrEmpty(actionKey))
                actionLabel.text = LocalizationManager.Get(actionKey);
            layoutDirty = true;
        }

        /// <summary>Re-evaluate before input dispatch as well as after the camera's LateUpdate.</summary>
        public bool FollowAnchor()
        {
            if (!IsConfigured || !isActiveAndEnabled || !worldCanvas.isActiveAndEnabled ||
                anchor == null || !anchor.gameObject.activeInHierarchy || viewCamera == null ||
                !viewCamera.isActiveAndEnabled)
            {
                SetVisible(false);
                return false;
            }

            Vector3 viewport = viewCamera.WorldToViewportPoint(anchor.position);
            // Reject the original anchor before clamping the UI: offscreen targets get no edge marker.
            if (!Finite(viewport.x) || !Finite(viewport.y) || !Finite(viewport.z) ||
                viewport.z <= viewCamera.nearClipPlane || viewport.x < 0f || viewport.x > 1f ||
                viewport.y < 0f || viewport.y > 1f)
            {
                SetVisible(false);
                return false;
            }

            var canvasRect = (RectTransform)worldCanvas.transform;
            if (layoutDirty || measuredMinimumSize != minimumSize)
            {
                // A newly enabled Canvas must have its scaler/rect resolved before measuring child text.
                Canvas.ForceUpdateCanvases();
                Vector2 preferred = actionLabel.GetPreferredValues(actionLabel.text, Mathf.Infinity, Mathf.Infinity);
                RectTransform labelRect = actionLabel.rectTransform;
                if (!measuredRow)
                {
                    // Measure the original prefab spacing in one coordinate space, independent of anchors.
                    float keyRight = keycap.localPosition.x + keycap.rect.xMax;
                    float actionLeft = labelRect.localPosition.x + labelRect.rect.xMin;
                    keyToActionGap = Mathf.Max(0f, actionLeft - keyRight);
                    labelVerticalInset = labelRect.offsetMin.y - labelRect.offsetMax.y;
                    measuredRow = true;
                }
                float rowWidth = keycap.rect.width + keyToActionGap + preferred.x;
                tagContent.sizeDelta = new Vector2(Mathf.Max(minimumSize.x, rowWidth + 12f),
                    Mathf.Max(minimumSize.y, preferred.y + labelVerticalInset + 8f));
                // Center the visible key + action row, rather than its wider transparent container.
                keycap.anchorMin = new Vector2(.5f, keycap.anchorMin.y);
                keycap.anchorMax = new Vector2(.5f, keycap.anchorMax.y);
                keycap.pivot = new Vector2(0f, keycap.pivot.y);
                keycap.anchoredPosition = new Vector2(-rowWidth * .5f, keycap.anchoredPosition.y);
                labelRect.anchorMin = new Vector2(.5f, labelRect.anchorMin.y);
                labelRect.anchorMax = new Vector2(.5f, labelRect.anchorMax.y);
                labelRect.pivot = new Vector2(0f, labelRect.pivot.y);
                labelRect.sizeDelta = new Vector2(preferred.x, labelRect.sizeDelta.y);
                labelRect.anchoredPosition = new Vector2(-rowWidth * .5f + keycap.rect.width + keyToActionGap,
                    labelRect.anchoredPosition.y);
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(tagContent);
                measuredMinimumSize = minimumSize;
                layoutDirty = false;
            }

            Rect cameraPixels = viewCamera.pixelRect;
            Rect safePixels = Screen.safeArea;
            Vector2 pixelMin = Vector2.Max(cameraPixels.min, safePixels.min);
            Vector2 pixelMax = Vector2.Min(cameraPixels.max, safePixels.max);
            Vector2 screenPoint = viewCamera.WorldToScreenPoint(anchor.position);
            if (pixelMax.x <= pixelMin.x || pixelMax.y <= pixelMin.y ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, pixelMin, null, out Vector2 safeMin) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, pixelMax, null, out Vector2 safeMax) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, null, out Vector2 position))
            {
                SetVisible(false);
                return false;
            }

            safeMin += Vector2.one * safeMargin;
            safeMax -= Vector2.one * safeMargin;
            Rect bounds = tagContent.rect;
            if (bounds.width <= 0f || bounds.height <= 0f ||
                bounds.width > safeMax.x - safeMin.x || bounds.height > safeMax.y - safeMin.y)
            {
                SetVisible(false);
                return false;
            }
            position += screenOffset;
            position.x = Mathf.Clamp(position.x, safeMin.x - bounds.xMin, safeMax.x - bounds.xMax);
            position.y = Mathf.Clamp(position.y, safeMin.y - bounds.yMin, safeMax.y - bounds.yMax);
            // Local position is the pivot in canvas coordinates, independent of the content's anchors.
            tagContent.localPosition = new Vector3(position.x, position.y, 0f);
            SetVisible(true);
            return IsVisible;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private void SetVisible(bool visible)
        {
            if (visibility == null) return;
            visibility.alpha = visible ? 1f : 0f;
            visibility.interactable = false;
            visibility.blocksRaycasts = false;
        }

        public void Hide()
        {
            anchor = null;
            viewCamera = null;
            SetVisible(false);
        }
    }
}

