using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// Controls NPC dialogue with voice audio, talking animations, and player locking
/// Works with Animator to switch between Idle and Talking animations
/// </summary>
[RequireComponent(typeof(Animator))]
public class NPCDialogueController : MonoBehaviour
{
    [System.Serializable]
    public class DialogueLine
    {
        public string audioClipName; // Name of the audio clip in AudioManager (REQUIRED)
        [Tooltip("Leave at 0 to auto-detect from audio clip length")]
        public float manualDuration = 0f; // Override duration if needed
    }

    [Header("Dialogue Settings")]
    [SerializeField] private List<DialogueLine> dialogueLines = new List<DialogueLine>();
    [SerializeField] private bool playOnStart = false;
    [SerializeField] private float delayBeforeStart = 1f;

    [Header("Animation Settings")]
    [SerializeField] private string idleAnimationTrigger = "Idle";
    [SerializeField] private string talkingAnimationTrigger = "Talking";
    [SerializeField] private string animatorBoolParameter = "IsTalking"; // Bool parameter for talking state

    [Header("Player Lock Settings")]
    [SerializeField] private bool lockPlayerDuringDialogue = true;
    [SerializeField] private bool autoFindXROrigin = true;
    [SerializeField] private string xrOriginName = "XR Origin";

    [Header("Optional UI (for subtitles/captions)")]
    [SerializeField] private UnityEngine.UI.Text subtitleTextField;
    [SerializeField] private GameObject subtitlePanel;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    private Animator animator;
    private AudioManager audioManager;
    private bool isPlayingDialogue = false;
    private GameObject xrOrigin;
    private ActionBasedContinuousMoveProvider moveProvider;
    private ActionBasedSnapTurnProvider snapTurnProvider;
    private ActionBasedContinuousTurnProvider continuousTurnProvider;
    private int currentDialogueIndex = 0;

    // Store original movement states
    private bool originalMoveEnabled = true;
    private bool originalSnapTurnEnabled = true;
    private bool originalContinuousTurnEnabled = true;

    private void Start()
    {
        // Get components
        animator = GetComponent<Animator>();
        if (animator == null)
        {
            Debug.LogError("NPCDialogueController: Animator component not found!");
            return;
        }

        // Find AudioManager
        audioManager = AudioManager.instance;
        if (audioManager == null)
        {
            Debug.LogWarning("NPCDialogueController: AudioManager not found in scene!");
        }

        // Find XR Origin for player locking
        if (autoFindXROrigin && lockPlayerDuringDialogue)
        {
            FindXROrigin();
        }

        // Hide subtitle UI initially
        if (subtitlePanel != null)
        {
            subtitlePanel.SetActive(false);
        }

        // Set initial animation state to Idle
        SetIdleAnimation();

        // Play dialogue on start if enabled
        if (playOnStart)
        {
            StartCoroutine(PlayDialogueSequenceDelayed(delayBeforeStart));
        }
    }

    private void FindXROrigin()
    {
        xrOrigin = GameObject.Find(xrOriginName);
        
        if (xrOrigin == null)
        {
            xrOrigin = GameObject.Find("XR Rig");
        }
        
        if (xrOrigin == null)
        {
            GameObject[] allObjects = FindObjectsOfType<GameObject>();
            foreach (GameObject obj in allObjects)
            {
                if (obj.name.Contains("XR Origin") || obj.name.Contains("XR Rig"))
                {
                    xrOrigin = obj;
                    break;
                }
            }
        }
        
        if (xrOrigin != null)
        {
            moveProvider = xrOrigin.GetComponentInChildren<ActionBasedContinuousMoveProvider>();
            snapTurnProvider = xrOrigin.GetComponentInChildren<ActionBasedSnapTurnProvider>();
            continuousTurnProvider = xrOrigin.GetComponentInChildren<ActionBasedContinuousTurnProvider>();

            if (showDebugLogs)
            {
                Debug.Log($"NPCDialogue: Found XR Origin and locomotion components");
            }
        }
        else
        {
            Debug.LogWarning($"NPCDialogue: Could not find XR Origin named '{xrOriginName}'");
        }
    }

