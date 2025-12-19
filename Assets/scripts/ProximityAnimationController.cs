using UnityEngine;

[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(Collider))]
public class ProximityAnimationController : MonoBehaviour
{
    [Header("Animation Settings")]
    [SerializeField] private string animatorParameterName = "PlayerNearby";
    
    [Header("Trigger Settings")]
    [SerializeField] private bool autoFindPlayer = true;
    [SerializeField] private string playerTag = "Player";
    
    [Header("Animation Transition")]
    [SerializeField] private bool useTrigger = true;
    
    private Animator animator;
    private Collider triggerCollider;
    private Transform playerTransform;
    private bool playerInZone = false;
    private Vector3 startPosition;
    private bool lockPosition = true;
    
    private void Start()
    {
        animator = GetComponent<Animator>();
        if (animator == null)
        {

            return;
        }
        
        triggerCollider = GetComponent<Collider>();
        if (triggerCollider != null)
        {
            triggerCollider.isTrigger = true;
        }
        else
        {

        }
        
        if (autoFindPlayer)
        {
            FindPlayer();
        }
        
        if (animator != null && !string.IsNullOrEmpty(animatorParameterName))
        {
            animator.SetBool(animatorParameterName, false);
        }
        
        startPosition = transform.position;
        
        if (animator != null)
        {
            animator.applyRootMotion = false;
        }
    }
    
    private void FindPlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag(playerTag);
        
        if (player != null)
        {
            playerTransform = player.transform;
        }
        else
        {
            GameObject xrOrigin = GameObject.Find("XR Origin");
            if (xrOrigin != null)
            {
                Camera playerCamera = xrOrigin.GetComponentInChildren<Camera>();
                if (playerCamera != null)
                {
                    playerTransform = playerCamera.transform;
                }
                else
                {
                    playerTransform = xrOrigin.transform;
                }
            }
            else
            {

            }
        }
    }
    
    private void Update()
    {
        if (!useTrigger && playerTransform != null)
        {
            float distance = Vector3.Distance(transform.position, playerTransform.position);
            
            float triggerDistance = 3f;
            if (triggerCollider != null)
            {
                if (triggerCollider is SphereCollider)
                {
                    triggerDistance = (triggerCollider as SphereCollider).radius;
                }
                else if (triggerCollider is BoxCollider)
                {
                    triggerDistance = (triggerCollider as BoxCollider).size.magnitude / 2f;
                }
            }
            
            bool shouldBeInZone = distance <= triggerDistance;
            
            if (shouldBeInZone && !playerInZone)
            {
                OnPlayerEntered();
            }
            else if (!shouldBeInZone && playerInZone)
            {
                OnPlayerExited();
            }
        }
        
        if (lockPosition)
        {
            transform.position = startPosition;
        }
    }
    
    private void OnTriggerEnter(Collider other)
    {
        if (!useTrigger) return;
        
        if (other.CompareTag(playerTag) || other.name.Contains("XR Origin") || other.name.Contains("Main Camera"))
        {
            OnPlayerEntered();
        }
    }
    
    private void OnTriggerExit(Collider other)
    {
        if (!useTrigger) return;
        
        if (other.CompareTag(playerTag) || other.name.Contains("XR Origin") || other.name.Contains("Main Camera"))
        {
            OnPlayerExited();
        }
    }
    
    private void OnPlayerEntered()
    {
        if (playerInZone) return;
        
        playerInZone = true;
        
        if (animator != null && !string.IsNullOrEmpty(animatorParameterName))
        {
            animator.SetBool(animatorParameterName, true);

        }
    }
    
    private void OnPlayerExited()
    {
        if (!playerInZone) return;
        
        playerInZone = false;
        
        if (animator != null && !string.IsNullOrEmpty(animatorParameterName))
        {
            animator.SetBool(animatorParameterName, false);

        }
    }
    
    public void ForceIdle()
    {
        OnPlayerExited();
    }
    
    public void ForceProximity()
    {
        OnPlayerEntered();
    }
    
    private void OnDrawGizmosSelected()
    {
        if (triggerCollider != null)
        {
            Gizmos.color = new Color(0f, 1f, 0f, 0.3f);
            Gizmos.matrix = transform.localToWorldMatrix;
            
            if (triggerCollider is BoxCollider)
            {
                BoxCollider box = triggerCollider as BoxCollider;
                Gizmos.DrawCube(box.center, box.size);
            }
            else if (triggerCollider is SphereCollider)
            {
                SphereCollider sphere = triggerCollider as SphereCollider;
                Gizmos.DrawSphere(sphere.center, sphere.radius);
            }
        }
    }
}

