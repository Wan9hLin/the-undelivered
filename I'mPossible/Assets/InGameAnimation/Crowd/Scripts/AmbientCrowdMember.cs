using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace ImPossible.Crowd
{
    /// <summary>
    /// One townsperson of the ambient crowd (docs/29). Wanders inside its zone on the crowd NavMesh, stands and
    /// fidgets, talks with a neighbour or greets a passer-by when the crowd pairs it. When the player comes close in
    /// front, adults may turn their heads toward the player for lookSeconds. The next look requires the player to go
    /// past lookStopDistance and come back. During a dialogue it walks out of the clear area and never walks through it.
    /// Kids sometimes run.
    /// The NavMeshAgent stays disabled in the scene and is switched on in Start, after the crowd loaded its NavMesh.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Animator))]
    public sealed class AmbientCrowdMember : MonoBehaviour
    {
        [Tooltip("The zone this person stays in.")] public AmbientCrowdZone zone;
        [Tooltip("Base character, e.g. OldMan.")] public string baseId;
        public bool isKid;
        [Tooltip("Ground speed (m/s) of the walk clip on this body. The agent walks at it, so the feet do not slide.")]
        public float walkClipSpeed = 1.33f;
        [Tooltip("Ground speed (m/s) of the run clip on this body.")]
        public float runClipSpeed = 2.1f;
        [Tooltip("The run plays this much faster than the clip, and the person moves faster by the same factor.")]
        public float runPlayback = 1f;
        [Range(0f, 1f), Tooltip("Chance a move is a run (kids).")] public float runChance;
        [Tooltip("Personal tempo: walking speed and animation speed both scale by it.")]
        public float tempo = 1f;

        // states of AC_AmbientCrowd
        static readonly int SpeedParam = Animator.StringToHash("Speed");
        static readonly int LocomotionState = Animator.StringToHash("Locomotion");
        static readonly string[] SoloAdult = { "Solo_LookL", "Solo_LookR", "Solo_CheckWatch", "Solo_WeightShift", "Solo_Yawn", "Solo_Stretch", "Solo_FootTap" };
        static readonly string[] SoloKid = { "Solo_LookL", "Solo_LookR", "Solo_SwingArms", "Solo_FootTap" };
        static readonly string[] Gestures = { "Talk_Point", "Talk_Chin", "Talk_Shrug", "Talk_Nodding", "Talk_CalmDown", "Talk_HeadShake" };
        static readonly string[] Nods = { "Listen_NodSmall", "Listen_NodLarge" };

        enum Mode { Idle, Move, ToTalk, Talk, Greet }

        NavMeshAgent agent;
        Animator anim;
        AmbientCrowd crowd;
        Vector3 startPos;
        Quaternion startRot;
        Behaviour[] detailBehaviours = new Behaviour[0];
        Renderer[] shadowRenderers = new Renderer[0];
        Renderer body;
        bool started, resting, detailOn = true, shadowsOn = true;

        Mode mode;
        float modeStart, modeUntil, nextFidget, stuckTime;
        float baseStop = 0.15f; // the agent's own stopping distance; a talk walk-up uses TalkStop instead
        const float TalkStop = 0.02f;
        bool running;

        bool inAction, actionSeen;
        float actionStart;
        string lastAction;
        int requested = LocomotionState; // the Animator state last asked for

        bool pinned;
        Vector3 pinPoint;

        AmbientCrowdMember partner;
        Vector3 talkSpot;
        bool talkArrived, initiator, talker;
        float talkDuration, talkEnd, nextTurn;
        int turn, listenPose; // pose: 0 stand, 1 arms folded, 2 hands on hips

        Transform greetTarget;
        float greetAt;
        bool greeted, greetResume;

        float talkReadyAt, greetReadyAt;

        bool looking;
        float lookWeight;
        Vector3 lookPoint;
        bool lookArmed = true, lookGranted; // armed: the next close pass decides again whether to look
        float lookUntil;
        Transform headBone, leftArmBone, rightArmBone; // head yaw is limited against the shoulder line

        bool leaving;         // walking out of the dialogue clear area
        int clearSeen;         // the crowd's ClearVersion at this person's last check
        float nextClearCheck;

        public bool InTalk => mode == Mode.ToTalk || mode == Mode.Talk;
        public bool Resting => resting;
        public bool Looking => looking;
        public float LookWeight => lookWeight;
        public bool LookArmed => lookArmed;
        public bool LookGranted => lookGranted;
        public float LookSecondsLeft => !lookArmed && lookGranted ? Mathf.Max(0f, lookUntil - Time.time) : 0f;
        public bool Leaving => leaving;
        public bool DetailOn => detailOn;
        public bool ShadowsOn => shadowsOn;
        public string State => resting ? "Rest" : mode.ToString();

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            anim = GetComponent<Animator>();
            if (anim != null && anim.isHuman)
            {
                headBone = anim.GetBoneTransform(HumanBodyBones.Head);
                leftArmBone = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                rightArmBone = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
            }
            if (agent != null) baseStop = agent.stoppingDistance;
            startPos = transform.position;
            startRot = transform.rotation;
        }

        void Start()
        {
            crowd = GetComponentInParent<AmbientCrowd>();
            if (crowd == null || agent == null)
            {
                Debug.LogWarning("AmbientCrowdMember needs an AmbientCrowd parent and a NavMeshAgent.", this);
                enabled = false;
                return;
            }
            CacheParts();
            if (NavMesh.SamplePosition(transform.position, out var hit, 2f, NavMesh.AllAreas)) transform.position = hit.position;
            agent.enabled = true;
            if (!agent.isOnNavMesh)
            {
                Debug.LogWarning("AmbientCrowdMember: not on the crowd NavMesh.", this);
                agent.enabled = false;
                enabled = false;
                return;
            }
            agent.updateRotation = true;
            anim.speed = tempo;
            started = true;
            crowd.Register(this);
            talkReadyAt = Time.time + Random.Range(3f, 15f);
            greetReadyAt = Time.time + Random.Range(1f, 6f);
            EnterIdle(Random.Range(0.5f, 4f));
            crowd.RefreshTier(this);
        }

        void OnDestroy()
        {
            if (crowd != null) crowd.Unregister(this);
        }

        void CacheParts()
        {
            var names = crowd.detailScripts;
            var list = new List<Behaviour>();
            foreach (var b in GetComponentsInChildren<Behaviour>(true))
            {
                if (b == null) continue;
                string n = b.GetType().Name;
                foreach (var s in names)
                    if (n == s) { list.Add(b); break; }
            }
            detailBehaviours = list.ToArray();
            var casters = new List<Renderer>();
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                string n = r.name;
                if (body == null || n.EndsWith("_Body")) body = r;
                bool bodyPart = !n.Contains("Eye_") && !n.Contains("Mouth_") && !n.Contains("Outline");
                if (bodyPart && r.shadowCastingMode != ShadowCastingMode.Off) casters.Add(r);
                else r.shadowCastingMode = ShadowCastingMode.Off; // eyes and mouth are inside the head
            }
            shadowRenderers = casters.ToArray();
        }

        /// <summary>Called by the crowd with the flat distance to the player.</summary>
        public void ApplyTier(float distance)
        {
            if (!started) return;
            bool detail = distance <= crowd.detailDistance;
            if (detail != detailOn)
            {
                detailOn = detail;
                foreach (var b in detailBehaviours) if (b != null) b.enabled = detail;
            }
            bool shadows = distance <= crowd.shadowDistance;
            if (shadows != shadowsOn)
            {
                shadowsOn = shadows;
                var cast = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                foreach (var r in shadowRenderers) if (r != null) r.shadowCastingMode = cast;
            }
            bool rest = resting ? distance > crowd.wakeDistance : distance > crowd.restDistance;
            if (rest != resting) SetResting(rest);
        }

        void SetResting(bool rest)
        {
            resting = rest;
            if (rest)
            {
                if (InTalk) EndTalk();
                StopAction(0.3f);
                listenPose = 0;
                running = false;
                leaving = false;
                anim.speed = tempo;
                if (agent.isOnNavMesh) { agent.isStopped = false; agent.ResetPath(); }
                agent.updateRotation = true;
                mode = Mode.Idle;
                modeUntil = float.MaxValue;
            }
            else EnterIdle(Random.Range(0.3f, 2.5f));
        }

        void Update()
        {
            if (!started) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            UpdateLook(dt);
            if (!agent.isOnNavMesh) return;
            float now = Time.time;
            if (inAction) ActionDone(now);
            if (crowd.ClearActive || leaving) CheckClearArea(now);
            switch (mode)
            {
                case Mode.Idle: TickIdle(now); break;
                case Mode.Move: TickMove(now, dt); break;
                case Mode.ToTalk: TickToTalk(now, dt); break;
                case Mode.Talk: TickTalk(now, dt); break;
                case Mode.Greet: TickGreet(now, dt); break;
            }
            float natural = walkClipSpeed * tempo * (running ? runPlayback : 1f);
            float speed = Walking && !agent.isStopped ? agent.velocity.magnitude / Mathf.Max(0.1f, natural) : 0f;
            anim.SetFloat(SpeedParam, speed, 0.1f, dt);
        }

        bool Walking => mode == Mode.Move || (mode == Mode.ToTalk && !talkArrived);

        // Agents push each other apart when they overlap: someone walking past would slide a standing person (or a
        // talking pair) across the street in an idle pose. A standing person keeps the spot they stopped on. Runs after
        // the navigation update and the Animator, before the frame is drawn.
        void LateUpdate()
        {
            if (!started || !agent.isOnNavMesh) return;
            if (Walking) { pinned = false; return; }
            if (!pinned)
            {
                pinned = true;
                pinPoint = transform.position;
                return;
            }
            Vector3 d = transform.position - pinPoint;
            if (d.x * d.x + d.z * d.z > 1e-6f)
            {
                agent.nextPosition = pinPoint;
                transform.position = pinPoint;
            }
        }

        // ---- idle and moving ----

        void TickIdle(float now)
        {
            if (resting || inAction) return;
            if (now >= modeUntil) { Decide(); return; }
            if (now >= nextFidget)
            {
                nextFidget = now + Random.Range(5f, 10f);
                if (Random.value < 0.6f) PlayAction(Pick(isKid ? SoloKid : SoloAdult));
            }
        }

        void Decide()
        {
            float moveChance = isKid ? 0.75f : 0.6f;
            if (Random.value < moveChance && crowd.TryPickDestination(this, out var destination))
                StartMove(destination, Random.value < runChance);
            else EnterIdle(isKid ? Random.Range(1f, 3f) : Random.Range(3f, 8f));
        }

        void EnterIdle(float seconds)
        {
            mode = Mode.Idle;
            modeStart = Time.time;
            modeUntil = modeStart + seconds;
            nextFidget = modeStart + Random.Range(0.5f, Mathf.Max(0.6f, seconds * 0.6f));
            running = false;
            anim.speed = tempo;
            agent.stoppingDistance = baseStop;
            if (agent.isOnNavMesh) { agent.isStopped = false; agent.ResetPath(); }
            agent.updateRotation = true;
        }

        void StartMove(Vector3 destination, bool run)
        {
            StopAction(0.2f);
            running = run;
            anim.speed = tempo * (run ? runPlayback : 1f);
            agent.speed = run ? runClipSpeed * tempo * runPlayback : walkClipSpeed * tempo;
            agent.isStopped = false;
            agent.updateRotation = true;
            agent.SetDestination(destination);
            mode = Mode.Move;
            modeStart = Time.time;
            stuckTime = 0f;
            crowd.movesStarted++;
        }

        void TickMove(float now, float dt)
        {
            if (agent.pathPending) return;
            // remainingDistance is only fresh once the agent has updated on its new path
            if (now - modeStart > 0.25f && agent.remainingDistance <= agent.stoppingDistance + 0.1f)
            {
                EnterIdle(isKid ? Random.Range(0.5f, 2.5f) : Random.Range(2.5f, 7f));
                return;
            }
            if (agent.velocity.sqrMagnitude < 0.04f)
            {
                stuckTime += dt;
                if (stuckTime > 2.5f) EnterIdle(Random.Range(1f, 2f));
            }
            else stuckTime = 0f;
            if (now - modeStart > 45f) EnterIdle(1f);
        }

        // ---- talks (paired by the crowd) ----

        public bool CanTalk(float now)
        {
            return started && !isKid && !resting && !inAction && !leaving && now >= talkReadyAt && agent.isOnNavMesh
                && (mode == Mode.Idle || mode == Mode.Move);
        }

        public void BeginTalk(AmbientCrowdMember other, Vector3 spot, float duration, bool isInitiator, bool isTalker)
        {
            StopAction(0.2f);
            partner = other;
            initiator = isInitiator;
            talker = isTalker;
            talkDuration = duration;
            talkArrived = false;
            listenPose = 0;
            running = false;
            anim.speed = tempo;
            agent.speed = walkClipSpeed * tempo;
            agent.isStopped = false;
            agent.updateRotation = true;
            agent.stoppingDistance = TalkStop; // walk right up to the spot, so the pair ends up about 1 m apart
            stuckTime = 0f;
            agent.SetDestination(spot);
            talkSpot = spot;
            mode = Mode.ToTalk;
            modeStart = Time.time;
        }

        void TickToTalk(float now, float dt)
        {
            if (partner == null || partner.partner != this || !partner.InTalk || now - modeStart > 15f) { EndTalk(); return; }
            if (!talkArrived)
            {
                // the crowd pairs people before their own Update, so the agent's remainingDistance may still be the
                // old path's this frame: measure to the spot instead. Both walk up to their own spot (each stopping
                // short would leave them too far apart); one held off its spot by someone in the way stops where it is.
                float d2 = AmbientCrowd.FlatSqr(transform.position - talkSpot);
                if (agent.velocity.sqrMagnitude < 0.01f && d2 < 0.6f * 0.6f && now - modeStart > 1f) stuckTime += dt;
                else stuckTime = 0f;
                if (d2 <= 0.1f * 0.1f || stuckTime > 0.5f)
                {
                    talkArrived = true;
                    agent.stoppingDistance = baseStop;
                    agent.ResetPath();
                    agent.updateRotation = false;
                }
                return;
            }
            Face(partner.transform.position, dt);
            if (initiator && partner.talkArrived)
            {
                float end = now + talkDuration;
                StartTalking(now, end);
                partner.StartTalking(now, end);
            }
        }

        void StartTalking(float now, float end)
        {
            mode = Mode.Talk;
            talkEnd = end;
            turn = 0;
            nextTurn = now + Random.Range(0.3f, 1.2f);
            agent.updateRotation = false;
            if (!talker)
            {
                float r = Random.value;
                listenPose = r < 0.5f ? 0 : r < 0.75f ? 1 : 2;
                if (listenPose == 1) PlayPose("Listen_ArmsEnter", 0.3f);
                else if (listenPose == 2) PlayPose("Listen_HandsOnHips", 0.4f);
            }
        }

        void TickTalk(float now, float dt)
        {
            if (partner == null || partner.partner != this || partner.mode != Mode.Talk || now >= talkEnd) { EndTalk(); return; }
            Face(partner.transform.position, dt);
            if (!initiator || now < nextTurn) return;
            // the initiator leads the turns, so the two never gesture over each other
            turn++;
            nextTurn = now + Random.Range(2.6f, 4.2f);
            AmbientCrowdMember speaker = this, listener = partner;
            if (partner.talker && turn % 2 == 0) { speaker = partner; listener = this; }
            if (Random.value < 0.85f) speaker.Speak();
            listener.Listen();
        }

        void Speak() { if (!inAction && listenPose == 0) PlayAction(Pick(Gestures)); }
        void Listen() { if (!inAction && listenPose == 0 && Random.value < 0.5f) PlayAction(Pick(Nods)); }

        void EndTalk()
        {
            var other = partner;
            partner = null;
            if (mode == Mode.Talk || mode == Mode.ToTalk)
            {
                if (listenPose != 1 || !PlayAction("Listen_ArmsExit", 0.25f)) StopAction(0.4f);
                listenPose = 0;
                talkReadyAt = Time.time + Random.Range(crowd.talkCooldown.x, crowd.talkCooldown.y);
                EnterIdle(Random.Range(1f, 3f));
            }
            if (other != null && other.partner == this) other.EndTalk();
        }

        // ---- greetings (paired by the crowd) ----

        public bool CanGreet(float now)
        {
            return started && !resting && !inAction && !leaving && now >= greetReadyAt && agent.isOnNavMesh
                && (mode == Mode.Idle || mode == Mode.Move);
        }

        public bool Faces(Vector3 point, float maxAngle)
        {
            Vector3 d = point - transform.position; d.y = 0f;
            if (d.sqrMagnitude < 1e-4f) return true;
            Vector3 f = transform.forward; f.y = 0f;
            return Vector3.Angle(f, d) <= maxAngle;
        }

        public void BeginGreet(AmbientCrowdMember other)
        {
            greetResume = mode == Mode.Move;
            greetTarget = other.transform;
            greeted = false;
            greetAt = Time.time + Random.Range(0.15f, 0.6f);
            greetReadyAt = Time.time + Random.Range(crowd.greetCooldown.x, crowd.greetCooldown.y);
            anim.speed = tempo;
            agent.isStopped = true;
            agent.updateRotation = false;
            mode = Mode.Greet;
            modeStart = Time.time;
        }

        void TickGreet(float now, float dt)
        {
            if (greetTarget != null) Face(greetTarget.position, dt);
            if (!greeted)
            {
                if (now >= greetAt)
                {
                    greeted = true;
                    PlayAction(isKid || Random.value < 0.6f ? "Greet_Wave" : "Greet_Nod");
                }
                return;
            }
            if (inAction && now - modeStart < 6f) return;
            agent.isStopped = false;
            agent.updateRotation = true;
            if (greetResume && agent.hasPath)
            {
                mode = Mode.Move;
                modeStart = now;
                stuckTime = 0f;
                anim.speed = tempo * (running ? runPlayback : 1f);
            }
            else EnterIdle(Random.Range(1f, 3f));
        }

        // ---- dialogue clear area (set by the crowd while a dialogue holds the player) ----

        // Checked when the area appears or moves, then twice a second. Someone in it walks straight out; someone whose
        // walk would pass through it picks another destination (or stops where they are, outside); a pair walking up
        // to a talk spot in it or across it gives the talk up.
        void CheckClearArea(float now)
        {
            if (!crowd.ClearActive) { leaving = false; return; } // the dialogue is over: a walk out just finishes
            if (resting) return;
            bool fresh = clearSeen != crowd.ClearVersion;
            if (!fresh && now < nextClearCheck) return;
            clearSeen = crowd.ClearVersion;
            nextClearCheck = now + Random.Range(0.4f, 0.6f);
            Vector3 p = transform.position;
            if (crowd.InClearArea(p, AmbientCrowd.ClearMargin))
            {
                if (leaving && mode == Mode.Move) return; // already walking out
                if (!fresh && !leaving) crowd.clearIntrusions++; // got in while the area stood still
                LeaveClearArea();
                return;
            }
            leaving = false;
            if (crowd.ClearDistance(p) > 40f) return; // no walk of ours is that long
            if (mode == Mode.Move)
            {
                if (crowd.RouteCrossesClearArea(p, agent.destination)) Reroute();
            }
            else if (mode == Mode.ToTalk && !talkArrived)
            {
                if (crowd.InClearArea(talkSpot, AmbientCrowd.ClearMargin) || crowd.RouteCrossesClearArea(p, talkSpot)) EndTalk();
            }
        }

        void Reroute()
        {
            crowd.clearReroutes++;
            if (crowd.TryPickDestination(this, out var destination)) StartMove(destination, running);
            else EnterIdle(Random.Range(1.5f, 3f));
        }

        void LeaveClearArea()
        {
            if (InTalk) EndTalk();
            if (crowd.TryPickExit(this, out var exit))
            {
                StartMove(exit, false);
                leaving = true;
                crowd.clearExits++;
            }
            else EnterIdle(1f); // tried again at the next check
        }

        // ---- actions ----

        // Off screen the Animator is culled and would play a request late, maybe while walking: one-shots are skipped
        // there (nobody sees them), and stopping always sends the Animator back to Locomotion if anything else was asked.
        bool Visible => body == null || body.isVisible;

        void Request(int state, float fade)
        {
            anim.CrossFadeInFixedTime(state, fade, 0);
            requested = state;
            actionSeen = false;
        }

        bool PlayAction(string state, float fade = 0.25f)
        {
            if (!Visible) return false;
            Request(Animator.StringToHash(state), fade);
            inAction = true;
            actionStart = Time.time;
            lastAction = state;
            return true;
        }

        void PlayPose(string state, float fade)
        {
            Request(Animator.StringToHash(state), fade);
            inAction = false;
        }

        void StopAction(float fade)
        {
            inAction = false;
            if (requested != LocomotionState) Request(LocomotionState, fade);
        }

        bool ActionDone(float now)
        {
            if (!inAction) return true;
            var current = anim.GetCurrentAnimatorStateInfo(0);
            bool inTransition = anim.IsInTransition(0);
            if (current.shortNameHash == requested || (inTransition && anim.GetNextAnimatorStateInfo(0).shortNameHash == requested))
                actionSeen = true;
            if (actionSeen && current.shortNameHash == LocomotionState && !inTransition)
            {
                // back in Locomotion by the state's own exit transition
                inAction = false;
                requested = LocomotionState;
                return true;
            }
            if (now - actionStart > 8f)
            {
                // a culled Animator does not move on; never wait for it for long
                StopAction(0.25f);
                return true;
            }
            return false;
        }

        string Pick(string[] list)
        {
            int i = Random.Range(0, list.Length);
            if (list[i] == lastAction && list.Length > 1) i = (i + 1) % list.Length;
            return list[i];
        }

        void Face(Vector3 target, float dt)
        {
            Vector3 d = target - transform.position; d.y = 0f;
            if (d.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 220f * dt);
        }

        // ---- head look at the player ----

        // One decision per close pass: when the player first comes within lookStartDistance in front, the person
        // looks with lookChance, for lookSeconds, then turns back. The player has to go past lookStopDistance before
        // the next pass decides again. Inside the look time the head follows while the player stays in front
        // (it turns back when they go behind, past lookStopAngle, and turns to them again when they come round).
        void UpdateLook(float dt)
        {
            bool want = false;
            if (!isKid && crowd.HasPlayer && !resting)
            {
                Vector3 eye = crowd.PlayerEye;
                Vector3 d = eye - transform.position; d.y = 0f;
                float dist = d.magnitude;
                Vector3 f = transform.forward; f.y = 0f;
                float angle = dist > 0.05f ? Vector3.Angle(f, d) : 0f;
                float now = Time.time;
                if (dist > crowd.lookStopDistance) lookArmed = true;
                else if (lookArmed && dist <= crowd.lookStartDistance && angle <= crowd.lookStartAngle)
                {
                    lookArmed = false;
                    lookGranted = Random.value < crowd.lookChance;
                    lookUntil = now + Random.Range(crowd.lookSeconds.x, crowd.lookSeconds.y);
                    crowd.looksRolled++;
                    if (lookGranted) crowd.looksGranted++;
                }
                bool window = !lookArmed && lookGranted && now < lookUntil;
                looking = window && angle <= (looking ? crowd.lookStopAngle : crowd.lookStartAngle);
                want = looking;
                if (want || lookWeight > 0f) lookPoint = eye;
            }
            else
            {
                looking = false;
                if (resting) lookArmed = true;
            }
            float seconds = want ? crowd.lookInSeconds : crowd.lookOutSeconds;
            lookWeight = Mathf.MoveTowards(lookWeight, want ? 1f : 0f, dt / Mathf.Max(0.01f, seconds));
        }

        void OnAnimatorIK(int layerIndex)
        {
            if (crowd == null || lookWeight <= 0.001f) return;
            float w = lookWeight * lookWeight * (3f - 2f * lookWeight);
            anim.SetLookAtWeight(w, 0f, 1f, 0f, crowd.lookClamp);
            anim.SetLookAtPosition(LimitedLookPoint());
        }

        /// <summary>Front of the chest, flat: across the shoulder line (the root when the arms are not mapped).</summary>
        public Vector3 ShoulderForward()
        {
            Vector3 f = transform.forward;
            if (leftArmBone != null && rightArmBone != null)
            {
                Vector3 across = rightArmBone.position - leftArmBone.position; across.y = 0f;
                if (across.sqrMagnitude > 1e-4f) f = Vector3.Cross(across, Vector3.up);
            }
            f.y = 0f;
            return f.sqrMagnitude > 1e-6f ? f.normalized : transform.forward;
        }

        // The neck turns at most lookMaxYaw left or right of the shoulders. A player further round is looked at along
        // that limit (same height), so the head stops at the shoulder instead of twisting backwards.
        Vector3 LimitedLookPoint()
        {
            if (headBone == null) return lookPoint;
            Vector3 from = headBone.position;
            Vector3 to = lookPoint - from;
            Vector3 flat = to; flat.y = 0f;
            float reach = flat.magnitude;
            if (reach < 1e-3f) return lookPoint;
            Vector3 fwd = ShoulderForward();
            float yaw = Vector3.SignedAngle(fwd, flat, Vector3.up);
            float max = crowd.lookMaxYaw;
            if (Mathf.Abs(yaw) <= max) return lookPoint;
            Vector3 side = Quaternion.AngleAxis(Mathf.Sign(yaw) * max, Vector3.up) * fwd;
            return from + side * reach + Vector3.up * to.y;
        }

        /// <summary>Back to the placed spot (a new session in the same scene).</summary>
        public void ResetToStart()
        {
            if (!started) return;
            if (InTalk) EndTalk();
            StopAction(0f);
            listenPose = 0;
            agent.Warp(startPos);
            transform.rotation = startRot;
            pinned = false;
            looking = false;
            lookWeight = 0f;
            lookArmed = true;
            lookGranted = false;
            leaving = false;
            resting = false;
            EnterIdle(Random.Range(0.5f, 3f));
        }
    }
}
