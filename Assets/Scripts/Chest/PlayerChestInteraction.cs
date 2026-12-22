using LowPolyMapGen;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInventory))]
public class PlayerChestInteraction : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float interactionDistance = 3.2f;
    [SerializeField, Range(0f, 1f)] private float minLookDot = 0.72f;
    [SerializeField, Min(0.1f)] private float maxHeightDifference = 1.8f;
    [SerializeField] private Key interactKey = Key.E;

    private PlayerInventoryUI inventoryUI;
    private Camera playerCamera;
    private LootChest[] chests;
    private LootChest nearbyChest;
    private int rayMask = ~0;

    private void Awake()
    {
        inventoryUI = GetComponent<PlayerInventoryUI>();
        if (inventoryUI == null)
            inventoryUI = gameObject.AddComponent<PlayerInventoryUI>();

        playerCamera = GetComponentInChildren<Camera>();
        int playerLayer = LayerMask.NameToLayer("Player");
        if (playerLayer >= 0) rayMask &= ~(1 << playerLayer);
        int ignoreRaycast = LayerMask.NameToLayer("Ignore Raycast");
        if (ignoreRaycast >= 0) rayMask &= ~(1 << ignoreRaycast);
    }

    private void Start()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;
        RefreshChests();
    }

    public void RefreshChests()
    {
        if (inventoryUI != null && inventoryUI.OpenChestRef != null)
            inventoryUI.CloseAll();

        chests = FindObjectsByType<LootChest>(FindObjectsSortMode.None);
    }

    private void Update()
    {
        if (inventoryUI == null)
            return;

        if (inventoryUI.OpenChestRef != null)
        {
            float distSq = (inventoryUI.OpenChestRef.transform.position - transform.position).sqrMagnitude;
            float maxDist = interactionDistance + 0.8f;
            if (distSq > maxDist * maxDist)
                inventoryUI.CloseAll();
        }

        nearbyChest = inventoryUI.OpenChestRef != null ? inventoryUI.OpenChestRef : FindVisibleChest();
        inventoryUI.SetChestPrompt(nearbyChest, interactKey);

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard[interactKey].wasPressedThisFrame)
        {
            if (ExtractionPoint.ActivePoint != null && !inventoryUI.IsOpen)
                return;

            if (inventoryUI.OpenChestRef != null)
            {
                inventoryUI.CloseAll();
            }
            else if (!inventoryUI.IsOpen && nearbyChest != null)
            {
                inventoryUI.OpenChest(nearbyChest);
            }
        }
    }

    private LootChest FindVisibleChest()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;
        if (playerCamera == null)
            return null;

        Vector3 camPos = playerCamera.transform.position;
        Vector3 camForward = playerCamera.transform.forward;

        if (Physics.Raycast(camPos, camForward, out RaycastHit directHit, interactionDistance, rayMask, QueryTriggerInteraction.Collide))
        {
            LootChest directChest = directHit.collider.GetComponentInParent<LootChest>();
            if (directChest != null && directChest.isActiveAndEnabled)
                return directChest;
        }

        if (chests == null || chests.Length == 0)
            return null;

        LootChest bestChest = null;
        float bestScore = -1f;

        for (int i = 0; i < chests.Length; i++)
        {
            LootChest chest = chests[i];
            if (chest == null || !chest.isActiveAndEnabled)
                continue;

            if (Mathf.Abs(chest.transform.position.y - transform.position.y) > maxHeightDifference)
                continue;

            Vector3 targetPoint = GetChestAimPoint(chest);
            Vector3 toChest = targetPoint - camPos;
            float dist = toChest.magnitude;
            if (dist > interactionDistance || dist < 0.05f)
                continue;

            Vector3 dir = toChest / dist;
            float dot = Vector3.Dot(camForward, dir);
            if (dot < minLookDot)
                continue;

            if (!HasLineOfSight(camPos, dir, dist, chest))
                continue;

            if (dot > bestScore)
            {
                bestScore = dot;
                bestChest = chest;
            }
        }

        return bestChest;
    }

    private static Vector3 GetChestAimPoint(LootChest chest)
    {
        Collider col = chest.GetComponentInChildren<Collider>();
        return col != null ? col.bounds.center : chest.transform.position + Vector3.up * 0.4f;
    }

    private bool HasLineOfSight(Vector3 origin, Vector3 dir, float distance, LootChest targetChest)
    {
        if (!Physics.Raycast(origin, dir, out RaycastHit hit, distance, rayMask, QueryTriggerInteraction.Ignore))
            return true;

        return hit.collider.GetComponentInParent<LootChest>() == targetChest;
    }
}
