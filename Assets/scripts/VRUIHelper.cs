using UnityEngine;
using UnityEngine.UI;

public class VRUIHelper : MonoBehaviour
{
    [Header("Auto-Fix Settings")]
    [Tooltip("Automatically add box colliders to all buttons in this canvas")]
    [SerializeField] private bool autoFixButtons = true;
    
    [Tooltip("Automatically add box colliders to all sliders in this canvas")]
    [SerializeField] private bool autoFixSliders = true;
    
    [Tooltip("Automatically add box colliders to all toggles in this canvas")]
    [SerializeField] private bool autoFixToggles = true;
    
    [Header("Collider Padding")]
    [Tooltip("Extra padding around UI elements to make them easier to hit (in Unity units)")]
    [Range(0f, 0.5f)]
    [SerializeField] private float colliderPadding = 0.1f;
    
    [Header("Minimum Sizes (World Space)")]
    [Tooltip("Minimum width for interactive elements")]
    [SerializeField] private float minWidth = 0.2f;
    
    [Tooltip("Minimum height for interactive elements")]
    [SerializeField] private float minHeight = 0.1f;

    private void Start()
    {
        FixVRInteraction();
    }

    [ContextMenu("Fix VR Interaction")]
    public void FixVRInteraction()
    {
        if (autoFixButtons)
            FixButtons();
            
        if (autoFixSliders)
            FixSliders();
            
        if (autoFixToggles)
            FixToggles();
    }

    private void FixButtons()
    {
        Button[] buttons = GetComponentsInChildren<Button>(true);

        foreach (Button button in buttons)
        {
            AddOrUpdateCollider(button.gameObject, "Button");
        }
    }

    private void FixSliders()
    {
        Slider[] sliders = GetComponentsInChildren<Slider>(true);

        foreach (Slider slider in sliders)
        {
            AddOrUpdateCollider(slider.gameObject, "Slider Background");
            
            if (slider.handleRect != null)
            {
                AddOrUpdateCollider(slider.handleRect.gameObject, "Slider Handle");
            }
            
            if (slider.handleRect != null)
            {
                RectTransform handleRect = slider.handleRect;
                Vector2 currentSize = handleRect.sizeDelta;
                
                float minHandleSize = 40f;
                if (currentSize.x < minHandleSize || currentSize.y < minHandleSize)
                {
                    handleRect.sizeDelta = new Vector2(
                        Mathf.Max(currentSize.x, minHandleSize),
                        Mathf.Max(currentSize.y, minHandleSize)
                    );
                }
            }
        }
    }

    private void FixToggles()
    {
        Toggle[] toggles = GetComponentsInChildren<Toggle>(true);

        foreach (Toggle toggle in toggles)
        {
            AddOrUpdateCollider(toggle.gameObject, "Toggle");
        }
    }

    private void AddOrUpdateCollider(GameObject obj, string elementType)
    {
        BoxCollider existingCollider = obj.GetComponent<BoxCollider>();
        
        if (existingCollider == null)
        {
            existingCollider = obj.AddComponent<BoxCollider>();
        }

        RectTransform rectTransform = obj.GetComponent<RectTransform>();
        if (rectTransform == null)
        {
            return;
        }

        Vector3[] corners = new Vector3[4];
        rectTransform.GetWorldCorners(corners);
        
        float width = Vector3.Distance(corners[0], corners[3]);
        float height = Vector3.Distance(corners[0], corners[1]);
        
        width = Mathf.Max(width, minWidth);
        height = Mathf.Max(height, minHeight);
        
        width += colliderPadding;
        height += colliderPadding;
        
        Vector3 localSize = rectTransform.rect.size;
        float scaleX = rectTransform.lossyScale.x;
        float scaleY = rectTransform.lossyScale.y;
        
        existingCollider.size = new Vector3(
            localSize.x + (colliderPadding / Mathf.Abs(scaleX)),
            localSize.y + (colliderPadding / Mathf.Abs(scaleY)),
            0.01f
        );
        
        existingCollider.center = Vector3.zero;
    }

    public void FixElement(GameObject element)
    {
        if (element.GetComponent<Button>() != null)
        {
            AddOrUpdateCollider(element, "Button");
        }
        else if (element.GetComponent<Slider>() != null)
        {
            AddOrUpdateCollider(element, "Slider");
        }
        else if (element.GetComponent<Toggle>() != null)
        {
            AddOrUpdateCollider(element, "Toggle");
        }
        else
        {
            AddOrUpdateCollider(element, "Generic UI Element");
        }
    }
}
