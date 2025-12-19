using System.Collections;
using UnityEngine;
using UnityEngine.XR;

public class MenuToggle : MonoBehaviour
{
    [Header("Menu to Toggle")]
    [Tooltip("Drag your Canvas/Menu GameObject here")]
    public GameObject menuCanvas;

    [Header("Fade Settings")]
    [Tooltip("How fast the menu fades in/out")]
    [Range(0.1f, 1f)]
    public float fadeDuration = 0.25f;

    [Header("Optional Audio")]
    public AudioSource audioSource;
    public AudioClip openSound;
    public AudioClip closeSound;

    private CanvasGroup canvasGroup;
    private bool isMenuOpen = false;
    private bool isAnimating = false;
    private bool buttonWasPressed = false;

    private InputDevice leftController;
    private bool leftControllerFound = false;

    void Start()
    {
        if (menuCanvas != null)
        {
            canvasGroup = menuCanvas.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = menuCanvas.AddComponent<CanvasGroup>();
            }

            canvasGroup.alpha = 0f;
            menuCanvas.SetActive(false);
            isMenuOpen = false;

        }
        else
        {

        }
    }

    void Update()
    {
        if (!leftControllerFound)
        {
            TryFindLeftController();
        }

        if (leftControllerFound && !isAnimating)
        {
            bool buttonPressed = false;
            
            if (leftController.TryGetFeatureValue(CommonUsages.primaryButton, out buttonPressed))
            {
                if (buttonPressed && !buttonWasPressed)
                {

                    ToggleMenu();
                }
                buttonWasPressed = buttonPressed;
            }
        }
    }

    void TryFindLeftController()
    {
        var leftHandDevices = new System.Collections.Generic.List<InputDevice>();
        InputDevices.GetDevicesAtXRNode(XRNode.LeftHand, leftHandDevices);

        if (leftHandDevices.Count > 0)
        {
            leftController = leftHandDevices[0];
            leftControllerFound = true;

        }
    }

    public void ToggleMenu()
    {
        if (menuCanvas == null || isAnimating) return;

        if (isMenuOpen)
        {
            StartCoroutine(FadeOut());
        }
        else
        {
            StartCoroutine(FadeIn());
        }
    }

    IEnumerator FadeIn()
    {
        isAnimating = true;
        isMenuOpen = true;

        if (audioSource != null && openSound != null)
            audioSource.PlayOneShot(openSound);

        menuCanvas.SetActive(true);
        canvasGroup.alpha = 0f;

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / fadeDuration);
            yield return null;
        }

        canvasGroup.alpha = 1f;
        isAnimating = false;

    }

    IEnumerator FadeOut()
    {
        isAnimating = true;

        if (audioSource != null && closeSound != null)
            audioSource.PlayOneShot(closeSound);

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
            yield return null;
        }

        canvasGroup.alpha = 0f;
        menuCanvas.SetActive(false);
        isMenuOpen = false;
        isAnimating = false;

    }

    public void OpenMenu()
    {
        if (!isMenuOpen && !isAnimating)
            StartCoroutine(FadeIn());
    }

    public void CloseMenu()
    {
        if (isMenuOpen && !isAnimating)
            StartCoroutine(FadeOut());
    }
}
