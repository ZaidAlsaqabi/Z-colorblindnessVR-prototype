using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;

public class VRInitializer : MonoBehaviour
{
    [Header("VR Initialization")]
    [Tooltip("Force VR mode on start")]
    [SerializeField] private bool forceVRModeOnStart = true;
    
    [Tooltip("Maximum time to wait for XR initialization (seconds)")]
    [SerializeField] private float maxWaitTime = 5f;

    private void Awake()
    {
        if (forceVRModeOnStart)
        {
            InitializeVR();
        }
    }

    private void InitializeVR()
    {
        StartCoroutine(StartXR());
    }

    private System.Collections.IEnumerator StartXR()
    {
        var xrManager = XRGeneralSettings.Instance?.Manager;
        if (xrManager == null)
        {
            yield break;
        }

        if (!xrManager.isInitializationComplete)
        {
            yield return xrManager.InitializeLoader();
        }

        if (xrManager.activeLoader != null)
        {
            xrManager.StartSubsystems();
        }
    }

    private void OnDestroy()
    {
        StopXR();
    }

    private void StopXR()
    {
        var xrManager = XRGeneralSettings.Instance?.Manager;
        if (xrManager != null && xrManager.activeLoader != null)
        {
            xrManager.StopSubsystems();
            xrManager.DeinitializeLoader();
        }
    }

    [ContextMenu("Force VR Mode Now")]
    public void ForceVRMode()
    {
        InitializeVR();
    }
}

