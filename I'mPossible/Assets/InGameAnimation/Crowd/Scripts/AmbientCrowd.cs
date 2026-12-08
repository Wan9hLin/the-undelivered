using System;
using System.Collections.Generic;
using ImPossible.Shared;
using ImPossible.Shared.Session;
using UnityEngine;
using UnityEngine.AI;

namespace ImPossible.Crowd
{
    /// <summary>
    /// Townspeople who fill the street (docs/29). The crowd loads its own baked NavMesh (sidewalks, bridge and stairs;
    /// the tram road is closed), keeps a moving obstacle on the player so people step around them, pairs neighbours for
    /// short talks and passers-by for greetings, and makes far people cheaper: they stand still past restDistance,
    /// the face, finger and hair scripts run only within detailDistance, body shadows only within shadowDistance.
    /// While a dialogue holds the player's controls next to one of dialogueNpcs, nobody walks, stands, talks or greets
    /// in the dialogue clear area: within clearRadius of the line from the player to that NPC.
    /// Nobody in the crowd can be interacted with.
    /// </summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-50)]
    public sealed class AmbientCrowd : MonoBehaviour
    {
        [Serializable]
        public sealed class BakeRules
        {
            [Tooltip("Path from a scene root to the environment.")]
            public string environmentPath = "TownEnviroment/Environment";
            [Tooltip("Children of the environment whose walkable meshes people may walk on.")]
            public string[] walkableRoots = { "Sidewalks", "Bridge", "Street Stairs" };
            [Tooltip("Mesh names that are walkable when under a walkable root. Every other mesh is an obstacle.")]
            public string[] walkableMeshes =
            {
                "SM_Road", "SM_Road_Sidewalk_Half", "SM_Sidewalk_Corner_Inner", "SM_Sidewalk_Corner_Outer",
                "SM_Plane", "SM_Plane_Half", "SM_Street_Stairs"
            };
            [Tooltip("Objects (and their children) left out of the bake entirely.")]
            public string[] ignoredNames = { "AmbientNPCs", "NPCs", "Player", "TramMotion", "TramRoute", "UIs" };
            [Tooltip("Objects whose name contains this are left out too.")]
            public string ignoredNameContains = "RosePin";
            public Bounds buildBounds = new Bounds(new Vector3(-27f, 4f, -11f), new Vector3(118f, 10f, 90f));
            [Tooltip("Boxes marked not walkable: the tram road and 1 m around it.")]
            public Bounds[] closedBoxes = { new Bounds(new Vector3(-32.315f, 1f, 0.03f), new Vector3(74.99f, 4f, 4f)) };
            public float agentRadius = 0.3f, agentHeight = 1.8f, agentClimb = 0.35f, agentSlope = 45f, voxelSize = 0.1f;
        }

        [Header("Navigation")]
        [Tooltip("Baked by the Bake Crowd NavMesh button. Loaded while this object exists.")]
        public NavMeshData navMesh;
        public BakeRules bake = new BakeRules();
        [Tooltip("Seed for Place People (same seed, same spots).")]
        public int placementSeed = 2611;

        [Header("Player")]
        [Tooltip("The first-person camera. Empty: Camera.main.")]
        public Transform playerView;
        [Tooltip("Eye height over the feet; puts the avoidance obstacle on the ground.")]
        public float playerEyeHeight = 1.7f;
        public float playerAvoidRadius = 0.45f;

        [Header("Keep clear")]
        [Tooltip("Quest NPCs, doors and player standing points. Nobody stops, talks or greets within the radius.")]
        public Transform[] keepClear = new Transform[0];
        public float keepClearRadius = 3f;

        [Header("Dialogue clear area")]
        [Tooltip("NPCs the player talks to. While a dialogue holds the player's controls and one of them is within " +
                 "dialogueRange, people keep out of the area around the player, that NPC and the line between them.")]
        public Transform[] dialogueNpcs = new Transform[0];
        public float dialogueRange = 6f;
        [Tooltip("People keep at least this far (m) from the line between the player and the NPC.")]
        public float clearRadius = 2.2f;
        [Tooltip("The line runs this far (m) past the NPC, so nobody brushes past right behind them.")]
        public float clearBeyondNpc = 0.8f;

