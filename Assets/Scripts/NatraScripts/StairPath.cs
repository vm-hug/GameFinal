using UnityEngine;

public class StairPath : MonoBehaviour
{
    [Tooltip("Ordered world-offset waypoints from TOP of the staircase to BOTTOM of the staircase.")]
    public Vector2[] localWaypoints = new Vector2[]
    {
        new Vector2(-0.5f, 0.5f),
        new Vector2(0.5f, -0.5f)
    };

    [Tooltip("Number of visual stone steps along this flight for realistic step-by-step walking.")]
    [Min(2)] public int stepCount = 6;

    [Tooltip("Use each authored waypoint as the center of a visible stair tread.")]
    public bool followTreads;

    [Tooltip("Follow the bridge profile smoothly without stair tread easing or step bob.")]
    public bool smoothSurface;

    [Tooltip("If true, player needs to hold Down (S/DownArrow) when entering from the top end (useful at junctions like Area 2).")]
    public bool requireDownToEnterTop = false;

    [Tooltip("How close the player's feet must be to an endpoint to step onto the stairs.")]
    public float entryRadius = 0.42f;

    public Vector2 GetWorldPoint(int index)
    {
        return (Vector2)transform.position + localWaypoints[index];
    }

    public Vector2 TopPoint => GetWorldPoint(0);
    public Vector2 BottomPoint => GetWorldPoint(localWaypoints.Length - 1);

    /// <summary>
    /// +1 if going down moves right (Bottom.x > Top.x), -1 if going down moves left.
    /// </summary>
    public float DownHorizontalSign => BottomPoint.x >= TopPoint.x ? 1f : -1f;

    public float GetTotalLength()
    {
        float len = 0f;
        for (int i = 1; i < localWaypoints.Length; i++)
            len += Vector2.Distance(localWaypoints[i - 1], localWaypoints[i]);
        return Mathf.Max(0.01f, len);
    }

    /// <summary>
    /// Evaluates position along the staircase for normalized progress t in [0..1] (0 = Top, 1 = Bottom),
    /// applying subtle step-tread easing so feet step down realistically rather than sliding linearly.
    /// </summary>
    public Vector2 EvaluateStepped(float t, float stepSharpness = 0.45f)
    {
        t = Mathf.Clamp01(t);
        if (smoothSurface) return EvaluateLinear(t);
        if (followTreads) return EvaluatePath(t, stepSharpness);
        Vector2 smooth = EvaluateLinear(t);

        if (stepCount < 2 || stepSharpness <= 0.001f)
            return smooth;

        // Subtle stepped height curve: feet pause briefly on each tread then drop cleanly to the next step
        float scaled = t * stepCount;
        float stepIndex = Mathf.Floor(scaled);
        float frac = scaled - stepIndex;
        // S-curve concentrated in the second half of each step stride
        float easedFrac = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.90f, frac));
        float steppedT = Mathf.Clamp01((stepIndex + easedFrac) / stepCount);
        Vector2 stepped = EvaluateLinear(steppedT);

        // Keep horizontal motion smooth while giving vertical height a realistic stepped feel
        return new Vector2(smooth.x, Mathf.Lerp(smooth.y, stepped.y, stepSharpness));
    }

    public Vector2 EvaluateLinear(float t) => EvaluatePath(t, 0f);

    private Vector2 EvaluatePath(float t, float stepSharpness)
    {
        t = Mathf.Clamp01(t);
        if (localWaypoints == null || localWaypoints.Length == 0)
            return transform.position;
        if (localWaypoints.Length == 1)
            return GetWorldPoint(0);

        float total = GetTotalLength();
        float targetDist = t * total;
        float accum = 0f;

        for (int i = 1; i < localWaypoints.Length; i++)
        {
            Vector2 a = GetWorldPoint(i - 1);
            Vector2 b = GetWorldPoint(i);
            float seg = Vector2.Distance(a, b);
            if (accum + seg >= targetDist || i == localWaypoints.Length - 1)
            {
                float segT = seg > 0.0001f ? (targetDist - accum) / seg : 0f;
                segT = Mathf.Clamp01(segT);
                float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.26f, 0.83f, segT));
                return new Vector2(Mathf.Lerp(a.x, b.x, segT), Mathf.Lerp(a.y, b.y, Mathf.Lerp(segT, rise, stepSharpness)));
            }
            accum += seg;
        }
        return BottomPoint;
    }

    private void OnDrawGizmosSelected()
    {
        if (localWaypoints == null || localWaypoints.Length < 2) return;
        Gizmos.color = Color.yellow;
        for (int i = 1; i < localWaypoints.Length; i++)
            Gizmos.DrawLine(GetWorldPoint(i - 1), GetWorldPoint(i));
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(TopPoint, 0.12f);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(BottomPoint, 0.12f);
    }
}
