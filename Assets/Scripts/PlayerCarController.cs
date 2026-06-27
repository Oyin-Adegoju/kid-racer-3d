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

    [Header("Road Limits")]
    public float roadHalfWidth = 5.2f;

    [Header("Display Speed")]
    public float maxDisplayedKmh = 210f;

    private Rigidbody rb;
    private float currentSpeed = 0f;

    public bool CarefulModeActive { get; private set; }

    public float CurrentSpeed
    {
        get { return currentSpeed; }
    }

    public float SpeedKmh
    {
        get
        {
            float speedPercent = Mathf.Abs(currentSpeed) / maxForwardSpeed;
            return speedPercent * maxDisplayedKmh;
        }
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void FixedUpdate()
    {
        if (Keyboard.current == null || rb == null)
        {
            return;
        }

        float turnInput = GetTurnInput();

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
                // If moving forward, S acts as a brake first.
                targetSpeed = 0f;
                speedChangeRate = braking;
            }
            else
            {
                // Once almost stopped, S becomes reverse.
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
            // No throttle: car coasts down naturally.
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

    void TurnCar(float turnInput)
    {
        if (Mathf.Abs(currentSpeed) <= 0.1f)
        {
            return;
        }

        float speedRatio = Mathf.Abs(currentSpeed) / maxForwardSpeed;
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
        rb.MoveRotation(rb.rotation * turnRotation);
    }

    void MoveCar()
    {
        Vector3 movement = transform.forward * currentSpeed * Time.fixedDeltaTime;
        Vector3 newPosition = rb.position + movement;

        newPosition.x = Mathf.Clamp(
            newPosition.x,
            -roadHalfWidth,
            roadHalfWidth
        );

        rb.MovePosition(newPosition);
    }
}