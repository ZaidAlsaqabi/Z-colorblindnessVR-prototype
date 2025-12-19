using UnityEngine;
using UnityEngine.Events;
using System.Collections;
using System.Collections.Generic;

public class SpecificFruitQuest : MonoBehaviour
{
    [System.Serializable]
    public class FruitRequirement
    {
        public FruitType fruitType;
        public int requiredCount;
        [SerializeField] private int collectedCount = 0;
        
        public int CollectedCount => collectedCount;
        
        public void AddFruit()
        {
            collectedCount++;
        }
        
        public bool IsComplete()
        {
            return collectedCount >= requiredCount;
        }
        
        public void Reset()
        {
            collectedCount = 0;
        }
    }
    
    [Header("Fruit Requirements")]
    [Tooltip("Specific fruits required for quest")]
    public List<FruitRequirement> fruitRequirements = new List<FruitRequirement>();
    
    [Header("Basket Detection")]
    [Tooltip("Basket GameObject (auto-finds if not assigned)")]
    public GameObject basket;
    
    [Tooltip("Tag for basket GameObject")]
    public string basketTag = "Basket";
    
    [Tooltip("Basket fruit detector (optional - will listen to FruitCollectable directly if not assigned)")]
    public BasketFruitDetector basketDetector;
    
    [Header("Desk Placement")]
    [Tooltip("Desk placement detector (detects when basket is placed on desk)")]
    public DeskBasketPlacement deskPlacement;
    
    [Tooltip("Auto-find desk placement if not assigned")]
    public bool autoFindDeskPlacement = true;
    
    [Header("NPC Second Dialogue")]
    [Tooltip("NPC Dialogue Controller for second dialogue")]
    public NPCDialogueController npcDialogue;
    
    [Tooltip("Auto-find NPC dialogue if not assigned")]
    public bool autoFindNPCDialogue = true;
    
    [Tooltip("Second dialogue audio clip names (from AudioManager)")]
    public List<string> secondDialogueAudioNames = new List<string>();
    
    [Header("GameObject Activation")]
    [Tooltip("GameObjects to enable when all fruits are collected")]
    public GameObject[] gameObjectsToEnable;
    
    [Tooltip("Delay before enabling GameObjects (seconds)")]
    [Range(0f, 5f)]
    public float enableDelay = 0f;
    
    [Header("GameObject Activation (After Second Dialogue)")]
    [Tooltip("GameObjects to activate after second dialogue completes")]
    public GameObject[] gameObjectsToActivateAfterDialogue;
    
    [Tooltip("Delay before activating GameObjects (seconds)")]
    [Range(0f, 5f)]
    public float activateAfterDialogueDelay = 0f;
    
    [Header("Colorblindness Reset")]
    [Tooltip("Reset colorblindness to Normal vision when all fruits are collected?")]
    public bool resetColorblindnessOnComplete = true;
    
    [Header("Events")]
    public UnityEvent<FruitType> OnFruitCollected;
    public UnityEvent OnAllFruitsCollected;
    public UnityEvent OnBasketPlacedOnDesk;
    public UnityEvent OnSecondDialogueComplete;
    
    [Header("Status (Read-Only)")]
    [SerializeField] private bool allFruitsCollected = false;
    [SerializeField] private bool basketPlaced = false;
    [SerializeField] private bool dialoguePlayed = false;
    
    private HashSet<GameObject> collectedFruitObjects = new HashSet<GameObject>();
    private Collider basketCollider;
    private List<NPCDialogueController.DialogueLine> savedOriginalDialogueLines = null;
    
