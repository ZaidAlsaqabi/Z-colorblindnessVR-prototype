using UnityEngine;

public class BasketTrigger : MonoBehaviour
{
    [Header("Collection Settings")]
    [Tooltip("Tag for collectible fruits")]
    public string fruitTag = "Fruit";
    
    [Tooltip("Audio to play when fruit is collected")]
    public AudioClip collectSound;
    
    [Header("Detection Settings")]
    [Tooltip("Also check fruit position (works even if fruit hits basket rim)")]
    public bool usePositionCheck = true;
    
    [Tooltip("How often to check positions (seconds)")]
    [Range(0.1f, 1f)]
    public float checkInterval = 0.2f;
    
    [Tooltip("Extra margin for position detection")]
    [Range(0f, 0.5f)]
    public float detectionMargin = 0.1f;
    
    private AudioSource audioSource;
    private int fruitsCollected = 0;
    private Collider triggerCollider;
    private Bounds detectionBounds;
    private float lastCheckTime = 0f;
    private QuestManager questManager;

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

        if (triggerCollider is BoxCollider boxCol)
        {
            Vector3 size = boxCol.size;
            size += Vector3.one * detectionMargin;
            boxCol.size = size;

        }

        if (usePositionCheck)
        {
            UpdateDetectionBounds();
        }

        if (!gameObject.CompareTag("Basket"))
        {

            try
            {
                gameObject.tag = "Basket";
            }
            catch
            {

            }
        }

        if (collectSound != null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 1f;
            }
        }

        questManager = FindObjectOfType<QuestManager>();
        if (questManager == null)
        {

        }

    }

    void UpdateDetectionBounds()
    {
        if (triggerCollider != null)
        {
            detectionBounds = triggerCollider.bounds;
            detectionBounds.Expand(detectionMargin);
        }
    }

    void Update()
    {
        if (usePositionCheck && Time.time - lastCheckTime >= checkInterval)
        {
            lastCheckTime = Time.time;
            CheckNearbyFruits();
        }
    }

    void CheckNearbyFruits()
    {
        UpdateDetectionBounds();
        
        GameObject[] fruits = GameObject.FindGameObjectsWithTag(fruitTag);
        
        foreach (GameObject fruitObj in fruits)
        {
            if (fruitObj == null) continue;
            
            FruitCollectable fruit = fruitObj.GetComponent<FruitCollectable>();
            if (fruit == null || fruit.IsCollected) continue;
            
            if (detectionBounds.Contains(fruitObj.transform.position))
            {

                fruit.CollectFruit();
                
                NotifyQuestManager(fruit);
                
                fruitsCollected++;
                
                if (audioSource != null && collectSound != null)
                {
                    audioSource.PlayOneShot(collectSound);
                }

            }
        }
    }

    void OnTriggerEnter(Collider other)
    {

        if (other.CompareTag(fruitTag))
        {

            FruitCollectable fruit = other.GetComponent<FruitCollectable>();
            if (fruit != null)
            {

                fruit.CollectFruit();

                NotifyQuestManager(fruit);

                fruitsCollected++;

                if (audioSource != null && collectSound != null)
                {
                    audioSource.PlayOneShot(collectSound);
                }

            }
            else
            {

            }
        }
        else
        {

        }
    }

                private void NotifyQuestManager(FruitCollectable fruit)
    {
        if (questManager != null)
        {
            questManager.OnFruitCollectedInBasket(fruit.FruitType);
        }
    }

    public int GetFruitsCollected()
    {
        return fruitsCollected;
    }

    public void ResetStats()
    {
        fruitsCollected = 0;
    }

    void OnDrawGizmosSelected()
    {
        if (triggerCollider == null)
            triggerCollider = GetComponent<Collider>();
        
        if (triggerCollider != null)
        {
            Gizmos.color = Color.green;
            Bounds bounds = triggerCollider.bounds;
            bounds.Expand(detectionMargin);
            Gizmos.DrawWireCube(bounds.center, bounds.size);
            
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(triggerCollider.bounds.center, triggerCollider.bounds.size);
        }
    }
}

