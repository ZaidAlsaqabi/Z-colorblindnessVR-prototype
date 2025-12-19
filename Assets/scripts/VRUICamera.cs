using UnityEngine;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(Camera))]
public class VRUICamera : MonoBehaviour
{
    [Header("Setup")]
    [Tooltip("Auto-setup this camera as a UI overlay on Start?")]
    public bool autoSetup = true;
    
    [Tooltip("The main VR camera (will be auto-found if not assigned)")]
    public Camera mainCamera;
    
    [Tooltip("Layer mask for UI elements (default: UI layer only)")]
    public LayerMask uiLayerMask = 1 << 5;
    
    [Header("Camera Settings")]
    [Tooltip("Clear flags for this camera")]
    public CameraClearFlags clearFlags = CameraClearFlags.Depth;
    
    [Tooltip("Camera depth (higher = renders later)")]
    public int cameraDepth = 10;    private Camera uiCamera;
    private UniversalAdditionalCameraData uiCameraData;

    void Start()
    {
        if (autoSetup)
        {
            SetupUICamera();
        }
    }

                public void SetupUICamera()
    {
        uiCamera = GetComponent<Camera>();
        
        if (uiCamera == null)
        {

            return;
        }
        
        if (mainCamera == null)
        {
            mainCamera = FindMainVRCamera();
        }
        
        if (mainCamera == null)
        {

            return;
        }
        
        uiCameraData = uiCamera.GetUniversalAdditionalCameraData();
        
        if (uiCameraData == null)
        {

            return;
        }
        
        uiCameraData.renderType = CameraRenderType.Overlay;
        
        var mainCameraData = mainCamera.GetUniversalAdditionalCameraData();
        if (mainCameraData != null)
        {
            if (!mainCameraData.cameraStack.Contains(uiCamera))
            {
                mainCameraData.cameraStack.Add(uiCamera);
            }
        }
        else
        {

            return;
        }
        
        uiCamera.clearFlags = clearFlags;
        uiCamera.cullingMask = uiLayerMask;
        uiCamera.depth = cameraDepth;
        
        transform.position = mainCamera.transform.position;
        transform.rotation = mainCamera.transform.rotation;
        transform.SetParent(mainCamera.transform);
    }

    Camera FindMainVRCamera()
    {
        Camera main = Camera.main;
        if (main != null)
            return main;
        
        GameObject xrOrigin = GameObject.Find("XR Origin");
        if (xrOrigin == null)
            xrOrigin = GameObject.Find("XR Rig");
        
        if (xrOrigin != null)
        {
            Camera cam = xrOrigin.GetComponentInChildren<Camera>();
            if (cam != null)
                return cam;
        }
        
        Camera[] allCameras = FindObjectsOfType<Camera>();
        foreach (Camera cam in allCameras)
        {
            if (cam.enabled && cam.gameObject.activeInHierarchy && cam != uiCamera)
                return cam;
        }
        
        return null;
    }

    int GetFirstSetLayer(LayerMask mask)
    {
        for (int i = 0; i < 32; i++)
        {
            if ((mask.value & (1 << i)) != 0)
                return i;
        }
        return 0;
    }

    void LateUpdate()
    {
        if (mainCamera != null && uiCamera != null && transform.parent != mainCamera.transform)
        {
            transform.position = mainCamera.transform.position;
            transform.rotation = mainCamera.transform.rotation;
        }
    }

    [ContextMenu("Setup UI Camera")]
    void SetupUICameraContextMenu()
    {
        SetupUICamera();
    }
    
    [ContextMenu("Remove from Camera Stack")]
    void RemoveFromCameraStack()
    {
        if (mainCamera != null && uiCamera != null)
        {
            var mainCameraData = mainCamera.GetUniversalAdditionalCameraData();
            if (mainCameraData != null && mainCameraData.cameraStack.Contains(uiCamera))
            {
                mainCameraData.cameraStack.Remove(uiCamera);

            }
        }
    }
}

