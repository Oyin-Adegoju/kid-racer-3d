using UnityEngine;

public class ChaseCamera : MonoBehaviour
{
    public Transform target;

    [Header("Camera Settings")]
    public Vector3 offset = new Vector3(0f, 5f, -11f);
    public float positionSmoothTime = 0.15f;
    public float rotationSmoothSpeed = 8f;
    public float lookHeight = 1.4f;

    [Header("Wall Avoidance")]
    [Tooltip("Move the camera in front of buildings and walls that come between it and the car.")]
    public bool avoidWalls = true;
    [Tooltip("Size of the camera's safety bubble when checking for walls.")]
    public float cameraRadius = 0.4f;
    [Tooltip("Extra gap kept between the camera and a wall.")]
    public float wallPadding = 0.3f;
    [Tooltip("Closest the camera may come to the car.")]
    public float minDistance = 1.5f;
    [Tooltip("How fast the camera moves back out once the wall is gone (units per second).")]
    public float wallReturnSpeed = 15f;
    public LayerMask wallLayers = ~0;

    private Vector3 positionVelocity;
    private Vector3 followPosition;
    private bool hasFollowPosition;
    private float currentDistance = float.MaxValue;
    private Rigidbody targetBody;
    private readonly RaycastHit[] wallHits = new RaycastHit[16];

    public void SnapToTarget()
    {
        if (target == null) return;

        positionVelocity = Vector3.zero;
        followPosition = target.TransformPoint(offset);
        hasFollowPosition = true;
        currentDistance = float.MaxValue;
        PlaceCamera();
        Vector3 lookDirection = target.position + Vector3.up * lookHeight - transform.position;
        if (lookDirection.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(lookDirection, Vector3.up);
        }
    }

    void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        if (!hasFollowPosition)
        {
            followPosition = transform.position;
            hasFollowPosition = true;
        }

        Vector3 desiredPosition = target.TransformPoint(offset);

        // Smooth the normal chase position first, then pull it in front of any wall.
        followPosition = Vector3.SmoothDamp(
            followPosition,
            desiredPosition,
            ref positionVelocity,
            positionSmoothTime
        );

        PlaceCamera();

        Vector3 lookTarget = target.position + Vector3.up * lookHeight;
        Vector3 lookDirection = lookTarget - transform.position;

        if (lookDirection.sqrMagnitude > 0.001f)
        {
            Quaternion desiredRotation = Quaternion.LookRotation(
                lookDirection,
                Vector3.up
            );

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                desiredRotation,
                rotationSmoothSpeed * Time.deltaTime
            );
        }
    }

    void PlaceCamera()
    {
        Vector3 pivot = target.position + Vector3.up * lookHeight;
        Vector3 toCamera = followPosition - pivot;
        float fullDistance = toCamera.magnitude;

        if (fullDistance < 0.01f)
        {
            transform.position = followPosition;
            return;
        }

        Vector3 direction = toCamera / fullDistance;
        float clearDistance = avoidWalls ? GetClearDistance(pivot, direction, fullDistance) : fullDistance;

        // Jump in at once so the camera never enters a wall; ease back out when the view is clear.
        if (clearDistance < currentDistance)
        {
            currentDistance = clearDistance;
        }
        else
        {
            currentDistance = Mathf.MoveTowards(currentDistance, clearDistance, wallReturnSpeed * Time.deltaTime);
        }

        transform.position = pivot + direction * currentDistance;
    }

    float GetClearDistance(Vector3 pivot, Vector3 direction, float fullDistance)
    {
        if (targetBody == null) targetBody = target.GetComponentInParent<Rigidbody>();

        int count = Physics.SphereCastNonAlloc(pivot, cameraRadius, direction, wallHits,
            fullDistance, wallLayers, QueryTriggerInteraction.Ignore);

        float clearDistance = fullDistance;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = wallHits[i];

            // Ignore the car itself and anything already touching the starting point.
            if (hit.distance <= 0f) continue;
            if (targetBody != null && hit.collider.attachedRigidbody == targetBody) continue;
            if (hit.transform.IsChildOf(target)) continue;

            clearDistance = Mathf.Min(clearDistance, hit.distance - wallPadding);
        }

        return Mathf.Clamp(clearDistance, Mathf.Min(minDistance, fullDistance), fullDistance);
    }
}
