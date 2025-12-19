using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using System.Collections.Generic;

[RequireComponent(typeof(Collider))]
public class NPCSecondInteraction : MonoBehaviour
{
    [Header("Fruit Collection Requirement")]
    [Tooltip("Basket fruit detector to monitor")]
    public BasketFruitDetector basketDetector;
    
    [Tooltip("Auto-find basket detector if not assigned")]
    public bool autoFindBasketDetector = true;
    
    [Tooltip("Required number of fruits (usually 4)")]
    public int requiredFruits = 4;
    
    [Header("Interaction Settings")]
    [Tooltip("How player interacts with NPC")]
    public InteractionType interactionType = InteractionType.Proximity;
    
    public enum InteractionType
    {
        Proximity,
        ButtonPress,
        Both
    }
    
    [Tooltip("Distance for proximity interaction (meters)")]
    [Range(1f, 10f)]
    public float proximityDistance = 2f;
    
    [Tooltip("Delay before triggering after entering proximity (seconds)")]
    [Range(0f, 5f)]
    public float proximityDelay = 1f;
    
    [Header("NPC Dialogue")]
    [Tooltip("NPC Dialogue Controller for second dialogue")]
    public NPCDialogueController npcDialogue;
    
    [Tooltip("Auto-find NPC dialogue if not assigned")]
    public bool autoFindNPCDialogue = true;
    
    [Tooltip("Second dialogue lines (will be added to NPC dialogue)")]
    public List<string> secondDialogueAudioNames = new List<string>();
    
    [Header("Object Spawning")]
    [Tooltip("Objects to spawn after dialogue completes")]
    public GameObject[] objectsToSpawn;
    
    [Tooltip("Where to spawn objects (if null, spawns at this object's position)")]
    public Transform[] spawnPoints;
    
    [Tooltip("Delay before spawning objects after dialogue (seconds)")]
    [Range(0f, 5f)]
    public float spawnDelay = 0.5f;
    
    [Tooltip("Parent spawned objects to a specific transform?")]
    public Transform parentSpawnedObjects;
    
    [Header("Visual Feedback")]
    [Tooltip("Show visual indicator when interaction is available?")]
    public bool showIndicator = true;
    
    [Tooltip("GameObject to show/hide as indicator (e.g., glow, icon)")]
    public GameObject indicatorObject;
    
    [Tooltip("Material to apply when interaction is available")]
    public Material availableMaterial;
    
    private Material originalMaterial;
    private Renderer indicatorRenderer;
    
    [Header("Audio Feedback")]
    [Tooltip("Sound to play when interaction becomes available")]
    public AudioClip availableSound;
    
    [Tooltip("Sound to play when player interacts")]
    public AudioClip interactSound;
    
    [Tooltip("Volume for audio feedback")]
    [Range(0f, 1f)]
    public float audioVolume = 0.7f;
    
    [Header("Events")]
    public UnityEvent OnInteractionAvailable;
    public UnityEvent OnInteractionTriggered;
    public UnityEvent OnDialogueComplete;
    public UnityEvent OnObjectsSpawned;    [Header("Status (Read-Only)")]
    [SerializeField] private bool allFruitsCollected = false;
    [SerializeField] private bool interactionAvailable = false;
    [SerializeField] private bool interactionTriggered = false;
    [SerializeField] private bool isPlayerNearby = false;
    
    private Collider interactionCollider;
    private XRSimpleInteractable xrInteractable;
    private AudioSource audioSource;
    private Transform playerTransform;
    private float proximityTimer = 0f;
    private bool dialoguePlaying = false;
    
    void Start()
    {
        interactionCollider = GetComponent<Collider>();
        if (interactionCollider == null)
        {
            interactionCollider = gameObject.AddComponent<BoxCollider>();
        }
        
        if (interactionType == InteractionType.Proximity || interactionType == InteractionType.Both)
        {
            interactionCollider.isTrigger = true;
        }
        
        if (interactionType == InteractionType.ButtonPress || interactionType == InteractionType.Both)
        {
            xrInteractable = GetComponent<XRSimpleInteractable>();
            if (xrInteractable == null)
            {
                xrInteractable = gameObject.AddComponent<XRSimpleInteractable>();
            }
            
            xrInteractable.selectEntered.AddListener(OnXRInteract);
            xrInteractable.enabled = false;
        }
        
        if (basketDetector == null && autoFindBasketDetector)
        {
            basketDetector = FindObjectOfType<BasketFruitDetector>();
        }
        
        if (basketDetector != null)
        {
            basketDetector.OnAllFruitsCollected.AddListener(OnAllFruitsCollected);
        }
        
        if (npcDialogue == null && autoFindNPCDialogue)
        {
            npcDialogue = FindObjectOfType<NPCDialogueController>();
        }
        
        if (npcDialogue == null)
        {
        }
        
        FindPlayer();
        
        if (indicatorObject != null)
        {
            indicatorObject.SetActive(false);
            indicatorRenderer = indicatorObject.GetComponent<Renderer>();
            if (indicatorRenderer != null)
            {
                originalMaterial = indicatorRenderer.material;
            }
        }
        
        if (availableSound != null || interactSound != null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 1f;
                audioSource.volume = audioVolume;
            }
        }
        
