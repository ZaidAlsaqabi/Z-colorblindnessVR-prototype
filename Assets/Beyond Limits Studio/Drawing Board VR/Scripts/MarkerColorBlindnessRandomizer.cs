using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace BeyondLimitsStudios
{
    namespace VRInteractables
    {
        [RequireComponent(typeof(Marker))]
        [RequireComponent(typeof(XRBaseInteractable))]
        public class MarkerColorBlindnessRandomizer : MonoBehaviour
        {
            [Header("Colorblind-Friendly Colors")]
            [Tooltip("Color 1: Bright Blue - distinguishable for all colorblindness types")]
            [SerializeField] private Color color1 = new Color(0.0f, 0.5f, 1.0f, 1.0f);
            
            [Tooltip("Color 2: Bright Yellow/Orange - distinguishable for all colorblindness types")]
            [SerializeField] private Color color2 = new Color(1.0f, 0.8f, 0.0f, 1.0f);
            
            [Tooltip("Color 3: Bright Magenta/Pink - distinguishable for all colorblindness types")]
            [SerializeField] private Color color3 = new Color(1.0f, 0.0f, 0.8f, 1.0f);
            
            [Header("Settings")]
            [Tooltip("Assign color on first grab only (true) or every time marker is grabbed (false)")]
            [SerializeField] private bool assignOnceOnly = true;
            
            [Tooltip("Randomize color even if marker already has a color set")]
            [SerializeField] private bool overrideExistingColor = true;
            
            private Marker marker;
            private XRBaseInteractable interactable;
            private bool hasBeenColored = false;
            
            private void Awake()
            {
                marker = GetComponent<Marker>();
                interactable = GetComponent<XRBaseInteractable>();
                
                if (marker == null)
                {
                    enabled = false;
                    return;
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
                if (assignOnceOnly && hasBeenColored)
                {
                    return;
                }
                
                if (!overrideExistingColor && marker != null)
                {
                }
                
                Color[] colors = { color1, color2, color3 };
                Color randomColor = colors[Random.Range(0, colors.Length)];
                
                if (marker != null)
                {
                    marker.SetColor(randomColor);
                    hasBeenColored = true;
                }
            }
            
            [ContextMenu("Assign Random Colorblind-Friendly Color")]
            public void AssignRandomColor()
            {
                if (marker == null)
                {
                    marker = GetComponent<Marker>();
                }
                
                if (marker != null)
                {
                    Color[] colors = { color1, color2, color3 };
                    Color randomColor = colors[Random.Range(0, colors.Length)];
                    marker.SetColor(randomColor);
                    hasBeenColored = true;
                }
            }
            
            [ContextMenu("Reset Color Assignment")]
            public void ResetColorAssignment()
            {
                hasBeenColored = false;
            }
        }
    }
}
