using UnityEngine;
using UnityEngine.Events;
using System.Collections;

public class EnableAfterDialogue : MonoBehaviour
{
    [Header("Dialogue Detection")]
    [Tooltip("NPC Dialogue Controller to monitor (auto-finds if not assigned)")]
    public NPCDialogueController npcDialogue;
    
    [Tooltip("Auto-find NPC Dialogue Controller if not assigned")]
    public bool autoFindNPCDialogue = true;
    
    [Tooltip("Monitor specific audio clip name (leave empty to monitor any dialogue)")]
    public string audioClipNameToMonitor = "";
    
    [Header("GameObject Activation")]
    [Tooltip("GameObject to enable after dialogue finishes")]
    public GameObject objectToEnable;
    
    [Tooltip("Delay after dialogue finishes before enabling (seconds)")]
    [Range(0f, 10f)]
    public float enableDelay = 0f;
    
    [Tooltip("Enable only once? (if false, will enable every time dialogue finishes)")]
    public bool enableOnlyOnce = true;
    
    [Header("Events")]
    public UnityEvent OnDialogueFinished;
    public UnityEvent OnObjectEnabled;
    
    private bool hasEnabled = false;
    private bool isMonitoring = false;
    
    void Start()
    {
        if (npcDialogue == null && autoFindNPCDialogue)
        {
            npcDialogue = FindObjectOfType<NPCDialogueController>();
        }
        
        if (npcDialogue == null)
        {
            return;
        }
        
        StartMonitoring();
    }
    
    void StartMonitoring()
    {
        if (isMonitoring)
            return;
        
        isMonitoring = true;
        StartCoroutine(MonitorDialogue());
    }
    
    IEnumerator MonitorDialogue()
    {
        while (!npcDialogue.IsPlayingDialogue())
        {
            yield return new WaitForSeconds(0.1f);
        }
        
        while (npcDialogue.IsPlayingDialogue())
        {
            yield return new WaitForSeconds(0.1f);
        }
        
        if (enableOnlyOnce && hasEnabled)
        {
            yield break;
        }
        
        OnDialogueFinished?.Invoke();
        
        if (objectToEnable != null)
        {
            StartCoroutine(EnableObjectAfterDelay());
        }
    }
    
    IEnumerator EnableObjectAfterDelay()
    {
        if (enableDelay > 0f)
        {
            yield return new WaitForSeconds(enableDelay);
        }
        
        if (objectToEnable != null)
        {
            objectToEnable.SetActive(true);
            hasEnabled = true;
            
            OnObjectEnabled?.Invoke();
        }
    }
    
    [ContextMenu("Test: Enable Object Now")]
    public void TestEnable()
    {
        if (objectToEnable != null)
        {
            objectToEnable.SetActive(true);
            hasEnabled = true;
            
            OnObjectEnabled?.Invoke();
        }
    }
    
    [ContextMenu("Reset State")]
    public void ResetState()
    {
        hasEnabled = false;
        isMonitoring = false;
        
        if (objectToEnable != null)
        {
            objectToEnable.SetActive(false);
        }
    }
}