        [Header("Look at the player (head only)")]
        public float lookStartDistance = 3f;
        public float lookStopDistance = 5f;
        [Tooltip("Degrees between the person's facing and the player. Wider: the player is behind.")]
        public float lookStartAngle = 100f;
        public float lookStopAngle = 120f;
        public float lookInSeconds = 0.35f;
        public float lookOutSeconds = 0.9f;
        [Range(0f, 1f), Tooltip("Animator look-at clamp: 0 free, 1 no turn.")] public float lookClamp = 0.55f;
        [Range(30f, 120f), Tooltip("The head turns at most this far (deg) left or right of the shoulders. 80: about over the shoulder.")]
        public float lookMaxYaw = 80f;
        [Range(0f, 1f), Tooltip("Chance that a person looks at all when the player comes close in front. " +
                                "Rolled again once the player has gone past lookStopDistance and comes back. 0.5 since 2026-11-19 (user, was 0.7).")]
        public float lookChance = 0.5f;
        [Tooltip("A person who looks keeps looking this long (s, random in the range), then turns back.")]
        public Vector2 lookSeconds = new Vector2(4f, 8f);

        [Header("Distance tiers (m from the player)")]
        [Tooltip("Face, finger, hair and outline-follow scripts run only this close.")]
        public float detailDistance = 12f;
        [Tooltip("Body shadows only this close (eyes, mouth and outlines never cast).")]
        public float shadowDistance = 25f;
        [Tooltip("Farther people stop walking and stand.")]
        public float restDistance = 35f;
        [Tooltip("Resting people walk again inside this distance.")]
        public float wakeDistance = 32f;
        public string[] detailScripts = { "CharacterFacial52", "CharacterFingerGroup", "CharacterHairMotion", "CharacterOutlineFollow" };

        [Header("Talks")]
        public float talkSearchRadius = 8f;
        public Vector2 talkSeconds = new Vector2(8f, 16f);
        public Vector2 talkCooldown = new Vector2(25f, 50f);
        [Range(0f, 1f)] public float talkChancePerCheck = 0.25f;

        [Header("Greetings")]
        public float greetRadius = 4f;
        [Range(0f, 1f)] public float greetChance = 0.5f;
        public Vector2 greetCooldown = new Vector2(20f, 40f);

        [Header("Debug")]
        public bool logEvents;
        [NonSerialized] public int talksStarted, greetsStarted, movesStarted;
        [NonSerialized] public int looksRolled, looksGranted;
        [NonSerialized] public int clearExits, clearReroutes, clearIntrusions;

        /// <summary>Body radius added to the clear area: a person whose middle is this close already overlaps it.</summary>
        public const float ClearMargin = 0.3f;

        public Vector3 PlayerEye { get; private set; }
        public Vector3 PlayerFeet => PlayerEye - Vector3.up * playerEyeHeight;
        public bool HasPlayer { get; private set; }
        public IReadOnlyList<AmbientCrowdMember> Members => members;
        /// <summary>A dialogue holds the player's controls next to ClearNpc.</summary>
        public bool ClearActive { get; private set; }
        public Transform ClearNpc { get; private set; }
        /// <summary>Changes when the clear area turns on or off, or moves by more than half a metre.</summary>
        public int ClearVersion { get; private set; }
        public Vector3 ClearStart => clearA;
        public Vector3 ClearEnd => clearB;

        readonly List<AmbientCrowdMember> members = new List<AmbientCrowdMember>();
        readonly List<AmbientCrowdZone> zones = new List<AmbientCrowdZone>();
        readonly Dictionary<long, float> pairSeen = new Dictionary<long, float>();
        readonly List<AmbientCrowdMember> scratch = new List<AmbientCrowdMember>();
        readonly Vector3[] corners = new Vector3[64];
        NavMeshPath path;
        NavMeshDataInstance navInstance;
        Transform proxy;
        NavMeshObstacle proxyObstacle;
        Vector3 proxyLast;
        float nextSocial;
        int tierCursor;
        Transform view;
        PlayerControlGate gate;
        float nextGateSearch;
        Vector3 clearA, clearB, bumpA, bumpB;

