using UnityEngine;

// A simple traffic car: follows a TrafficRoute, slows for corners and stops behind the player or other traffic.
[RequireComponent(typeof(Rigidbody))]
public class TrafficCar : MonoBehaviour
{
    [Header("Route")]
    public TrafficRoute route;
    [Tooltip("Where on the route the car starts, in units along the route from its first corner.")]
    public float startDistance = 0f;

    [Header("Speed")]
    public float cruiseSpeed = 18f;
    public float cornerSpeed = 8f;
    public float acceleration = 6f;
    public float braking = 18f;
    [Tooltip("How far ahead the car looks for corners to slow down for.")]
    public float cornerLookAhead = 30f;

    [Header("Keeping Distance")]
    [Tooltip("How far ahead the car checks for the player or another traffic car.")]
    public float carLookAhead = 25f;
    [Tooltip("Gap the car keeps when it stops behind something.")]
    public float stopGap = 3f;
    public Vector3 sensorHalfSize = new Vector3(1.5f, 0.6f, 0.2f);
    public float sensorHeight = 1f;

    public float CurrentSpeed
    {
        get { return speed; }
    }

    private Rigidbody rb;
    private BoxCollider body;
    private float distance;
    private float speed;
    private readonly RaycastHit[] sensorHits = new RaycastHit[16];

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        body = GetComponent<BoxCollider>();

        // Traffic moves itself along the route; the player bumps into it but cannot shove it.
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    void Start()
    {
        if (route == null || route.Length <= 0f)
        {
            Debug.LogWarning(name + " has no traffic route, so it will not drive.", this);
            enabled = false;
            return;
        }

        distance = route.Wrap(startDistance);
        speed = 0f;
        Vector3 position = route.PointAt(distance);
        Quaternion rotation = Quaternion.LookRotation(route.DirectionAt(distance), Vector3.up);
        rb.position = position;
        rb.rotation = rotation;
        transform.SetPositionAndRotation(position, rotation);
    }

    void FixedUpdate()
    {
        if (route == null || route.Length <= 0f) return;

        float targetSpeed = route.SpeedLimitAhead(distance, cruiseSpeed, cornerSpeed, braking, cornerLookAhead);

        float gap = GapToCarAhead();
        if (gap < stopGap * 0.5f)
        {
            // Something is right in front: stop at once rather than push into it.
            speed = 0f;
            targetSpeed = 0f;
        }
        else if (gap < float.MaxValue)
        {
            // Slow down early enough to stop with the chosen gap.
            targetSpeed = Mathf.Min(targetSpeed, Mathf.Sqrt(Mathf.Max(0f, 2f * braking * (gap - stopGap))));
        }

        float changeRate = targetSpeed < speed ? braking : acceleration;
        speed = Mathf.MoveTowards(speed, targetSpeed, changeRate * Time.fixedDeltaTime);

        distance = route.Wrap(distance + speed * Time.fixedDeltaTime);
        rb.MovePosition(route.PointAt(distance));
        rb.MoveRotation(Quaternion.LookRotation(route.DirectionAt(distance), Vector3.up));
    }

    float GapToCarAhead()
    {
        Vector3 forward = rb.rotation * Vector3.forward;
        float halfLength = body != null ? body.size.z * 0.5f : 3.6f;
        Vector3 start = rb.position + Vector3.up * sensorHeight;

        int count = Physics.BoxCastNonAlloc(start, sensorHalfSize, forward, sensorHits, rb.rotation,
            halfLength + carLookAhead, Physics.AllLayers, QueryTriggerInteraction.Ignore);

        float gap = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = sensorHits[i];
            if (hit.collider.attachedRigidbody == rb) continue;

            bool isPlayer = hit.collider.GetComponentInParent<PlayerCarController>() != null;

            // Only follow traffic going roughly the same way; cars crossing a junction are ignored.
            TrafficCar other = hit.collider.GetComponentInParent<TrafficCar>();
            bool isTrafficAhead = other != null && other != this &&
                Vector3.Dot(other.transform.forward, forward) > 0.3f;

            if (!isPlayer && !isTrafficAhead) continue;

            gap = Mathf.Min(gap, hit.distance - halfLength);
        }

        return gap;
    }
}
