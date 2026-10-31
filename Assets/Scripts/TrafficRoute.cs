using System.Collections.Generic;
using UnityEngine;

// A closed loop for traffic to follow, made from corner points with rounded corners.
public class TrafficRoute : MonoBehaviour
{
    [Tooltip("Corner points of the loop, in driving order. The route closes back to the first point.")]
    public List<Vector3> corners = new List<Vector3>();
    [Tooltip("How round the corners are. Bigger = wider, smoother corners.")]
    public float cornerRadius = 8f;
    public int pointsPerCorner = 12;
    public Color gizmoColor = Color.yellow;

    private readonly List<Vector3> points = new List<Vector3>();
    private readonly List<float> distances = new List<float>();
    private readonly List<float> turnAngles = new List<float>();
    private float length;

    public float Length
    {
        get { EnsureBuilt(); return length; }
    }

    void Awake()
    {
        Rebuild();
    }

    void OnValidate()
    {
        // Corners were edited in the Inspector: rebuild the path the next time it is used.
        points.Clear();
    }

    void EnsureBuilt()
    {
        if (points.Count == 0) Rebuild();
    }

    public void Rebuild()
    {
        points.Clear();
        distances.Clear();
        turnAngles.Clear();
        length = 0f;

        int n = corners.Count;
        if (n < 3) return;

        for (int i = 0; i < n; i++)
        {
            Vector3 previous = corners[(i - 1 + n) % n];
            Vector3 corner = corners[i];
            Vector3 next = corners[(i + 1) % n];

            float radius = Mathf.Min(cornerRadius,
                Mathf.Min(Vector3.Distance(previous, corner), Vector3.Distance(corner, next)) * 0.45f);
            Vector3 entry = corner + (previous - corner).normalized * radius;
            Vector3 exit = corner + (next - corner).normalized * radius;

            int steps = Mathf.Max(1, pointsPerCorner);
            for (int s = 0; s <= steps; s++)
            {
                float t = s / (float)steps;
                // Curve from the entry point, bending around the corner, to the exit point.
                Vector3 p = (1f - t) * (1f - t) * entry + 2f * (1f - t) * t * corner + t * t * exit;
                points.Add(p);
            }
        }

        distances.Add(0f);
        for (int i = 1; i < points.Count; i++)
        {
            distances.Add(distances[i - 1] + Vector3.Distance(points[i - 1], points[i]));
        }
        length = distances[points.Count - 1] + Vector3.Distance(points[points.Count - 1], points[0]);

        for (int i = 0; i < points.Count; i++)
        {
            Vector3 before = points[i] - points[(i - 1 + points.Count) % points.Count];
            Vector3 after = points[(i + 1) % points.Count] - points[i];
            before.y = 0f;
            after.y = 0f;
            bool tooShort = before.sqrMagnitude < 0.000001f || after.sqrMagnitude < 0.000001f;
            turnAngles.Add(tooShort ? 0f : Vector3.Angle(before, after));
        }
    }

    public float Wrap(float distance)
    {
        EnsureBuilt();
        if (length <= 0f) return 0f;
        distance %= length;
        if (distance < 0f) distance += length;
        return distance;
    }

    public Vector3 PointAt(float distance)
    {
        EnsureBuilt();
        if (points.Count == 0) return transform.position;

        distance = Wrap(distance);
        int i = FindSegment(distance);
        int j = (i + 1) % points.Count;
        float segmentStart = distances[i];
        float segmentEnd = j == 0 ? length : distances[j];
        float t = segmentEnd > segmentStart ? (distance - segmentStart) / (segmentEnd - segmentStart) : 0f;
        return Vector3.Lerp(points[i], points[j], t);
    }

    int FindSegment(float distance)
    {
        // The last path point at or before this distance.
        int low = 0;
        int high = points.Count - 1;
        while (low < high)
        {
            int middle = (low + high + 1) / 2;
            if (distances[middle] <= distance) low = middle;
            else high = middle - 1;
        }
        return low;
    }

    public Vector3 DirectionAt(float distance)
    {
        // Look a little ahead and behind so the car turns smoothly instead of in small jumps.
        Vector3 direction = PointAt(distance + 2f) - PointAt(distance - 2f);
        direction.y = 0f;
        return direction.sqrMagnitude > 0.000001f ? direction.normalized : Vector3.forward;
    }

    // Highest speed allowed now, so the car is slow enough by the time it reaches each upcoming corner.
    public float SpeedLimitAhead(float distance, float cruiseSpeed, float cornerSpeed, float braking, float lookAhead)
    {
        EnsureBuilt();
        float limit = cruiseSpeed;
        distance = Wrap(distance);

        for (int i = 0; i < points.Count; i++)
        {
            if (turnAngles[i] < 2f) continue;

            float ahead = distances[i] - distance;
            if (ahead < 0f) ahead += length;
            if (ahead > lookAhead) continue;

            limit = Mathf.Min(limit, Mathf.Sqrt(cornerSpeed * cornerSpeed + 2f * braking * ahead));
        }

        return limit;
    }

    public float NearestDistance(Vector3 position)
    {
        EnsureBuilt();
        float bestSqr = float.MaxValue;
        float result = 0f;

        for (int i = 0; i < points.Count; i++)
        {
            int j = (i + 1) % points.Count;
            Vector3 a = points[i];
            Vector3 ab = points[j] - a;
            Vector3 p = new Vector3(position.x, a.y, position.z);
            float t = ab.sqrMagnitude > 0.000001f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            float sqr = (p - (a + ab * t)).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                float segmentLength = (j == 0 ? length : distances[j]) - distances[i];
                result = distances[i] + segmentLength * t;
            }
        }

        return result;
    }

    void OnDrawGizmos()
    {
        Rebuild();
        if (points.Count < 2) return;

        Gizmos.color = gizmoColor;
        Vector3 lift = Vector3.up * 0.3f;
        for (int i = 0; i < points.Count; i++)
        {
            Gizmos.DrawLine(points[i] + lift, points[(i + 1) % points.Count] + lift);
        }
        foreach (Vector3 corner in corners)
        {
            Gizmos.DrawWireSphere(corner + lift, 0.8f);
        }
    }
}
