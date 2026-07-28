using Game.Gameplay.Characters;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Equinox.Planning
{
    public sealed class PlanningItemSlotView :
        MonoBehaviour,
        IDropHandler,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerClickHandler,
        IPointerMoveHandler
    {
        private PlanningPrototypeController _controller;
        private CharacterState _character;
        private EquipmentSlotId _equipmentSlot;
        private int _backpackIndex = -1;
        private ItemSlotKind _kind;
        private Image _background;
        private Image _frame;
        private RectTransform _itemVisual;
        private Image _itemTint;
        private Image _itemIcon;
        private Text _itemName;
        private Outline _itemBorder;
        private CanvasGroup _itemCanvasGroup;
        private Canvas _itemCanvas;
        private PlanningDraggableItemView _draggable;
        private Color _baseColor;
        private string _label;
        private bool _usesNarviaPrefab;
        private float _visualInset;
        private Transform _equipmentViewRoot;

        public ItemSlotKind Kind => _kind;
        public string Label => _label;
        public bool IsBackpack => _backpackIndex >= 0;
        public CharacterState Character => _character;
        public EquipmentSlotId EquipmentSlot => _equipmentSlot;
        public Transform EquipmentViewRoot => _equipmentViewRoot;
        public int BackpackIndex => _backpackIndex;
        public ItemInstance CurrentItem => _controller != null ? _controller.GetItem(this) : null;
        public PlanningDraggableItemView Draggable => _draggable;

        public void ConfigureEquipment(
            PlanningPrototypeController controller,
            CharacterState character,
            EquipmentSlotId equipmentSlot,
            ItemSlotKind kind,
            string label,
            Sprite placeholder)
        {
            _controller = controller;
            _character = character;
            _equipmentSlot = equipmentSlot;
            _backpackIndex = -1;
            _kind = kind;
            _label = label;
            CharacterHealth health = GetComponentInParent<CharacterHealth>();
            _equipmentViewRoot = health != null ? health.transform : transform.parent;
            BuildVisual(placeholder, false);
            Refresh();
        }

        public void ConfigureBackpack(
            PlanningPrototypeController controller,
            int backpackIndex,
            string label,
            Sprite placeholder)
        {
            _controller = controller;
            _character = null;
            _backpackIndex = backpackIndex;
            _kind = ItemSlotKind.Backpack;
            _label = label;
            _equipmentViewRoot = null;
            BuildVisual(placeholder, false);
            Refresh();
        }

        public void ConfigureNarviaEquipment(
            PlanningPrototypeController controller,
            CharacterState character,
            EquipmentSlotId equipmentSlot,
            ItemSlotKind kind,
            string label)
        {
            _controller = controller;
            _character = character;
            _equipmentSlot = equipmentSlot;
            _backpackIndex = -1;
            _kind = kind;
            _label = label;
            CharacterHealth health = GetComponentInParent<CharacterHealth>();
            _equipmentViewRoot = health != null ? health.transform : transform.parent;
            BuildVisual(null, true);
            Refresh();
        }

        public void ConfigureNarviaBackpack(
            PlanningPrototypeController controller,
            int backpackIndex,
            string label)
        {
            _controller = controller;
            _character = null;
            _backpackIndex = backpackIndex;
            _kind = ItemSlotKind.Backpack;
            _label = label;
            _equipmentViewRoot = null;
            BuildVisual(null, true);
            Refresh();
        }

        public bool Accepts(ItemInstance item)
        {
            return _controller != null && _controller.CanItemUseSlot(this, item);
        }

        public void Refresh()
        {
            if (_itemVisual == null)
                return;

            ItemInstance item = CurrentItem;
            bool hasItem = item != null;
            bool isAnchor = hasItem && _controller.IsItemAnchor(this, item);
            _itemVisual.gameObject.SetActive(isAnchor);

            if (!isAnchor)
            {
                _draggable.Configure(_controller, this, null);
                return;
            }

            ApplyItemSpan(item);
            if (_itemTint != null)
            {
                _itemTint.color =
                    PlanningPrototypeController.ItemBaseColor(
                        item.Definition.Rarity);
            }
            if (_itemBorder != null)
            {
                _itemBorder.effectColor =
                    PlanningPrototypeController.ItemBorderColor(
                        item.Definition.Rarity);
            }
            _itemIcon.sprite = _controller.LoadSprite(item.Definition.IconResource);
            if (_itemName != null)
                _itemName.text = item.Definition.Name;
            _draggable.Configure(_controller, this, item);
        }

        public void SetHighlight(bool active, bool compatible)
        {
            if (_frame == null)
                return;

            _frame.color = !active
                ? _baseColor
                : compatible
                    ? (Color)new Color32(75, 220, 159, 255)
                    : (Color)new Color32(205, 72, 78, 230);
        }

        public void OnDrop(PointerEventData eventData)
        {
            PlanningDraggableItemView dragging = _controller != null ? _controller.DraggingItem : null;
            if (dragging == null || dragging.SourceSlot == this)
                return;

            // The actual model transfer is deliberately deferred until OnEndDrag.
            // This keeps both slot visuals alive throughout the EventSystem callback.
            dragging.SetPendingTarget(this);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_controller == null)
                return;

            if (CurrentItem != null)
                _controller.ShowItemInfo(CurrentItem, eventData.position);
            else
                _controller.HideTooltip();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_controller != null && _controller.DraggingItem == null)
                _controller.HideTooltip();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (CurrentItem != null)
                _controller?.ShowItemInfo(CurrentItem, eventData.position);
            else
                _controller?.HideTooltip();
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            _controller?.UpdateTooltipPosition(eventData.position);
        }

        private void BuildVisual(Sprite placeholder, bool useNarviaPrefab)
        {
            if (_itemVisual != null)
                return;

            _usesNarviaPrefab = useNarviaPrefab;

            if (_usesNarviaPrefab)
            {
                _background = GetComponentInChildren<Image>();
                if (_background == null)
                    _background = gameObject.AddComponent<Image>();

                _frame = _background;
                _baseColor = _frame.color;

                GameObject prefabItemObject = new GameObject(
                    "EquinoxItemVisual",
                    typeof(RectTransform),
                    typeof(Image),
                    typeof(CanvasGroup),
                    typeof(Outline));
                _itemVisual = prefabItemObject.GetComponent<RectTransform>();
                _itemVisual.SetParent(transform, false);
                _visualInset = IsBackpack ? 2f : 5f;
                Stretch(_itemVisual, _visualInset);

                _itemTint = prefabItemObject.GetComponent<Image>();
                _itemTint.color =
                    PlanningPrototypeController.ItemBaseColor(
                        ItemRarity.Common);
                _itemTint.raycastTarget = true;
                _itemBorder = prefabItemObject.GetComponent<Outline>();
                ConfigureItemBorder(_itemBorder, ItemRarity.Common);
                _itemCanvasGroup = prefabItemObject.GetComponent<CanvasGroup>();

                GameObject narviaIconObject =
                    new GameObject("Icon", typeof(RectTransform), typeof(Image));
                RectTransform narviaIconRect =
                    narviaIconObject.GetComponent<RectTransform>();
                narviaIconRect.SetParent(_itemVisual, false);
                narviaIconRect.anchorMin = new Vector2(0.07f, 0.08f);
                narviaIconRect.anchorMax = new Vector2(0.93f, 0.92f);
                narviaIconRect.offsetMin = Vector2.zero;
                narviaIconRect.offsetMax = Vector2.zero;
                _itemIcon = narviaIconObject.GetComponent<Image>();
                _itemIcon.color = Color.white;
                _itemIcon.preserveAspect = true;
                _itemIcon.raycastTarget = false;

                _draggable = prefabItemObject.AddComponent<PlanningDraggableItemView>();
                _draggable.SetVisualCanvasGroup(_itemCanvasGroup);
                return;
            }

            _background = GetComponent<Image>();
            if (_background == null)
                _background = gameObject.AddComponent<Image>();

            _background.color = new Color32(29, 34, 42, 255);
            _background.sprite = placeholder;
            _background.preserveAspect = true;

            GameObject frameObject = new GameObject("Frame", typeof(RectTransform), typeof(Image));
            RectTransform frameRect = frameObject.GetComponent<RectTransform>();
            frameRect.SetParent(transform, false);
            Stretch(frameRect);
            _frame = frameObject.GetComponent<Image>();
            _baseColor = new Color32(92, 100, 112, 210);
            _frame.color = _baseColor;
            _frame.raycastTarget = false;

            GameObject innerObject = new GameObject("Inner", typeof(RectTransform), typeof(Image));
            RectTransform innerRect = innerObject.GetComponent<RectTransform>();
            innerRect.SetParent(frameRect, false);
            Stretch(innerRect, 2f);
            Image inner = innerObject.GetComponent<Image>();
            inner.color = new Color32(18, 22, 28, 220);
            inner.sprite = placeholder;
            inner.preserveAspect = true;
            inner.raycastTarget = false;

            GameObject itemObject = new GameObject(
                "ItemVisual",
                typeof(RectTransform),
                typeof(Image),
                typeof(CanvasGroup),
                typeof(Outline));
            _itemVisual = itemObject.GetComponent<RectTransform>();
            _itemVisual.SetParent(transform, false);
            _visualInset = 3f;
            Stretch(_itemVisual, _visualInset);

            _itemTint = itemObject.GetComponent<Image>();
            _itemTint.color =
                PlanningPrototypeController.ItemBaseColor(ItemRarity.Common);
            _itemCanvasGroup = itemObject.GetComponent<CanvasGroup>();
            _itemBorder = itemObject.GetComponent<Outline>();
            ConfigureItemBorder(_itemBorder, ItemRarity.Common);

            GameObject iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            RectTransform iconRect = iconObject.GetComponent<RectTransform>();
            iconRect.SetParent(_itemVisual, false);
            iconRect.anchorMin = new Vector2(0.08f, 0.16f);
            iconRect.anchorMax = new Vector2(0.92f, 0.94f);
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;
            _itemIcon = iconObject.GetComponent<Image>();
            _itemIcon.preserveAspect = true;
            _itemIcon.raycastTarget = false;

            GameObject stripObject = new GameObject("NameStrip", typeof(RectTransform), typeof(Image));
            RectTransform stripRect = stripObject.GetComponent<RectTransform>();
            stripRect.SetParent(_itemVisual, false);
            stripRect.anchorMin = Vector2.zero;
            stripRect.anchorMax = new Vector2(1f, 0.25f);
            stripRect.offsetMin = Vector2.zero;
            stripRect.offsetMax = Vector2.zero;
            Image strip = stripObject.GetComponent<Image>();
            strip.color = new Color(0.03f, 0.04f, 0.06f, 0.9f);
            strip.raycastTarget = false;

            GameObject textObject = new GameObject("Name", typeof(RectTransform), typeof(Text));
            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.SetParent(stripRect, false);
            Stretch(textRect);
            _itemName = textObject.GetComponent<Text>();
            _itemName.font = _controller.UIFont;
            _itemName.fontSize = 10;
            _itemName.color = Color.white;
            _itemName.alignment = TextAnchor.MiddleCenter;
            _itemName.resizeTextForBestFit = true;
            _itemName.resizeTextMinSize = 7;
            _itemName.resizeTextMaxSize = 10;
            _itemName.raycastTarget = false;

            _draggable = itemObject.AddComponent<PlanningDraggableItemView>();
            _draggable.SetVisualCanvasGroup(_itemCanvasGroup);
        }

        private void ApplyItemSpan(ItemInstance item)
        {
            int width = Mathf.Clamp(item.Definition.SlotWidth, 1, 3);
            RectTransform slotRect = GetComponent<RectTransform>();
            if (IsBackpack &&
                _controller != null &&
                _controller.TryPlaceBackpackItemVisual(
                    this,
                    item,
                    _itemVisual,
                    _visualInset))
            {
                // The backpack overlay layer owns the final visual geometry.
            }
            else if (slotRect != null &&
                _controller != null &&
                _controller.TryGetItemVisualLocalBounds(
                    this,
                    item,
                    out Vector2 localMin,
                    out Vector2 localMax))
            {
                ApplyLocalBounds(
                    _itemVisual,
                    slotRect,
                    localMin,
                    localMax,
                    _visualInset);
            }
            else
            {
                ApplyFallbackSpan(item, width);
            }

            if (width > 1 && _itemCanvas == null)
            {
                _itemCanvas = _itemVisual.gameObject.AddComponent<Canvas>();
                _itemVisual.gameObject.AddComponent<GraphicRaycaster>();
            }

            if (_itemCanvas != null)
            {
                _itemCanvas.overrideSorting = width > 1;
                _itemCanvas.sortingOrder =
                    IsBackpack && _controller != null
                        ? _controller.BackpackItemVisualSortingOrder
                        : PlanningPrototypeController.ItemVisualSortingOrder;
            }
            _itemVisual.SetAsLastSibling();
        }

        private void OnDestroy()
        {
            if (_itemVisual != null && _itemVisual.parent != transform)
                Destroy(_itemVisual.gameObject);
        }

        private void ApplyFallbackSpan(ItemInstance item, int width)
        {
            float spacing =
                IsBackpack && _controller != null
                    ? _controller.BackpackVisualSpacing
                    : 0f;
            float direction =
                _controller != null
                    ? _controller.ItemVisualHorizontalDirection(this, item)
                    : 1f;
            if (direction >= 0f)
            {
                _itemVisual.anchorMin = Vector2.zero;
                _itemVisual.anchorMax = new Vector2(width, 1f);
                _itemVisual.offsetMin =
                    new Vector2(_visualInset, _visualInset);
                _itemVisual.offsetMax = new Vector2(
                    -_visualInset + spacing * (width - 1),
                    -_visualInset);
            }
            else
            {
                _itemVisual.anchorMin = new Vector2(1f - width, 0f);
                _itemVisual.anchorMax = Vector2.one;
                _itemVisual.offsetMin = new Vector2(
                    _visualInset - spacing * (width - 1),
                    _visualInset);
                _itemVisual.offsetMax =
                    new Vector2(-_visualInset, -_visualInset);
            }
        }

        private static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        private static void ApplyLocalBounds(
            RectTransform rect,
            RectTransform parent,
            Vector2 localMin,
            Vector2 localMax,
            float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            Vector2 parentBottomLeft = parent.rect.min;
            rect.offsetMin =
                localMin - parentBottomLeft + new Vector2(inset, inset);
            rect.offsetMax =
                localMax - parentBottomLeft - new Vector2(inset, inset);
        }

        private static void ConfigureItemBorder(
            Outline border,
            ItemRarity rarity)
        {
            if (border == null)
                return;

            border.effectColor =
                PlanningPrototypeController.ItemBorderColor(rarity);
            border.effectDistance = new Vector2(2f, -2f);
            border.useGraphicAlpha = false;
        }
    }

    public sealed class PlanningBackpackDropTarget :
        MonoBehaviour,
        IDropHandler,
        IPointerEnterHandler,
        IPointerExitHandler
    {
        private PlanningPrototypeController _controller;
        private Image _targetGraphic;
        private Color _baseColor;

        public void Configure(PlanningPrototypeController controller)
        {
            _controller = controller;
            _targetGraphic = GetComponent<Image>();
            if (_targetGraphic != null)
                _baseColor = _targetGraphic.color;
        }

        public void OnDrop(PointerEventData eventData)
        {
            _controller?.DraggingItem?.SetPendingBackpack();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_controller?.DraggingItem == null || _targetGraphic == null)
                return;

            _targetGraphic.color = Color.Lerp(
                _baseColor,
                new Color32(57, 211, 190, 255),
                0.62f);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            ResetHighlight();
        }

        public void ResetHighlight()
        {
            if (_targetGraphic != null)
                _targetGraphic.color = _baseColor;
        }
    }

    [RequireComponent(typeof(CanvasGroup))]
    public sealed class PlanningDraggableItemView :
        MonoBehaviour,
        IBeginDragHandler,
        IDragHandler,
        IEndDragHandler,
        IPointerClickHandler,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerMoveHandler
    {
        private PlanningPrototypeController _controller;
        private PlanningItemSlotView _sourceSlot;
        private PlanningItemSlotView _pendingTarget;
        private ItemInstance _item;
        private RectTransform _rect;
        private RectTransform _ghost;
        private CanvasGroup _canvasGroup;
        private bool _isDragging;
        private bool _pendingBackpack;

        public PlanningItemSlotView SourceSlot => _sourceSlot;
        public ItemInstance Item => _item;

        public void SetVisualCanvasGroup(CanvasGroup canvasGroup)
        {
            _canvasGroup = canvasGroup;
        }

        public void Configure(
            PlanningPrototypeController controller,
            PlanningItemSlotView sourceSlot,
            ItemInstance item)
        {
            _controller = controller;
            _sourceSlot = sourceSlot;
            _item = item;
            _rect = GetComponent<RectTransform>();
            if (_canvasGroup == null)
                _canvasGroup = GetComponent<CanvasGroup>();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_controller == null ||
                _controller.InventoryLocked ||
                _sourceSlot == null ||
                _item == null)
            {
                return;
            }

            _isDragging = true;
            _pendingTarget = null;
            _pendingBackpack = false;
            _canvasGroup.alpha = 0.3f;
            _canvasGroup.blocksRaycasts = false;
            _ghost = CreateGhost();
            PositionGhost(eventData);
            _controller.BeginItemDrag(this);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_isDragging)
                return;

            PositionGhost(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_isDragging)
                return;

            ItemInstance draggedItem = _item;
            PlanningItemSlotView source = _sourceSlot;
            PlanningItemSlotView target = _pendingTarget;
            bool sendToBackpack = _pendingBackpack;

            _isDragging = false;
            _pendingTarget = null;
            _pendingBackpack = false;
            _canvasGroup.alpha = 1f;
            _canvasGroup.blocksRaycasts = true;

            if (_ghost != null)
                Destroy(_ghost.gameObject);
            _ghost = null;

            _controller.EndItemDrag(this);

            if (target != null && target != source)
                _controller.TryMoveItem(source, target, draggedItem);
            else if (sendToBackpack)
                _controller.TryMoveItemToBackpack(source, draggedItem);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_item != null)
                _controller?.ShowItemInfo(_item, eventData.position);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_item != null)
                _controller?.ShowItemInfo(_item, eventData.position);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!_isDragging && _controller?.DraggingItem == null)
                _controller?.HideTooltip();
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            _controller?.UpdateTooltipPosition(eventData.position);
        }

        public void SetPendingTarget(PlanningItemSlotView target)
        {
            if (_isDragging)
            {
                _pendingTarget = target;
                _pendingBackpack = false;
            }
        }

        public void SetPendingBackpack()
        {
            if (_isDragging)
            {
                _pendingTarget = null;
                _pendingBackpack = true;
            }
        }

        private RectTransform CreateGhost()
        {
            GameObject ghostObject = new GameObject(
                $"Dragging_{_item.Definition.Id}",
                typeof(RectTransform),
                typeof(Image),
                typeof(CanvasGroup),
                typeof(Canvas),
                typeof(Outline));
            RectTransform ghost = ghostObject.GetComponent<RectTransform>();
            ghost.SetParent(_controller.DragLayer, false);
            ghost.anchorMin = new Vector2(0.5f, 0.5f);
            ghost.anchorMax = new Vector2(0.5f, 0.5f);
            ghost.pivot = new Vector2(0.5f, 0.5f);
            ghost.sizeDelta = Vector2.Max(_rect.rect.size, new Vector2(56f, 56f));

            Image image = ghostObject.GetComponent<Image>();
            image.color =
                PlanningPrototypeController.ItemBaseColor(
                    _item.Definition.Rarity);
            image.raycastTarget = false;

            GameObject iconObject =
                new GameObject("Icon", typeof(RectTransform), typeof(Image));
            RectTransform iconRect =
                iconObject.GetComponent<RectTransform>();
            iconRect.SetParent(ghost, false);
            Stretch(iconRect, 7f);
            Image icon = iconObject.GetComponent<Image>();
            icon.sprite =
                _controller.LoadSprite(_item.Definition.IconResource);
            icon.color = Color.white;
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            CanvasGroup group = ghostObject.GetComponent<CanvasGroup>();
            group.alpha = 0.92f;
            group.blocksRaycasts = false;
            group.interactable = false;

            Canvas ghostCanvas = ghostObject.GetComponent<Canvas>();
            ghostCanvas.overrideSorting = true;
            ghostCanvas.sortingOrder =
                PlanningPrototypeController.DragGhostSortingOrder;

            Outline outline = ghostObject.GetComponent<Outline>();
            outline.effectColor =
                PlanningPrototypeController.ItemBorderColor(
                    _item.Definition.Rarity);
            outline.effectDistance = new Vector2(2f, -2f);
            outline.useGraphicAlpha = false;
            return ghost;
        }

        private void PositionGhost(PointerEventData eventData)
        {
            if (_ghost == null)
                return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _controller.DragLayer,
                    eventData.position,
                    eventData.pressEventCamera,
                    out Vector2 localPoint))
            {
                _ghost.anchoredPosition = localPoint;
            }
        }

        private static void Stretch(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }
    }
}
