using TMPro;
using UnityEngine;

public class SpeedometerUI : MonoBehaviour
{
    [Header("References")]
    public PlayerCarController playerCar;
    public TMP_Text speedText;
    public TMP_Text warningText;

    [Header("Speed Rules")]
    public float yellowSpeedKmh = 120f;
    public float speedingSpeedKmh = 170f;
    public float slowSpeedKmh = 40f;
    public float slowWarningDelay = 3f;

    private float slowTimer = 0f;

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

        if (speed >= speedingSpeedKmh)
        {
            slowTimer = 0f;
            warningText.text = "SPEEDING!";
            warningText.color = dangerColor;
            return;
        }

        if (Time.timeSinceLevelLoad > 5f && speed > 0f && speed < slowSpeedKmh)
        {
            slowTimer += Time.deltaTime;
        }
        else
        {
            slowTimer = 0f;
        }

        if (slowTimer >= slowWarningDelay)
        {
            warningText.text = "Slow poke 😂";
            warningText.color = slowColor;
        }
        else
        {
            warningText.text = "";
        }
    }
}