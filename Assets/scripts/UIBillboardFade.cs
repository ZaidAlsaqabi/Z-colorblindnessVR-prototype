using UnityEngine;

[RequireComponent(typeof(Canvas))]
public class UIBillboardFade : MonoBehaviour
{
    [Header("Player/Camera Reference")]
    [SerializeField] private Transform playerCamera;
    [SerializeField] private bool autoFindCamera = true;

    [Header("Fade Settings")]
    [SerializeField] private float fadeInDistance = 3f;
    [SerializeField] private float fadeOutDistance = 5f;
    [SerializeField] private float fadeSmoothness = 5f;

    [Header("Billboard Settings")]
    [SerializeField] private bool enableBillboard = true;
    [SerializeField] private float rotationSmoothness = 5f;
    [SerializeField] private bool reverseDirection = false;
    
    [Header("Position Lock")]
    [Tooltip("Lock position - UI will not move, only fade in/out")]
    [SerializeField] private bool lockPosition = false;
    [Tooltip("Initial position to lock to (if null, uses current position)")]
    [SerializeField] private Transform lockPositionReference;

    [Header("Optional - Start Hidden")]
    [SerializeField] private bool startHidden = false;
    
    [Header("UI Interaction (Optional)")]
    [SerializeField] private float interactionPauseDuration = 2f;

    private CanvasGroup canvasGroup;
    private float targetAlpha = 1f;
    private Canvas canvas;
    private float interactionPauseTimer = 0f;
    private bool billboardLocked = false;
    private Vector3 lockedPosition;
    private bool positionLocked = false;

    private void Start()
    {
        if (playerCamera == null && autoFindCamera)
        {
            playerCamera = Camera.main?.transform;
        }

        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        canvas = GetComponent<Canvas>();

        if (lockPosition)
        {
            if (lockPositionReference != null)
            {
                lockedPosition = lockPositionReference.position;
            }
            else
            {
                lockedPosition = transform.position;
            }
            positionLocked = true;
        }

        if (startHidden)
        {
            canvasGroup.alpha = 0f;
        }
    }

    private void Update()
    {
        if (playerCamera == null)
            return;

        if (lockPosition && positionLocked)
        {
            transform.position = lockedPosition;
        }

        float distance = Vector3.Distance(transform.position, playerCamera.position);

        if (distance <= fadeInDistance)
        {
            targetAlpha = 1f;
        }
        else if (distance >= fadeOutDistance)
        {
            targetAlpha = 0f;
        }
        else
        {
            float fadeRange = fadeOutDistance - fadeInDistance;
            float fadeProgress = (distance - fadeInDistance) / fadeRange;
            targetAlpha = 1f - fadeProgress;
        }

        canvasGroup.alpha = Mathf.Lerp(canvasGroup.alpha, targetAlpha, Time.deltaTime * fadeSmoothness);

        canvasGroup.interactable = canvasGroup.alpha > 0.5f;
        canvasGroup.blocksRaycasts = canvasGroup.alpha > 0.5f;

        if (interactionPauseTimer > 0f)
        {
            interactionPauseTimer -= Time.deltaTime;
        }

        if (enableBillboard && !billboardLocked && interactionPauseTimer <= 0f)
        {
            RotateToFacePlayer();
        }
    }

    private void RotateToFacePlayer()
    {
        Vector3 directionToCamera = playerCamera.position - transform.position;
        
        directionToCamera.y = 0;
        
        if (directionToCamera.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(reverseDirection ? -directionToCamera : directionToCamera);
            
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * rotationSmoothness);
        }
    }

    public void ForceShow()
    {
        targetAlpha = 1f;
        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
    }

    public void ForceHide()
    {
        targetAlpha = 0f;
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    public void SetFadeDistances(float fadeIn, float fadeOut)
    {
        fadeInDistance = fadeIn;
        fadeOutDistance = fadeOut;
    }
    
    public void OnUIInteraction()
    {
        interactionPauseTimer = interactionPauseDuration;
    }
    
    public void ToggleBillboardRotation()
    {
        billboardLocked = !billboardLocked;
    }
    
    public bool IsBillboardEnabled()
    {
        return enableBillboard && !billboardLocked;
    }
    
    public void LockBillboard()
    {
        billboardLocked = true;
    }
    
    public void UnlockBillboard()
    {
        billboardLocked = false;
    }
    
    public void LockPosition()
    {
        lockPosition = true;
        lockedPosition = transform.position;
        positionLocked = true;
    }
    
    public void UnlockPosition()
    {
        lockPosition = false;
        positionLocked = false;
    }
    
    public void SetLockedPosition(Vector3 position)
    {
        lockedPosition = position;
        if (lockPosition)
        {
            positionLocked = true;
        }
    }
    
    public bool IsPositionLocked()
    {
        return lockPosition && positionLocked;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0f, 1f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, fadeInDistance);

        Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, fadeOutDistance);

        #if UNITY_EDITOR
        UnityEditor.Handles.Label(transform.position + Vector3.up * 0.5f, 
            $"Fade In: {fadeInDistance}m\nFade Out: {fadeOutDistance}m");
        #endif
    }
}