    void Start()
    {
        if (fruitRequirements.Count == 0)
        {
            fruitRequirements = new List<FruitRequirement>
            {
                new FruitRequirement { fruitType = FruitType.Apple, requiredCount = 2 },
                new FruitRequirement { fruitType = FruitType.Banana, requiredCount = 1 },
                new FruitRequirement { fruitType = FruitType.Pear, requiredCount = 1 }
            };
        }
        
        if (basket == null)
        {
            GameObject foundBasket = GameObject.FindGameObjectWithTag(basketTag);
            if (foundBasket != null)
            {
                basket = foundBasket;
            }
        }
        
        if (basket != null)
        {
            basketCollider = basket.GetComponent<Collider>();
            if (basketCollider == null)
            {
                basketCollider = basket.GetComponentInChildren<Collider>();
            }
        }
        
        if (basketDetector == null)
        {
            basketDetector = FindObjectOfType<BasketFruitDetector>();
        }
        
        if (basketDetector != null)
        {
            basketDetector.OnFruitAddedWithObject.RemoveListener(OnFruitAddedToBasketWithObject);
            basketDetector.OnFruitAddedWithObject.AddListener(OnFruitAddedToBasketWithObject);
        }
        
        if (deskPlacement == null && autoFindDeskPlacement)
        {
            deskPlacement = FindObjectOfType<DeskBasketPlacement>();
        }
        
        if (deskPlacement != null)
        {
            deskPlacement.OnBasketPlaced.AddListener(OnBasketPlacedOnDeskHandler);
        }
        
        if (npcDialogue == null && autoFindNPCDialogue)
        {
            npcDialogue = FindObjectOfType<NPCDialogueController>();
        }
        
        if (npcDialogue != null)
        {
            StartCoroutine(SaveOriginalDialogueLinesDelayed());
        }
        
        SetupBasketTrigger();
    }
    
    void SetupBasketTrigger()
    {
    }
    
    void OnTriggerEnter(Collider other)
    {
        TryCollectFruit(other.gameObject);
    }
    
    void TryCollectFruit(GameObject fruitObj)
    {
        if (collectedFruitObjects.Contains(fruitObj))
            return;
        
        if (!fruitObj.CompareTag("Fruit"))
            return;
        
        FruitCollectable fruit = fruitObj.GetComponent<FruitCollectable>();
        if (fruit == null)
            return;
        
        if (fruit.IsCollected)
            return;
        
        FruitType fruitType = fruit.FruitType;
        
        FruitRequirement requirement = fruitRequirements.Find(r => r.fruitType == fruitType);
        if (requirement == null)
            return;
        
        if (requirement.IsComplete())
            return;
        
        CollectFruit(fruitObj, fruitType, requirement);
    }
    
    void CollectFruit(GameObject fruitObj, FruitType fruitType, FruitRequirement requirement)
    {
        collectedFruitObjects.Add(fruitObj);
        requirement.AddFruit();
        
        OnFruitCollected?.Invoke(fruitType);
        
        CheckIfAllFruitsCollected();
    }
    
    public void OnFruitCollectedInBasket(FruitCollectable fruit)
    {
        if (fruit == null || fruit.IsCollected == false)
            return;
        
        GameObject fruitObj = fruit.gameObject;
        
        if (collectedFruitObjects.Contains(fruitObj))
            return;
        
        FruitType fruitType = fruit.FruitType;
        
        FruitRequirement requirement = fruitRequirements.Find(r => r.fruitType == fruitType);
        if (requirement == null)
            return;
        
        if (requirement.IsComplete())
            return;
        
        CollectFruit(fruitObj, fruitType, requirement);
    }
    
    void OnFruitAddedToBasketWithObject(GameObject fruitObj)
    {
        if (fruitObj == null)
            return;
        
        if (collectedFruitObjects.Contains(fruitObj))
            return;
        
        FruitCollectable fruit = fruitObj.GetComponent<FruitCollectable>();
        if (fruit == null)
        {
            FruitTypeIdentifier typeId = fruitObj.GetComponent<FruitTypeIdentifier>();
            if (typeId == null)
                return;
            
            TryCollectFruitByType(fruitObj, typeId.fruitType);
            return;
        }
        
        if (fruit.IsCollected)
        {
            TryCollectFruitByType(fruitObj, fruit.FruitType);
        }
        else
        {
            TryCollectFruitByType(fruitObj, fruit.FruitType);
        }
    }
    
    void TryCollectFruitByType(GameObject fruitObj, FruitType fruitType)
    {
        FruitRequirement requirement = fruitRequirements.Find(r => r.fruitType == fruitType);
        if (requirement == null)
            return;
        
        if (requirement.IsComplete())
            return;
        
        CollectFruit(fruitObj, fruitType, requirement);
    }
    
