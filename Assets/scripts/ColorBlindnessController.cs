using UnityEngine;

public class ColorBlindnessController : MonoBehaviour
{
    public enum FilterType
    {
        Normal = 0,
        Protanopia = 1,
        Deuteranopia = 2,
        Tritanopia = 3
    }
    
    [Header("Settings")]
    [SerializeField] private Material colorBlindnessMaterial;
    
    [Header("Current Filter")]
    [SerializeField] private FilterType currentFilter = FilterType.Normal;
    [SerializeField] private float filterIntensity = 1.0f;
    
    private bool canSwitchFilters = false;
    
    private void Start()
    {
        if (colorBlindnessMaterial == null)
        {
            return;
        }

        UpdateMaterial();
    }
    
    private void Update()
    {
        if (!canSwitchFilters)
            return;
        
        if (Input.GetKeyDown(KeyCode.N))
        {
            SetFilter(FilterType.Normal);
        }
        else if (Input.GetKeyDown(KeyCode.R))
        {
            SetFilter(FilterType.Protanopia);
        }
        else if (Input.GetKeyDown(KeyCode.T))
        {
            SetFilter(FilterType.Deuteranopia);
        }
        else if (Input.GetKeyDown(KeyCode.Y))
        {
            SetFilter(FilterType.Tritanopia);
        }
    }
    
    public void SetFilter(FilterType filterType)
    {
        currentFilter = filterType;
        UpdateMaterial();
    }
    
    public void EnableFilterSwitching(bool enable)
    {
        canSwitchFilters = enable;
    }
    
    public void SetFilterIntensity(float intensity)
    {
        filterIntensity = Mathf.Clamp01(intensity);
        UpdateMaterial();
    }
    
    private void UpdateMaterial()
    {
        if (colorBlindnessMaterial == null)
            return;
        
        colorBlindnessMaterial.SetFloat("_FilterType", (float)currentFilter);
        colorBlindnessMaterial.SetFloat("_Intensity", filterIntensity);
    }
    
    public FilterType GetCurrentFilter()
    {
        return currentFilter;
    }
    
    public bool IsFilterSwitchingEnabled()
    {
        return canSwitchFilters;
    }
}
