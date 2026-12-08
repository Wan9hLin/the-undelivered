using UnityEngine;

namespace ImPossible.Shared.Interaction
{
    /// <summary>Seated view limits and response used by the PostOffice camera owners.</summary>
    internal readonly struct SeatedLookMotion
    {
        public const float DegreesPerPixel = .12f;
        public const float SmoothSeconds = .06f;

        public static readonly SeatedLookMotion ReviewWeek = new SeatedLookMotion(70f, 32f, 31f, 10f, 45f, 1.5f);

        private readonly float sideLimit, upLimit, downLimit, softStop, chairFromYaw, chairRaise;

        public SeatedLookMotion(float sideLimit, float upLimit, float downLimit,
            float softStop, float chairFromYaw, float chairRaise)
        {
            this.sideLimit = sideLimit;
            this.upLimit = upLimit;
            this.downLimit = downLimit;
            this.softStop = softStop;
            this.chairFromYaw = chairFromYaw;
            this.chairRaise = chairRaise;
        }

        public Vector2 DragTarget(Vector2 currentTarget, Vector2 turnDegrees, Quaternion restRotation)
        {
            float soft = Mathf.Max(.5f, softStop);
            float yaw = Mathf.Clamp(
                EaseTowards(currentTarget.x, turnDegrees.x, turnDegrees.x > 0f ? sideLimit : -sideLimit, soft),
                -sideLimit, sideLimit);
            float seatDown = Mathf.Asin(Mathf.Clamp(-(restRotation * Vector3.forward).y, -1f, 1f)) * Mathf.Rad2Deg;
            float up = -(seatDown + upLimit);
            float down = Mathf.Max(0f, downLimit - seatDown);
            // Look up slightly at far right yaw to keep the empty chair below the view.
            if (yaw > chairFromYaw && sideLimit > chairFromYaw)
                down = Mathf.Lerp(down, -chairRaise, Mathf.InverseLerp(chairFromYaw, sideLimit, yaw));
            float pitch = Mathf.Clamp(
                EaseTowards(currentTarget.y, turnDegrees.y, turnDegrees.y > 0f ? down : up, soft), up, down);
            return new Vector2(yaw, pitch);
        }

        public static Vector2 Follow(Vector2 current, Vector2 target, ref Vector2 velocity,
            float smoothSeconds, float deltaSeconds)
        {
            if (deltaSeconds <= 0f || (current - target).sqrMagnitude < 1e-8f) return current;
            var next = smoothSeconds > .001f
                ? Vector2.SmoothDamp(current, target, ref velocity, smoothSeconds, Mathf.Infinity, deltaSeconds)
                : target;
            if ((next - target).sqrMagnitude >= 1e-6f) return next;
            velocity = Vector2.zero;
            return target;
        }

        // Integrate the soft part of the turn so the result does not depend on how many frames the drag spans.
        private static float EaseTowards(float angle, float turn, float limit, float soft)
        {
            float amount = Mathf.Abs(turn);
            if (amount <= 0f) return angle;
            float direction = Mathf.Sign(turn);
            float remaining = (limit - angle) * direction;
            if (remaining <= 0f) return angle;
            float free = Mathf.Max(0f, remaining - soft);
            if (amount <= free) return angle + direction * amount;
            return limit - direction * Mathf.Min(remaining, soft) * Mathf.Exp(-(amount - free) / soft);
        }
    }
}
