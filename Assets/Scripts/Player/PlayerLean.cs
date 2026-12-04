using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerLean : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private InputActionReference leanLeftAction;
    [SerializeField] private InputActionReference leanRightAction;

    [Header("References")]
    [SerializeField] private Transform leanPivot;
    [SerializeField] private LayerMask wallLayers = ~0;

    [Header("Lean Settings")]
    [SerializeField] private float leanAngle = 15f;
    [SerializeField] private float leanOffset = 0.45f;
    [SerializeField] private float leanDropY = 0.05f;
    [SerializeField] private float leanSpeed = 10f;
    [SerializeField] private float wallCheckRadius = 0.2f;

    private Vector3 baseLocalPos;
    private float currentLean;

    private void Awake()
    {
        if (leanPivot != null)
        {
            baseLocalPos = leanPivot.localPosition;
        }
    }

    private void OnEnable()
    {
        if (leanLeftAction != null)
            leanLeftAction.action.Enable();

        if (leanRightAction != null)
            leanRightAction.action.Enable();
    }

    private void OnDisable()
    {
        if (leanLeftAction != null)
            leanLeftAction.action.Disable();

        if (leanRightAction != null)
            leanRightAction.action.Disable();
    }

    private void Update()
    {
        if (leanPivot == null) return;

        float targetDir = ReadLeanInput();
        float targetLean = CalculateSafeLean(targetDir);

        currentLean = Mathf.Lerp(currentLean, targetLean, leanSpeed * Time.deltaTime);

        Vector3 offset = new Vector3(currentLean * leanOffset, -Mathf.Abs(currentLean) * leanDropY, 0f);
        leanPivot.localPosition = baseLocalPos + offset;
        leanPivot.localRotation = Quaternion.Euler(0f, 0f, -currentLean * leanAngle);
    }

    private float ReadLeanInput()
    {
        bool left = leanLeftAction != null && leanLeftAction.action.IsPressed();
        bool right = leanRightAction != null && leanRightAction.action.IsPressed();

        if (left && !right) return -1f;
        if (right && !left) return 1f;
        return 0f;
    }

       private float CalculateSafeLean(float targetDir)
    {
        if (Mathf.Approximately(targetDir, 0f) || leanPivot.parent == null)
            return 0f;

        Vector3 origin = leanPivot.parent.TransformPoint(baseLocalPos);
        Vector3 worldDir = leanPivot.parent.TransformDirection(Vector3.right * targetDir);

        if (Physics.CheckSphere(origin, wallCheckRadius, wallLayers, QueryTriggerInteraction.Ignore))
            return 0f;

        if (Physics.SphereCast(origin, wallCheckRadius, worldDir, out RaycastHit hit, leanOffset, wallLayers, QueryTriggerInteraction.Ignore))
        {
            float safeOffset = Mathf.Max(0f, hit.distance - 0.1f);
            return targetDir * (safeOffset / leanOffset);
        }

        return targetDir;
    }
}