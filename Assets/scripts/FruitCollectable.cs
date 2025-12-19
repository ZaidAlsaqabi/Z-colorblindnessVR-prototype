using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

public class FruitCollectable : MonoBehaviour
{
    [Header("Fade Settings")]
    [Tooltip("How long it takes to fade out (seconds)")]
    [Range(0.5f, 5f)]
    public float fadeDuration = 2f;
    
    [Tooltip("Delay before starting to fade after entering basket")]
    [Range(0f, 2f)]
    public float fadeDelay = 0.5f;

    [Header("Collection Settings")]
    [Tooltip("Sound to play when collected")]
    public AudioClip collectSound; 
    
    [Tooltip("Destroy after fade completes")]
    public bool destroyAfterFade = true;

    [Header("Normal Vision Settings")]
    [Tooltip("Layer that is excluded from color blindness filter (same as UI)")]
    public string normalVisionLayer = "UI";

    private bool isCollected = false;
    private Renderer[] renderers;
    private Collider[] colliders;
    private XRGrabInteractable grabInteractable;
    private Rigidbody rb;
    private FruitTypeIdentifier fruitTypeIdentifier;

    public bool IsCollected => isCollected;

    public FruitType FruitType
    {
        get
        {
            if (fruitTypeIdentifier != null)
                return fruitTypeIdentifier.fruitType;
            return FruitType.Apple;
        }
    }

    void Start()
    {
        renderers = GetComponentsInChildren<Renderer>();
        
        colliders = GetComponentsInChildren<Collider>();
        
        grabInteractable = GetComponent<XRGrabInteractable>();
        
        rb = GetComponent<Rigidbody>();

        fruitTypeIdentifier = GetComponent<FruitTypeIdentifier>();

        if (!gameObject.CompareTag("Fruit"))
        {
            try
            {
                gameObject.tag = "Fruit";
            }
            catch
            {
            }
        }

        bool hasEnabledCollider = false;
        foreach (Collider col in colliders)
        {
            if (col != null && col.enabled && !col.isTrigger)
            {
                hasEnabledCollider = true;
                break;
            }
        }

        if (GetComponent<NormalVisionMaterialCloner>() == null)
        {
            SetLayerRecursively(gameObject, normalVisionLayer);
        }
    }

    void SetLayerRecursively(GameObject obj, string layerName)
    {
        int layer = LayerMask.NameToLayer(layerName);
        if (layer == -1)
        {
            return;
        }

        obj.layer = layer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, layerName);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!isCollected && other.CompareTag("Basket"))
        {
            CollectFruit();
        }
    }

    public void CollectFruit()
    {
        if (isCollected) return;

        isCollected = true;

        if (grabInteractable != null)
        {
            grabInteractable.enabled = false;
        }

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        if (collectSound != null)
        {
            AudioSource.PlayClipAtPoint(collectSound, transform.position);
        }

        StartCoroutine(FadeAndDestroy());
    }

    IEnumerator FadeAndDestroy()
    {
        yield return new WaitForSeconds(fadeDelay);

        foreach (Collider col in colliders)
        {
            col.enabled = false;
        }

        float elapsed = 0f;
        Vector3 originalScale = transform.localScale;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / fadeDuration;
            
            float fadeValue = 1f - t;
            
            transform.localScale = originalScale * fadeValue;

            yield return null;
        }

        if (destroyAfterFade)
        {
            Destroy(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
}
