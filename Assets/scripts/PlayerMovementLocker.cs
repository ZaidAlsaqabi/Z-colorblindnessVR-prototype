using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using System.Collections.Generic;

public class PlayerMovementLocker : MonoBehaviour
{
    [Header("Auto-Find Components")]
    [Tooltip("Auto-find locomotion components if not assigned?")]
    public bool autoFindComponents = true;
    
    [Header("Movement Providers")]
    [Tooltip("Continuous move provider to lock/unlock")]
    public ContinuousMoveProviderBase continuousMoveProvider;
    
    [Tooltip("Snap turn provider to lock/unlock")]
    public SnapTurnProviderBase snapTurnProvider;
    
    [Tooltip("Continuous turn provider to lock/unlock")]
    public ContinuousTurnProviderBase continuousTurnProvider;
    
    [Tooltip("Teleportation provider to lock/unlock")]
    public TeleportationProvider teleportationProvider;
    
    [Header("Ray Interactors (for teleport)")]
    [Tooltip("Ray interactors to disable during lock")]
    public List<XRRayInteractor> rayInteractors = new List<XRRayInteractor>();
    
    [Header("Lock Settings")]
    [Tooltip("Lock continuous movement?")]
    public bool lockContinuousMove = true;
    
    [Tooltip("Lock snap turning?")]
    public bool lockSnapTurn = true;
    
    [Tooltip("Lock continuous turning?")]
    public bool lockContinuousTurn = true;
    
    [Tooltip("Lock teleportation?")]
    public bool lockTeleportation = true;
    
    [Header("Visual Feedback")]
    [Tooltip("Show UI message when movement is locked?")]
    public bool showLockMessage = false;
    
    [Tooltip("UI text to display lock message (optional)")]
    public TMPro.TMP_Text lockMessageText;
    
    [Tooltip("Message to display when locked")]
    public string lockedMessage = "Movement Locked";
    
    [Header("Events")]
    public UnityEngine.Events.UnityEvent OnMovementLocked;
    public UnityEngine.Events.UnityEvent OnMovementUnlocked;    [Header("Status (Read-Only)")]
    [SerializeField] private bool isLocked = false;
    [SerializeField] private int lockCount = 0;
    
    private bool originalContinuousMoveEnabled;
    private bool originalSnapTurnEnabled;
    private bool originalContinuousTurnEnabled;
    private bool originalTeleportationEnabled;
    private List<bool> originalRayInteractorStates = new List<bool>();

    void Awake()
    {
        if (autoFindComponents)
        {
            FindComponents();
        }
        
        if (lockMessageText != null)
        {
            lockMessageText.gameObject.SetActive(false);
        }
    }

                void FindComponents()
    {
        GameObject xrOrigin = GameObject.Find("XR Origin");
        if (xrOrigin == null)
        {
            xrOrigin = GameObject.Find("XR Rig");
        }
        
        if (xrOrigin == null)
        {

            return;
        }
        
        GameObject locomotionSystem = GameObject.Find("Locomotion System");
        if (locomotionSystem == null)
        {
            Transform locSystem = xrOrigin.transform.Find("Locomotion System");
            if (locSystem != null)
            {
                locomotionSystem = locSystem.gameObject;
            }
        }
        
        if (locomotionSystem != null)
        {
            if (continuousMoveProvider == null)
            {
                continuousMoveProvider = locomotionSystem.GetComponentInChildren<ContinuousMoveProviderBase>();
            }
            
            if (snapTurnProvider == null)
            {
                snapTurnProvider = locomotionSystem.GetComponentInChildren<SnapTurnProviderBase>();
            }
            
            if (continuousTurnProvider == null)
            {
                continuousTurnProvider = locomotionSystem.GetComponentInChildren<ContinuousTurnProviderBase>();
            }
            
            if (teleportationProvider == null)
            {
                teleportationProvider = locomotionSystem.GetComponentInChildren<TeleportationProvider>();
            }
        }
        
        if (rayInteractors.Count == 0)
        {
            rayInteractors.AddRange(FindObjectsOfType<XRRayInteractor>());
        }}

                public void LockMovement()
    {
        lockCount++;
        
        if (isLocked)
        {
            return;
        }
        
        isLocked = true;
        
        StoreOriginalStates();
        
        if (lockContinuousMove && continuousMoveProvider != null)
        {
            continuousMoveProvider.enabled = false;
        }
        
        if (lockSnapTurn && snapTurnProvider != null)
        {
            snapTurnProvider.enabled = false;
        }
        
        if (lockContinuousTurn && continuousTurnProvider != null)
        {
            continuousTurnProvider.enabled = false;
        }
        
        if (lockTeleportation && teleportationProvider != null)
        {
            teleportationProvider.enabled = false;
        }
        
        if (lockTeleportation)
        {
            foreach (XRRayInteractor ray in rayInteractors)
            {
                if (ray != null)
                {
                    ray.enabled = false;
                }
            }
        }
        
        if (showLockMessage && lockMessageText != null)
        {
            lockMessageText.text = lockedMessage;
            lockMessageText.gameObject.SetActive(true);
        }
        
        OnMovementLocked?.Invoke();
    }

                public void UnlockMovement()
    {
        lockCount = Mathf.Max(0, lockCount - 1);
        
        if (!isLocked)
        {        }
        
        if (lockCount > 0)
        {
            return;
        }
        
        isLocked = false;
        
        RestoreOriginalStates();
        
        if (lockMessageText != null)
        {
            lockMessageText.gameObject.SetActive(false);
        }
        
        OnMovementUnlocked?.Invoke();
    }

                void StoreOriginalStates()
    {
        if (continuousMoveProvider != null)
            originalContinuousMoveEnabled = continuousMoveProvider.enabled;
        
        if (snapTurnProvider != null)
            originalSnapTurnEnabled = snapTurnProvider.enabled;
        
        if (continuousTurnProvider != null)
            originalContinuousTurnEnabled = continuousTurnProvider.enabled;
        
        if (teleportationProvider != null)
            originalTeleportationEnabled = teleportationProvider.enabled;
        
        originalRayInteractorStates.Clear();
        foreach (XRRayInteractor ray in rayInteractors)
        {
            if (ray != null)
            {
                originalRayInteractorStates.Add(ray.enabled);
            }
        }
    }

                void RestoreOriginalStates()
    {
        if (continuousMoveProvider != null)
            continuousMoveProvider.enabled = originalContinuousMoveEnabled;
        
        if (snapTurnProvider != null)
            snapTurnProvider.enabled = originalSnapTurnEnabled;
        
        if (continuousTurnProvider != null)
            continuousTurnProvider.enabled = originalContinuousTurnEnabled;
        
        if (teleportationProvider != null)
            teleportationProvider.enabled = originalTeleportationEnabled;
        
        for (int i = 0; i < rayInteractors.Count && i < originalRayInteractorStates.Count; i++)
        {
            if (rayInteractors[i] != null)
            {
                rayInteractors[i].enabled = originalRayInteractorStates[i];
            }
        }
    }

                public void ForceUnlock()
    {
        lockCount = 0;
        UnlockMovement();
    }

                public bool IsMovementLocked()
    {
        return isLocked;
    }

                public int GetLockCount()
    {
        return lockCount;
    }

    [ContextMenu("Lock Movement")]
    void LockMovementContextMenu()
    {
        LockMovement();
    }
    
    [ContextMenu("Unlock Movement")]
    void UnlockMovementContextMenu()
    {
        UnlockMovement();
    }
    
    [ContextMenu("Force Unlock")]
    void ForceUnlockContextMenu()
    {
        ForceUnlock();
    }
}