    void CheckIfAllFruitsCollected()
    {
        if (allFruitsCollected)
            return;
        
        bool allComplete = true;
        foreach (FruitRequirement req in fruitRequirements)
        {
            if (!req.IsComplete())
            {
                allComplete = false;
                break;
            }
        }
        
        if (allComplete)
        {
            allFruitsCollected = true;
            OnAllFruitsCollected?.Invoke();
            
            if (resetColorblindnessOnComplete)
            {
                ResetColorblindnessToNormal();
            }
            
            if (gameObjectsToEnable != null && gameObjectsToEnable.Length > 0)
            {
                StartCoroutine(EnableGameObjectsAfterDelay());
            }
        }
    }
    
    void OnBasketPlacedOnDeskHandler()
    {
        if (basketPlaced)
            return;
        
        basketPlaced = true;
        
        OnBasketPlacedOnDesk?.Invoke();
        
        if (!allFruitsCollected)
            return;
        
        PlaySecondDialogue();
    }
    
    void PlaySecondDialogue()
    {
        if (dialoguePlayed)
            return;
        
        if (npcDialogue == null)
            return;
        
        dialoguePlayed = true;
        
        if (secondDialogueAudioNames.Count > 0)
        {
            npcDialogue.ClearDialogueLines();
            
            foreach (string audioName in secondDialogueAudioNames)
            {
                if (!string.IsNullOrEmpty(audioName))
                {
                    npcDialogue.AddDialogueLine(audioName, 0f);
                }
            }
        }
        else
        {
            return;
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
        
        if (savedOriginalDialogueLines != null && savedOriginalDialogueLines.Count > 0)
        {
            npcDialogue.RestoreDialogueLines(savedOriginalDialogueLines);
        }
        
        OnSecondDialogueComplete?.Invoke();
        
        if (gameObjectsToActivateAfterDialogue != null && gameObjectsToActivateAfterDialogue.Length > 0)
        {
            StartCoroutine(ActivateGameObjectsAfterDialogueDelay());
        }
    }
    
    System.Collections.IEnumerator ActivateGameObjectsAfterDialogueDelay()
    {
        if (activateAfterDialogueDelay > 0f)
        {
            yield return new WaitForSeconds(activateAfterDialogueDelay);
        }
        
        foreach (GameObject obj in gameObjectsToActivateAfterDialogue)
        {
            if (obj != null)
            {
                obj.SetActive(true);
            }
        }
    }
    
    void ResetColorblindnessToNormal()
    {
        if (ColorBlindnessManager.Instance == null)
            return;
        
        ColorBlindnessManager.Instance.SetFilter(ColorBlindnessManager.FilterType.Normal);
        ColorBlindnessManager.Instance.filterIntensity = 0f;
    }
    
    public string GetProgressStatus()
    {
        string status = "Progress: ";
        foreach (FruitRequirement req in fruitRequirements)
        {
            status += $"{req.fruitType} {req.CollectedCount}/{req.requiredCount}, ";
        }
        return status.TrimEnd(',', ' ');
    }
    
    public bool AreAllFruitsCollected()
    {
        return allFruitsCollected;
    }
    
    [ContextMenu("Reset Quest")]
    public void ResetQuest()
    {
        foreach (FruitRequirement req in fruitRequirements)
        {
            req.Reset();
        }
        
        collectedFruitObjects.Clear();
        allFruitsCollected = false;
        basketPlaced = false;
        dialoguePlayed = false;
    }
    
    System.Collections.IEnumerator SaveOriginalDialogueLinesDelayed()
    {
        yield return new WaitForSeconds(0.5f);
        
        if (npcDialogue != null)
        {
            savedOriginalDialogueLines = npcDialogue.GetDialogueLinesCopy();
        }
    }
    
    System.Collections.IEnumerator EnableGameObjectsAfterDelay()
    {
        if (enableDelay > 0f)
        {
            yield return new WaitForSeconds(enableDelay);
        }
        
        if (gameObjectsToEnable == null || gameObjectsToEnable.Length == 0)
        {
            yield break;
        }
        
        foreach (GameObject obj in gameObjectsToEnable)
        {
            if (obj != null)
            {
                obj.SetActive(true);
            }
        }
    }
    
    void OnDestroy()
    {
        if (basketDetector != null)
        {
            basketDetector.OnFruitAddedWithObject.RemoveListener(OnFruitAddedToBasketWithObject);
        }
        
        if (deskPlacement != null)
        {
            deskPlacement.OnBasketPlaced.RemoveListener(OnBasketPlacedOnDeskHandler);
        }
    }
}
