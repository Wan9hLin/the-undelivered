using UnityEngine;

namespace ImPossible.Crowd
{
    /// <summary>
    /// One area of the ambient crowd (docs/29). People placed in it only walk to points inside its rectangles, so a
    /// colour variant never wanders near its original NPC. Rectangles are world XZ (x = min X, y = min Z, width = size X,
    /// height = size Z) so they match the map the user marked.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AmbientCrowdZone : MonoBehaviour
    {
        [Tooltip("Yellow box (busy) or white box (only a few people). Only changes the gizmo colour.")]
        public bool busy = true;
        [Tooltip("World XZ rectangles: x = min X, y = min Z, width = size X, height = size Z.")]
        public Rect[] areas = new Rect[0];
        [Tooltip("A point on the zone's main walkable island (set by Place People). People are placed where they can reach it.")]
        public Vector3 anchor;
        [Tooltip("Most talking pairs at once in this zone.")]
        [Min(0)] public int maxTalks = 1;

        public float Area
        {
            get { float a = 0f; foreach (var r in areas) a += r.width * r.height; return a; }
        }

        /// <summary>Inside any rectangle. A negative margin shrinks the rectangles.</summary>
        public bool Contains(Vector3 p, float margin = 0f)
        {
            foreach (var r in areas)
                if (p.x >= r.xMin - margin && p.x <= r.xMax + margin && p.z >= r.yMin - margin && p.z <= r.yMax + margin)
                    return true;
            return false;
        }

        /// <summary>A uniform random point over the rectangles (area weighted) at height y.</summary>
        public Vector3 RandomPoint(System.Func<float> random01, float y)
        {
            if (areas.Length == 0) return anchor;
            float pick = random01() * Area;
            for (int i = 0; i < areas.Length; i++)
            {
                var r = areas[i];
                float a = r.width * r.height;
                if (pick <= a || i == areas.Length - 1)
                    return new Vector3(r.xMin + random01() * r.width, y, r.yMin + random01() * r.height);
                pick -= a;
            }
            return anchor;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = busy ? new Color(1f, 0.77f, 0f, 0.9f) : new Color(1f, 1f, 1f, 0.9f);
            float y = transform.position.y + 0.15f;
            foreach (var r in areas)
            {
                var a = new Vector3(r.xMin, y, r.yMin); var b = new Vector3(r.xMax, y, r.yMin);
                var c = new Vector3(r.xMax, y, r.yMax); var d = new Vector3(r.xMin, y, r.yMax);
                Gizmos.DrawLine(a, b); Gizmos.DrawLine(b, c); Gizmos.DrawLine(c, d); Gizmos.DrawLine(d, a);
            }
        }
    }
}