    private IEnumerator PlayDialogueSequenceDelayed(float delay)
    {
        yield return new WaitForSeconds(delay);
        PlayDialogueSequence();
    }

    /// <summary>
    /// Start playing the dialogue sequence from the beginning
    /// </summary>
    public void PlayDialogueSequence()
    {
        if (isPlayingDialogue)
        {
            if (showDebugLogs)
                Debug.LogWarning("NPCDialogue: Already playing dialogue!");
            return;
        }

        if (dialogueLines.Count == 0)
        {
            Debug.LogError("NPCDialogue: No dialogue lines configured!");
            return;
        }

        StartCoroutine(DialogueSequenceCoroutine());
    }

    private IEnumerator DialogueSequenceCoroutine()
    {
        isPlayingDialogue = true;
        currentDialogueIndex = 0;

        // Lock player movement
        if (lockPlayerDuringDialogue)
        {
            LockPlayerMovement();
        }

        // Show subtitle UI if configured
        if (subtitlePanel != null)
        {
            subtitlePanel.SetActive(true);
        }

        // Play each dialogue line
        for (int i = 0; i < dialogueLines.Count; i++)
        {
            currentDialogueIndex = i;
            yield return StartCoroutine(PlayDialogueLine(dialogueLines[i]));

            // Small pause between lines
            if (i < dialogueLines.Count - 1)
            {
                yield return new WaitForSeconds(0.5f);
            }
        }

        // Dialogue finished
        EndDialogue();
    }

    private IEnumerator PlayDialogueLine(DialogueLine line)
    {
        if (string.IsNullOrEmpty(line.audioClipName))
        {
            Debug.LogError("NPCDialogue: Audio clip name is required!");
            yield break;
        }

        if (showDebugLogs)
            Debug.Log($"NPCDialogue: Playing audio - '{line.audioClipName}'");

        // Set talking animation
        SetTalkingAnimation();

        // Play audio from AudioManager
        float lineDuration = line.manualDuration;
        
        if (audioManager != null)
        {
            audioManager.Play(line.audioClipName);
            
            // Auto-detect duration from audio clip if not manually set
            if (lineDuration <= 0)
            {
                Sound sound = System.Array.Find(audioManager.sounds, s => s.name == line.audioClipName);
                if (sound != null && sound.clip != null)
                {
                    lineDuration = sound.clip.length;
                    if (showDebugLogs)
                        Debug.Log($"NPCDialogue: Auto-detected duration: {lineDuration}s");
                }
                else
                {
                    Debug.LogWarning($"NPCDialogue: Could not find audio '{line.audioClipName}' in AudioManager! Using default 3s");
                    lineDuration = 3f;
                }
            }
        }
        else
        {
            Debug.LogError("NPCDialogue: AudioManager not found!");
            lineDuration = 3f;
        }

        // Wait for audio to finish
        yield return new WaitForSeconds(lineDuration);

        // Return to idle animation after each line
        SetIdleAnimation();
    }

    private void EndDialogue()
    {
        if (showDebugLogs)
            Debug.Log("NPCDialogue: Dialogue sequence completed");

        // Hide subtitle UI
        if (subtitlePanel != null)
        {
            subtitlePanel.SetActive(false);
        }

        // Unlock player movement
        if (lockPlayerDuringDialogue)
        {
            UnlockPlayerMovement();
        }

        // Return to idle animation
        SetIdleAnimation();

        isPlayingDialogue = false;
    }

    private void SetTalkingAnimation()
    {
        if (animator == null) return;

        // Set bool parameter for talking
        if (!string.IsNullOrEmpty(animatorBoolParameter))
        {
            animator.SetBool(animatorBoolParameter, true);
        }

        // Trigger talking animation if using triggers
        if (!string.IsNullOrEmpty(talkingAnimationTrigger))
        {
            animator.SetTrigger(talkingAnimationTrigger);
        }

        if (showDebugLogs)
            Debug.Log("NPCDialogue: Set TALKING animation");
    }

