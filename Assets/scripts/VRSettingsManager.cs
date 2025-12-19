using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

public class VRSettingsManager : MonoBehaviour
{
    [Header("Locomotion Providers (Auto-found if empty)")]
    [SerializeField] private ActionBasedContinuousTurnProvider continuousTurnProvider;
    [SerializeField] private ActionBasedSnapTurnProvider snapTurnProvider;
    [SerializeField] private ActionBasedContinuousMoveProvider moveProvider;

    [Header("Turn Settings")]
    [Range(10f, 180f)]
    public float continuousTurnSpeed = 60f;
    [Range(15f, 90f)]
    public float snapTurnAngle = 45f;

    [Header("Movement Settings")]
    [Range(0.5f, 5f)]
    public float moveSpeed = 2f;

    void Start()
    {
        FindProviders();
        ApplySpeedSettings();
    }
    
    void FindProviders()
    {
        if (continuousTurnProvider == null)
            continuousTurnProvider = FindObjectOfType<ActionBasedContinuousTurnProvider>(true);
        if (snapTurnProvider == null)
            snapTurnProvider = FindObjectOfType<ActionBasedSnapTurnProvider>(true);
        if (moveProvider == null)
            moveProvider = FindObjectOfType<ActionBasedContinuousMoveProvider>(true);
            }

    void ApplySpeedSettings()
    {
            if (continuousTurnProvider != null)
            continuousTurnProvider.turnSpeed = continuousTurnSpeed;
        
            if (snapTurnProvider != null)
            snapTurnProvider.turnAmount = snapTurnAngle;
        
        if (moveProvider != null)
            moveProvider.moveSpeed = moveSpeed;
                }
                    
    public void SetTurnSpeed(float speed)
    {
        continuousTurnSpeed = speed;
        if (continuousTurnProvider != null)
            continuousTurnProvider.turnSpeed = speed;
    }

    public void SetMoveSpeed(float speed)
    {
        moveSpeed = speed;
        if (moveProvider != null)
            moveProvider.moveSpeed = speed;
    }
        }
