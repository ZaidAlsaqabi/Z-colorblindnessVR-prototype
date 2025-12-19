using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;

[RequireComponent(typeof(XRBaseInteractable))]
public class PushButtonSceneLoader : MonoBehaviour
{
    [Header("Scene Settings")]
    [Tooltip("Name of the scene to load when button is fully pressed")]
    public string sceneToLoad = "Shop area";
    
    [Tooltip("Load scene asynchronously? (Recommended for smooth transition)")]
    public bool loadAsync = true;
    
    [Header("Press Detection")]
    [Tooltip("If using a physical button (e.g., XRPushButton), detect when fully pressed")]
    public bool useThresholdDetection = true;
    
    [Tooltip("Threshold for considering button 'fully pressed' (0.0 to 1.0)")]
    [Range(0f, 1f)]
    public float pressThreshold = 0.95f;
    
    [Header("Optional: Cooldown")]
    [Tooltip("Prevent accidental double-presses (seconds)")]
    public float cooldownTime = 0.5f;
    
    [Header("Feedback")]
    [Tooltip("Play sound when button triggers scene load?")]
    public AudioSource buttonSound;
    
    [Header("Fade Transition (Using Existing System)")]
    [Tooltip("Reference to SceneTransitionManager (auto-finds if null)")]
    public SceneTransitionManager transitionManager;
    
    [Tooltip("Additional delay before starting scene load (after fade out)")]
    public float additionalDelay = 0.3f;
    
    private XRBaseInteractable interactable;
    private bool hasTriggered = false;
    private float lastTriggerTime = -999f;
    
    void Awake()
    {
        interactable = GetComponent<XRBaseInteractable>();
        
        if (interactable != null)
        {
            interactable.selectEntered.AddListener(OnButtonPressed);
        }
        
        if (transitionManager == null)
        {
            transitionManager = FindObjectOfType<SceneTransitionManager>();
        }
    }
    
    void OnDestroy()
    {
        if (interactable != null)
        {
            interactable.selectEntered.RemoveListener(OnButtonPressed);
        }
    }
    
    void OnButtonPressed(SelectEnterEventArgs args)
    {
        if (Time.time - lastTriggerTime < cooldownTime)
        {
            return;
        }
        
        if (!hasTriggered)
        {
            hasTriggered = true;
            lastTriggerTime = Time.time;

            if (buttonSound != null)
            {
                buttonSound.Play();
            }
            
            LoadScene();
        }
    }
    
    void LoadScene()
    {
        int sceneIndex = GetSceneIndex(sceneToLoad);
        if (sceneIndex == -1)
        {
            return;
        }
        
        if (transitionManager != null)
        {
            if (loadAsync)
            {
                StartCoroutine(LoadSceneWithTransitionAsync(sceneIndex));
            }
            else
            {
                StartCoroutine(LoadSceneWithTransition(sceneIndex));
            }
        }
        else
        {
            SceneManager.LoadScene(sceneIndex);
        }
    }
    
    System.Collections.IEnumerator LoadSceneWithTransitionAsync(int sceneIndex)
    {
        transitionManager.fadeScreen.FadeOut();
        
        float totalWaitTime = transitionManager.fadeScreen.fadeDuration + additionalDelay;
        yield return new WaitForSeconds(totalWaitTime);
        
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneIndex);
        
        asyncLoad.allowSceneActivation = false;
        
        while (asyncLoad.progress < 0.9f)
        {
            yield return null;
        }
        
        yield return new WaitForSeconds(0.1f);
        
        asyncLoad.allowSceneActivation = true;
        
        while (!asyncLoad.isDone)
        {
            yield return null;
        }
    }
    
    System.Collections.IEnumerator LoadSceneWithTransition(int sceneIndex)
    {
        transitionManager.fadeScreen.FadeOut();
        
        float totalWaitTime = transitionManager.fadeScreen.fadeDuration + additionalDelay;
        yield return new WaitForSeconds(totalWaitTime);
        
        SceneManager.LoadScene(sceneIndex);
    }
    
    int GetSceneIndex(string sceneName)
    {
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string scenePath = SceneUtility.GetScenePathByBuildIndex(i);
            string sceneNameFromPath = System.IO.Path.GetFileNameWithoutExtension(scenePath);
            
            if (sceneNameFromPath == sceneName)
            {
                return i;
            }
        }
        return -1;
    }
    
    [ContextMenu("Test Button Press")]
    void TestButtonPress()
    {
        hasTriggered = false;
        OnButtonPressed(null);
    }
}
