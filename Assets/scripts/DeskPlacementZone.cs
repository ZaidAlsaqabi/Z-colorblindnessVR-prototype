using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

[RequireComponent(typeof(Collider))]
public class DeskPlacementZone : MonoBehaviour
{
    [Header("Detection Settings")]
    [Tooltip("Tag for the basket GameObject")]
    public string basketTag = "Basket";

    [Tooltip("Require basket to be released (not grabbed) to count as placed")]
    public bool requireReleased = true;

    [Tooltip("How long basket must stay on desk before triggering (seconds)")]
    [Range(0f, 2f)]
    public float placementDelay = 0.5f;    public System.Action OnBasketPlaced;

    private Collider triggerCollider;
    private GameObject basketOnDesk = null;
    private float basketEnterTime = 0f;
    private bool basketPlaced = false;

    void Start()
    {
        triggerCollider = GetComponent<Collider>();
        if (triggerCollider == null)
        {

            triggerCollider = gameObject.AddComponent<BoxCollider>();
        }

        if (!triggerCollider.isTrigger)
        {
            triggerCollider.isTrigger = true;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (basketPlaced) return;

        if (other.CompareTag(basketTag))
        {
            basketOnDesk = other.gameObject;
            basketEnterTime = Time.time;

            if (requireReleased)
            {
                CheckBasketPlacement();
            }
            else
            {
                StartCoroutine(CheckPlacementAfterDelay());
            }
        }
    }

    void OnTriggerStay(Collider other)
    {
        if (basketPlaced) return;

        if (other.CompareTag(basketTag) && basketOnDesk == other.gameObject)
        {
            if (requireReleased)
            {
                CheckBasketPlacement();
            }
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(basketTag) && basketOnDesk == other.gameObject)
        {
            basketOnDesk = null;
            basketEnterTime = 0f;
        }
    }

                private void CheckBasketPlacement()
    {
        if (basketOnDesk == null) return;

        XRGrabInteractable grabInteractable = basketOnDesk.GetComponent<XRGrabInteractable>();
        if (grabInteractable != null)
        {
            if (grabInteractable.isSelected)
            {
                return;
            }
        }

        if (Time.time - basketEnterTime >= placementDelay)
        {
            TriggerBasketPlaced();
        }
    }

                private System.Collections.IEnumerator CheckPlacementAfterDelay()
    {
        yield return new WaitForSeconds(placementDelay);

        if (basketOnDesk != null && !basketPlaced)
        {
            TriggerBasketPlaced();
        }
    }

                private void TriggerBasketPlaced()
    {
        if (basketPlaced) return;

        basketPlaced = true;
        OnBasketPlaced?.Invoke();
    }

                public void ResetPlacement()
    {
        basketPlaced = false;
        basketOnDesk = null;
        basketEnterTime = 0f;
    }

    void OnDrawGizmosSelected()
    {
        if (triggerCollider == null)
            triggerCollider = GetComponent<Collider>();

        if (triggerCollider != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(triggerCollider.bounds.center, triggerCollider.bounds.size);
        }
    }
}

