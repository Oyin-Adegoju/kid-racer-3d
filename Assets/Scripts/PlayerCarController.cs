using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCarController : MonoBehaviour
{
    [Header("Driving Settings")]
    public float normalAcceleration = 8f;
    public float carefulAcceleration = 4f;
    public float reverseAcceleration = 6f;
    public float braking = 35f;
    public float coastDeceleration = 8f;

    [Header("Speed Limits")]
    public float maxForwardSpeed = 32f;
    public float carefulForwardSpeed = 10f;
    public float maxReverseSpeed = 7f;

    [Header("Turning")]
    public float turnSpeed = 95f;
    public float lowSpeedTurnMultiplier = 0.65f;

    [Header("Steering Feel")]
    [Tooltip("Seconds for steering to build from straight to a full turn while A/D is held.")]
    public float steerBuildUpTime = 0.25f;
    [Tooltip("Seconds for steering to return to straight after A/D is released.")]
    public float steerReleaseTime = 0.04f;

    [Header("Crashes")]
    [Tooltip("How straight the car must hit a wall (0 to 1) to stop dead. 0.7 is about 45 degrees.")]
    public float headOnHitAmount = 0.7f;
    [Tooltip("How far a wall may push the car away in one physics step while it turns. Bigger turns are blocked.")]
    public float maxWallPushPerStep = 0.35f;

    [Header("Road Limits")]
    public bool useRoadLimits = true;
    public float roadHalfWidth = 6f;
    public float carHalfWidth = 1.4f;
    public float roadEdgeMargin = 0.25f;

    [Header("Display Speed")]
    [Tooltip("Turns the car's real speed (units per second) into km/h. 3.6 treats one unit as one metre.")]
    public float kmhPerUnitPerSecond = 3.6f;

    private Rigidbody rb;
    private BoxCollider bodyCollider;
    private Quaternion driveRotation;
    private readonly Collider[] turnObstacles = new Collider[32];
    private float currentSpeed = 0f;
    private float steerAmount = 0f;
    private Vector3 turnPush = Vector3.zero;

    public bool CarefulModeActive { get; private set; }

    public float CurrentSpeed
    {
        get { return currentSpeed; }
    }

    public float SpeedKmh
    {
        get
        {
            // Show the real speed, so a faster car shows a higher number.
            return Mathf.Abs(currentSpeed) * kmhPerUnitPerSecond;
        }
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        bodyCollider = GetComponent<BoxCollider>();
        if (rb != null)
        {
            driveRotation = rb.rotation;
        }
    }

    void FixedUpdate()
    {
        if (Keyboard.current == null || rb == null)
        {
            return;
        }

        float turnInput = SmoothSteering(GetTurnInput());

        UpdateCarefulMode();
        UpdateSpeed();
        TurnCar(turnInput);
        MoveCar();
    }

    void UpdateCarefulMode()
    {
        CarefulModeActive =
            Keyboard.current.leftShiftKey.isPressed ||
            Keyboard.current.rightShiftKey.isPressed;
    }

    void UpdateSpeed()
    {
        bool forwardPressed =
            Keyboard.current.wKey.isPressed ||
            Keyboard.current.upArrowKey.isPressed;

        bool brakePressed =
            Keyboard.current.sKey.isPressed ||
            Keyboard.current.downArrowKey.isPressed;

        float targetSpeed = 0f;
        float speedChangeRate = coastDeceleration;

        if (brakePressed)
        {
            if (currentSpeed > 1f)
            {
                targetSpeed = 0f;
                speedChangeRate = braking;
            }
            else
            {
                targetSpeed = -maxReverseSpeed;
                speedChangeRate = reverseAcceleration;
            }
        }
        else if (forwardPressed)
        {
            if (CarefulModeActive)
            {
                targetSpeed = carefulForwardSpeed;
                speedChangeRate = carefulAcceleration;
            }
            else
            {
                targetSpeed = maxForwardSpeed;
                speedChangeRate = normalAcceleration;
            }
        }
        else
        {
            targetSpeed = 0f;
            speedChangeRate = coastDeceleration;
        }

        currentSpeed = Mathf.MoveTowards(
            currentSpeed,
            targetSpeed,
            speedChangeRate * Time.fixedDeltaTime
        );
    }

    float GetTurnInput()
    {
        bool leftPressed =
            Keyboard.current.aKey.isPressed ||
            Keyboard.current.leftArrowKey.isPressed;

        bool rightPressed =
            Keyboard.current.dKey.isPressed ||
            Keyboard.current.rightArrowKey.isPressed;

        if (leftPressed)
        {
            return -1f;
        }

        if (rightPressed)
        {
            return 1f;
        }

        return 0f;
    }

    float SmoothSteering(float targetSteer)
    {
        // Build up slowly so taps give small corrections; let go quickly so the car stops turning on release.
        bool buildingUp =
            Mathf.Abs(targetSteer) > Mathf.Abs(steerAmount) &&
            targetSteer * steerAmount >= 0f;

        float changeTime = buildingUp ? steerBuildUpTime : steerReleaseTime;
        float changeRate = 1f / Mathf.Max(0.001f, changeTime);

        // When switching direction, straighten out first, then build up the other way.
        float stepTarget = targetSteer * steerAmount < 0f ? 0f : targetSteer;

        steerAmount = Mathf.MoveTowards(
            steerAmount,
            stepTarget,
            changeRate * Time.fixedDeltaTime
        );

        return steerAmount;
    }

    void TurnCar(float turnInput)
    {
        driveRotation = rb.rotation;
        turnPush = Vector3.zero;

        if (Mathf.Abs(currentSpeed) <= 0.1f)
        {
            return;
        }

        float speedRatio = Mathf.Abs(currentSpeed) / Mathf.Max(0.01f, maxForwardSpeed);

        float turnStrength = Mathf.Lerp(
            lowSpeedTurnMultiplier,
            1f,
            speedRatio
        );

        float turnAmount =
            turnInput *
            turnSpeed *
            turnStrength *
            Time.fixedDeltaTime *
            Mathf.Sign(currentSpeed);

        Quaternion turnRotation = Quaternion.Euler(0f, turnAmount, 0f);
        Quaternion nextRotation = rb.rotation * turnRotation;
        if (useRoadLimits)
        {
            GetRoadCenterLimits(nextRotation, out float minCenterX, out float maxCenterX);

            // Do not swing the nose or rear through the road edge while turning.
            if (rb.position.x < minCenterX || rb.position.x > maxCenterX)
            {
                return;
            }
        }
        else if (Mathf.Abs(turnAmount) > 0.001f)
        {
            // Near a wall, let the wall push the car away while it turns instead of blocking the turn.
            if (!TryGetTurnPush(nextRotation, out Vector3 push))
            {
                return;
            }

            turnPush = push;
        }

        driveRotation = nextRotation;
        rb.MoveRotation(driveRotation);
    }

    void MoveCar()
    {
        // Movement and steering must use the same physics pose for this step.
        Vector3 driveVelocity = (driveRotation * Vector3.forward) * currentSpeed;

        if (useRoadLimits)
        {
            GetRoadCenterLimits(driveRotation, out float minCenterX, out float maxCenterX);

            // Limit sideways travel during the next physics step without teleporting the body.
            float minSidewaysVelocity = (minCenterX - rb.position.x) / Time.fixedDeltaTime;
            float maxSidewaysVelocity = (maxCenterX - rb.position.x) / Time.fixedDeltaTime;
            driveVelocity.x = Mathf.Clamp(driveVelocity.x, minSidewaysVelocity, maxSidewaysVelocity);
        }

        // Slide away from a wall the car is turning against, during this physics step only.
        driveVelocity += turnPush / Time.fixedDeltaTime;
        turnPush = Vector3.zero;

        // This arcade controller owns horizontal speed. Physics owns gravity and road contact.
        rb.linearVelocity = new Vector3(driveVelocity.x, rb.linearVelocity.y, driveVelocity.z);
    }

    void OnCollisionEnter(Collision collision)
    {
        HandleWallHit(collision, true);
    }

    void OnCollisionStay(Collision collision)
    {
        HandleWallHit(collision, false);
    }

    void HandleWallHit(Collision collision, bool firstContact)
    {
        if (rb == null || Mathf.Abs(currentSpeed) < 0.1f) return;

        // Direction the car is actually travelling: forward, or backward when reversing.
        Vector3 moveDirection = (rb.rotation * Vector3.forward) * Mathf.Sign(currentSpeed);
        float strongestHit = 0f;

        for (int i = 0; i < collision.contactCount; i++)
        {
            Vector3 normal = collision.GetContact(i).normal;

            // Ignore the road; only walls, buildings and other cars count.
            if (Mathf.Abs(normal.y) > 0.5f) continue;

            normal.y = 0f;
            normal.Normalize();

            // 1 = driving straight into it, 0 = sliding along it.
            float hit = -Vector3.Dot(moveDirection, normal);
            strongestHit = Mathf.Max(strongestHit, hit);
        }

        if (strongestHit <= 0f) return;

        if (strongestHit >= headOnHitAmount)
        {
            // A straight hit stops the car, so reversing starts straight away.
            currentSpeed = 0f;
        }
        else if (firstContact)
        {
            // A glancing scrape only costs some speed, once.
            currentSpeed *= 1f - strongestHit;
        }
    }

    public void ResetToPose(Vector3 position, Quaternion rotation)
    {
        if (rb == null) rb = GetComponent<Rigidbody>();
        if (rb == null) return;

        currentSpeed = 0f;
        steerAmount = 0f;
        CarefulModeActive = false;
        driveRotation = rotation;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.position = position;
        rb.rotation = rotation;
        // Reset the rendered pose immediately as well as the interpolated physics body.
        transform.SetPositionAndRotation(position, rotation);
    }

    bool TryGetTurnPush(Quaternion nextRotation, out Vector3 push)
    {
        push = Vector3.zero;
        if (bodyCollider == null) return true;

        Vector3 scale = transform.lossyScale;
        Vector3 size = Vector3.Scale(bodyCollider.size, scale);
        Vector3 halfSize = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)) * 0.5f;
        Vector3 center = rb.position + nextRotation * Vector3.Scale(bodyCollider.center, scale);
        int count = Physics.OverlapBoxNonAlloc(center, halfSize, turnObstacles,
            nextRotation, Physics.AllLayers, QueryTriggerInteraction.Ignore);
        if (count == turnObstacles.Length) return false;

        Vector3 firstPushDirection = Vector3.zero;

        for (int i = 0; i < count; i++)
        {
            Collider obstacle = turnObstacles[i];
            if (obstacle.attachedRigidbody == rb ||
                Physics.GetIgnoreLayerCollision(gameObject.layer, obstacle.gameObject.layer) ||
                Physics.GetIgnoreCollision(bodyCollider, obstacle)) continue;

            if (!Physics.ComputePenetration(bodyCollider, rb.position, nextRotation,
                obstacle, obstacle.transform.position, obstacle.transform.rotation,
                out Vector3 direction, out float nextDepth)) continue;

            // Ground contact must not prevent steering. Allow turns that reduce an existing overlap.
            if (Mathf.Abs(direction.y) > 0.5f || nextDepth <= 0.005f) continue;
            Physics.ComputePenetration(bodyCollider, rb.position, rb.rotation,
                obstacle, obstacle.transform.position, obstacle.transform.rotation,
                out _, out float currentDepth);
            if (nextDepth <= currentDepth + 0.001f) continue;

            Vector3 flatDirection = new Vector3(direction.x, 0f, direction.z);
            if (flatDirection.sqrMagnitude < 0.0001f) return false;
            flatDirection.Normalize();

            // Walls on opposite sides cannot both push the car away, so block the turn.
            if (firstPushDirection == Vector3.zero) firstPushDirection = flatDirection;
            else if (Vector3.Dot(firstPushDirection, flatDirection) < 0f) return false;

            push += flatDirection * nextDepth;
        }

        return push.magnitude <= maxWallPushPerStep;
    }

    void GetRoadCenterLimits(Quaternion rotation, out float minCenterX, out float maxCenterX)
    {
        float halfWidth = carHalfWidth;
        float centerOffsetX = 0f;

        if (bodyCollider != null)
        {
            Vector3 scale = transform.lossyScale;
            Vector3 halfSize = Vector3.Scale(bodyCollider.size, scale) * 0.5f;
            Vector3 right = rotation * Vector3.right;
            Vector3 up = rotation * Vector3.up;
            Vector3 forward = rotation * Vector3.forward;

            // The car's length contributes to its sideways reach as it turns.
            halfWidth = Mathf.Max(halfWidth,
                Mathf.Abs(right.x * halfSize.x) +
                Mathf.Abs(up.x * halfSize.y) +
                Mathf.Abs(forward.x * halfSize.z));
            centerOffsetX = (rotation * Vector3.Scale(bodyCollider.center, scale)).x;
        }

        float allowedCenterX = Mathf.Max(0f, roadHalfWidth - roadEdgeMargin - halfWidth);
        minCenterX = -allowedCenterX - centerOffsetX;
        maxCenterX = allowedCenterX - centerOffsetX;
    }
}
