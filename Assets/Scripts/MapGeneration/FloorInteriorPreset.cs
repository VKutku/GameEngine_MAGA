using UnityEngine;

namespace LowPolyMapGen
{
    public enum FloorSizeType
    {
        Narrow_2x3, // 8m x 12m (2-window buildings)
        Wide_3x3    // 12m x 12m (3-window buildings & Townhall)
    }

    public enum FloorLevelRule
    {
        AnyFloor,
        GroundFloorOnly,
        UpperFloorsOnly
    }

    /// <summary>
    /// Attach to a floor interior preset prefab to control where CityBuildingBuilder can spawn it.
    /// Automatically draws golden chest gizmos on any child named 'LootAnchor'.
    /// </summary>
    public class FloorInteriorPreset : MonoBehaviour
    {
        [Header("Preset Matching Rules")]
        public FloorSizeType floorSize = FloorSizeType.Narrow_2x3;
        public FloorLevelRule allowedFloors = FloorLevelRule.AnyFloor;

        [Tooltip("Leave empty to allow on ALL building types with this floor size.")]
        public BuildingArchetype[] allowedArchetypes;

        [Tooltip("Higher weight = picked more frequently when choosing randomly.")]
        [Min(1)] public int weight = 1;

        public bool Matches(int floorIndex, BuildingArchetype archetype)
        {
            if (allowedFloors == FloorLevelRule.GroundFloorOnly && floorIndex != 0)
                return false;
            if (allowedFloors == FloorLevelRule.UpperFloorsOnly && floorIndex == 0)
                return false;

            if (allowedArchetypes != null && allowedArchetypes.Length > 0)
            {
                bool found = false;
                for (int i = 0; i < allowedArchetypes.Length; i++)
                {
                    if (allowedArchetypes[i] == archetype)
                    {
                        found = true;
                        break;
                    }
                }
                if (!found) return false;
            }

            return true;
        }

        private void OnDrawGizmos()
        {
            // Highlight every LootAnchor inside this preset in Scene View so placement is effortless
            Gizmos.color = new Color(1f, 0.82f, 0.15f, 0.85f);
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t != transform && t.name == LowPolyModels.LootAnchorName)
                {
                    Matrix4x4 old = Gizmos.matrix;
                    Gizmos.matrix = Matrix4x4.TRS(t.position + Vector3.up * 0.42f, t.rotation, Vector3.one);
                    Gizmos.DrawWireCube(Vector3.zero, new Vector3(1.15f, 0.84f, 0.78f));
                    Gizmos.matrix = old;
                }
            }
        }
    }
}
