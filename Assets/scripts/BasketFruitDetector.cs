using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;

[RequireComponent(typeof(Collider))]
public class BasketFruitDetector : MonoBehaviour
{
    [Header("Fruit Collection Settings")]
    [Tooltip("Number of fruits required")]
    public int requiredFruits = 4;
    
    [Tooltip("Tag that fruits must have to be detected")]
    public string fruitTag = "Fruit";
    
    [Tooltip("Only allow each fruit to be counted once?")]
    public bool preventDuplicates = true;
    
    [Tooltip("Destroy fruits when collected? (If false, fruits will be deactivated)")]
    public bool destroyFruitsOnCollection = true;
    
    [Tooltip("Delay before destroying fruit (seconds)")]
    [Range(0f, 2f)]
    public float destroyDelay = 0.1f;
    
    [Header("Detection Method")]
    [Tooltip("Use trigger collider for detection?")]
    public bool useTrigger = true;
    
    [Header("Audio Feedback")]
    [Tooltip("Sound to play when fruit is collected")]
    public AudioClip fruitCollectSound;
    
    [Tooltip("Sound to play when all fruits are collected")]
    public AudioClip questCompleteSound;
    
    [Tooltip("Volume for audio feedback")]
    [Range(0f, 1f)]
    public float audioVolume = 0.7f;
    
    [Header("Events")]
    public UnityEvent<int> OnFruitAdded;
    public UnityEvent<GameObject> OnFruitAddedWithObject;
    public UnityEvent OnAllFruitsCollected;
    
    [Header("Status (Read-Only)")]
    [SerializeField] private int currentFruitCount = 0;
    [SerializeField] private bool allFruitsCollected = false;
    
    private HashSet<GameObject> collectedFruits = new HashSet<GameObject>();
    private AudioSource audioSource;

    void Awake()
    {
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = useTrigger;
        }
        
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null && (fruitCollectSound != null || questCompleteSound != null))
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            audioSource.volume = audioVolume;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!useTrigger)
            return;
        
        TryCollectFruit(other.gameObject);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (useTrigger)
            return;
        
        TryCollectFruit(collision.gameObject);
    }

    void TryCollectFruit(GameObject obj)
    {
        if (allFruitsCollected)
            return;
        
        if (!obj.CompareTag(fruitTag))
            return;
        
        if (preventDuplicates && collectedFruits.Contains(obj))
            return;
        
        CollectFruit(obj);
    }

    void CollectFruit(GameObject fruit)
    {
        collectedFruits.Add(fruit);
        currentFruitCount++;
        
        var grabInteractable = fruit.GetComponent<UnityEngine.XR.Interaction.Toolkit.XRGrabInteractable>();
        if (grabInteractable != null)
        {
            grabInteractable.enabled = false;
        }
        
        Collider[] colliders = fruit.GetComponentsInChildren<Collider>();
        foreach (Collider col in colliders)
        {
            if (col != null)
            {
                col.enabled = false;
            }
        }
        
        if (fruitCollectSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(fruitCollectSound, audioVolume);
        }
        
        OnFruitAdded?.Invoke(currentFruitCount);
        OnFruitAddedWithObject?.Invoke(fruit);
        
        if (destroyFruitsOnCollection)
        {
            Destroy(fruit, destroyDelay);
        }
        else
        {
            fruit.SetActive(false);
        }
        
        if (currentFruitCount >= requiredFruits)
        {
            CompleteCollection();
        }
    }

    void CompleteCollection()
    {
        if (allFruitsCollected)
            return;
        
        allFruitsCollected = true;
        
        if (questCompleteSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(questCompleteSound, audioVolume);
        }
        
        OnAllFruitsCollected?.Invoke();
    }

    public int GetFruitCount()
    {
        return currentFruitCount;
    }

    public bool AreAllFruitsCollected()
    {
        return allFruitsCollected;
    }

    public List<GameObject> GetCollectedFruits()
    {
        return new List<GameObject>(collectedFruits);
    }

    [ContextMenu("Reset Basket")]
    public void ResetBasket()
    {
        collectedFruits.Clear();
        currentFruitCount = 0;
        allFruitsCollected = false;
    }

    public void ManuallyAddFruit(GameObject fruit)
    {
        TryCollectFruit(fruit);
    }

    public bool IsFruitCollected(GameObject fruit)
    {
        return collectedFruits.Contains(fruit);
    }

    void OnDrawGizmos()
    {
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            Gizmos.color = allFruitsCollected ? Color.green : Color.yellow;
            Gizmos.matrix = transform.localToWorldMatrix;
            
            if (col is BoxCollider)
            {
                BoxCollider box = col as BoxCollider;
                Gizmos.DrawWireCube(box.center, box.size);
            }
            else if (col is SphereCollider)
            {
                SphereCollider sphere = col as SphereCollider;
                Gizmos.DrawWireSphere(sphere.center, sphere.radius);
            }
        }
    }
}
