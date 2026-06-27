using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCarController : MonoBehaviour
{
    [Header("Driving Settings")]
    public float acceleration = 18f;
    public float braking = 25f;
    public float maxForwardSpeed = 30f;
    public float maxReverseSpeed = 8f;
    public float turnSpeed = 90f;

    private Rigidbody rb;
    private float currentSpeed = 0f;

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

        float moveInput = 0f;
        float turnInput = 0f;

        bool acceleratePressed =
            Keyboard.current.wKey.isPressed ||
            Keyboard.current.upArrowKey.isPressed;

        bool brakePressed =
            Keyboard.current.sKey.isPressed ||
            Keyboard.current.downArrowKey.isPressed;

        bool leftPressed =
            Keyboard.current.aKey.isPressed ||
            Keyboard.current.leftArrowKey.isPressed;

        bool rightPressed =
            Keyboard.current.dKey.isPressed ||
            Keyboard.current.rightArrowKey.isPressed;

        if (acceleratePressed)
        {
            moveInput = 1f;
        }

        if (brakePressed)
        {
            moveInput = -1f;
        }

        if (leftPressed)
        {
            turnInput = -1f;
        }

        if (rightPressed)
        {
            turnInput = 1f;
        }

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

        if (Mathf.Abs(currentSpeed) > 0.1f)
        {
            float turnAmount =
                turnInput *
                turnSpeed *
                Time.fixedDeltaTime *
                Mathf.Sign(currentSpeed);

            Quaternion turnRotation = Quaternion.Euler(0f, turnAmount, 0f);
            rb.MoveRotation(rb.rotation * turnRotation);
        }

        Vector3 movement = transform.forward * currentSpeed * Time.fixedDeltaTime;
        rb.MovePosition(rb.position + movement);
    }
}