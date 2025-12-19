using UnityEngine;
using UnityEngine.UI;

public class ColorBlindnessUI : MonoBehaviour
{
    [Header("Filter Toggles")]
    [Tooltip("Toggle for Protanopia (red-blind)")]
    public Toggle protanopiaToggle;
    
    [Tooltip("Toggle for Deuteranopia (green-blind)")]
    public Toggle deuteranopiaToggle;
    
    [Tooltip("Toggle for Tritanopia (blue-blind)")]
    public Toggle tritanopiaToggle;
    
    [Tooltip("Toggle for Achromatopsia (complete color blindness)")]
    public Toggle achromatopsiaToggle;

    [Header("Optional - Toggle Group")]
    [Tooltip("Assign a ToggleGroup to make toggles exclusive (only one active at a time)")]
    public ToggleGroup filterToggleGroup;

    [Header("Filter Display Text")]
    [Tooltip("TextMeshPro to display the currently selected filter type name")]
    public TMPro.TextMeshProUGUI filterNameText;
    
    [Header("Optional - Intensity Scrollbar")]
    public Scrollbar intensityScrollbar;
    public TMPro.TextMeshProUGUI intensityText;
    
    [Header("Highlight Effect Control")]
    [Tooltip("Toggle to enable/disable highlight effects on objects (fruits)")]
    public Toggle highlightEffectToggle;
    public TMPro.TextMeshProUGUI highlightEffectText;
    
    [Tooltip("Objects with these tags will be excluded from highlight control (e.g., 'Basket')")]
    public string[] excludedTags = new string[] { "Basket" };
    
    [Header("Reset Button")]
    public UnityEngine.UI.Button resetButton;

    private ColorBlindnessManager manager;

    void Start()
    {
        manager = FindObjectOfType<ColorBlindnessManager>();
        
        if (manager == null)
        {
            return;
        }

        SetupToggles();
        SetupIntensityScrollbar();
        SetupResetButton();
        
        SetHighlightEffectsEnabled(false);
        
        SetupHighlightEffectToggle();
        
        UpdateUIFromCurrentSettings();
    }

    void SetupToggles()
    {
        if (filterToggleGroup != null)
        {
            if (protanopiaToggle != null) protanopiaToggle.group = filterToggleGroup;
            if (deuteranopiaToggle != null) deuteranopiaToggle.group = filterToggleGroup;
            if (tritanopiaToggle != null) tritanopiaToggle.group = filterToggleGroup;
            if (achromatopsiaToggle != null) achromatopsiaToggle.group = filterToggleGroup;
        }

        if (protanopiaToggle != null)
        {
            protanopiaToggle.onValueChanged.AddListener((isOn) =>
            {
                if (isOn) SetFilter(ColorBlindnessManager.FilterType.Protanopia);
            });
        }
        
        if (deuteranopiaToggle != null)
        {
            deuteranopiaToggle.onValueChanged.AddListener((isOn) =>
            {
                if (isOn) SetFilter(ColorBlindnessManager.FilterType.Deuteranopia);
            });
        }
        
        if (tritanopiaToggle != null)
        {
            tritanopiaToggle.onValueChanged.AddListener((isOn) =>
            {
                if (isOn) SetFilter(ColorBlindnessManager.FilterType.Tritanopia);
            });
        }

        if (achromatopsiaToggle != null)
        {
            achromatopsiaToggle.onValueChanged.AddListener((isOn) =>
            {
                if (isOn) SetFilter(ColorBlindnessManager.FilterType.Achromatopsia);
            });
        }
    }

    void SetupIntensityScrollbar()
    {
        if (intensityScrollbar != null)
        {
            intensityScrollbar.onValueChanged.AddListener(OnIntensityChanged);
        }
    }

    void SetupHighlightEffectToggle()
    {
        if (highlightEffectToggle != null)
        {
            highlightEffectToggle.SetIsOnWithoutNotify(false);
            UpdateHighlightEffectText(false);
            
            highlightEffectToggle.onValueChanged.AddListener(OnHighlightEffectToggleChanged);
        }
    }

    void SetupResetButton()
    {
        if (resetButton != null)
        {
            resetButton.onClick.AddListener(OnResetClicked);
        }
    }
    
    void SetFilter(ColorBlindnessManager.FilterType filterType)
    {
        if (manager != null)
        {
            manager.SetFilter(filterType);
            
            manager.filterIntensity = 1.0f;
            
            if (intensityScrollbar != null)
            {
                intensityScrollbar.SetValueWithoutNotify(1.0f);
                UpdateIntensityText(1.0f);
            }
            
            UpdateFilterNameText(filterType);
        }
    }

    void UpdateFilterNameText(ColorBlindnessManager.FilterType filterType)
    {
        if (filterNameText != null)
        {
            if (manager != null && manager.filterIntensity <= 0.01f)
            {
                filterNameText.text = "Normal Vision";
            }
            else
            {
                filterNameText.text = GetFilterDisplayName(filterType);
            }
        }
    }
    
