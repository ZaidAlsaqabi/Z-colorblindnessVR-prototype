using UnityEngine;
using UnityEngine.Rendering.Universal;
using System.Reflection;

namespace BeyondLimitsStudios
{
    namespace VRInteractables
    {
        [RequireComponent(typeof(DrawingBoardTexture))]
        public class DrawingBoardDiagnostics : MonoBehaviour
        {
            [Header("Auto-Check on Start")]
            [SerializeField] private bool runDiagnosticsOnStart = true;
            
            [Header("Found Issues")]
            [SerializeField] private string[] detectedIssues = new string[0];

            private void Start()
            {
                if (runDiagnosticsOnStart)
                {
                    RunFullDiagnostics();
                }
            }

            [ContextMenu("Run Full Diagnostics")]
            public void RunFullDiagnostics()
            {
                System.Collections.Generic.List<string> issues = new System.Collections.Generic.List<string>();

                CheckDrawingBoardLayer(ref issues);
                CheckCameraRenderer(ref issues);
                CheckColorBlindnessManager(ref issues);
                CheckNormalVisionOverride(ref issues);

                if (issues.Count > 0)
                {
                    detectedIssues = issues.ToArray();
                }
            }

            private void CheckDrawingBoardLayer(ref System.Collections.Generic.List<string> issues)
            {
                int expectedLayer = DrawingBoardSettings.DrawingBoardLayer;
                int actualLayer = gameObject.layer;

                if (actualLayer != expectedLayer)
                {
                    string issue = $"Drawing board is on wrong layer (Layer {actualLayer} instead of {expectedLayer})";
                    issues.Add(issue);
                }
            }

            private void CheckCameraRenderer(ref System.Collections.Generic.List<string> issues)
            {
                Camera mainCam = Camera.main;
                if (mainCam == null)
                {
                    return;
                }
                
                int drawingBoardLayer = gameObject.layer;
                bool cameraSeesBoard = (mainCam.cullingMask & (1 << drawingBoardLayer)) != 0;
                
                if (!cameraSeesBoard)
                {
                    string issue = "Camera culling mask doesn't include drawing board layer";
                    issues.Add(issue);
                }

                var cameraData = mainCam.GetUniversalAdditionalCameraData();
                if (cameraData != null)
                {
                    try
                    {
                        var rendererDataList = cameraData.scriptableRenderer?.GetType()
                            .GetProperty("rendererFeatures", BindingFlags.NonPublic | BindingFlags.Instance)
                            ?.GetValue(cameraData.scriptableRenderer);
                    }
                    catch (System.Exception e)
                    {
                    }
                }
            }

            private void CheckColorBlindnessManager(ref System.Collections.Generic.List<string> issues)
            {
                if (ColorBlindnessManager.Instance == null)
                {
                    string issue = "ColorBlindnessManager not found in scene";
                    issues.Add(issue);
                    return;
                }

                if (ColorBlindnessManager.Instance.filterIntensity <= 0.01f && 
                    ColorBlindnessManager.Instance.currentFilter != ColorBlindnessManager.FilterType.Normal)
                {
                }
            }

            private void CheckNormalVisionOverride(ref System.Collections.Generic.List<string> issues)
            {
            }

            [ContextMenu("Print Current Layer Mask Info")]
            public void PrintLayerMaskInfo()
            {
            }

            [ContextMenu("Force Update Drawing Board Layer")]
            public void ForceUpdateLayer()
            {
                int targetLayer = DrawingBoardSettings.DrawingBoardLayer;
                gameObject.layer = targetLayer;
            }
        }
    }
}
