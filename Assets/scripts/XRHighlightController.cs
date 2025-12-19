using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

[RequireComponent(typeof(XRBaseInteractable))]
public class XRHighlightController : MonoBehaviour
{
    [Header("Highlight Plus Settings")]
    [Tooltip("Auto-add HighlightEffect component if missing")]
    public bool autoAddHighlight = true;
    
    [Tooltip("Highlight color (if auto-adding)")]
    public Color highlightColor = Color.yellow;
    
    [Tooltip("Highlight width (if auto-adding)")]
    [Range(0f, 1f)]
    public float highlightWidth = 0.1f;

    [Header("Behavior Settings")]
    [Tooltip("Show highlight on hover (ray or direct)")]
    public bool highlightOnHover = true;
    
    [Tooltip("Remove highlight when grabbed/selected")]
    public bool removeOnGrab = true;
    
    [Tooltip("Show highlight again when released")]
    public bool showOnRelease = false;

    private XRBaseInteractable interactable;
    private Component highlightEffect;
    private bool isGrabbed = false;

    void Start()
    {
        interactable = GetComponent<XRBaseInteractable>();
        if (interactable == null)
        {

            return;
        }

        FindOrAddHighlightEffect();

        interactable.hoverEntered.AddListener(OnHoverEntered);
        interactable.hoverExited.AddListener(OnHoverExited);
        interactable.selectEntered.AddListener(OnSelectEntered);
        interactable.selectExited.AddListener(OnSelectExited);

    }

    void FindOrAddHighlightEffect()
    {
        highlightEffect = GetComponent("HighlightEffect");
        
        if (highlightEffect == null)
        {
            highlightEffect = GetComponent("HighlightPlus.HighlightEffect");
            if (highlightEffect == null)
            {
                highlightEffect = GetComponent("HighlightPlus");
            }
        }

        if (highlightEffect == null && autoAddHighlight)
        {
            System.Type highlightType = System.Type.GetType("HighlightEffect");
            if (highlightType == null)
            {
                highlightType = System.Type.GetType("HighlightPlus.HighlightEffect");
            }
            if (highlightType == null)
            {
                highlightType = System.Type.GetType("HighlightPlus");
            }

            if (highlightType != null)
            {
                highlightEffect = gameObject.AddComponent(highlightType);

                SetHighlightProperty("color", highlightColor);
                SetHighlightProperty("outlineWidth", highlightWidth);
            }
            else
            {

            }
        }

        if (highlightEffect == null)
        {

        }
    }

    void SetHighlightProperty(string propertyName, object value)
    {
        if (highlightEffect == null) return;

        try
        {
            var prop = highlightEffect.GetType().GetProperty(propertyName);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(highlightEffect, value);
            }
        }
        catch (System.Exception e)
        {

        }
    }

    void OnHoverEntered(HoverEnterEventArgs args)
    {
        if (highlightOnHover && !isGrabbed)
        {
            ShowHighlight();
        }
    }

    void OnHoverExited(HoverExitEventArgs args)
    {
        if (!isGrabbed)
        {
            HideHighlight();
        }
    }

    void OnSelectEntered(SelectEnterEventArgs args)
    {
        isGrabbed = true;
        
        if (removeOnGrab)
        {
            HideHighlight();
        }
    }

    void OnSelectExited(SelectExitEventArgs args)
    {
        isGrabbed = false;
        
        if (showOnRelease && highlightOnHover)
        {
            if (interactable.isHovered)
            {
                ShowHighlight();
            }
        }
    }

    void ShowHighlight()
    {
        if (highlightEffect == null) return;

        try
        {
            System.Type highlightType = highlightEffect.GetType();
            
            var setHighlightedMethod = highlightType.GetMethod("SetHighlighted", 
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            if (setHighlightedMethod != null)
            {
                setHighlightedMethod.Invoke(highlightEffect, new object[] { true });
                return;
            }

            var highlightMethod = highlightType.GetMethod("Highlight", 
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            if (highlightMethod != null)
            {
                highlightMethod.Invoke(highlightEffect, null);
                return;
            }

            var enabledProp = highlightType.GetProperty("enabled");
            if (enabledProp != null && enabledProp.CanWrite)
            {
                enabledProp.SetValue(highlightEffect, true);
                return;
            }

            var setGlowMethod = highlightType.GetMethod("SetGlow", 
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            if (setGlowMethod != null)
            {
                setGlowMethod.Invoke(highlightEffect, new object[] { true });
                return;
            }

        }
        catch (System.Exception e)
        {

        }
    }

    void HideHighlight()
    {
        if (highlightEffect == null) return;

        try
        {
            System.Type highlightType = highlightEffect.GetType();
            
            var setHighlightedMethod = highlightType.GetMethod("SetHighlighted", 
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            if (setHighlightedMethod != null)
            {
                setHighlightedMethod.Invoke(highlightEffect, new object[] { false });
                return;
            }

            var unhighlightMethod = highlightType.GetMethod("Unhighlight", 
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            if (unhighlightMethod != null)
            {
                unhighlightMethod.Invoke(highlightEffect, null);
                return;
            }

            var enabledProp = highlightType.GetProperty("enabled");
            if (enabledProp != null && enabledProp.CanWrite)
            {
                enabledProp.SetValue(highlightEffect, false);
                return;
            }

            var setGlowMethod = highlightType.GetMethod("SetGlow", 
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            if (setGlowMethod != null)
            {
                setGlowMethod.Invoke(highlightEffect, new object[] { false });
                return;
            }

        }
        catch (System.Exception e)
        {

        }
    }

    void OnDestroy()
    {
        if (interactable != null)
        {
            interactable.hoverEntered.RemoveListener(OnHoverEntered);
            interactable.hoverExited.RemoveListener(OnHoverExited);
            interactable.selectEntered.RemoveListener(OnSelectEntered);
            interactable.selectExited.RemoveListener(OnSelectExited);
        }
    }

    public void ForceShowHighlight()
    {
        ShowHighlight();
    }

    public void ForceHideHighlight()
    {
        HideHighlight();
    }
}