        void Awake()
        {
            path = new NavMeshPath();
            if (navMesh != null) navInstance = NavMesh.AddNavMeshData(navMesh);
            else Debug.LogWarning("AmbientCrowd: no NavMesh baked; press Bake Crowd NavMesh.", this);
            GetComponentsInChildren(true, zones);
        }

        void OnEnable()
        {
            GameSessionState.SessionReset += OnSessionReset;
            if (proxy == null)
            {
                var go = new GameObject("PlayerAvoidance (runtime)") { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(transform, false);
                proxy = go.transform;
                proxyObstacle = go.AddComponent<NavMeshObstacle>();
                proxyObstacle.shape = NavMeshObstacleShape.Capsule;
                proxyObstacle.radius = playerAvoidRadius;
                proxyObstacle.height = 1.8f;
                proxyObstacle.center = new Vector3(0f, 0.9f, 0f);
                proxyObstacle.carving = false;
            }
        }

        void OnDisable() { GameSessionState.SessionReset -= OnSessionReset; }

        void OnDestroy() { if (navInstance.valid) navInstance.Remove(); }

        public void Register(AmbientCrowdMember m) { if (!members.Contains(m)) members.Add(m); }
        public void Unregister(AmbientCrowdMember m) { members.Remove(m); }

        void Update()
        {
            UpdatePlayer();
            UpdateClearArea();
            float now = Time.time;
            // a quarter of the people per frame: every person's tier is fresh every 4 frames
            int n = members.Count;
            if (n > 0)
            {
                int count = Mathf.Max(1, Mathf.CeilToInt(n / 4f));
                for (int i = 0; i < count; i++)
                {
                    tierCursor = (tierCursor + 1) % n;
                    var m = members[tierCursor];
                    if (m != null) m.ApplyTier(HasPlayer ? FlatDistance(m.transform.position, PlayerEye) : 0f);
                }
            }
            if (now >= nextSocial)
            {
                nextSocial = now + 0.4f;
                Greetings(now);
                Talks(now);
            }
        }

        void UpdatePlayer()
        {
            var v = playerView;
            if (v == null && Camera.main != null) v = Camera.main.transform;
            if (v != view) { view = v; gate = null; nextGateSearch = 0f; }
            HasPlayer = view != null && view.gameObject.activeInHierarchy;
            if (!HasPlayer) return;
            PlayerEye = view.position;
            if (proxy != null)
            {
                Vector3 feet = PlayerFeet;
                float dt = Time.deltaTime;
                proxyObstacle.velocity = dt > 0f ? (feet - proxyLast) / dt : Vector3.zero;
                proxy.position = feet;
                proxyLast = feet;
            }
        }

        // ---- dialogue clear area ----

        // A dialogue takes the player's controls (Q1, Q2 and the chapter 3 talks all hold a PlayerControlGate lease
        // while the player steps to the standing point and talks). The NPC closest to the player within dialogueRange
        // is the one being talked to; the area follows the player and that NPC while they move.
        void UpdateClearArea()
        {
            Transform npc = null;
            if (HasPlayer && dialogueNpcs != null && dialogueNpcs.Length > 0 && PlayerHeld())
            {
                Vector3 feet = PlayerFeet;
                float best = dialogueRange * dialogueRange;
                foreach (var t in dialogueNpcs)
                {
                    if (t == null || !t.gameObject.activeInHierarchy) continue;
                    float d2 = FlatSqr(t.position - feet);
                    if (d2 < best) { best = d2; npc = t; }
                }
            }
            if (npc == null)
            {
                if (ClearActive) { ClearActive = false; ClearNpc = null; ClearVersion++; }
                return;
            }
            Vector3 a = PlayerFeet, b = npc.position;
            Vector3 line = b - a; line.y = 0f;
            if (line.sqrMagnitude > 1e-4f) b += line.normalized * clearBeyondNpc;
            clearA = a;
            clearB = b;
            ClearNpc = npc;
            if (!ClearActive || FlatSqr(a - bumpA) > 0.25f || FlatSqr(b - bumpB) > 0.25f)
            {
                ClearActive = true;
                bumpA = a;
                bumpB = b;
                ClearVersion++;
            }
        }

        bool PlayerHeld()
        {
            if (gate == null)
            {
                if (view == null || Time.time < nextGateSearch) return false;
                nextGateSearch = Time.time + 2f;
                gate = view.GetComponentInParent<PlayerControlGate>();
                if (gate == null) return false;
            }
            return !gate.Allows(ControlChannels.Move);
        }

        /// <summary>p (flat) is in the clear area grown by margin.</summary>
        public bool InClearArea(Vector3 p, float margin = 0f)
        {
            if (!ClearActive) return false;
            float r = clearRadius + margin;
            return PointSegmentSqr(p, clearA, clearB) < r * r;
        }

        /// <summary>Flat distance from p to the edge of the clear area (negative inside, infinite when there is none).</summary>
        public float ClearDistance(Vector3 p)
        {
            return ClearActive ? Mathf.Sqrt(PointSegmentSqr(p, clearA, clearB)) - clearRadius : float.PositiveInfinity;
        }

        bool CornersCrossClear(int count)
        {
            float r = clearRadius + ClearMargin, r2 = r * r;
            for (int i = 1; i < count; i++)
                if (SegmentSegmentSqr(corners[i - 1], corners[i], clearA, clearB) < r2) return true;
            return false;
        }

        /// <summary>The walk from 'from' to 'to' on the NavMesh passes through the clear area or ends in it.</summary>
        public bool RouteCrossesClearArea(Vector3 from, Vector3 to)
        {
            if (!ClearActive) return false;
            if (!NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                return InClearArea(to, ClearMargin);
            return CornersCrossClear(path.GetCornersNonAlloc(corners));
        }

        static readonly float[] ExitAngles = { 0f, 40f, -40f, 80f, -80f, 120f, -120f, 180f };

        /// <summary>A spot just outside the clear area for someone standing in it: straight out first, inside their zone if it can be.</summary>
        public bool TryPickExit(AmbientCrowdMember m, out Vector3 exit)
        {
            Vector3 p = m.transform.position;
            exit = p;
            if (!ClearActive) return false;
            Vector3 c = ClosestOnSegment(p, clearA, clearB);
            Vector3 away = p - c; away.y = 0f;
            if (away.sqrMagnitude < 0.01f)
            {
                Vector3 line = clearB - clearA; line.y = 0f;
                away = line.sqrMagnitude > 1e-4f ? Vector3.Cross(Vector3.up, line) : Vector3.right;
            }
            away.Normalize();
            float reach = clearRadius + 1f;
            for (int pass = 0; pass < 2; pass++)
                for (int k = 0; k < ExitAngles.Length; k++)
                {
                    Vector3 q = c + Quaternion.Euler(0f, ExitAngles[k], 0f) * away * reach;
                    if (!NavMesh.SamplePosition(q, out var hit, 1f, NavMesh.AllAreas)) continue;
                    q = hit.position;
                    if (InClearArea(q, ClearMargin + 0.2f)) continue;
                    if (pass == 0 && (m.zone == null || !m.zone.Contains(q, 0.5f))) continue;
                    if (!NavMesh.CalculatePath(p, q, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                    if (PathLength(path.GetCornersNonAlloc(corners)) > 15f) continue;
                    exit = q;
                    return true;
                }
            return false;
        }

        float PathLength(int count)
        {
            float length = 0f;
            for (int i = 1; i < count; i++) length += Vector3.Distance(corners[i - 1], corners[i]);
            return length;
        }

        public void RefreshTier(AmbientCrowdMember m)
        {
            UpdatePlayer();
            m.ApplyTier(HasPlayer ? FlatDistance(m.transform.position, PlayerEye) : 0f);
        }

        // ---- destinations ----

        public bool IsKeptClear(Vector3 p)
        {
            float r2 = keepClearRadius * keepClearRadius;
            foreach (var t in keepClear)
                if (t != null && t.gameObject.activeInHierarchy && FlatSqr(p - t.position) < r2) return true;
            return false;
        }

        /// <summary>Nobody stops, talks or greets here: a keep-clear spot, or the dialogue clear area.</summary>
        public bool IsBlocked(Vector3 p) { return IsKeptClear(p) || InClearArea(p, ClearMargin); }

        /// <summary>A reachable point inside the person's zone, away from keep-clear spots, at least 3 m away.
        /// During a dialogue the point and the walk there stay out of the clear area.</summary>
        public bool TryPickDestination(AmbientCrowdMember m, out Vector3 destination)
        {
            destination = m.transform.position;
            var zone = m.zone;
            if (zone == null) return false;
            Vector3 from = m.transform.position;
            for (int i = 0; i < 10; i++)
            {
                Vector3 p = zone.RandomPoint(Rand01, from.y);
                if (!NavMesh.SamplePosition(p, out var hit, 1.2f, NavMesh.AllAreas)) continue;
                Vector3 q = hit.position;
                if (!zone.Contains(q, -0.2f) || IsBlocked(q) || FlatSqr(q - from) < 9f) continue;
                if (!PathInside(zone, from, q, 35f)) continue;
                destination = q;
                return true;
            }
            return false;
        }

        bool PathInside(AmbientCrowdZone zone, Vector3 from, Vector3 to, float maxLength)
        {
            if (!NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                return false;
            int count = path.GetCornersNonAlloc(corners);
            if (count >= corners.Length) return false; // too winding anyway
            float length = 0f;
            for (int i = 1; i < count; i++)
            {
                // the start may lie outside the zone: someone who stepped out of a clear area walks back in
                if (!zone.Contains(corners[i], 1f)) return false;
                length += Vector3.Distance(corners[i - 1], corners[i]);
            }
            return length <= maxLength && !(ClearActive && CornersCrossClear(count));
        }

        // ---- social ----

        void Greetings(float now)
        {
            int n = members.Count;
            for (int i = 0; i < n; i++)
            {
                var a = members[i];
                if (a == null || !a.CanGreet(now)) continue;
                for (int j = i + 1; j < n; j++)
                {
                    var b = members[j];
                    if (b == null || !b.CanGreet(now)) continue;
                    float d2 = FlatSqr(a.transform.position - b.transform.position);
                    if (d2 > greetRadius * greetRadius || d2 < 0.8f * 0.8f) continue;
                    long key = PairKey(a, b);
                    if (pairSeen.TryGetValue(key, out float until) && now < until) continue;
                    pairSeen[key] = now + 30f;
                    if (!a.Faces(b.transform.position, 75f) && !b.Faces(a.transform.position, 75f)) continue;
                    if (IsBlocked(a.transform.position) || IsBlocked(b.transform.position)) continue;
                    if (UnityEngine.Random.value > greetChance) continue;
                    a.BeginGreet(b);
                    b.BeginGreet(a);
                    greetsStarted++;
                    if (logEvents) Debug.Log("AmbientCrowd greet: " + a.name + " / " + b.name, this);
                    break;
                }
            }
        }

        void Talks(float now)
        {
            foreach (var zone in zones)
            {
                if (zone == null || zone.maxTalks <= 0) continue;
                int talking = 0;
                scratch.Clear();
                foreach (var m in members)
                {
                    if (m == null || m.zone != zone) continue;
                    if (m.InTalk) talking++;
                    else if (m.CanTalk(now)) scratch.Add(m);
                }
                if (talking / 2 >= zone.maxTalks || scratch.Count < 2) continue;
                AmbientCrowdMember bestA = null, bestB = null;
                float best = talkSearchRadius * talkSearchRadius;
                for (int i = 0; i < scratch.Count; i++)
                    for (int j = i + 1; j < scratch.Count; j++)
                    {
                        float d2 = FlatSqr(scratch[i].transform.position - scratch[j].transform.position);
                        if (d2 < best) { best = d2; bestA = scratch[i]; bestB = scratch[j]; }
                    }
                if (bestA == null || UnityEngine.Random.value > talkChancePerCheck) continue;
                if (TryStartTalk(bestA, bestB, now))
                {
                    talksStarted++;
                    if (logEvents) Debug.Log("AmbientCrowd talk: " + bestA.name + " / " + bestB.name, this);
                }
            }
        }

        bool TryStartTalk(AmbientCrowdMember a, AmbientCrowdMember b, float now)
        {
            var zone = a.zone;
            Vector3 mid = (a.transform.position + b.transform.position) * 0.5f;
            if (!NavMesh.SamplePosition(mid, out var hit, 1.5f, NavMesh.AllAreas)) return false;
            mid = hit.position;
            if (!zone.Contains(mid, -0.5f) || IsBlocked(mid)) return false;
            Vector3 dir = b.transform.position - a.transform.position; dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = a.transform.right;
            dir.Normalize();
            float half = UnityEngine.Random.Range(0.5f, 0.6f); // 1.0 to 1.2 m apart, face to face
            if (!NavMesh.SamplePosition(mid - dir * half, out var ha, 0.6f, NavMesh.AllAreas)) return false;
            if (!NavMesh.SamplePosition(mid + dir * half, out var hb, 0.6f, NavMesh.AllAreas)) return false;
            if (IsBlocked(ha.position) || IsBlocked(hb.position)) return false;
            if (!PathInside(zone, a.transform.position, ha.position, 15f)) return false;
            if (!PathInside(zone, b.transform.position, hb.position, 15f)) return false;
            float duration = UnityEngine.Random.Range(talkSeconds.x, talkSeconds.y);
            bool bothTalk = UnityEngine.Random.value < 0.5f;
            a.BeginTalk(b, ha.position, duration, true, true);
            b.BeginTalk(a, hb.position, duration, false, bothTalk);
            return true;
        }

        void OnSessionReset(int generation)
        {
            foreach (var m in members) if (m != null) m.ResetToStart();
            pairSeen.Clear();
        }

        // ---- helpers ----

        static long PairKey(AmbientCrowdMember a, AmbientCrowdMember b)
        {
            long x = a.GetInstanceID(), y = b.GetInstanceID();
            return x < y ? (x << 32) ^ (uint)y : (y << 32) ^ (uint)x;
        }

        static readonly Func<float> Rand01 = () => UnityEngine.Random.value;
        public static float FlatSqr(Vector3 v) { return v.x * v.x + v.z * v.z; }
        public static float FlatDistance(Vector3 a, Vector3 b) { return Mathf.Sqrt(FlatSqr(a - b)); }

        /// <summary>The point of segment a-b closest to p, on the ground plane (y is p's).</summary>
        public static Vector3 ClosestOnSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            float abx = b.x - a.x, abz = b.z - a.z;
            float len2 = abx * abx + abz * abz;
            float t = len2 > 1e-8f ? Mathf.Clamp01(((p.x - a.x) * abx + (p.z - a.z) * abz) / len2) : 0f;
            return new Vector3(a.x + abx * t, p.y, a.z + abz * t);
        }

        public static float PointSegmentSqr(Vector3 p, Vector3 a, Vector3 b)
        {
            return FlatSqr(p - ClosestOnSegment(p, a, b));
        }

        /// <summary>Flat squared distance between segments p1-p2 and q1-q2 (0 when they cross).</summary>
        public static float SegmentSegmentSqr(Vector3 p1, Vector3 p2, Vector3 q1, Vector3 q2)
        {
            float d1 = Side(q1, q2, p1), d2 = Side(q1, q2, p2), d3 = Side(p1, p2, q1), d4 = Side(p1, p2, q2);
            if (((d1 > 0f && d2 < 0f) || (d1 < 0f && d2 > 0f)) && ((d3 > 0f && d4 < 0f) || (d3 < 0f && d4 > 0f)))
                return 0f;
            return Mathf.Min(Mathf.Min(PointSegmentSqr(p1, q1, q2), PointSegmentSqr(p2, q1, q2)),
                Mathf.Min(PointSegmentSqr(q1, p1, p2), PointSegmentSqr(q2, p1, p2)));
        }

        static float Side(Vector3 a, Vector3 b, Vector3 c) { return (b.x - a.x) * (c.z - a.z) - (b.z - a.z) * (c.x - a.x); }
    }
}
