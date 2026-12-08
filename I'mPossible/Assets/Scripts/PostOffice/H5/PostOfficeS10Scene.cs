using System;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using UnityEngine;

namespace ImPossible.PostOffice.H5
{
    /// <summary>S10-only props and editable anchors. Does not advance sorting, dialogue or cameras.</summary>
    [DefaultExecutionOrder(-170)]
    [DisallowMultipleComponent]
    public sealed class PostOfficeS10Scene : MonoBehaviour
    {
        public PostOfficeS10Controller owner;
        public PostOfficeAmbientWorkers ambientWorkers;
        public GameObject fifthBasket;
        [Tooltip("Authored, initially hidden envelope revealed after the first fifth-basket delivery lands.")]
        public GameObject deliveredLetter;
        public GameObject secondDeliveredLetter;
        [Header("Authored ending variants")]
        public GameObject laterEndingNote, laterEndingLetters;
        public GameObject worthEndingNote, worthEndingLetters;
        public GameObject worthDeliveredLetter, worthSecondDeliveredLetter;
        public GameObject[] hiddenDeskProps = Array.Empty<GameObject>();
        public Transform fifthBasketEntry, fifthBasketLanding;
        public Transform tableClock;
        public GameObject coworker;
        public Animation coworkerAnimation;
        public AnimationClip seatedWork;
        [Range(0f, 1f)] public float workOffset = .31f;
        public Transform coworkerSeat, coworkerHome, coworkerStand, coworkerApproach, coworkerRetreat;
        public Transform coworkerLookTarget, alignedCamera;
        [Tooltip("S10 opening close-up of the authored basket tag and notes; independent from the ending path.")]
        public Transform basketIntroCamera;
        public Transform[] approachRoute = Array.Empty<Transform>();
        public Transform[] pullbackRoute = Array.Empty<Transform>();
        public GameObject anchorsRoot;

        private bool[] propVisibility;
        private GameObject[] endingGroups;
        private bool[] endingVisibility;
        private bool captured, presenting, working;
        private float workSeconds;
        private Vector3 homePosition;
        private Quaternion homeRotation;
        private bool animatorEnabled, rootMotion;
        private Animator animator;
        private Transform[] deliveryLandings = Array.Empty<Transform>();
        public bool IsPresenting => presenting;
        public bool IsCoworkerWorking => presenting && working;
        public float WorkSeconds => workSeconds;
        public PostOfficeS10EndingVariant PresentedEnding { get; private set; }
        public GameObject ActiveDeliveredLetter => PresentedEnding == PostOfficeS10EndingVariant.WorthDeliver
            ? worthDeliveredLetter : deliveredLetter;
        public GameObject ActiveSecondDeliveredLetter => PresentedEnding == PostOfficeS10EndingVariant.WorthDeliver
            ? worthSecondDeliveredLetter : secondDeliveredLetter;
        private const string StateName = "S10 Seated Work";

        public bool HasEndingBindings
        {
            get
            {
                if (fifthBasket == null) return false;
                var groups = new[] { laterEndingNote, laterEndingLetters, worthEndingNote, worthEndingLetters };
                for (int i = 0; i < groups.Length; i++)
                {
                    if (groups[i] == null || groups[i].transform.parent != fifthBasket.transform) return false;
                    for (int j = 0; j < i; j++) if (groups[i] == groups[j]) return false;
                }
                return IsLetterIn(deliveredLetter, laterEndingLetters) &&
                    IsLetterIn(secondDeliveredLetter, laterEndingLetters) && deliveredLetter != secondDeliveredLetter &&
                    IsLetterIn(worthDeliveredLetter, worthEndingLetters) &&
                    IsLetterIn(worthSecondDeliveredLetter, worthEndingLetters) && worthDeliveredLetter != worthSecondDeliveredLetter;
            }
        }

        private static bool IsLetterIn(GameObject letter, GameObject group) => letter != null &&
            letter != group && letter.transform.IsChildOf(group.transform);

        private void Awake()
        {
            Capture();
            HideExclusiveObjects();
        }

