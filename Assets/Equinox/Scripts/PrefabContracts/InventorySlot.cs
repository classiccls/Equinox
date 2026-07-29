using Game.Gameplay.Items;
using UnityEngine;

namespace Game.Gameplay.Inventory
{
    /// <summary>
    /// Serialized slot contract used by the shared item-slot prefabs.
    /// PlanningItemSlotView owns transfers; this component preserves the prefab's
    /// authoring data and makes the slot inspectable in the Unity Inspector.
    /// </summary>
    public sealed class InventorySlot : MonoBehaviour
    {
        [Tooltip("If true, this slot accepts every movable item.")]
        public bool AcceptsAny;

        [Tooltip("Serialized item tags accepted by this prefab slot.")]
        public ItemTag[] AcceptedTags;

        public bool Accepts(ItemTag tag)
        {
            if (AcceptsAny)
                return true;

            if (AcceptedTags == null)
                return false;

            for (int index = 0; index < AcceptedTags.Length; index++)
            {
                if (AcceptedTags[index] == tag)
                    return true;
            }

            return false;
        }
    }
}
