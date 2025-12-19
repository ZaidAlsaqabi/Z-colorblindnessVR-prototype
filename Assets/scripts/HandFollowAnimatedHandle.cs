using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

[RequireComponent(typeof(XRGrabInteractable))]
public class HandFollowAnimatedHandle : MonoBehaviour
{
    [Header("Handle Reference")]
    [Tooltip("The animated handle GameObject (the child that has the animation)")]
    public Transform animatedHandle;
    
    [Tooltip("Auto-find handle by name")]
    public string handleName = "handle";

    [Header("Hand Attachment Points")]
    [Tooltip("Left hand attachment point (empty GameObject on handle)")]
    public Transform leftHandAttachPoint;
    
    [Tooltip("Right hand attachment point (empty GameObject on handle)")]
    public Transform rightHandAttachPoint;
    
    [Tooltip("Auto-create attach points if missing")]
    public bool autoCreateAttachPoints = true;

    [Header("Follow Settings")]
    [Tooltip("How smoothly hand follows handle (0 = instant, 1 = very smooth)")]
    [Range(0f, 1f)]
    public float followSmoothness = 0.1f;
    
    [Tooltip("Parent hand directly to handle (more accurate but may cause issues)")]
    public bool parentHandToHandle = false;

    private XRGrabInteractable grabInteractable;
    
    private Transform leftHandModel;
    private Transform rightHandModel;
    private Transform activeLeftHand;
    private Transform activeRightHand;
    
    private Transform leftHandOriginalParent;
    private Transform rightHandOriginalParent;

    void Start()
    {
        if (animatedHandle == null)
        {
            animatedHandle = transform.Find(handleName);
            if (animatedHandle == null)
            {

                return;
            }
        }

        if (autoCreateAttachPoints)
        {
            CreateAttachPoints();
        }

        grabInteractable = GetComponent<XRGrabInteractable>();
        if (grabInteractable != null)
        {
            grabInteractable.selectEntered.AddListener(OnGrab);
            grabInteractable.selectExited.AddListener(OnRelease);

        }
    }

    void CreateAttachPoints()
    {
        if (animatedHandle == null) return;

        if (leftHandAttachPoint == null)
        {
            GameObject leftPoint = new GameObject("LeftHandAttachPoint");
            leftPoint.transform.SetParent(animatedHandle);
            leftPoint.transform.localPosition = new Vector3(-0.05f, 0f, 0f);
            leftPoint.transform.localRotation = Quaternion.identity;
            leftHandAttachPoint = leftPoint.transform;

        }

        if (rightHandAttachPoint == null)
        {
            GameObject rightPoint = new GameObject("RightHandAttachPoint");
            rightPoint.transform.SetParent(animatedHandle);
            rightPoint.transform.localPosition = new Vector3(0.05f, 0f, 0f);
            rightPoint.transform.localRotation = Quaternion.identity;
            rightHandAttachPoint = rightPoint.transform;

        }
    }

    void OnDestroy()
    {
        if (grabInteractable != null)
        {
            grabInteractable.selectEntered.RemoveListener(OnGrab);
            grabInteractable.selectExited.RemoveListener(OnRelease);
        }
    }

    void OnGrab(SelectEnterEventArgs args)
    {
        Transform handModel = FindHandModel(args.interactorObject.transform);
        if (handModel == null)
        {

            return;
        }

        string handName = args.interactorObject.transform.name.ToLower();
        bool isLeftHand = handName.Contains("left");

        if (isLeftHand)
        {
            activeLeftHand = handModel;
            leftHandOriginalParent = handModel.parent;

            if (parentHandToHandle && leftHandAttachPoint != null)
            {
                handModel.SetParent(leftHandAttachPoint);
                handModel.localPosition = Vector3.zero;
                handModel.localRotation = Quaternion.identity;
            }

        }
        else
        {
            activeRightHand = handModel;
            rightHandOriginalParent = handModel.parent;

            if (parentHandToHandle && rightHandAttachPoint != null)
            {
                handModel.SetParent(rightHandAttachPoint);
                handModel.localPosition = Vector3.zero;
                handModel.localRotation = Quaternion.identity;
            }

        }
    }

    void OnRelease(SelectExitEventArgs args)
    {
        string handName = args.interactorObject.transform.name.ToLower();
        bool isLeftHand = handName.Contains("left");

        if (isLeftHand && activeLeftHand != null)
        {
            if (parentHandToHandle && leftHandOriginalParent != null)
            {
                activeLeftHand.SetParent(leftHandOriginalParent);
            }
            activeLeftHand = null;

        }
        else if (!isLeftHand && activeRightHand != null)
        {
            if (parentHandToHandle && rightHandOriginalParent != null)
            {
                activeRightHand.SetParent(rightHandOriginalParent);
            }
            activeRightHand = null;

        }
    }

    void LateUpdate()
    {
        if (!parentHandToHandle)
        {
            if (activeLeftHand != null && leftHandAttachPoint != null)
            {
                activeLeftHand.position = Vector3.Lerp(activeLeftHand.position, leftHandAttachPoint.position, 1f - followSmoothness);
                activeLeftHand.rotation = Quaternion.Lerp(activeLeftHand.rotation, leftHandAttachPoint.rotation, 1f - followSmoothness);
            }

            if (activeRightHand != null && rightHandAttachPoint != null)
            {
                activeRightHand.position = Vector3.Lerp(activeRightHand.position, rightHandAttachPoint.position, 1f - followSmoothness);
                activeRightHand.rotation = Quaternion.Lerp(activeRightHand.rotation, rightHandAttachPoint.rotation, 1f - followSmoothness);
            }
        }
    }

    Transform FindHandModel(Transform interactor)
    {
        foreach (Transform child in interactor.GetComponentsInChildren<Transform>())
        {
            string childName = child.name.ToLower();
            if (childName.Contains("hand") && !childName.Contains("controller"))
            {
                return child;
            }
        }

        return interactor;
    }

    void OnDrawGizmosSelected()
    {
        if (leftHandAttachPoint != null)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(leftHandAttachPoint.position, 0.02f);
            Gizmos.DrawLine(leftHandAttachPoint.position, leftHandAttachPoint.position + leftHandAttachPoint.forward * 0.05f);
        }

        if (rightHandAttachPoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(rightHandAttachPoint.position, 0.02f);
            Gizmos.DrawLine(rightHandAttachPoint.position, rightHandAttachPoint.position + rightHandAttachPoint.forward * 0.05f);
        }
    }
}

