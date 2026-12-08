using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImPossible.CompactDistrict.Ambient
{
    /// <summary>Explicit, scene-local roster. Owns scheduling, shared tuning and a walking budget.</summary>
    [DisallowMultipleComponent]
    public sealed class AmbientNpcManager : MonoBehaviour
    {
        [Serializable]
        public sealed class MotionSettings
        {
            [Header("Random action weights (zero disables that action)")]
            [Min(0f)] public float idleWeight = 1f;
            [Min(0f)] public float walkWeight = 2f;
            [Header("Breathing idle between walks")]
            public Vector2 idleSeconds = new Vector2(2f, 5f);
            [Header("Short straight walks")]
            public Vector2 walkDistance = new Vector2(0.8f, 1.4f);
            [Range(0.1f, 1f)] public float walkSpeed = 0.45f;
            [Range(30f, 360f)] public float turnDegreesPerSecond = 120f;
            [Range(0.1f, 0.45f)] public float stepDistance = 0.26f;
            [Range(0.01f, 0.15f)] public float footLift = 0.07f;
            [Min(0f)] public float walkCooldown = 5f;
            [Header("Ground and clearance (no NavMesh required)")]
            public LayerMask groundMask = Physics.DefaultRaycastLayers;
            public LayerMask obstacleMask = Physics.DefaultRaycastLayers;
            [Range(0.1f, 0.5f)] public float bodyRadius = 0.25f;
            [Range(1f, 2.5f)] public float bodyHeight = 1.8f;
            [Range(0.02f, 0.25f)] public float maxGroundHeightChange = 0.12f;
            [Range(0f, 40f)] public float maxGroundSlope = 25f;
        }

        [Tooltip("Only these actors receive random actions. Never auto-enrolls the other residents.")]
        public AmbientNpcAgent[] actors = Array.Empty<AmbientNpcAgent>();
        public MotionSettings settings = new MotionSettings();
        [Min(0)] public int maxSimultaneousWalkers = 1;
        [Tooltip("All resident containers to keep clear of, including stationary residents.")]
        public Transform[] residents = Array.Empty<Transform>();
        public Transform player;
        [SerializeField] private int activeActors;
        [SerializeField] private int walkingActors;
        private readonly List<AmbientNpcAgent> attached = new List<AmbientNpcAgent>();

        public int WalkingCount
        {
            get
            {
                int count = 0;
                foreach (AmbientNpcAgent actor in attached)
                    if (actor != null && actor.Owner == this && actor.ReservesWalk) count++;
                return count;
            }
        }

        private void Update()
        {
            // Release actors removed from the roster, even while paused.
            for (int i = attached.Count - 1; i >= 0; i--)
            {
                AmbientNpcAgent actor = attached[i];
                if (settings != null && actors != null && actor != null && actor.isActiveAndEnabled &&
                    actor.gameObject.scene == gameObject.scene && Array.IndexOf(actors, actor) >= 0) continue;
                if (actor != null) actor.Detach(this);
                attached.RemoveAt(i);
            }
            if (settings == null || actors == null) return;
            activeActors = 0;
            bool paused = Time.deltaTime <= 0f || CompactDistrictDemoController.PausedFor(this);
            foreach (AmbientNpcAgent actor in actors)
            {
                if (actor == null || !actor.isActiveAndEnabled || actor.gameObject.scene != gameObject.scene) continue;
                // Duplicate roster entries are rejected in authoring; this also guards runtime edits.
                if (!actor.Attach(this)) continue;
                if (!attached.Contains(actor)) attached.Add(actor);
                activeActors++;
                if (!paused) actor.Tick(this, Time.deltaTime);
            }
            walkingActors = WalkingCount;
        }

        public bool CanWalk(AmbientNpcAgent actor) =>
            actor != null && actor.Owner == this && maxSimultaneousWalkers > 0 && WalkingCount < maxSimultaneousWalkers;

        internal bool ClearOfResidents(AmbientNpcAgent actor, Vector3 from, Vector3 to)
        {
            if (residents != null)
                foreach (Transform resident in residents)
                    if (resident != null && resident != actor.transform && resident.gameObject.activeInHierarchy &&
                        NearSegment(resident.position, from, to, settings.bodyRadius * 2f + 0.15f)) return false;
            return player == null || !NearSegment(player.position, from, to, settings.bodyRadius + 0.45f);
        }

        private static bool NearSegment(Vector3 point, Vector3 from, Vector3 to, float radius)
        {
            if (Mathf.Abs(point.y - from.y) > 1f && Mathf.Abs(point.y - to.y) > 1f) return false;
            Vector3 line = to - from;
            line.y = 0f;
            Vector3 delta = point - from;
            delta.y = 0f;
            float t = line.sqrMagnitude > 0.000001f ? Mathf.Clamp01(Vector3.Dot(delta, line) / line.sqrMagnitude) : 0f;
            return (delta - line * t).sqrMagnitude < radius * radius;
        }

        private void OnDisable()
        {
            foreach (AmbientNpcAgent actor in attached)
                if (actor != null) actor.Detach(this);
            attached.Clear();
            activeActors = walkingActors = 0;
        }

        private void OnValidate()
        {
            if (actors == null) actors = Array.Empty<AmbientNpcAgent>();
            if (residents == null) residents = Array.Empty<Transform>();
            maxSimultaneousWalkers = Mathf.Max(0, maxSimultaneousWalkers);
            for (int i = 0; i < actors.Length; i++)
                for (int j = 0; j < i; j++)
                    if (actors[i] != null && actors[i] == actors[j]) actors[i] = null;
        }
    }
}
