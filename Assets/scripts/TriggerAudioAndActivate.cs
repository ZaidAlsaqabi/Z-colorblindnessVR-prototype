using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class TriggerAudioAndActivate : MonoBehaviour
{
    [Header("Trigger Settings")]
    [Tooltip("Tag of the player GameObject (e.g., 'Player', 'XR Origin')")]
    public string playerTag = "Player";
    
    [Tooltip("Use trigger collider for detection?")]
    public bool useTrigger = true;
    
    [Header("Audio Settings")]
    [Tooltip("Audio clip name to play from AudioManager (leave empty to skip)")]
    public string audioClipName = "";
    
    [Tooltip("Volume for audio (0-1)")]
    [Range(0f, 1f)]
    public float audioVolume = 1f;
    
    [Header("GameObject Activation")]
    [Tooltip("GameObject to activate when player enters trigger")]
    public GameObject objectToActivate;
    
    [Tooltip("How long to keep GameObject active (seconds)")]
    [Range(1f, 300f)]
    public float activeDuration = 30f;
    
    [Tooltip("Can trigger multiple times? (if false, only triggers once)")]
    public bool canTriggerMultipleTimes = false;
    
    [Header("Events")]
    public UnityEvent OnPlayerEntered;
    public UnityEvent OnPlayerExited;
    public UnityEvent OnObjectActivated;
    public UnityEvent OnObjectDeactivated;
    
    private bool hasTriggered = false;
    private bool isObjectActive = false;
    private Coroutine activeDurationCoroutine;
    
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
    }
    
    void Start()
    {
        if (objectToActivate != null && objectToActivate.activeSelf)
        {
            objectToActivate.SetActive(false);
        }
    }
    
    void OnTriggerEnter(Collider other)
    {
        if (!useTrigger)
            return;
        
        HandlePlayerEnter(other.gameObject);
    }
    
    void OnTriggerExit(Collider other)
    {
        if (!useTrigger)
            return;
        
        HandlePlayerExit(other.gameObject);
    }
    
    void OnCollisionEnter(Collision collision)
    {
        if (useTrigger)
            return;
        
        HandlePlayerEnter(collision.gameObject);
    }
    
    void OnCollisionExit(Collision collision)
    {
        if (useTrigger)
            return;
        
        HandlePlayerExit(collision.gameObject);
    }
    
    void HandlePlayerEnter(GameObject obj)
    {
        if (!obj.CompareTag(playerTag))
            return;
        
        if (!canTriggerMultipleTimes && hasTriggered)
            return;
        
        hasTriggered = true;
        
        OnPlayerEntered?.Invoke();
        
        if (!string.IsNullOrEmpty(audioClipName))
        {
            PlayAudio();
        }
        
        if (objectToActivate != null)
        {
            ActivateObject();
        }
    }
    
    void HandlePlayerExit(GameObject obj)
    {
        if (!obj.CompareTag(playerTag))
            return;
        
        OnPlayerExited?.Invoke();
    }
    
    void PlayAudio()
    {
        if (AudioManager.instance == null)
            return;
        
        AudioManager.instance.Play(audioClipName);
    }
    
    void ActivateObject()
    {
        if (objectToActivate == null)
            return;
        
        if (activeDurationCoroutine != null)
        {
            StopCoroutine(activeDurationCoroutine);
        }
        
        objectToActivate.SetActive(true);
        isObjectActive = true;
        
        OnObjectActivated?.Invoke();
        
        activeDurationCoroutine = StartCoroutine(DeactivateAfterDuration());
    }
    
    System.Collections.IEnumerator DeactivateAfterDuration()
    {
        yield return new WaitForSeconds(activeDuration);
        
        if (objectToActivate != null && isObjectActive)
        {
            objectToActivate.SetActive(false);
            isObjectActive = false;
            
            OnObjectDeactivated?.Invoke();
        }
    }
    
    [ContextMenu("Test: Trigger Activation")]
    public void TestTrigger()
    {
        GameObject player = GameObject.FindGameObjectWithTag(playerTag);
        if (player != null)
        {
            HandlePlayerEnter(player);
        }
        else
        {
            if (!string.IsNullOrEmpty(audioClipName))
                PlayAudio();
            if (objectToActivate != null)
                ActivateObject();
        }
    }
    
    [ContextMenu("Test: Deactivate Now")]
    public void TestDeactivate()
    {
        if (objectToActivate != null && isObjectActive)
        {
            if (activeDurationCoroutine != null)
            {
                StopCoroutine(activeDurationCoroutine);
                activeDurationCoroutine = null;
            }
            
            objectToActivate.SetActive(false);
            isObjectActive = false;
            
            OnObjectDeactivated?.Invoke();
        }
    }
    
    [ContextMenu("Reset Trigger State")]
    public void ResetTriggerState()
    {
        hasTriggered = false;
        
        if (activeDurationCoroutine != null)
        {
            StopCoroutine(activeDurationCoroutine);
            activeDurationCoroutine = null;
        }
        
        if (objectToActivate != null && isObjectActive)
        {
            objectToActivate.SetActive(false);
            isObjectActive = false;
        }
    }
    
    void OnDrawGizmosSelected()
    {
        Collider col = GetComponent<Collider>();
        if (col == null)
            return;
        
        Gizmos.color = useTrigger ? new Color(0f, 1f, 0f, 0.3f) : new Color(1f, 0f, 0f, 0.3f);
        
        if (col is BoxCollider)
        {
            BoxCollider box = col as BoxCollider;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.color = useTrigger ? Color.green : Color.red;
            Gizmos.DrawWireCube(box.center, box.size);
        }
        else if (col is SphereCollider)
        {
            SphereCollider sphere = col as SphereCollider;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawSphere(sphere.center, sphere.radius);
            Gizmos.color = useTrigger ? Color.green : Color.red;
            Gizmos.DrawWireSphere(sphere.center, sphere.radius);
        }
        else
        {
            Gizmos.DrawCube(col.bounds.center, col.bounds.size);
            Gizmos.color = useTrigger ? Color.green : Color.red;
            Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
        }
        
        Gizmos.matrix = Matrix4x4.identity;
    }
}
