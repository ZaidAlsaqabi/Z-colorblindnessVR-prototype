using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(XRGrabInteractable))]
public class GrabToggleConstraints : MonoBehaviour
{
    [Header("Constraint Settings")]
    [Tooltip("Constraints applied when the object is NOT being held (keeps it frozen/static by default)")]
    public RigidbodyConstraints startConstraints = RigidbodyConstraints.FreezeAll;
    
    [Tooltip("Restore constraints when released? (If false, object stays free/dynamic after grab)")]
    public bool restoreOnRelease = false;

    private Rigidbody rb;
    private XRGrabInteractable grab;
    private RigidbodyConstraints originalConstraints;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        grab = GetComponent<XRGrabInteractable>();

        originalConstraints = rb.constraints;
        rb.constraints = startConstraints;

        grab.selectEntered.AddListener(OnGrab);
        grab.selectExited.AddListener(OnRelease);
    }

    void OnDestroy()
    {
        if (grab != null)
        {
            grab.selectEntered.RemoveListener(OnGrab);
            grab.selectExited.RemoveListener(OnRelease);
        }
    }

    void OnGrab(SelectEnterEventArgs args)
    {
        if (rb != null)
        {
            rb.constraints = RigidbodyConstraints.None;
        }
    }

    void OnRelease(SelectExitEventArgs args)
    {
        if (restoreOnRelease && rb != null)
        {
            rb.constraints = startConstraints;
        }
    }
}

