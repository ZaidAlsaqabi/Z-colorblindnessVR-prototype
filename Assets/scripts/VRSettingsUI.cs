using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class VRSettingsUI : MonoBehaviour
{
    [Header("References (Auto-found if empty)")]
    [SerializeField] private VRSettingsManager settingsManager;
    [SerializeField] private SetTurnTypeFromPlayerPref turnManager;

    [Header("Turn Mode Toggle")]
    [SerializeField] private Toggle continuousTurnToggle;
    [SerializeField] private Toggle snapTurnToggle;

    [Header("Speed Sliders")]
    [SerializeField] private Slider turnSpeedSlider;
    [SerializeField] private Slider moveSpeedSlider;
    [SerializeField] private TextMeshProUGUI turnSpeedText;
    [SerializeField] private TextMeshProUGUI moveSpeedText;

    void Start()
    {
        if (settingsManager == null)
            settingsManager = FindObjectOfType<VRSettingsManager>();
        if (turnManager == null)
            turnManager = FindObjectOfType<SetTurnTypeFromPlayerPref>();

        SetupUI();
        UpdateUI();
    }

    void SetupUI()
    {
        if (continuousTurnToggle != null)
        {
            continuousTurnToggle.onValueChanged.AddListener(isOn => {
                if (isOn && turnManager != null)
                    turnManager.ApplyTurnMode(true);
            });
        }

        if (snapTurnToggle != null)
        {
            snapTurnToggle.onValueChanged.AddListener(isOn => {
                if (isOn && turnManager != null)
                    turnManager.ApplyTurnMode(false);
            });
        }

        if (turnSpeedSlider != null)
        {
            turnSpeedSlider.minValue = 10f;
            turnSpeedSlider.maxValue = 180f;
            turnSpeedSlider.onValueChanged.AddListener(value => {
                if (settingsManager != null)
                    settingsManager.SetTurnSpeed(value);
                if (turnSpeedText != null)
                    turnSpeedText.text = $"{value:F0}°/s";
            });
        }

        if (moveSpeedSlider != null)
        {
            moveSpeedSlider.minValue = 0.5f;
            moveSpeedSlider.maxValue = 5f;
            moveSpeedSlider.onValueChanged.AddListener(value => {
                if (settingsManager != null)
                    settingsManager.SetMoveSpeed(value);
                if (moveSpeedText != null)
                    moveSpeedText.text = $"{value:F1}x";
            });
        }
    }

    void UpdateUI()
    {
        int turnMode = PlayerPrefs.GetInt("turn", 1);
        bool isContinuous = turnMode == 1;

        if (continuousTurnToggle != null)
                continuousTurnToggle.SetIsOnWithoutNotify(isContinuous);
        if (snapTurnToggle != null)
                snapTurnToggle.SetIsOnWithoutNotify(!isContinuous);

        if (settingsManager != null)
        {
            if (turnSpeedSlider != null)
            {
                turnSpeedSlider.SetValueWithoutNotify(settingsManager.continuousTurnSpeed);
                if (turnSpeedText != null)
                    turnSpeedText.text = $"{settingsManager.continuousTurnSpeed:F0}°/s";
        }

        if (moveSpeedSlider != null)
            {
                moveSpeedSlider.SetValueWithoutNotify(settingsManager.moveSpeed);
        if (moveSpeedText != null)
                    moveSpeedText.text = $"{settingsManager.moveSpeed:F1}x";
        }
    }
}
}
