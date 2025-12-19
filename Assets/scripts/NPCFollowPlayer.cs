using UnityEngine;

[RequireComponent(typeof(Animator))]
public class NPCFollowPlayer : MonoBehaviour
{
    [Header("Player Reference")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private bool autoFindPlayer = true;
    [SerializeField] private string playerTag = "Player";

    [Header("Look At Settings")]
    [SerializeField] private bool enableLookAt = true;
    [SerializeField] private float lookAtSpeed = 2f;
    [SerializeField] private bool onlyRotateY = true;

    [Header("Movement Settings")]
    [SerializeField] private bool enableMovement = true;
    [SerializeField] private float moveSpeed = 1.5f;
    [SerializeField] private float stopDistance = 2f;
    [SerializeField] private float returnSpeed = 2f;

    [Header("Trigger Settings")]
    [SerializeField] private float triggerDistance = 5f;
    [SerializeField] private float returnDistance = 7f;

    [Header("Animation")]
    [SerializeField] private ProximityAnimationController animationController;

    private Vector3 startPosition;
    private Vector3 startRotation;
    private bool isFollowing = false;
    private bool isReturning = false;
    private float lastPlayerSearchTime = 0f;
    private const float PLAYER_SEARCH_INTERVAL = 1f;

    private void Start()
    {
        startPosition = transform.position;
        startRotation = transform.eulerAngles;

        if (playerTransform == null && autoFindPlayer)
        {
            FindPlayer();
        }

        if (animationController == null)
        {
            animationController = GetComponent<ProximityAnimationController>();
        }
        
        Animator anim = GetComponent<Animator>();
        if (anim != null)
        {
            anim.applyRootMotion = false;

        }
    }

    private void Update()
    {
        if (playerTransform == null)
        {
            if (Time.time - lastPlayerSearchTime >= PLAYER_SEARCH_INTERVAL)
            {
                lastPlayerSearchTime = Time.time;
            FindPlayer();
            if (playerTransform == null)
            {
                    if (Time.frameCount % 300 == 0)

                return;
            }
            }
            else
            {
                return;
            }
        }

        float distanceToPlayer = Vector3.SqrMagnitude(transform.position - playerTransform.position);
        
        float distanceToStart = Vector3.SqrMagnitude(transform.position - startPosition);
        
        float distanceToPlayerActual = Mathf.Sqrt(distanceToPlayer);
        float distanceToStartActual = Mathf.Sqrt(distanceToStart);

        float triggerDistanceSqr = triggerDistance * triggerDistance;
        float returnDistanceSqr = returnDistance * returnDistance;
        float maxDistanceFromStartSqr = (triggerDistance * 2) * (triggerDistance * 2);
        
        if (distanceToPlayer <= triggerDistanceSqr)
        {
            if (!isFollowing)
            {
                isFollowing = true;
                isReturning = false;
                OnPlayerEntered();
            }
        }
        else if (distanceToPlayer >= returnDistanceSqr || distanceToStart > maxDistanceFromStartSqr)
        {
            if (isFollowing || isReturning == false)
            {
                isFollowing = false;
                isReturning = true;
                OnPlayerExited();
            }
        }

        if (enableLookAt)
        {
            if (isFollowing && !isReturning)
            {
                LookAtPlayer();
            }
        }

        if (enableMovement)
        {
            if (isFollowing && !isReturning)
            {
                MoveTowardsPlayer(distanceToPlayerActual);
            }
            else if (isReturning)
            {
                ReturnToStart();
            }
        }
        
    }

    private void FindPlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag(playerTag);

        if (player != null)
        {
            playerTransform = player.transform;

            return;
        }
        
        GameObject xrOrigin = GameObject.Find("XR Origin");
        if (xrOrigin != null)
        {
            Camera playerCamera = xrOrigin.GetComponentInChildren<Camera>();
            if (playerCamera != null)
            {
                playerTransform = playerCamera.transform;

                return;
            }
            else
            {
                playerTransform = xrOrigin.transform;

                return;
            }
        }

    }

    private void LookAtPlayer()
    {
        if (playerTransform == null) return;

        Vector3 directionToPlayer = playerTransform.position - transform.position;

        if (onlyRotateY)
        {
            directionToPlayer.y = 0;
        }

        if (directionToPlayer.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(directionToPlayer);

            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * lookAtSpeed);
        }
    }

    private void MoveTowardsPlayer(float distance)
    {
        if (playerTransform == null) return;

        if (distance <= stopDistance)
        {
            return;
        }

        Vector3 directionToPlayer = (playerTransform.position - transform.position);
        
        directionToPlayer.y = 0;
        
        float sqrMagnitude = directionToPlayer.sqrMagnitude;
        if (sqrMagnitude > 0.0001f)
        {
            directionToPlayer /= Mathf.Sqrt(sqrMagnitude);
        
        Vector3 moveAmount = directionToPlayer * moveSpeed * Time.deltaTime;
        transform.position += moveAmount;
        }
        
    }

    private void ReturnToStart()
    {
        float distanceToStartSqr = Vector3.SqrMagnitude(transform.position - startPosition);
        const float snapDistanceSqr = 0.01f;
        
        if (distanceToStartSqr < snapDistanceSqr)
        {
            transform.position = startPosition;
            transform.eulerAngles = startRotation;
            isReturning = false;
            return;
        }

        Vector3 directionToStart = (startPosition - transform.position);
        directionToStart.y = 0;
        
        float sqrMagnitude = directionToStart.sqrMagnitude;
        if (sqrMagnitude > 0.0001f)
        {
            directionToStart /= Mathf.Sqrt(sqrMagnitude);

        Vector3 moveAmount = directionToStart * returnSpeed * Time.deltaTime;
        transform.position += moveAmount;
        }

        Quaternion targetRotation = Quaternion.Euler(startRotation);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * returnSpeed);
        
    }

    private void OnPlayerEntered()
    {
        if (animationController != null)
        {
            animationController.ForceProximity();
        }

    }

    private void OnPlayerExited()
    {
        if (animationController != null)
        {
            animationController.ForceIdle();
        }

    }

    public void SetStartPosition(Vector3 position)
    {
        startPosition = position;
    }

    public void ReturnToStartNow()
    {
        isFollowing = false;
        isReturning = true;
        OnPlayerExited();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0f, 1f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, triggerDistance);

        Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, returnDistance);

        if (isFollowing && playerTransform != null)
        {
            Gizmos.color = new Color(0f, 0f, 1f, 0.3f);
            Gizmos.DrawWireSphere(playerTransform.position, stopDistance);
        }

        if (Application.isPlaying && isReturning)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, startPosition);
        }
    }
}

