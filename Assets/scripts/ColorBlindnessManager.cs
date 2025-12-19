using UnityEngine;

public class ColorBlindnessManager : MonoBehaviour
{
    public enum FilterType
    {
        Normal = 0,
        Protanopia = 1,
        Deuteranopia = 2,
        Tritanopia = 3,
        Achromatopsia = 4
    }

    private static ColorBlindnessManager instance;
    public static ColorBlindnessManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<ColorBlindnessManager>();
                if (instance == null)
                {
                    GameObject go = new GameObject("ColorBlindnessManager");
                    instance = go.AddComponent<ColorBlindnessManager>();
                }
            }
            return instance;
        }
    }

    [Header("Current State")]
    public FilterType currentFilter = FilterType.Normal;
    [Tooltip("Filter intensity (0 = Normal Vision, 1 = Full filter effect). Defaults to 0 for normal vision.")]
    public float filterIntensity = 0f;
    
    [Header("Settings")]
    [SerializeField] private bool enableKeyboardControls = false;
    
    private bool canSwitchFilters = false;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (instance != this)
        {
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        if (!enableKeyboardControls || !canSwitchFilters)
            return;

        if (Input.GetKeyDown(KeyCode.R))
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
        else if (Input.GetKeyDown(KeyCode.A))
        {
            SetFilter(FilterType.Achromatopsia);
        }
        else if (Input.GetKeyDown(KeyCode.N))
        {
            SetFilter(FilterType.Normal);
        }
    }

    public void SetFilter(FilterType type)
    {
        currentFilter = type;
    }

    public void EnableFilterSwitching(bool enable)
    {
        canSwitchFilters = enable;
    }

    public int GetFilterTypeAsInt()
    {
        return (int)currentFilter;
    }
}
