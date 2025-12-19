using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;

[RequireComponent(typeof(Collider))]
public class DeskBasketPlacement : MonoBehaviour
{
    [Header("Detection Settings")]
    [Tooltip("Tag of the basket object to detect")]
    public string basketTag = "Basket";
    
    [Tooltip("Require basket to be released (not grabbed) for placement?")]
    public bool requireReleased = true;
    
    [Tooltip("Use trigger collider for detection?")]
    public bool useTrigger = true;
    
    [Tooltip("Time basket must stay on desk before confirming placement (seconds)")]
    public float confirmationDelay = 0.5f;
    
    [Header("Placement Behavior")]
    [Tooltip("Lock basket in place when placed?")]
    public bool lockBasketOnPlacement = true;
    
    [Tooltip("Disable basket grab after placement?")]
    public bool disableGrabOnPlacement = true;
    
    [Tooltip("Position to snap basket to (if null, uses contact point)")]
    public Transform snapPosition;
    
    [Tooltip("Snap basket to position smoothly?")]
    public bool smoothSnap = true;
    
    [Tooltip("Snap speed (if smooth snap enabled)")]
    public float snapSpeed = 5f;
    
    [Header("Visual Feedback")]
    [Tooltip("Highlight when basket is hovering over desk?")]
    public bool showPlacementIndicator = true;
    
    [Tooltip("Material to apply when basket can be placed (optional)")]
    public Material highlightMaterial;
    
    [Tooltip("GameObject to show when placement is ready (optional)")]
    public GameObject placementIndicator;
    
    [Header("Audio Feedback")]
    [Tooltip("Sound to play when basket is placed")]
    public AudioClip placementSound;
    
    [Tooltip("Volume for placement sound")]
    [Range(0f, 1f)]
    public float audioVolume = 0.7f;
    
    [Header("Events")]
    public UnityEvent OnBasketPlaced;
    public UnityEvent<GameObject> OnBasketEnterZone;
    public UnityEvent<GameObject> OnBasketExitZone;
    
    [Header("Status (Read-Only)")]
    [SerializeField] private bool basketPlaced = false;
    [SerializeField] private GameObject currentBasket = null;
    
    private AudioSource audioSource;
    private Material originalMaterial;
    private Renderer basketRenderer;
    private bool isSnapping = false;

    void Awake()
    {
        Collider col = GetComponent<Collider>();
        if (col == null)
        {
            col = gameObject.AddComponent<BoxCollider>();
        }
        
        if (col != null)
        {
            col.isTrigger = useTrigger;
        }
        
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null && placementSound != null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            audioSource.volume = audioVolume;
        }
        
        if (placementIndicator != null)
        {
            placementIndicator.SetActive(false);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!useTrigger)
            return;
        
        if (basketPlaced)
            return;
        