        private void OnEnable()
        {
            if (owner == null) return;
            owner.PhaseEntered += OnPhase;
            owner.FifthBasketLetterArrived += OnFifthBasketArrival;
            owner.Cancelled += OnEnded;
            owner.Completed += OnEnded;
        }

        private void Capture()
        {
            if (captured) return;
            propVisibility = new bool[hiddenDeskProps.Length];
            for (int i = 0; i < hiddenDeskProps.Length; i++)
                propVisibility[i] = hiddenDeskProps[i] != null && hiddenDeskProps[i].activeSelf;
            endingGroups = new[] { laterEndingNote, laterEndingLetters, worthEndingNote, worthEndingLetters };
            endingVisibility = Array.ConvertAll(endingGroups, group => group != null && group.activeSelf);
            if (coworker != null)
            {
                homePosition = coworker.transform.position;
                homeRotation = coworker.transform.rotation;
                animator = coworker.GetComponent<Animator>();
                if (animator != null) { animatorEnabled = animator.enabled; rootMotion = animator.applyRootMotion; }
            }
            captured = true;
        }

        private void OnPhase(PostOfficeS10Controller.PhaseTicket ticket)
        {
            if (!owner.IsCurrent(ticket)) return;
            if (presenting || ticket.Phase != PostOfficeS10Phase.Preparing) return;
            Capture();
            if (!HasEndingBindings ||
                fifthBasketLanding == null || coworker == null || coworkerAnimation == null || ambientWorkers == null)
            {
                Debug.LogError("Configure both S10 ending groups, their delivery letters and the coworker references.", this);
                owner.Cancel();
                return;
            }
            presenting = true;
            PresentedEnding = owner.EndingVariant;
            HideDeliveredLetters();
            bool worth = PresentedEnding == PostOfficeS10EndingVariant.WorthDeliver;
            laterEndingNote.SetActive(!worth); laterEndingLetters.SetActive(!worth);
            worthEndingNote.SetActive(worth); worthEndingLetters.SetActive(worth);
            fifthBasket.SetActive(true);
            if (anchorsRoot != null) anchorsRoot.SetActive(true);
            deliveryLandings = new Transform[2];
            var deposited = new[] { ActiveDeliveredLetter, ActiveSecondDeliveredLetter };
            for (int i = 0; i < deposited.Length; i++)
            {
                var landing = new GameObject("S10 Runtime Delivery Landing " + (i + 1)).transform;
                landing.SetParent(anchorsRoot != null ? anchorsRoot.transform : transform, false);
                var renderer = deposited[i].GetComponentInChildren<Renderer>(true);
                landing.SetPositionAndRotation(renderer != null ? renderer.bounds.center : deposited[i].transform.position,
                    fifthBasketLanding.rotation);
                deliveryLandings[i] = landing;
            }
            foreach (var prop in hiddenDeskProps) if (prop != null) prop.SetActive(false);
            ambientWorkers.SetS10Working(true);
            if (animator != null) { animator.applyRootMotion = false; animator.enabled = false; }
            coworker.transform.SetPositionAndRotation(homePosition, homeRotation);
            coworker.SetActive(false);
            coworkerAnimation.playAutomatically = false;
            coworkerAnimation.cullingType = AnimationCullingType.AlwaysAnimate;
        }

        public Transform GetFifthBasketLanding(int index) => presenting && index >= 0 && index < deliveryLandings.Length
            ? deliveryLandings[index] : null;

        public Texture GetFifthBasketDeliveryTexture(int ordinal)
        {
            if (!presenting || ordinal < 1 || ordinal > 2) return null;
            var letter = ordinal == 1 ? ActiveDeliveredLetter : ActiveSecondDeliveredLetter;
            var renderer = letter != null ? letter.GetComponentInChildren<Renderer>(true) : null;
            var material = renderer != null ? renderer.sharedMaterial : null;
            if (material == null) return null;

            var baseMap = material.HasProperty("_BaseMap") ? material.GetTexture("_BaseMap") : null;
            return baseMap != null ? baseMap : material.mainTexture;
        }