    string GetFilterDisplayName(ColorBlindnessManager.FilterType filterType)
    {
        switch (filterType)
        {
            case ColorBlindnessManager.FilterType.Protanopia:
                return "Protanopia";
            case ColorBlindnessManager.FilterType.Deuteranopia:
                return "Deuteranopia";
            case ColorBlindnessManager.FilterType.Tritanopia:
                return "Tritanopia";
            case ColorBlindnessManager.FilterType.Achromatopsia:
                return "Achromatopsia";
            case ColorBlindnessManager.FilterType.Normal:
            default:
                return "Normal Vision";
        }
    }
    
    void OnIntensityChanged(float value)
    {
        if (manager != null)
        {
            manager.filterIntensity = value;
            UpdateIntensityText(value);
            UpdateFilterNameText(manager.currentFilter);
        }
    }

    void UpdateIntensityText(float value)
    {
        if (intensityText != null)
        {
            intensityText.text = $"{(value * 100f):F0}%";
        }
    }

    void OnHighlightEffectToggleChanged(bool isEnabled)
    {
        SetHighlightEffectsEnabled(isEnabled);
        UpdateHighlightEffectText(isEnabled);
    }

    void UpdateHighlightEffectText(bool isEnabled)
    {
        if (highlightEffectText != null)
        {
            highlightEffectText.text = isEnabled ? "ON" : "OFF";
        }
    }

    void SetHighlightEffectsEnabled(bool enabled)
    {
        HighlightPlus.HighlightEffect[] allHighlights = FindObjectsOfType<HighlightPlus.HighlightEffect>();
        
        if (allHighlights == null || allHighlights.Length == 0)
        {
            return;
        }
        
        int affectedCount = 0;
        int excludedCount = 0;
        
        foreach (var highlightEffect in allHighlights)
        {
            if (highlightEffect != null)
            {
                bool isExcluded = false;
                if (excludedTags != null && excludedTags.Length > 0)
                {
                    foreach (string excludedTag in excludedTags)
                    {
                        if (!string.IsNullOrEmpty(excludedTag))
                        {
                            try
                            {
                                if (highlightEffect.CompareTag(excludedTag))
                                {
                                    isExcluded = true;
                                    excludedCount++;
                                    break;
                                }
                            }
                            catch
                            {
                            }
                        }
                    }
                }
                
                if (!isExcluded)
                {
                    highlightEffect.enabled = enabled;
                    affectedCount++;
                }
            }
        }
    }

    void OnResetClicked()
    {
        if (manager != null)
        {
            manager.filterIntensity = 0f;
            manager.SetFilter(ColorBlindnessManager.FilterType.Normal);

            UpdateUIFromCurrentSettings();
            
            if (highlightEffectToggle != null)
            {
                highlightEffectToggle.SetIsOnWithoutNotify(false);
                UpdateHighlightEffectText(false);
                SetHighlightEffectsEnabled(false);
            }
        }
    }

    void UpdateUIFromCurrentSettings()
    {
        if (manager == null) return;

        ColorBlindnessManager.FilterType currentFilter = manager.currentFilter;
        
        if (protanopiaToggle != null)
            protanopiaToggle.SetIsOnWithoutNotify(currentFilter == ColorBlindnessManager.FilterType.Protanopia);
        if (deuteranopiaToggle != null)
            deuteranopiaToggle.SetIsOnWithoutNotify(currentFilter == ColorBlindnessManager.FilterType.Deuteranopia);
        if (tritanopiaToggle != null)
            tritanopiaToggle.SetIsOnWithoutNotify(currentFilter == ColorBlindnessManager.FilterType.Tritanopia);
        if (achromatopsiaToggle != null)
            achromatopsiaToggle.SetIsOnWithoutNotify(currentFilter == ColorBlindnessManager.FilterType.Achromatopsia);

        UpdateFilterNameText(currentFilter);

        if (intensityScrollbar != null)
        {
            intensityScrollbar.SetValueWithoutNotify(manager.filterIntensity);
            UpdateIntensityText(manager.filterIntensity);
        }
        
        if (highlightEffectToggle != null)
        {
            HighlightPlus.HighlightEffect[] allHighlights = FindObjectsOfType<HighlightPlus.HighlightEffect>();
            bool anyEnabled = false;
            if (allHighlights != null && allHighlights.Length > 0)
            {
                foreach (var h in allHighlights)
                {
                    if (h != null && h.enabled)
                    {
                        bool isExcluded = false;
                        if (excludedTags != null && excludedTags.Length > 0)
                        {
                            foreach (string excludedTag in excludedTags)
                            {
                                if (!string.IsNullOrEmpty(excludedTag))
                                {
                                    try
                                    {
                                        if (h.CompareTag(excludedTag))
                                        {
                                            isExcluded = true;
                                            break;
                                        }
                                    }
                                    catch
                                    {
                                    }
                                }
                            }
                        }
                        
                        if (!isExcluded)
                        {
                            anyEnabled = true;
                            break;
                        }
                    }
                }
            }
            highlightEffectToggle.SetIsOnWithoutNotify(anyEnabled);
            UpdateHighlightEffectText(anyEnabled);
        }
    }
}
