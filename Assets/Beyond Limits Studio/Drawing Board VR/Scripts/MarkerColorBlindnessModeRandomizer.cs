using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace BeyondLimitsStudios
{
    namespace VRInteractables
    {
        public class MarkerColorBlindnessModeRandomizer : MonoBehaviour
        {
            [Header("Settings")]
            [Tooltip("Change mode on first grab only (true) or every time marker is grabbed (false)")]
            [SerializeField] private bool changeOnceOnly = true;
            
            [Tooltip("Set filter intensity when changing mode (0 = no effect, 1 = full effect)")]
            [Range(0f, 1f)]
            [SerializeField] private float filterIntensity = 1f;
            
            private XRBaseInteractable interactable;
            private XRGrabInteractable grabInteractable;
            private bool hasChangedMode = false;
            
            private readonly ColorBlindnessManager.FilterType[] availableModes = 
            {
                ColorBlindnessManager.FilterType.Protanopia,
                ColorBlindnessManager.FilterType.Deuteranopia,
                ColorBlindnessManager.FilterType.Tritanopia
            };
            
            private void Awake()
            {
                interactable = GetComponent<XRBaseInteractable>();
                
                if (interactable == null)
                {
                    grabInteractable = GetComponent<XRGrabInteractable>();
                    if (grabInteractable != null)
                    {
                        interactable = grabInteractable;
                    }
                }
                
                if (interactable == null)
                {
                    enabled = false;
                    return;
                }
            }
            
            private void OnEnable()
            {
                if (interactable != null)
                {
                    interactable.selectEntered.AddListener(OnMarkerGrabbed);
                }
            }
            
            private void OnDisable()
            {
                if (interactable != null)
                {
                    interactable.selectEntered.RemoveListener(OnMarkerGrabbed);
                }
            }
            
            private void OnMarkerGrabbed(SelectEnterEventArgs args)
            {
                if (changeOnceOnly && hasChangedMode)
                {
                    return;
                }
                
                if (ColorBlindnessManager.Instance == null)
                {
                    return;
                }
                
                ColorBlindnessManager.FilterType randomMode = availableModes[Random.Range(0, availableModes.Length)];
                
                ColorBlindnessManager.Instance.SetFilter(randomMode);
                ColorBlindnessManager.Instance.filterIntensity = filterIntensity;
                
                hasChangedMode = true;
            }
            
            private string GetModeName(ColorBlindnessManager.FilterType mode)
            {
                switch (mode)
                {
                    case ColorBlindnessManager.FilterType.Normal:
                        return "Normal Vision";
                    case ColorBlindnessManager.FilterType.Protanopia:
                        return "Protanopia (Red-Blind)";
                    case ColorBlindnessManager.FilterType.Deuteranopia:
                        return "Deuteranopia (Green-Blind)";
                    case ColorBlindnessManager.FilterType.Tritanopia:
                        return "Tritanopia (Blue-Blind)";
                    default:
                        return mode.ToString();
                }
            }
            
            [ContextMenu("Randomize Colorblindness Mode Now")]
            public void RandomizeModeNow()
            {
                if (ColorBlindnessManager.Instance == null)
                {
                    return;
                }
                
                ColorBlindnessManager.FilterType randomMode = availableModes[Random.Range(0, availableModes.Length)];
                ColorBlindnessManager.Instance.SetFilter(randomMode);
                ColorBlindnessManager.Instance.filterIntensity = filterIntensity;
            }
            
            [ContextMenu("Reset Mode Change Flag")]
            public void ResetModeChange()
            {
                hasChangedMode = false;
            }
        }
    }
}
