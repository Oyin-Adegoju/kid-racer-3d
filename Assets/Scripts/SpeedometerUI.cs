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

    [Header("Warning Timing")]
    public float startWarningDelay = 3f;

    private Color safeColor;
    private Color warningColor;
    private Color dangerColor;

    void Awake()
    {
        ColorUtility.TryParseHtmlString("#06b3d8", out safeColor);
        ColorUtility.TryParseHtmlString("#ffcc00", out warningColor);
        ColorUtility.TryParseHtmlString("#df2081", out dangerColor);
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
            warningText.text = "";
            return;
        }

        if (speed >= speedingSpeedKmh)
        {
            warningText.text = "SPEEDING!";
            warningText.color = dangerColor;
        }
        else
        {
            warningText.text = "";
        }
    }

}