    private void SetIdleAnimation()
    {
        if (animator == null) return;

        // Set bool parameter for idle
        if (!string.IsNullOrEmpty(animatorBoolParameter))
        {
            animator.SetBool(animatorBoolParameter, false);
        }

        // Trigger idle animation if using triggers
        if (!string.IsNullOrEmpty(idleAnimationTrigger))
        {
            animator.SetTrigger(idleAnimationTrigger);
        }

        if (showDebugLogs)
            Debug.Log("NPCDialogue: Set IDLE animation");
    }

    private void LockPlayerMovement()
    {
        if (xrOrigin == null)
        {
            FindXROrigin();
        }

        // Disable continuous movement
        if (moveProvider != null)
        {
            originalMoveEnabled = moveProvider.enabled;
            moveProvider.enabled = false;
            if (showDebugLogs)
                Debug.Log("NPCDialogue: Locked continuous movement");
        }

        // Disable snap turn
        if (snapTurnProvider != null)
        {
            originalSnapTurnEnabled = snapTurnProvider.enabled;
            snapTurnProvider.enabled = false;
            if (showDebugLogs)
                Debug.Log("NPCDialogue: Locked snap turn");
        }

        // Disable continuous turn
        if (continuousTurnProvider != null)
        {
            originalContinuousTurnEnabled = continuousTurnProvider.enabled;
            continuousTurnProvider.enabled = false;
            if (showDebugLogs)
                Debug.Log("NPCDialogue: Locked continuous turn");
        }
    }

    private void UnlockPlayerMovement()
    {
        // Re-enable continuous movement
        if (moveProvider != null)
        {
            moveProvider.enabled = originalMoveEnabled;
            if (showDebugLogs)
                Debug.Log("NPCDialogue: Unlocked continuous movement");
        }

        // Re-enable snap turn
        if (snapTurnProvider != null)
        {
            snapTurnProvider.enabled = originalSnapTurnEnabled;
            if (showDebugLogs)
                Debug.Log("NPCDialogue: Unlocked snap turn");
        }

        // Re-enable continuous turn
        if (continuousTurnProvider != null)
        {
            continuousTurnProvider.enabled = originalContinuousTurnEnabled;
            if (showDebugLogs)
                Debug.Log("NPCDialogue: Unlocked continuous turn");
        }
    }

    /// <summary>
    /// Stop dialogue sequence immediately
    /// </summary>
    public void StopDialogue()
    {
        StopAllCoroutines();
        EndDialogue();
    }

    /// <summary>
    /// Add a new dialogue line at runtime
    /// </summary>
    public void AddDialogueLine(string audioName, float duration = 0f)
    {
        DialogueLine newLine = new DialogueLine
        {
            audioClipName = audioName,
            manualDuration = duration
        };
        dialogueLines.Add(newLine);
    }

    /// <summary>
    /// Clear all dialogue lines
    /// </summary>
    public void ClearDialogueLines()
    {
        dialogueLines.Clear();
    }

    /// <summary>
    /// Check if dialogue is currently playing
    /// </summary>
    public bool IsPlayingDialogue()
    {
        return isPlayingDialogue;
    }

    public List<DialogueLine> GetDialogueLinesCopy()
    {
        List<DialogueLine> copy = new List<DialogueLine>();
        foreach (var line in dialogueLines)
        {
            copy.Add(new DialogueLine
            {
                audioClipName = line.audioClipName,
                manualDuration = line.manualDuration
            });
        }
        return copy;
    }

    public void RestoreDialogueLines(List<DialogueLine> linesToRestore)
    {
        if (linesToRestore == null)
            return;
            
        dialogueLines.Clear();
        foreach (var line in linesToRestore)
        {
            dialogueLines.Add(new DialogueLine
            {
                audioClipName = line.audioClipName,
                manualDuration = line.manualDuration
            });
        }
    }

    // Public getters
    public int GetCurrentDialogueIndex() => currentDialogueIndex;
    public int GetTotalDialogueLines() => dialogueLines.Count;

    private void OnDestroy()
    {
        // Make sure player movement is unlocked when this script is destroyed
        if (isPlayingDialogue && lockPlayerDuringDialogue)
        {
            UnlockPlayerMovement();
        }
    }
}

