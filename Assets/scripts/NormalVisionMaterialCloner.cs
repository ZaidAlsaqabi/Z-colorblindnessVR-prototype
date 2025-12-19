using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

[RequireComponent(typeof(Renderer))]
public class NormalVisionMaterialCloner : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Layer to move to when grabbed for normal vision rendering")]
    [SerializeField] private string normalVisionLayer = "UI";
    
    [Tooltip("Original layer to restore when released")]
    [SerializeField] private string originalLayer = "Default";
    
    [Tooltip("Clone materials on Start to avoid affecting shared materials")]
    [SerializeField] private bool cloneMaterialsOnStart = true;
    
    private Renderer rendererComponent;
    private Material[] clonedMaterials;
    private XRBaseInteractable interactable;
    private int normalVisionLayerIndex = -1;
    private int originalLayerIndex = -1;

    private void Awake()
    {
        rendererComponent = GetComponent<Renderer>();
        
        interactable = GetComponent<XRBaseInteractable>();
        if (interactable == null)
        {
            interactable = GetComponent<XRGrabInteractable>();
        }
        
        if (interactable == null)
        {
            enabled = false;
            return;
        }
        
        normalVisionLayerIndex = LayerMask.NameToLayer(normalVisionLayer);
        originalLayerIndex = LayerMask.NameToLayer(originalLayer);
        
        if (normalVisionLayerIndex == -1)
        {
        }
        
        if (originalLayerIndex == -1)
        {
            originalLayerIndex = gameObject.layer;
        }
        
        if (cloneMaterialsOnStart)
        {
            CloneMaterials();
        }
    }
    
    private void OnEnable()
    {
        if (interactable != null)
        {
            interactable.selectEntered.AddListener(OnGrabbed);
            interactable.selectExited.AddListener(OnReleased);
        }
    }
    
    private void OnDisable()
    {
        if (interactable != null)
        {
            interactable.selectEntered.RemoveListener(OnGrabbed);
            interactable.selectExited.RemoveListener(OnReleased);
        }
    }
    
    private void OnGrabbed(SelectEnterEventArgs args)
    {
        if (normalVisionLayerIndex != -1)
        {
            SetLayerRecursively(gameObject, normalVisionLayerIndex);
        }
    }
    
    private void OnReleased(SelectExitEventArgs args)
    {
        if (originalLayerIndex != -1)
        {
            SetLayerRecursively(gameObject, originalLayerIndex);
        }
    }

    private void CloneMaterials()
    {
        if (rendererComponent == null)
        {
            return;
        }

        Material[] originalMaterials = rendererComponent.sharedMaterials;
        
        if (originalMaterials == null || originalMaterials.Length == 0)
        {
            return;
        }

        clonedMaterials = new Material[originalMaterials.Length];
        
        for (int i = 0; i < originalMaterials.Length; i++)
        {
            if (originalMaterials[i] != null)
            {
                clonedMaterials[i] = new Material(originalMaterials[i]);
                clonedMaterials[i].name = originalMaterials[i].name + " (Normal Vision Clone)";
            }
            else
            {
                clonedMaterials[i] = null;
            }
        }

        rendererComponent.materials = clonedMaterials;
    }

    private void MoveToNormalVisionLayer()
    {
        int layer = LayerMask.NameToLayer(normalVisionLayer);
        
        if (layer == -1)
        {
            return;
        }

        SetLayerRecursively(gameObject, layer);
    }

    private void SetLayerRecursively(GameObject obj, int layer)
    {
        if (obj == null) return;

        obj.layer = layer;

        foreach (Transform child in obj.transform)
        {
            if (child != null)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }
    }

    private void OnDestroy()
    {
        if (clonedMaterials != null)
        {
            foreach (Material mat in clonedMaterials)
            {
                if (mat != null)
                {
                    Destroy(mat);
                }
            }
        }
    }
}