        private void OnFifthBasketArrival(int count)
        {
            if (!presenting || !owner.IsActive || owner.Phase != PostOfficeS10Phase.AutomaticFifthBasketTransfer ||
                owner.FifthBasketArrivalCount != count) return;
            if (count >= 1) ActiveDeliveredLetter.SetActive(true);
            if (count >= 2) ActiveSecondDeliveredLetter.SetActive(true);
        }

        private void Update()
        {
            if (!presenting || !working || !owner.IsActive || owner.IsPresentationPaused) return;
            workSeconds += Time.deltaTime;
            SampleWork();
        }

        private void SampleWork()
        {
            var state = coworkerAnimation[StateName];
            state.wrapMode = WrapMode.Loop;
            state.speed = 0f;
            state.time = Mathf.Repeat(workSeconds, seatedWork.length);
            state.weight = 1f;
            state.enabled = true;
            coworkerAnimation.Sample();
        }

        /// <summary>Later coworker stages release the seated loop before taking root-motion ownership.</summary>
        public void SetCoworkerWorking(bool show)
        {
            if (!presenting) return;
            working = show;
            if (show) SampleWork();
            else if (coworkerAnimation != null) coworkerAnimation.Stop();
        }

        private void OnEnded(int generation) => RestoreScene();

        private void HideDeliveredLetters()
        {
            if (deliveredLetter != null) deliveredLetter.SetActive(false);
            if (secondDeliveredLetter != null) secondDeliveredLetter.SetActive(false);
            if (worthDeliveredLetter != null) worthDeliveredLetter.SetActive(false);
            if (worthSecondDeliveredLetter != null) worthSecondDeliveredLetter.SetActive(false);
        }

        private void HideExclusiveObjects()
        {
            HideDeliveredLetters();
            if (fifthBasket != null) fifthBasket.SetActive(false);
            if (coworker != null) coworker.SetActive(false);
            if (anchorsRoot != null) anchorsRoot.SetActive(false);
        }

        public void RestoreScene()
        {
            if (!captured) return;
            bool wasPresenting = presenting;
            presenting = working = false;
            foreach (var landing in deliveryLandings) if (landing != null) Destroy(landing.gameObject);
            deliveryLandings = Array.Empty<Transform>();
            if (coworkerAnimation != null) coworkerAnimation.Stop();
            if (wasPresenting)
            {
                for (int i = 0; i < endingGroups.Length; i++)
                    if (endingGroups[i] != null) endingGroups[i].SetActive(endingVisibility[i]);
                for (int i = 0; i < hiddenDeskProps.Length; i++)
                    if (hiddenDeskProps[i] != null) hiddenDeskProps[i].SetActive(propVisibility[i]);
                if (ambientWorkers != null) ambientWorkers.SetS10Working(false);
                if (coworker != null) coworker.transform.SetPositionAndRotation(homePosition, homeRotation);
                if (animator != null) { animator.enabled = animatorEnabled; animator.applyRootMotion = rootMotion; }
            }
            HideExclusiveObjects();
        }

        private void OnDisable()
        {
            if (owner != null)
            {
                owner.PhaseEntered -= OnPhase;
                owner.FifthBasketLetterArrived -= OnFifthBasketArrival;
                owner.Cancelled -= OnEnded;
                owner.Completed -= OnEnded;
            }
            RestoreScene();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(.25f, .9f, .7f);
            DrawRoute(approachRoute);
            Gizmos.color = new Color(.4f, .65f, 1f);
            DrawRoute(pullbackRoute);
            if (fifthBasketLanding != null) Gizmos.DrawWireSphere(fifthBasketLanding.position, .06f);
            if (alignedCamera != null && coworkerLookTarget != null)
                Gizmos.DrawLine(alignedCamera.position, coworkerLookTarget.position);
        }

        private static void DrawRoute(Transform[] points)
        {
            for (int i = 0; i < points.Length; i++)
            {
                if (points[i] == null) continue;
                Gizmos.DrawWireSphere(points[i].position, .06f);
                if (i > 0 && points[i - 1] != null) Gizmos.DrawLine(points[i - 1].position, points[i].position);
            }
        }
    }
}
