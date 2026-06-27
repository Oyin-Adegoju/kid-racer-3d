using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCarController : MonoBehaviour
{
    [Header("Driving Settings")]
    public float acceleration = 25f;
    public float braking = 30f;
    public float maxForwardSpeed = 35f;
    public float maxReverseSpeed = 8f;
    public float turnSpeed = 95f;

    [Header("Road Limits")]
    public float roadHalfWidth = 5.2f;

    [Header("Display Speed")]
    public float maxDisplayedKmh = 220f;

    private Rigidbody rb;
    private float currentSpeed = 0f;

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
        if (Keyboard.current == null)
        {
            return;
        }

        float moveInput = GetMoveInput();
        float turnInput = GetTurnInput();

        UpdateSpeed(moveInput);
        TurnCar(turnInput);
        MoveCar();
    }

    float GetMoveInput()
    {
        bool acceleratePressed =
            Keyboard.current.wKey.isPressed ||
            Keyboard.current.upArrowKey.isPressed;

        bool brakePressed =
            Keyboard.current.sKey.isPressed ||
            Keyboard.current.downArrowKey.isPressed;

        if (acceleratePressed)
        {
            return 1f;
        }

        if (brakePressed)
        {
            return -1f;
        }

        return 0f;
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

    void UpdateSpeed(float moveInput)
    {
        if (moveInput != 0f)
        {
            currentSpeed += moveInput * acceleration * Time.fixedDeltaTime;
        }
        else
        {
            currentSpeed = Mathf.MoveTowards(
                currentSpeed,
                0f,
                braking * Time.fixedDeltaTime
            );
        }

        currentSpeed = Mathf.Clamp(
            currentSpeed,
            -maxReverseSpeed,
            maxForwardSpeed
        );
    }

    void TurnCar(float turnInput)
    {
        if (Mathf.Abs(currentSpeed) <= 0.1f)
        {
            return;
        }

        float turnAmount =
            turnInput *
            turnSpeed *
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