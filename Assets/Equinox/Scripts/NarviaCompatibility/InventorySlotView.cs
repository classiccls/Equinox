using UnityEngine;
using UnityEngine.UI;

namespace Game.Gameplay.Inventory.UI
{
    [RequireComponent(typeof(InventorySlot))]
    public sealed class InventorySlotView : MonoBehaviour
    {
        public Color compatibleColor = Color.green;
        public Color incompatibleColor = Color.red;

        [SerializeField] private Image targetImage;
        private Color _originalColor;

        private void Awake()
        {
            if (targetImage == null)
                targetImage = GetComponentInChildren<Image>();

            if (targetImage != null)
                _originalColor = targetImage.color;
        }

        public void ShowCompatible()
        {
            if (targetImage != null)
                targetImage.color = compatibleColor;
        }

        public void ShowIncompatible()
        {
            if (targetImage != null)
                targetImage.color = incompatibleColor;
        }

        public void ResetColor()
        {
            if (targetImage != null)
                targetImage.color = _originalColor;
        }
    }
}
