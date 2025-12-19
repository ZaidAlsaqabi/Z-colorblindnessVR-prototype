using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

public class SimulationStarter : MonoBehaviour
{
    [Header("Fade Settings")]
    [SerializeField] private FadeScreen fadeScreen;
    [SerializeField] private bool autoFindFadeScreen = true;
    [SerializeField] private float fadeInDuration = 2f;
    [SerializeField] private bool fadeOnStart = true;

    [Header("NPC Dialogue Settings")]
    [SerializeField] private NPCDialogueController npcDialogue;
    [SerializeField] private bool autoFindNPCDialogue = true;
    [SerializeField] private float delayBeforeDialogue = 1f;

    [Header("Player Lock Settings")]
    [SerializeField] private bool lockPlayerDuringFade = true;
    [SerializeField] private string xrOriginName = "XR Origin";

    [Header("Debug")]    private GameObject xrOrigin;
    private ActionBasedContinuousMoveProvider moveProvider;
    private ActionBasedSnapTurnProvider snapTurnProvider;
    private ActionBasedContinuousTurnProvider continuousTurnProvider;

    private void Start()
    {
        if (fadeScreen == null && autoFindFadeScreen)
        {
            fadeScreen = FindObjectOfType<FadeScreen>();
            if (fadeScreen == null)
            {

            }
        }

        if (npcDialogue == null && autoFindNPCDialogue)
        {
            npcDialogue = FindObjectOfType<NPCDialogueController>();
            if (npcDialogue == null)
            {

            }
        }

        xrOrigin = GameObject.Find(xrOriginName);
        if (xrOrigin != null)
        {
            moveProvider = xrOrigin.GetComponentInChildren<ActionBasedContinuousMoveProvider>();
            snapTurnProvider = xrOrigin.GetComponentInChildren<ActionBasedSnapTurnProvider>();
            continuousTurnProvider = xrOrigin.GetComponentInChildren<ActionBasedContinuousTurnProvider>();
        }

        if (fadeOnStart)
        {
            StartCoroutine(SimulationStartSequence());
        }
    }

    private IEnumerator SimulationStartSequence()
    {
        if (lockPlayerDuringFade)
        {
            LockPlayerMovement();
        }

        if (fadeScreen != null)
        {
            fadeScreen.FadeIn();
            
            if (fadeScreen.fadeDuration != fadeInDuration)
            {
                fadeScreen.fadeDuration = fadeInDuration;
            }
            
            yield return new WaitForSeconds(fadeInDuration);
        }
        else
        {
            yield return new WaitForSeconds(0.5f);
        }

        if (lockPlayerDuringFade)
        {
            UnlockPlayerMovement();
        }

        yield return new WaitForSeconds(delayBeforeDialogue);

        if (npcDialogue != null)
        {
            npcDialogue.PlayDialogueSequence();
        }
    }

    private void LockPlayerMovement()
    {
        if (moveProvider != null)
        {
            moveProvider.enabled = false;
        }

        if (snapTurnProvider != null)
        {
            snapTurnProvider.enabled = false;
        }

        if (continuousTurnProvider != null)
        {
            continuousTurnProvider.enabled = false;
        }
    }

    private void UnlockPlayerMovement()
    {
        if (moveProvider != null)
        {
            moveProvider.enabled = true;
        }

        if (snapTurnProvider != null)
        {
            snapTurnProvider.enabled = true;
        }

        if (continuousTurnProvider != null)
        {
            continuousTurnProvider.enabled = true;
        }
    }

                public void TriggerSimulationStart()
    {
        StartCoroutine(SimulationStartSequence());
    }
}

