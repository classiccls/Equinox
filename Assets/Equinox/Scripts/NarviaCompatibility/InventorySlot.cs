using Game.Gameplay.Items;
using UnityEngine;

namespace Game.Gameplay.Inventory
{
    /// <summary>
    /// The serialized slot contract used by the original Narvia item-slot prefabs.
    /// Equinox owns the actual item transfer logic; this component preserves the
    /// prefab configuration and makes those slots reusable as inventory containers.
    /// </summary>
    public sealed class InventorySlot : MonoBehaviour
    {
        [Tooltip("If true, this slot accepts every movable item.")]
        public bool AcceptsAny;

        [Tooltip("Narvia item tags accepted by this slot.")]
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
