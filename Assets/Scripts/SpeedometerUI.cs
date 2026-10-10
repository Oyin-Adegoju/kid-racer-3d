using TMPro;
using UnityEngine;

public class SpeedometerUI : MonoBehaviour
{
    [Header("References")]
    public PlayerCarController playerCar;
    public TMP_Text speedText;
    public TMP_Text warningText;

    [Header("Speed Rules")]
    public float yellowSpeedKmh = 110f;
    public float speedingSpeedKmh = 170f;
    public float slowSpeedKmh = 70f;
    public float minimumMovingSpeedKmh = 5f;

    [Header("Warning Timing")]
    public float slowWarningDelay = 2f;
    public float slowExitGraceSeconds = 1f;
    public float slowMessageHoldSeconds = 1.5f;
    public float startWarningDelay = 3f;

    private float slowTimer = 0f;
    private float outsideSlowTimer = 0f;
    private float slowMessageHoldTimer = 0f;

    private Color safeColor;
    private Color warningColor;
    private Color dangerColor;
    private Color slowColor;

    void Awake()
    {
        ColorUtility.TryParseHtmlString("#06b3d8", out safeColor);
        ColorUtility.TryParseHtmlString("#ffcc00", out warningColor);
        ColorUtility.TryParseHtmlString("#df2081", out dangerColor);
        ColorUtility.TryParseHtmlString("#ffffff", out slowColor);
    }

    void Update()
    {
        if (playerCar == null || speedText == null)
        {
            return;
        }

        float speed = playerCar.SpeedKmh;

        speedText.text = speed.ToString("0") + " km/h";

        UpdateSpeedColor(speed);
        UpdateWarningText(speed);
    }

    void UpdateSpeedColor(float speed)
    {
        if (speed >= speedingSpeedKmh)
        {
            speedText.color = dangerColor;
        }
        else if (speed >= yellowSpeedKmh)
        {
            speedText.color = warningColor;
        }
        else
        {
            speedText.color = safeColor;
        }
    }

    void UpdateWarningText(float speed)
    {
        if (warningText == null)
        {
            return;
        }

        if (Time.timeSinceLevelLoad < startWarningDelay)
        {
            ClearSlowWarning();
            warningText.text = "";
            return;
        }

        if (speed >= speedingSpeedKmh)
        {
            ClearSlowWarning();
            warningText.text = "SPEEDING!";
            warningText.color = dangerColor;
            return;
        }

        bool isMoving = speed >= minimumMovingSpeedKmh;
        bool isSlow = speed <= slowSpeedKmh;
        bool isInSlowZone = isMoving && isSlow;

        if (isInSlowZone)
        {
            slowTimer += Time.deltaTime;
            outsideSlowTimer = 0f;
        }
        else
        {
            outsideSlowTimer += Time.deltaTime;

            if (outsideSlowTimer >= slowExitGraceSeconds)
            {
                slowTimer = 0f;
            }
        }

        if (slowTimer >= slowWarningDelay)
        {
            slowMessageHoldTimer = slowMessageHoldSeconds;
        }

        if (slowMessageHoldTimer > 0f)
        {
            slowMessageHoldTimer -= Time.deltaTime;
            warningText.text = "Slow poke !";
            warningText.color = slowColor;
        }
        else
        {
            warningText.text = "";
        }
    }

    void ClearSlowWarning()
    {
        slowTimer = 0f;
        outsideSlowTimer = 0f;
        slowMessageHoldTimer = 0f;
    }
}