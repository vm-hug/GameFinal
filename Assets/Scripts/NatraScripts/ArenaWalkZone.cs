using UnityEngine;

public class ArenaWalkZone : MonoBehaviour
{
    [Tooltip("Offset of the elliptical walkable floor center in world units relative to this transform.")]
    public Vector2 centerOffset = Vector2.zero;

    [Tooltip("Horizontal half-width of the circular arena floor.")]
    public float radiusX = 2.5f;

    [Tooltip("Vertical half-height (depth) of the circular arena floor.")]
    public float radiusY = 0.30f;

    [Tooltip("Allow the player to walk off either side of the arena.")]
    public bool allowSideExit = true;

    public Vector2 WorldCenter => (Vector2)transform.position + centerOffset;

    public bool ContainsPoint(Vector2 worldPos, float margin = 0.08f)
    {
        Vector2 d = worldPos - WorldCenter;
        float rx = Mathf.Max(0.05f, radiusX + margin);
        float ry = Mathf.Max(0.05f, radiusY + margin);
        float nx = d.x / rx;
        float ny = d.y / ry;
        return (nx * nx + ny * ny) <= 1f;
    }

    public bool IsWithinHorizontalSpan(float worldX, float margin = 0.05f)
    {
        return Mathf.Abs(worldX - WorldCenter.x) <= radiusX + margin;
    }

    public float GetMaxYOffsetAtX(float worldX)
    {
        float dx = worldX - WorldCenter.x;
        float nx = Mathf.Clamp(dx / Mathf.Max(0.05f, radiusX), -1f, 1f);
        return radiusY * Mathf.Sqrt(Mathf.Max(0f, 1f - nx * nx));
    }

    public Vector2 ClampInsideEllipse(Vector2 worldPos)
    {
        Vector2 c = WorldCenter;
        Vector2 d = worldPos - c;
        float rx = Mathf.Max(0.05f, radiusX);
        float ry = Mathf.Max(0.05f, radiusY);
        float nx = d.x / rx;
        float ny = d.y / ry;
        float lenSq = nx * nx + ny * ny;
        if (lenSq > 1f)
        {
            float inv = 1f / Mathf.Sqrt(lenSq);
            d.x = nx * inv * rx;
            d.y = ny * inv * ry;
        }
        return c + d;
    }

    public Vector2 MoveOnFloor(Vector2 worldPos, Vector2 movement, out bool leavesSide)
    {
        Vector2 center = WorldCenter;
        Vector2 offset = ClampInsideEllipse(worldPos) - center;
        float requestedX = offset.x + movement.x;
        float halfWidth = Mathf.Max(0.05f, radiusX);
        leavesSide = allowSideExit && movement.x != 0f && Mathf.Abs(requestedX) > halfWidth;
        if (leavesSide) return center + new Vector2(requestedX, 0f);

        // Horizontal travel follows the narrowing floor toward either open side.
        offset.x = Mathf.Clamp(requestedX, -halfWidth, halfWidth);
        float depth = GetMaxYOffsetAtX(center.x + offset.x);
        offset.y = Mathf.Clamp(offset.y + movement.y, -depth, depth);
        return center + offset;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.9f);
        Vector2 c = WorldCenter;
        const int segs = 48;
        Vector3 prev = Vector3.zero;
        for (int i = 0; i <= segs; i++)
        {
            float a = (i / (float)segs) * Mathf.PI * 2f;
            Vector3 pt = new Vector3(c.x + Mathf.Cos(a) * radiusX, c.y + Mathf.Sin(a) * radiusY, 0f);
            if (i > 0) Gizmos.DrawLine(prev, pt);
            prev = pt;
        }
    }
}