        HandleBasketEnter(other.gameObject);
    }

    void OnTriggerExit(Collider other)
    {
        if (!useTrigger || basketPlaced)
            return;
        
        HandleBasketExit(other.gameObject);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (useTrigger || basketPlaced)
            return;
        
        HandleBasketEnter(collision.gameObject);
    }

    void OnCollisionExit(Collision collision)
    {
        if (useTrigger || basketPlaced)
            return;
        
        HandleBasketExit(collision.gameObject);
    }

    void HandleBasketEnter(GameObject obj)
    {
        if (!obj.CompareTag(basketTag))
            return;
        
        currentBasket = obj;
        
        if (showPlacementIndicator)
        {
            ShowPlacementFeedback(obj, true);
        }
        
        OnBasketEnterZone?.Invoke(obj);
        
        CheckBasketPlacement(obj);
    }

    void HandleBasketExit(GameObject obj)
    {
        if (!obj.CompareTag(basketTag))
            return;
        
        if (currentBasket == obj)
        {
            currentBasket = null;
        }
        
        if (showPlacementIndicator)
        {
            ShowPlacementFeedback(obj, false);
        }
        
        OnBasketExitZone?.Invoke(obj);
        
        CancelInvoke(nameof(ConfirmBasketPlacement));
    }
    
    void CheckBasketPlacement(GameObject basket)
    {
        if (requireReleased)
        {
            XRGrabInteractable grabInteractable = basket.GetComponent<XRGrabInteractable>();
            if (grabInteractable != null && grabInteractable.isSelected)
            {
                grabInteractable.selectExited.AddListener(OnBasketReleased);
                return;
            }
        }
        
        Invoke(nameof(ConfirmBasketPlacement), confirmationDelay);
    }

    void OnBasketReleased(SelectExitEventArgs args)
    {
        if (currentBasket == null)
            return;
        
        XRGrabInteractable grabInteractable = currentBasket.GetComponent<XRGrabInteractable>();
        if (grabInteractable != null)
        {
            grabInteractable.selectExited.RemoveListener(OnBasketReleased);
        }
        
        Invoke(nameof(ConfirmBasketPlacement), confirmationDelay);
    }

    void ConfirmBasketPlacement()
    {
        if (currentBasket == null || basketPlaced)
            return;
        
        PlaceBasket(currentBasket);
    }

    void PlaceBasket(GameObject basket)
    {
        if (basketPlaced)
            return;
        
        basketPlaced = true;
        
        if (lockBasketOnPlacement)
        {
            Rigidbody rb = basket.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
        
        if (disableGrabOnPlacement)
        {
            XRGrabInteractable grabInteractable = basket.GetComponent<XRGrabInteractable>();
            if (grabInteractable != null)
            {
                grabInteractable.enabled = false;
            }
        }
        
        if (snapPosition != null)
        {
            if (smoothSnap)
            {
                isSnapping = true;
            }
            else
            {
                basket.transform.position = snapPosition.position;
                basket.transform.rotation = snapPosition.rotation;
            }
        }
        
        if (placementSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(placementSound, audioVolume);
        }
        
        if (placementIndicator != null)
        {
            placementIndicator.SetActive(false);
        }
        
        OnBasketPlaced?.Invoke();
    }

    void Update()
    {
        if (isSnapping && currentBasket != null && snapPosition != null)
        {
            currentBasket.transform.position = Vector3.Lerp(
                currentBasket.transform.position,
                snapPosition.position,
                Time.deltaTime * snapSpeed
            );
            
            currentBasket.transform.rotation = Quaternion.Lerp(
                currentBasket.transform.rotation,
                snapPosition.rotation,
                Time.deltaTime * snapSpeed
            );
            
            if (Vector3.Distance(currentBasket.transform.position, snapPosition.position) < 0.01f)
            {
                currentBasket.transform.position = snapPosition.position;
                currentBasket.transform.rotation = snapPosition.rotation;
                isSnapping = false;
            }
        }
    }

    void ShowPlacementFeedback(GameObject basket, bool show)
    {
        if (placementIndicator != null)
        {
            placementIndicator.SetActive(show);
        }
        
        if (highlightMaterial != null)
        {
            basketRenderer = basket.GetComponent<Renderer>();
            if (basketRenderer != null)
            {
                if (show)
                {
                    originalMaterial = basketRenderer.material;
                    basketRenderer.material = highlightMaterial;
                }
                else
                {
                    if (originalMaterial != null)
                    {
                        basketRenderer.material = originalMaterial;
                    }
                }
            }
        }
    }

    public bool IsBasketPlaced()
    {
        return basketPlaced;
    }

    public GameObject GetPlacedBasket()
    {
        return basketPlaced ? currentBasket : null;
    }

    [ContextMenu("Reset Desk")]
    public void ResetDesk()
    {
        basketPlaced = false;
        currentBasket = null;
        isSnapping = false;
        
        if (placementIndicator != null)
        {
            placementIndicator.SetActive(false);
        }
    }

    void OnDrawGizmos()
    {
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            Gizmos.color = basketPlaced ? Color.green : Color.cyan;
            Gizmos.matrix = transform.localToWorldMatrix;
            
            if (col is BoxCollider)
            {
                BoxCollider box = col as BoxCollider;
                Gizmos.DrawWireCube(box.center, box.size);
            }
            else if (col is SphereCollider)
            {
                SphereCollider sphere = col as SphereCollider;
                Gizmos.DrawWireSphere(sphere.center, sphere.radius);
            }
        }
        
        if (snapPosition != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(snapPosition.position, 0.05f);
            Gizmos.DrawLine(transform.position, snapPosition.position);
        }
    }
}
