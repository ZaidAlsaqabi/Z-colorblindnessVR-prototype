using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class QuestManager : MonoBehaviour
{
    [Header("Quest Settings")]
    [Tooltip("Required fruit types for this quest")]
    public List<FruitType> requiredFruits = new List<FruitType> { FruitType.Apple, FruitType.Pear };

    [Header("Audio Settings")]
    [Tooltip("Audio clip name in AudioManager to play when all fruits are collected")]
    public string completionVoicelineName = "quest_items_collected";

    [Header("Desk Reference")]
    [Tooltip("The desk GameObject where basket should be placed (with DeskPlacementZone)")]
    public GameObject deskObject;    private bool questStarted = false;
    private bool questCompleted = false;
    private Dictionary<FruitType, bool> collectedFruits = new Dictionary<FruitType, bool>();
    private AudioManager audioManager;
    private DeskPlacementZone deskZone;

    public System.Action OnQuestStarted;
    public System.Action OnQuestCompleted;
    public System.Action<FruitType> OnFruitCollected;

    void Start()
    {
        audioManager = AudioManager.instance;
        if (audioManager == null)
        {

        }

        if (deskObject == null)
        {
            deskZone = FindObjectOfType<DeskPlacementZone>();
            if (deskZone != null)
            {
                deskObject = deskZone.gameObject;
            }
        }
        else
        {
            deskZone = deskObject.GetComponent<DeskPlacementZone>();
        }

        if (deskZone == null)
        {

        }
        else
        {
            deskZone.OnBasketPlaced += OnBasketPlacedOnDesk;
        }

        foreach (FruitType fruitType in requiredFruits)
        {
            collectedFruits[fruitType] = false;
        }

    }

    void OnDestroy()
    {
        if (deskZone != null)
        {
            deskZone.OnBasketPlaced -= OnBasketPlacedOnDesk;
        }
    }

                public void StartQuest()
    {
        if (questStarted)
        {        }

        questStarted = true;
        OnQuestStarted?.Invoke();
    }

                public void OnFruitCollectedInBasket(FruitType fruitType)
    {
        if (!questStarted)
        {        }

        if (questCompleted)
        {        }

        if (!requiredFruits.Contains(fruitType))
        {        }

        if (collectedFruits.ContainsKey(fruitType))
        {
            if (collectedFruits[fruitType])
            {            }

            collectedFruits[fruitType] = true;
            OnFruitCollected?.Invoke(fruitType);

            if (AllFruitsCollected())
            {
                PlayCompletionVoiceline();
            }
        }
    }

                private bool AllFruitsCollected()
    {
        foreach (FruitType fruitType in requiredFruits)
        {
            if (!collectedFruits.ContainsKey(fruitType) || !collectedFruits[fruitType])
            {
                return false;
            }
        }
        return true;
    }

                private int GetCollectedCount()
    {
        int count = 0;
        foreach (bool collected in collectedFruits.Values)
        {
            if (collected) count++;
        }
        return count;
    }

                private void PlayCompletionVoiceline()
    {
        if (string.IsNullOrEmpty(completionVoicelineName))
        {        }

        if (audioManager == null)
        {

            return;
        }

        audioManager.Play(completionVoicelineName);
    }

                private void OnBasketPlacedOnDesk()
    {
        if (!questStarted)
        {        }

        if (questCompleted)
        {        }

        if (!AllFruitsCollected())
        {
            return;
        }

        CompleteQuest();
    }

                private void CompleteQuest()
    {
        questCompleted = true;
        OnQuestCompleted?.Invoke();
    }

                public string GetQuestStatus()
    {
        if (!questStarted)
            return "Quest not started";
        
        if (questCompleted)
            return "Quest completed!";

        return $"Collect fruits: {GetCollectedCount()}/{requiredFruits.Count}";
    }

                public bool IsQuestCompleted()
    {
        return questCompleted;
    }

                public bool IsQuestStarted()
    {
        return questStarted;
    }
}

