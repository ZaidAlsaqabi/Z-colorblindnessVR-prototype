using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace BeyondLimitsStudios
{
    namespace VRInteractables
    {
        public class ResetColorBlindnessButton : MonoBehaviour
        {
            [Header("References")]
            [Tooltip("The drawing board GameObjects to check interaction with (GameObjects with DrawingBoardTexture component)")]
            [SerializeField] private GameObject[] drawingBoards;
            
            [Tooltip("The button UI component - required for click functionality")]
            [SerializeField] private Button button;
            
            [Tooltip("The panel/GameObject to show (usually the button or a panel containing the button)")]
            [SerializeField] private GameObject panelToShow;
            
            [Header("Settings")]
            [Tooltip("Duration of the fade-in animation (seconds)")]
            [SerializeField] private float fadeInDuration = 1f;
            
            [Tooltip("Optional delay before starting the fade-in (seconds)")]
            [SerializeField] private float startDelay = 0.2f;
            
            [Header("Audio & Scene Transition")]
            [Tooltip("Audio clip name to play from AudioManager when button is clicked")]
            [SerializeField] private string audioClipName = "";
            
            [Tooltip("Scene name to load after audio finishes (e.g., 'showroom')")]
            [SerializeField] private string showroomSceneName = "showroom";
            
            [Tooltip("Use SceneTransitionManager for fade transition? (if null, loads instantly)")]
            [SerializeField] private SceneTransitionManager transitionManager;
            
            [Tooltip("Delay after audio finishes before switching scene (seconds)")]
            [Range(0f, 3f)]
            [SerializeField] private float sceneSwitchDelay = 0.5f;
            
            private bool buttonHasBeenShown = false;
            
            private XRBaseInteractable vrInteractable;
            private DrawingBoardTexture[] drawingBoardTextures;
            private CanvasGroup canvasGroup;
            
            private void Awake()
            {
                if (transitionManager == null)
                {
                    transitionManager = FindObjectOfType<SceneTransitionManager>();
                }
                
                if (button != null)
                {
                    vrInteractable = button.GetComponent<XRBaseInteractable>();
                }
                
                if (panelToShow == null)
                {
                    if (button != null)
                    {
                        panelToShow = button.gameObject;
                    }
                }
                
                if (panelToShow != null)
                {
                    canvasGroup = panelToShow.GetComponent<CanvasGroup>();
                    if (canvasGroup == null)
                    {
                        canvasGroup = panelToShow.AddComponent<CanvasGroup>();
                    }
                }
                
                if (drawingBoards == null || drawingBoards.Length == 0)
                {
                    DrawingBoardTexture[] foundBoards = FindObjectsOfType<DrawingBoardTexture>();
                    if (foundBoards != null && foundBoards.Length > 0)
                    {
                        drawingBoards = new GameObject[foundBoards.Length];
                        drawingBoardTextures = foundBoards;
                        for (int i = 0; i < foundBoards.Length; i++)
                        {
                            drawingBoards[i] = foundBoards[i].gameObject;
                        }
                    }
                }
                else
                {
                    drawingBoardTextures = new DrawingBoardTexture[drawingBoards.Length];
                    for (int i = 0; i < drawingBoards.Length; i++)
                    {
                        if (drawingBoards[i] != null)
                        {
                            drawingBoardTextures[i] = drawingBoards[i].GetComponent<DrawingBoardTexture>();
                        }
                    }
                }
                
                if (button != null)
                {
                    button.onClick.AddListener(OnButtonClicked);
                }
                
                if (vrInteractable != null)
                {
                    vrInteractable.selectEntered.AddListener(OnButtonPoked);
                }
            }
            
            private void Start()
            {
                if (panelToShow != null && canvasGroup != null)
                {
                    panelToShow.SetActive(true);
                    canvasGroup.alpha = 0f;
                    canvasGroup.interactable = false;
                    canvasGroup.blocksRaycasts = false;
                }
                
                if (drawingBoardTextures == null || drawingBoardTextures.Length == 0)
                {
                    enabled = false;
                }
            }
            
            private void Update()
            {
                if (buttonHasBeenShown)
                {
                    return;
                }
                
                bool isCurrentlyDrawing = CheckIfDrawingOnBoard();
                
                if (isCurrentlyDrawing)
                {
                    StartCoroutine(ShowButtonAfterDelay());
                    buttonHasBeenShown = true;
                }
            }
            
            private System.Collections.IEnumerator ShowButtonAfterDelay()
            {
                if (startDelay > 0)
                {
                    yield return new WaitForSeconds(startDelay);
                }
                
                if (panelToShow != null && canvasGroup != null)
                {
                    float elapsedTime = 0f;
                    
                    while (elapsedTime < fadeInDuration)
                    {
                        elapsedTime += Time.deltaTime;
                        float alpha = Mathf.Clamp01(elapsedTime / fadeInDuration);
                        canvasGroup.alpha = alpha;
                        yield return null;
                    }
                    
                    canvasGroup.alpha = 1f;
                    canvasGroup.interactable = true;
                    canvasGroup.blocksRaycasts = true;
                }
            }
            
            private bool CheckIfDrawingOnBoard()
            {
                if (drawingBoardTextures == null || drawingBoardTextures.Length == 0)
                {
                    return false;
                }
                
                for (int i = 0; i < drawingBoardTextures.Length; i++)
                {
                    DrawingBoardTexture board = drawingBoardTextures[i];
                    
                    if (board == null)
                        continue;
                    
                    if (!board.IsDrawingEnabled())
                        continue;
                    
                    bool hasActiveDrawings = board.HasActiveDrawings();
                    
                    if (hasActiveDrawings)
                    {
                        return true;
                    }
                }
                
                return false;
            }
            
            private void OnButtonClicked()
            {
                ResetToNormalVision();
            }
            
            private void OnButtonPoked(SelectEnterEventArgs args)
            {
                ResetToNormalVision();
            }
            
            private void ResetToNormalVision()
            {
                if (ColorBlindnessManager.Instance == null)
                {
                    ColorBlindnessManager manager = FindObjectOfType<ColorBlindnessManager>();
                    if (manager == null)
                    {
                        return;
                    }
                }
                
                ColorBlindnessManager.Instance.SetFilter(ColorBlindnessManager.FilterType.Normal);
                ColorBlindnessManager.Instance.filterIntensity = 0f;
                
                if (ColorBlindnessManager.Instance.currentFilter != ColorBlindnessManager.FilterType.Normal)
                {
                    ColorBlindnessManager.Instance.currentFilter = ColorBlindnessManager.FilterType.Normal;
                }
                
                StartCoroutine(PlayAudioAndSwitchScene());
            }
            
            private System.Collections.IEnumerator PlayAudioAndSwitchScene()
            {
                if (!string.IsNullOrEmpty(audioClipName))
                {
                    if (AudioManager.instance != null)
                    {
                        AudioManager.instance.Play(audioClipName);
                        
                        float audioDuration = GetAudioClipDuration(audioClipName);
                        
                        if (audioDuration > 0f)
                        {
                            yield return new WaitForSeconds(audioDuration);
                        }
                        else
                        {
                            yield return new WaitForSeconds(3f);
                        }
                    }
                }
                
                if (sceneSwitchDelay > 0f)
                {
                    yield return new WaitForSeconds(sceneSwitchDelay);
                }
                
                LoadShowroomScene();
            }
            
            private float GetAudioClipDuration(string clipName)
            {
                if (AudioManager.instance == null)
                    return 0f;
                
                var sound = System.Array.Find(AudioManager.instance.sounds, s => s != null && s.name == clipName);
                if (sound != null && sound.clip != null)
                {
                    return sound.clip.length;
                }
                
                return 0f;
            }
            
            private void LoadShowroomScene()
            {
                if (string.IsNullOrEmpty(showroomSceneName))
                {
                    return;
                }
                
                if (transitionManager == null)
                {
                    transitionManager = FindObjectOfType<SceneTransitionManager>();
                }
                
                int sceneIndex = GetSceneIndex(showroomSceneName);
                if (sceneIndex == -1)
                {
                    return;
                }
                
                if (transitionManager != null && transitionManager.fadeScreen != null)
                {
                    transitionManager.GoToScene(sceneIndex);
                }
                else
                {
                    SceneManager.LoadScene(sceneIndex);
                }
            }
            
            private int GetSceneIndex(string sceneName)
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
            
            private void OnDestroy()
            {
                if (button != null)
                {
                    button.onClick.RemoveListener(OnButtonClicked);
                }
                
                if (vrInteractable != null)
                {
                    vrInteractable.selectEntered.RemoveListener(OnButtonPoked);
                }
            }
            
            [ContextMenu("Show Button Now (Instant)")]
            public void ShowButton()
            {
                if (panelToShow != null && canvasGroup != null)
                {
                    panelToShow.SetActive(true);
                    canvasGroup.alpha = 1f;
                    canvasGroup.interactable = true;
                    canvasGroup.blocksRaycasts = true;
                    buttonHasBeenShown = true;
                }
            }
            
            [ContextMenu("Show Button Now (With Fade)")]
            public void ShowButtonWithFade()
            {
                if (!buttonHasBeenShown)
                {
                    StartCoroutine(ShowButtonAfterDelay());
                    buttonHasBeenShown = true;
                }
            }
            
            [ContextMenu("Reset to Normal Vision")]
            public void TestReset()
            {
                ResetToNormalVision();
            }
            
            [ContextMenu("Reset Button State")]
            public void ResetButtonState()
            {
                buttonHasBeenShown = false;
                if (panelToShow != null && canvasGroup != null)
                {
                    canvasGroup.alpha = 0f;
                    canvasGroup.interactable = false;
                    canvasGroup.blocksRaycasts = false;
                }
            }
        }
    }
}
