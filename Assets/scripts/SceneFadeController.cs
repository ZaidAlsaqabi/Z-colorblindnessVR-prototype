using UnityEngine;
using System.Collections;

public class SceneFadeController : MonoBehaviour
{
    [Header("Auto Fade In Settings")]
    [Tooltip("Automatically fade in when this scene starts?")]
    public bool fadeInOnStart = true;
    
    [Tooltip("Delay before starting fade in (seconds)")]
    public float fadeInDelay = 0.1f;
    
    [Header("Manual Fade Manager Setup")]
    [Tooltip("If no SceneFadeManager exists, create one automatically?")]
    public bool autoCreateFadeManager = true;
    
    void Start()
    {
        if (fadeInOnStart)
        {
            StartCoroutine(FadeInOnSceneStart());
        }
    }
    
    IEnumerator FadeInOnSceneStart()
    {
        if (SceneFadeManager.Instance == null && autoCreateFadeManager)
        {
            GameObject fadeManagerObj = new GameObject("SceneFadeManager");
            fadeManagerObj.AddComponent<SceneFadeManager>();

            yield return null;
        }
        
        if (SceneFadeManager.Instance == null)
        {

            yield break;
        }
        
        SceneFadeManager.Instance.SetFadeVisible();
        
        if (fadeInDelay > 0)
        {
            yield return new WaitForSecondsRealtime(fadeInDelay);
        }
        
        yield return SceneFadeManager.Instance.FadeIn();
    }
    
                public void FadeOut()
    {
        if (SceneFadeManager.Instance != null)
        {
            StartCoroutine(SceneFadeManager.Instance.FadeOut());
        }
    }
    
                public void FadeIn()
    {
        if (SceneFadeManager.Instance != null)
        {
            StartCoroutine(SceneFadeManager.Instance.FadeIn());
        }
    }
}

