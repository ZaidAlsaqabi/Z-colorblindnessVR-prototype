using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class SceneFadeManager : MonoBehaviour
{
    public static SceneFadeManager Instance { get; private set; }
    
    [Header("Fade Settings")]
    [Tooltip("Duration of fade out effect (seconds)")]
    public float fadeOutDuration = 1f;
    
    [Tooltip("Duration of fade in effect (seconds)")]
    public float fadeInDuration = 1f;
    
    [Tooltip("Color to fade to/from (usually black)")]
    public Color fadeColor = Color.black;
    
    [Header("Auto-Setup")]
    [Tooltip("Automatically create fade canvas if none exists?")]
    public bool autoCreateCanvas = true;
    
    private Canvas fadeCanvas;
    private Image fadeImage;
    private CanvasGroup canvasGroup;
    
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        SetupFadeCanvas();
    }

    void OnEnable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        if (fadeCanvas != null && fadeCanvas.renderMode == RenderMode.ScreenSpaceCamera)
        {
            Camera vrCamera = FindVRCamera();
            if (vrCamera != null && fadeCanvas.worldCamera != vrCamera)
            {
                fadeCanvas.worldCamera = vrCamera;
            }
        }
    }
    
    void SetupFadeCanvas()
    {
        fadeCanvas = GetComponentInChildren<Canvas>();
        
        if (fadeCanvas == null && autoCreateCanvas)
        {
            Camera vrCamera = FindVRCamera();
            
            GameObject canvasObj = new GameObject("FadeCanvas");
            canvasObj.transform.SetParent(transform);
            
            fadeCanvas = canvasObj.AddComponent<Canvas>();
            
            if (vrCamera != null)
            {
                fadeCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                fadeCanvas.worldCamera = vrCamera;
                fadeCanvas.planeDistance = 0.05f;
                fadeCanvas.sortingOrder = 9999;
            }
            else
            {
                fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                fadeCanvas.sortingOrder = 9999;
            }
            
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            scaler.referencePixelsPerUnit = 100f;
            
            canvasObj.AddComponent<GraphicRaycaster>();
            
            GameObject imageObj = new GameObject("FadeImage");
            imageObj.transform.SetParent(canvasObj.transform);
            
            fadeImage = imageObj.AddComponent<Image>();
            fadeImage.color = fadeColor;
            
            RectTransform rect = fadeImage.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = new Vector2(100, 100);
            rect.anchoredPosition = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
            
            canvasGroup = imageObj.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
        }
        else if (fadeCanvas != null)
        {
            Camera vrCamera = FindVRCamera();
            if (vrCamera != null && fadeCanvas.renderMode != RenderMode.ScreenSpaceCamera)
            {
                fadeCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                fadeCanvas.worldCamera = vrCamera;
                fadeCanvas.planeDistance = 0.05f;
            }
            
            fadeImage = fadeCanvas.GetComponentInChildren<Image>();
            canvasGroup = fadeImage?.GetComponent<CanvasGroup>();
            
            if (canvasGroup == null && fadeImage != null)
            {
                canvasGroup = fadeImage.gameObject.AddComponent<CanvasGroup>();
            }
            
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
            }
        }
    }
    
    Camera FindVRCamera()
    {
        GameObject xrOrigin = GameObject.Find("XR Origin");
        if (xrOrigin == null)
        {
            xrOrigin = GameObject.Find("XR Rig");
        }
        
        if (xrOrigin != null)
        {
            Camera cam = xrOrigin.GetComponentInChildren<Camera>();
            if (cam != null)
            {
                return cam;
            }
        }
        
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            return mainCam;
        }

        return null;
    }
    
    public IEnumerator FadeOut()
    {
        if (canvasGroup == null)
        {
            yield break;
        }
        
        canvasGroup.blocksRaycasts = true;
        float elapsed = 0f;
        
        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Clamp01(elapsed / fadeOutDuration);
            yield return null;
        }
        
        canvasGroup.alpha = 1f;
    }
    
    public IEnumerator FadeIn()
    {
        if (canvasGroup == null)
        {
            yield break;
        }
        
        canvasGroup.alpha = 1f;
        float elapsed = 0f;
        
        while (elapsed < fadeInDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = 1f - Mathf.Clamp01(elapsed / fadeInDuration);
            yield return null;
        }
        
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
    }
    
    public void SetFadeVisible()
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
            canvasGroup.blocksRaycasts = true;
        }
    }
    
    public void SetFadeInvisible()
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
        }
    }
}
