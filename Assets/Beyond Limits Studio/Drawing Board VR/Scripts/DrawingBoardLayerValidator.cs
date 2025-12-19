using UnityEngine;

namespace BeyondLimitsStudios
{
    namespace VRInteractables
    {
        [RequireComponent(typeof(DrawingBoardTexture))]
        public class DrawingBoardLayerValidator : MonoBehaviour
        {
            [Header("Configuration Check")]
            [Tooltip("Enable to show validation messages in console on Start")]
            [SerializeField] private bool showDebugMessages = true;

            private void Start()
            {
                ValidateConfiguration();
            }

            public void ValidateConfiguration()
            {
                bool hasIssues = false;
                
                int expectedLayer = DrawingBoardSettings.DrawingBoardLayer;
                int actualLayer = gameObject.layer;
                
                if (actualLayer != expectedLayer)
                {
                    hasIssues = true;
                }

                CheckNormalVisionOverride(expectedLayer);

                if (ColorBlindnessManager.Instance == null)
                {
                    hasIssues = true;
                }
            }

            private void CheckNormalVisionOverride(int drawingBoardLayer)
            {
            }

            [ContextMenu("Validate Drawing Board Configuration")]
            private void ValidateFromMenu()
            {
                ValidateConfiguration();
            }

            [ContextMenu("Print Troubleshooting Guide")]
            private void PrintTroubleshootingGuide()
            {
            }
        }
    }
}