        SetInteractionAvailable(false);
    }
    
    void Update()
    {
        if ((interactionType == InteractionType.Proximity || interactionType == InteractionType.Both) && 
            interactionAvailable && !interactionTriggered && !dialoguePlaying)
        {
            CheckProximity();
        }
    }
    
    void FindPlayer()
    {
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
        
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            playerTransform = player.transform;
        }
    }
    
    void CheckProximity()
    {
        if (playerTransform == null)
        {
            FindPlayer();
            return;
        }
        
        float distance = Vector3.Distance(transform.position, playerTransform.position);
        bool wasNearby = isPlayerNearby;
        isPlayerNearby = distance <= proximityDistance;
        
        if (isPlayerNearby && !wasNearby)
        {
            proximityTimer = 0f;
        }
        else if (!isPlayerNearby && wasNearby)
        {
            proximityTimer = 0f;
        }
        
        if (isPlayerNearby && proximityTimer >= proximityDelay)
        {
            TriggerInteraction();
        }
        else if (isPlayerNearby)
        {
            proximityTimer += Time.deltaTime;
        }
    }
    
    void OnTriggerEnter(Collider other)
    {
        if (interactionType == InteractionType.ButtonPress)
            return;
            
        if (IsPlayer(other.gameObject) && interactionAvailable && !interactionTriggered)
        {
            isPlayerNearby = true;
            proximityTimer = 0f;
        }
    }
    
    void OnTriggerExit(Collider other)
    {
        if (IsPlayer(other.gameObject))
        {
            isPlayerNearby = false;
            proximityTimer = 0f;
        }
    }
    
    bool IsPlayer(GameObject obj)
    {
        if (playerTransform == null)
            return false;
            
        return obj == playerTransform.gameObject || 
               obj.transform.IsChildOf(playerTransform) ||
               obj.CompareTag("Player") ||
               obj.name.Contains("XR Origin") ||
               obj.name.Contains("Camera");
    }
    
    void OnXRInteract(SelectEnterEventArgs args)
    {
        if (interactionAvailable && !interactionTriggered)
        {
            TriggerInteraction();
        }
    }
    
    void OnAllFruitsCollected()
    {
        allFruitsCollected = true;
        SetInteractionAvailable(true);
    }
    
    void SetInteractionAvailable(bool available)
    {
        interactionAvailable = available;
        
        if (xrInteractable != null)
        {
            xrInteractable.enabled = available;
        }
        
        if (indicatorObject != null)
        {
            indicatorObject.SetActive(available);
        }
        
        if (indicatorRenderer != null && availableMaterial != null)
        {
            if (available)
            {
                indicatorRenderer.material = availableMaterial;
            }
            else if (originalMaterial != null)
            {
                indicatorRenderer.material = originalMaterial;
            }
        }
        
        if (available && availableSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(availableSound, audioVolume);
        }
        
        if (available)
        {
            OnInteractionAvailable?.Invoke();
        }
    }
    
    void TriggerInteraction()
    {
        if (interactionTriggered)
            return;
            
        interactionTriggered = true;
        
        if (interactSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(interactSound, audioVolume);
        }
        
        OnInteractionTriggered?.Invoke();
        
        if (indicatorObject != null)
        {
            indicatorObject.SetActive(false);
        }
        
        PlaySecondDialogue();
    }
    
    void PlaySecondDialogue()
    {
        if (npcDialogue == null)
        {

            SpawnObjects();
            return;
        }
        
        dialoguePlaying = true;
        
        if (secondDialogueAudioNames.Count > 0)
        {
            foreach (string audioName in secondDialogueAudioNames)
            {
                if (!string.IsNullOrEmpty(audioName))
                {
                    npcDialogue.AddDialogueLine(audioName, 0f);
                }
            }
        }
        
        npcDialogue.PlayDialogueSequence();
        
        StartCoroutine(WaitForDialogueComplete());
    }
    
    System.Collections.IEnumerator WaitForDialogueComplete()
    {
        yield return new WaitForSeconds(0.1f);
        
        while (npcDialogue.IsPlayingDialogue())
        {
            yield return new WaitForSeconds(0.1f);
        }
        
        dialoguePlaying = false;
        
        OnDialogueComplete?.Invoke();
        
        yield return new WaitForSeconds(spawnDelay);
        SpawnObjects();
    }
    
    void SpawnObjects()
    {
        if (objectsToSpawn == null || objectsToSpawn.Length == 0)
        {        }
        
        for (int i = 0; i < objectsToSpawn.Length; i++)
        {
            if (objectsToSpawn[i] == null)
                continue;
                
            Vector3 spawnPos = transform.position;
            Quaternion spawnRot = transform.rotation;
            
            if (spawnPoints != null && i < spawnPoints.Length && spawnPoints[i] != null)
            {
                spawnPos = spawnPoints[i].position;
                spawnRot = spawnPoints[i].rotation;
            }
            
            GameObject spawned = Instantiate(objectsToSpawn[i], spawnPos, spawnRot);
            
            if (parentSpawnedObjects != null)
            {
                spawned.transform.SetParent(parentSpawnedObjects);
            }
        }
        
        OnObjectsSpawned?.Invoke();
    }
    
    void OnDestroy()
    {
        if (basketDetector != null)
        {
            basketDetector.OnAllFruitsCollected.RemoveListener(OnAllFruitsCollected);
        }
        
        if (xrInteractable != null)
        {
            xrInteractable.selectEntered.RemoveListener(OnXRInteract);
        }
    }
    
    void OnDrawGizmosSelected()
    {
        if (interactionType == InteractionType.Proximity || interactionType == InteractionType.Both)
        {
            Gizmos.color = interactionAvailable ? Color.green : Color.yellow;
            Gizmos.DrawWireSphere(transform.position, proximityDistance);
        }
    }
}

