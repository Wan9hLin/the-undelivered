using ImPossible.Localization;
using ImPossible.Shared;
using ImPossible.Shared.Interaction;
using ImPossible.Shared.Session;
using ImPossible.CompactDistrict.Q1;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ImPossible.CompactDistrict
{
    [DefaultExecutionOrder(-150)]
    public sealed class DistrictDeliveryInspectionController : MonoBehaviour
    {
        private CompactDistrictTestPlayer player;
        private Q1DeliveryController q1;
        private Camera view;
        private PlayerControlGate gate;
        private PlayerControlGate.Lease lease;
        private ObjectInspectionPresenter presenter;
        private GameObject template;
        private GameObject canvas;
        private TextMeshPro paperText;
        private TextMeshProUGUI heading, letterLabel, noteLabel, flipLabel, closeLabel;
        private UnityEngine.UI.Button flipButton;
        private GameObject stampTemplate;
        private Material stampMaterial;
        private DeliveryTaskId current;
        private bool back, note;
        private readonly InspectionInputAdapter escape = new InspectionInputAdapter();
        public bool IsOpen => presenter != null && presenter.IsOpen;
        public DeliveryTaskId Current => current;

        public void Configure(CompactDistrictTestPlayer districtPlayer, Camera camera, Q1DeliveryController owner, Texture2D holdStamp = null)
        {
            player = districtPlayer; view = camera; q1 = owner;
            gate = player.ControlGate;
            presenter = gameObject.AddComponent<ObjectInspectionPresenter>();
            BuildTemplate(); BuildControls();
            if (holdStamp != null)
            {
                stampTemplate = GameObject.CreatePrimitive(PrimitiveType.Quad);
                stampTemplate.name = "Existing S01 HOLD Stamp";
                stampTemplate.transform.SetParent(template.transform, false);
                stampTemplate.transform.localPosition = new Vector3(.29f, .19f, .024f);
                stampTemplate.transform.localRotation = Quaternion.Euler(0, 180, 0);
                stampTemplate.transform.localScale = new Vector3(.13f, .10f, 1);
                Destroy(stampTemplate.GetComponent<Collider>());
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                stampMaterial = new Material(shader != null ? shader : Shader.Find("Sprites/Default"));
                stampMaterial.mainTexture = holdStamp; stampMaterial.SetTexture("_BaseMap", holdStamp);
                stampTemplate.GetComponent<Renderer>().sharedMaterial = stampMaterial;
            }
            canvas.SetActive(false);
        }

        private bool CanOpen => player != null && view != null && gate != null && DistrictDeliverySession.BagEquipped &&
            q1 != null && !q1.IsStoryBusy && !player.InputSuppressed &&
            !gate.HasBlockingOwnerExcept(lease, ControlChannels.All) && !gate.InputConsumed;

        private void Update()
        {
            if (player == null) return;
            // Pause owns an additional lease without cancelling the existing inspection.
            if (CompactDistrictDemoController.BlocksInputFor(this)) return;
            if (IsOpen && (!DistrictDeliverySession.CanInspect(current) || !CanOpen)) { Close(); return; }
            var keys = Keyboard.current;
            if (keys == null) return;
            if (IsOpen && keys.escapeKey.wasPressedThisFrame)
            {
                escape.ConsumeEscape(); gate.ConsumeInput(); presenter.RequestClose(); return;
            }
            int requested = keys.digit1Key.wasPressedThisFrame ? 1 : keys.digit2Key.wasPressedThisFrame ? 2 : 0;
            if (requested == 0 || !CanOpen || !IsOpen && !player.CursorLocked) return;
            if (IsOpen && current == DistrictDeliveryCatalog.FromDisplayNumber(requested)) return;
            Open(DistrictDeliveryCatalog.FromDisplayNumber(requested));
        }

        public void Open(DeliveryTaskId id)
        {
            if (!CanOpen || !DistrictDeliverySession.CanInspect(id)) return;
            Close(); current = id; note = back = false;
            lease = gate.Acquire(ControlChannels.All, SharedCursorPolicy.Free);
            presenter.OpenFixed(template, view, .6f, 0f, Refresh, Close);
            paperText = presenter.ActiveProxy.GetComponentInChildren<TextMeshPro>(true);
            canvas.SetActive(true); Refresh();
        }

        public void Close()
        {
            if (presenter != null) presenter.Cancel();
            if (canvas != null) canvas.SetActive(false);
            paperText = null;
            lease?.Dispose(); lease = null;
        }

        private void Refresh(string _) => Refresh();
        private void Refresh()
        {
            if (heading == null || !IsOpen) return;
            string prefix = DistrictDeliveryCatalog.ContentPrefix(current);
            heading.text = LocalizationManager.Get(prefix + ".label") + " · " +
                LocalizationManager.Get(DistrictDeliverySession.IsArchiveCopy(current) ? "district.inspect.copy" : "district.inspect.original");
            letterLabel.text = LocalizationManager.Get("district.inspect.letter");
            noteLabel.text = LocalizationManager.Get("district.inspect.note");
            flipLabel.text = LocalizationManager.Get(back ? "district.inspect.front" : "district.inspect.back");
            closeLabel.text = LocalizationManager.Get("district.inspect.close");
            flipButton.interactable = !note;
            string content = note ? LocalizationManager.Get(DistrictDeliveryCatalog.NoteKey(current)) : LocalizationManager.Get(prefix + (back ? ".back" : ".front"));

            if (paperText != null) paperText.text = content;
            if (presenter.ActiveProxy != null)
            {
                Transform stamp = presenter.ActiveProxy.transform.Find("Existing S01 HOLD Stamp");
                if (stamp != null) stamp.gameObject.SetActive(false);
            }
        }

        private void BuildTemplate()
        {
            template = new GameObject("Delivery Readable Paper Template");
            template.transform.SetParent(transform, false);
            var paper = GameObject.CreatePrimitive(PrimitiveType.Cube);
            paper.transform.SetParent(template.transform, false);
            paper.transform.localScale = new Vector3(.82f, .54f, .015f);
            Destroy(paper.GetComponent<Collider>());
            var colors = new MaterialPropertyBlock();
            colors.SetColor("_BaseColor", new Color(.91f, .86f, .72f));
            colors.SetColor("_Color", new Color(.91f, .86f, .72f));
            paper.GetComponent<Renderer>().SetPropertyBlock(colors);
            var textObject = new GameObject("Letter Or Emilia Note", typeof(TextMeshPro));
            textObject.transform.SetParent(template.transform, false);
            textObject.transform.localPosition = new Vector3(0, 0, .018f);
            textObject.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var text = textObject.GetComponent<TextMeshPro>();
            text.font = TMP_Settings.defaultFontAsset;
            text.rectTransform.sizeDelta = new Vector2(.70f, .44f);
            text.fontSize = 2; text.enableAutoSizing = true; text.fontSizeMin = .5f; text.fontSizeMax = 2.5f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(.13f, .16f, .19f);
            template.SetActive(false);
        }

        private void BuildControls()
        {
            canvas = DistrictDeliveryUI.Canvas(transform, "Delivery Inspection Controls", 65, true);
            var titleRect = DistrictDeliveryUI.Rect(canvas.transform, "Inspection Heading", new Vector2(.5f, 1),
                new Vector2(.5f, 1), new Vector2(1000, 58), new Vector2(0, -25));
            titleRect.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(.06f, .08f, .10f, .95f);
            heading = DistrictDeliveryUI.Text(titleRect, "Selected QID", 25);
            heading.alignment = TextAlignmentOptions.Center;
            DistrictDeliveryUI.Button(canvas.transform, "Letter", new Vector2(-300, -260), new Vector2(180, 52),
                () => { if (CompactDistrictDemoController.BlocksInputFor(this)) return; note = false; Refresh(); }, out letterLabel);
            DistrictDeliveryUI.Button(canvas.transform, "Flip", new Vector2(-100, -260), new Vector2(180, 52),
                () => { if (CompactDistrictDemoController.BlocksInputFor(this)) return; back = !back; Refresh(); }, out flipLabel);
            flipButton = flipLabel.GetComponentInParent<UnityEngine.UI.Button>();
            DistrictDeliveryUI.Button(canvas.transform, "Emilia Note", new Vector2(100, -260), new Vector2(180, 52),
                () =>
                {
                    if (CompactDistrictDemoController.BlocksInputFor(this)) return;
                    note = true; Refresh();
                    if (current == DeliveryTaskId.RoseBadge)
                        DistrictDeliverySession.Set(DistrictDeliverySession.RoseBadgeMemoRead, true);
                }, out noteLabel);
            DistrictDeliveryUI.Button(canvas.transform, "Close", new Vector2(300, -260), new Vector2(180, 52),
                () => { if (CompactDistrictDemoController.BlocksInputFor(this)) return; escape.ConsumeEscape(); gate.ConsumeInput(); presenter.RequestClose(); }, out closeLabel);
        }

        private void OnEnable()
        {
            GameSessionState.SessionReset += ResetForRun;
            LocalizationManager.LanguageChanged += Refresh;
        }
        private void ResetForRun(int _) => Close();
        private void OnDisable()
        {
            GameSessionState.SessionReset -= ResetForRun;
            LocalizationManager.LanguageChanged -= Refresh;
            Close();
        }
        private void OnDestroy() { if (stampMaterial != null) Destroy(stampMaterial); }
    }
}
