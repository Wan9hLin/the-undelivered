using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace ImPossible.CompactDistrict
{
    internal static class DistrictDeliveryUI
    {
        public static GameObject Canvas(Transform parent, string name, int order, bool interactive = false)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.Canvas), typeof(UnityEngine.UI.CanvasScaler));
            root.transform.SetParent(parent, false);
            root.GetComponent<UnityEngine.Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            root.GetComponent<UnityEngine.Canvas>().sortingOrder = order;
            var scaler = root.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .5f;
            if (interactive)
            {
                root.AddComponent<UnityEngine.UI.GraphicRaycaster>();
                if (Object.FindFirstObjectByType<EventSystem>() == null)
                {
                    var events = new GameObject("District UI EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                    events.transform.SetParent(parent, false);
                }
            }
            return root;
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 size, Vector2 position)
        {
            var root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var rect = (RectTransform)root.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        public static TextMeshProUGUI Text(Transform parent, string name, float size = 22)
        {
            var rect = Rect(parent, name, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(14, 8); rect.offsetMax = new Vector2(-14, -8);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = size;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.raycastTarget = false;
            return text;
        }

        public static UnityEngine.UI.Button Button(Transform parent, string name, Vector2 position, Vector2 size,
            UnityEngine.Events.UnityAction clicked, out TextMeshProUGUI label)
        {
            var rect = Rect(parent, name, new Vector2(.5f, .5f), new Vector2(.5f, .5f), size, position);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = new Color(.16f, .19f, .21f, .98f);
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(clicked);
            label = Text(rect, name + " Label", 21);
            label.alignment = TextAlignmentOptions.Center;
            return button;
        }
    }
}
