// How a rubber stamp moves when a hand that is not drawn uses it (user 2026-11-16: straight up, across, straight down
// reads as a machine). One arc instead of three straight legs: the stamp is gripped, swings over in a curve with its
// handle leaning the way it travels, is squared just above the paper, struck, rocked once to print, peeled off and
// set back down. Pure maths, no scene access, so any stamping code can call it:
//
//   for (float t = 0f; t < 1f; t += Time.deltaTime / StampHandMotion.ApproachSeconds)
//   { StampHandMotion.Approach(t, home, homeRotation, contact, towardHand, out p, out r); stamp.SetPositionAndRotation(p, r); yield return null; }
//   ... print the mark, play the impact ...
//   then Press for PressSeconds and Leave for LeaveSeconds in the same way.
//
// home = where the stamp stands, contact = the stamp's position when its face touches the paper,
// towardHand = flat direction from the stamp to the person stamping (the wrist side).
using UnityEngine;

public static class StampHandMotion
{
    public const float ApproachSeconds = 0.5f, PressSeconds = 0.16f, LeaveSeconds = 0.5f;
    private const float Hover = 0.035f;      // squared this far above the paper before the strike
    private const float StrikeStart = 0.78f; // the last part of the approach is the strike

    private static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
    private static float Smoother(float t) { t = Mathf.Clamp01(t); return t * t * t * (t * (t * 6f - 15f) + 10f); }

    private static Vector3 Travel(Vector3 home, Vector3 contact, out float distance)
    {
        var flat = contact - home;
        flat.y = 0f;
        distance = flat.magnitude;
        return distance > 0.0001f ? flat / distance : Vector3.forward;
    }

    private static Vector3 Side(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.000001f) return Vector3.right;
        return Vector3.Cross(Vector3.up, direction.normalized);
    }

    /// <summary>Where the stamp's own origin must be so that the point a hand would hold (gripLocal, in the stamp's own
    /// axes at home) follows the path, and the stamp turns about that point instead of about its origin.</summary>
    public static Vector3 AboutGrip(Vector3 position, Quaternion rotation, Vector3 home, Quaternion homeRotation, Vector3 gripLocal)
    {
        return home + homeRotation * gripLocal + (position - home) - rotation * gripLocal;
    }

    /// <summary>How high the swing goes over the straight line: a longer reach swings higher.</summary>
    public static float Apex(Vector3 home, Vector3 contact)
    {
        float distance;
        Travel(home, contact, out distance);
        return Mathf.Clamp(0.07f + distance * 0.22f, 0.09f, 0.2f);
    }

    /// <summary>From its place to the paper. u = 0 at the grip, 1 at the moment the face hits the paper.</summary>
    public static void Approach(float u, Vector3 home, Quaternion homeRotation, Vector3 contact, Vector3 towardHand,
        out Vector3 position, out Quaternion rotation)
    {
        u = Mathf.Clamp01(u);
        float distance;
        var direction = Travel(home, contact, out distance);
        float apex = Apex(home, contact);
        // Across: nothing during the grip, there a little before the strike ends, so it comes down slightly on the move.
        float across = Smoother((u - 0.05f) / 0.85f);
        float lift;
        if (u < StrikeStart)
        {
            float p = u / StrikeStart;
            float s = Mathf.Sin(Mathf.PI * p);
            lift = Hover * Smooth(p) + (apex - Hover * 0.5f) * s * s;
        }
        else
        {
            float v = (u - StrikeStart) / (1f - StrikeStart);
            lift = Hover * (1f - v * v); // speeds up into the paper
        }
        position = Vector3.LerpUnclamped(home, contact, across) + Vector3.up * lift;

        // The handle leads: it leans the way it travels, and a little toward the wrist. Square again for the strike.
        float swing = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u / 0.8f));
        float grip = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u / 0.86f));
        rotation = Quaternion.AngleAxis(15f * swing, Side(direction)) * Quaternion.AngleAxis(8f * grip, Side(towardHand)) *
            Quaternion.AngleAxis(-9f * swing, Vector3.up) * homeRotation;
    }

    /// <summary>On the paper: pressed in and rocked once across the travel, the way ink is made to take.</summary>
    public static void Press(float u, Vector3 home, Quaternion homeRotation, Vector3 contact, out Vector3 position, out Quaternion rotation)
    {
        u = Mathf.Clamp01(u);
        float distance;
        var direction = Travel(home, contact, out distance);
        position = contact - Vector3.up * (Mathf.Sin(Mathf.PI * u) * 0.0025f);
        rotation = Quaternion.AngleAxis(Mathf.Sin(2f * Mathf.PI * u) * 3.5f * (1f - 0.4f * u), direction) * homeRotation;
    }

    /// <summary>Off the paper and back to its place. u = 0 on the paper, 1 standing again.</summary>
    public static void Leave(float u, Vector3 home, Quaternion homeRotation, Vector3 contact, Vector3 towardHand,
        out Vector3 position, out Quaternion rotation)
    {
        u = Mathf.Clamp01(u);
        float distance;
        var direction = Travel(home, contact, out distance);
        float apex = Apex(home, contact) * 0.7f;
        float across = Smoother((u - 0.08f) / 0.82f);
        // Up quickly (peeled off the ink), down softly (set down, not dropped).
        float q = 1f - Mathf.Pow(1f - u, 1.6f);
        float lift = apex * Mathf.Sin(Mathf.PI * q);
        position = Vector3.LerpUnclamped(contact, home, across) + Vector3.up * lift;

        float swing = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u / 0.85f));
        float settle = 0f;
        if (u > 0.85f)
        {
            float w = (u - 0.85f) / 0.15f;
            settle = Mathf.Sin(w * 2f * Mathf.PI) * 2.5f * (1f - w);
        }
        rotation = Quaternion.AngleAxis(-12f * swing, Side(direction)) * Quaternion.AngleAxis(7f * swing + settle, Side(towardHand)) *
            Quaternion.AngleAxis(6f * swing, Vector3.up) * homeRotation;
    }
}
