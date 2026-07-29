using System;
using System.Collections.Generic;
using Game.Gameplay.Characters;
using Game.Gameplay.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Equinox.Planning
{
    /// <summary>
    /// Owns the current planning and combat prototype presentation. Character
    /// views are instantiated from the shared CharacterUI prefab family and
    /// bound to the runtime model without reconstructing their hierarchy.
    /// </summary>
    public sealed class PlanningPrototypeController : MonoBehaviour
    {
        private const int FormationCapacity = FormationRules.MaxCapacity;
        private const float FormationUnitWidth = 92f;
        private const int FirstJourneyGoldReward = 35;
        private const int BackpackColumns = 6;
        private const int BackpackRows = 4;
        private const int BackpackCapacity = BackpackColumns * BackpackRows;
        private const float BackpackCellSize = 72f;
        private const float BackpackCellSpacing = 2f;
        private const float CombatFormationSlotHeight = 100f;
        private const float CombatFormationVisualScale =
            CombatFormationSlotHeight / 100f;
        private const float CombatFormationSpacing = 8f;
        private const float TooltipWidth = 360f;
        private const float TooltipMinimumHeight = 104f;
        private const float TooltipMaximumHeight = 224f;
        private const float EnemyExitDuration = 0.52f;
        private const float EnemyExitDistance = 920f;
        private const float EnemyReflowDuration = 0.34f;
        private const float CombatProjectileMinimumDuration = 0.30f;
        private const float CombatProjectileMaximumDuration = 0.48f;
        private const float FloatingDamageDuration = 0.86f;
        private const float FloatingDamageRise = 76f;
        public const int ItemVisualSortingOrder = 120;
        public const int CombatSkillSortingOrder = 125;
        public const int CombatIndicatorSortingOrder = 130;
        public const int FallenOverlaySortingOrder = 140;
        public const int CharacterStatusSortingOrder = 145;
        public const int CombatEffectSortingOrder = 148;
        public const int DragGhostSortingOrder = 150;
        public const int CombatBackpackSortingOrder = 155;
        public const int CombatBackpackItemSortingOrder = 156;
        public const int CombatSpellbookSortingOrder = 158;
        public const int TooltipSortingOrder = 160;
        private const int BattleSummarySortingOrder = 180;

        private static readonly Color Background = new Color32(10, 13, 18, 255);
        private static readonly Color Management = new Color32(21, 26, 34, 255);
        private static readonly Color Panel = new Color32(29, 35, 45, 255);
        private static readonly Color PanelRaised = new Color32(39, 46, 58, 255);
        private static readonly Color NavigationSurface =
            new Color32(43, 50, 63, 255);
        private static readonly Color BattleHudSurface =
            new Color32(18, 23, 31, 255);
        private static readonly Color Ink = new Color32(235, 235, 228, 255);
        private static readonly Color Muted = new Color32(151, 161, 176, 255);
        private static readonly Color Gold = new Color32(224, 174, 74, 255);
        private static readonly Color Teal = new Color32(57, 211, 190, 255);
        private static readonly Color Red = new Color32(220, 76, 70, 255);

        private sealed class CombatItemIndicator
        {
            public CombatItemRuntimeState Action;
            public RectTransform Root;
            public Image Fill;
            public Text Label;
            public Color Accent;
        }

        private sealed class CombatSkillIndicator
        {
            public CombatSkillSlotRuntimeState Action;
            public RectTransform Root;
            public Image Background;
            public Image Art;
            public Image Fill;
            public Text Name;
            public Text Cost;
            public Text Charge;
            public SkillDefinition DisplayedSkill;
        }

        private enum CharacterStatusKind
        {
            DamageReduction,
            DamageBonus,
            Guard,
            Fatigue
        }

        private sealed class CharacterStatusBadge
        {
            public RectTransform Root;
            public Text Icon;
            public Text Value;
            public PlanningStatusView Inspection;
        }

        private sealed class CharacterStatusOverlay
        {
            public RectTransform Root;
            public readonly Dictionary<CharacterStatusKind, CharacterStatusBadge>
                Badges =
                    new Dictionary<CharacterStatusKind, CharacterStatusBadge>();
        }

        private sealed class EnemyExitAnimation
        {
            public CombatantRuntimeState Combatant;
            public RectTransform Wrapper;
            public RectTransform View;
            public CanvasGroup CanvasGroup;
            public Vector2 StartPosition;
            public float StartAlpha;
            public float Elapsed;
        }

        private sealed class EnemyReflowAnimation
        {
            public RectTransform View;
            public Vector2 StartPosition;
            public float Elapsed;
        }

        private sealed class FloatingDamageAnimation
        {
            public RectTransform Root;
            public CanvasGroup CanvasGroup;
            public Vector2 StartPosition;
            public float Delay;
            public float Elapsed;
        }

        private sealed class CombatItemProjectileAnimation
        {
            public RectTransform Root;
            public CanvasGroup CanvasGroup;
            public Vector2 StartPosition;
            public Vector2 EndPosition;
            public float ArcHeight;
            public float Duration;
            public float SpinDegrees;
            public float Elapsed;
        }

        private sealed class ItemPlacement
        {
            public bool IsBackpack;
            public int BackpackStart = -1;
            public CharacterState Character;
            public EquipmentSlotId EquipmentAnchor;
            public int[] BackpackCells = Array.Empty<int>();
            public EquipmentSlotId[] EquipmentCells =
                Array.Empty<EquipmentSlotId>();
        }

        private sealed class InventorySnapshot
        {
            public List<ItemInstance> Backpack;
            public Dictionary<CharacterState, Dictionary<EquipmentSlotId, ItemInstance>>
                Equipment;
        }

        private sealed class RectTransformLayoutState
        {
            public Transform Parent;
            public int SiblingIndex;
            public Vector2 AnchorMin;
            public Vector2 AnchorMax;
            public Vector3 AnchoredPosition3D;
            public Vector2 SizeDelta;
            public Vector2 Pivot;
            public Vector3 LocalScale;
            public Quaternion LocalRotation;
        }

        private readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();
        private readonly Dictionary<CharacterState, GameObject> _characterObjects =
            new Dictionary<CharacterState, GameObject>();
        private readonly Dictionary<CombatantRuntimeState, GameObject> _combatantObjects =
            new Dictionary<CombatantRuntimeState, GameObject>();
        private readonly Dictionary<CombatItemRuntimeState, CombatItemIndicator> _combatIndicators =
            new Dictionary<CombatItemRuntimeState, CombatItemIndicator>();
        private readonly Dictionary<CombatSkillSlotRuntimeState, CombatSkillIndicator>
            _combatSkillIndicators =
                new Dictionary<CombatSkillSlotRuntimeState, CombatSkillIndicator>();
        private readonly Dictionary<GameObject, CharacterStatusOverlay>
            _characterStatusOverlays =
                new Dictionary<GameObject, CharacterStatusOverlay>();
        private readonly List<EnemyExitAnimation> _enemyExitAnimations =
            new List<EnemyExitAnimation>();
        private readonly Dictionary<RectTransform, EnemyReflowAnimation>
            _enemyReflowAnimations =
                new Dictionary<RectTransform, EnemyReflowAnimation>();
        private readonly List<FloatingDamageAnimation> _floatingDamageAnimations =
            new List<FloatingDamageAnimation>();
        private readonly List<CombatItemProjectileAnimation>
            _combatItemProjectileAnimations =
                new List<CombatItemProjectileAnimation>();
        private readonly List<PlanningItemSlotView> _slotViews = new List<PlanningItemSlotView>();
        private readonly List<PlanningItemSlotView> _partySlotViews = new List<PlanningItemSlotView>();
        private readonly List<PlanningItemSlotView> _battleSlotViews = new List<PlanningItemSlotView>();
        private readonly List<string> _battleLogHistory = new List<string>();

        private List<CharacterState> _characters;
        private List<CharacterState> _party;
        private List<ItemInstance> _backpack;
        private List<CharacterState> _journeyEnemies;
        private Dictionary<string, ItemDefinition> _itemDefinitions;
        private List<ItemDefinition> _shopStock;
        private RectTransform _planningRoot;
        private RectTransform _partyRoot;
        private RectTransform _battleRoot;
        private RectTransform _battleEnemyRoot;
        private RectTransform _battlePlayerRoot;
        private RectTransform _combatEffectsLayer;
        private RectTransform _managementContent;
        private RectTransform _formationLane;
        private RectTransform _reserveGrid;
        private RectTransform _shopStockRoot;
        private RectTransform _shopSellRoot;
        private RectTransform _backpackGrid;
        private RectTransform _backpackItemLayer;
        private RectTransform _backpackPanel;
        private Canvas _backpackCanvas;
        private RectTransform _backpackButtonRect;
        private RectTransform _combatSpellbookPanel;
        private RectTransform _combatSpellbookContent;
        private Text _combatSpellbookTitle;
        private Text _combatSpellbookSubtitle;
        private CharacterState _combatSpellbookCharacter;
        private int _combatSpellbookRenderedDrawCount = -1;
        private int _combatSpellbookRenderedDiscardCount = -1;
        private int _combatSpellbookRenderedActiveCount = -1;
        private RectTransform _resourceRoot;
        private Text _managementTitle;
        private Text _partyCountText;
        private Text _partyCapacityText;
        private Text _shopWalletText;
        private Text _weekText;
        private Text _goldText;
        private Text _battleClockText;
        private Text _battleStateText;
        private Text _battleLogText;
        private Text _battleWeekText;
        private Text _battleGoldText;
        private Button _battlePauseButton;
        private Text _battlePauseLabel;
        private RectTransform _tooltipRoot;
        private Text _tooltipTitle;
        private Text _tooltipBody;
        private Image _tooltipAccent;
        private Vector2 _lastPointerScreenPosition;
        private float _tooltipHideAt;
        private Font _font;
        private Font _symbolFont;
        private int _expectedItemCount;
        private int _week;
        private int _gold;
        private bool _partyManagementOpen;
        private bool _shopOpen;
        private bool _inventoryLocked;
        private bool _battleRunning;
        private bool _battlePaused;
        private bool _journeyResolved;
        private int _battleLayoutRefreshFramesRemaining;
        private JourneyBattleState _battle;

        public Canvas RootCanvas { get; private set; }
        public RectTransform DragLayer { get; private set; }
        public Font UIFont => _font;
        public float BackpackVisualSpacing => BackpackCellSpacing;
        public bool InventoryLocked => _inventoryLocked;
        public int BackpackItemVisualSortingOrder =>
            _inventoryLocked
                ? CombatBackpackItemSortingOrder
                : ItemVisualSortingOrder;
        public PlanningDraggableItemView DraggingItem { get; private set; }
        public PlanningCharacterDragView DraggingCharacter { get; private set; }

        #region Shared presentation values

        public static Color ItemBaseColor(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Rare:
                    return new Color32(38, 78, 126, 255);
                case ItemRarity.Epic:
                    return new Color32(82, 48, 119, 255);
                case ItemRarity.Legendary:
                    return new Color32(125, 79, 30, 255);
                default:
                    return new Color32(75, 79, 87, 255);
            }
        }

        public static Color ItemBorderColor(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Rare:
                    return new Color32(91, 167, 238, 255);
                case ItemRarity.Epic:
                    return new Color32(188, 112, 239, 255);
                case ItemRarity.Legendary:
                    return new Color32(239, 181, 79, 255);
                default:
                    return new Color32(172, 177, 187, 255);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        #endregion

        #region Lifecycle and screen bootstrap

        private static void EnsurePrototypeExists()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName != "SampleScene" && sceneName != "PlanningPrototype")
                return;

            if (UnityEngine.Object.FindAnyObjectByType<PlanningPrototypeController>() != null)
                return;

            new GameObject("Equinox Planning Prototype")
                .AddComponent<PlanningPrototypeController>();
        }

        private void Awake()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null)
                _font = Font.CreateDynamicFontFromOSFont("Segoe UI", 16);
            _symbolFont =
                Font.CreateDynamicFontFromOSFont("Segoe UI Symbol", 24);
            if (_symbolFont == null)
                _symbolFont = _font;

            InitializeModel();
            EnsureEventSystem();
            BuildScreen();
        }

        private void Update()
        {
            if (_tooltipHideAt > 0f && Time.unscaledTime >= _tooltipHideAt)
                HideTooltip();

            float presentationDelta = _battlePaused ? 0f : Time.deltaTime;
            UpdateEnemyExitAnimations(presentationDelta);
            UpdateEnemyReflowAnimations(presentationDelta);
            UpdateCombatEffects(presentationDelta);

            if (_battleRunning && !_battlePaused)
                UpdateBattle(Time.deltaTime);
        }

        private void LateUpdate()
        {
            if (_battleLayoutRefreshFramesRemaining <= 0 ||
                _battleRoot == null ||
                _journeyResolved)
            {
                return;
            }

            _battleLayoutRefreshFramesRemaining--;
            RebuildBattleItemPresentationAfterLayout();
        }

        public Sprite LoadSprite(string resourcePath)
        {
            if (string.IsNullOrWhiteSpace(resourcePath))
                return null;

            if (_spriteCache.TryGetValue(resourcePath, out Sprite cached))
                return cached;

            Sprite sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite == null)
            {
                Sprite[] sprites = Resources.LoadAll<Sprite>(resourcePath);
                if (sprites != null && sprites.Length > 0)
                    sprite = sprites[0];
            }

            _spriteCache[resourcePath] = sprite;
            return sprite;
        }

        #endregion

        #region Inventory and party drag interaction

        public ItemInstance GetItem(PlanningItemSlotView slot)
        {
            if (slot == null)
                return null;

            if (slot.IsBackpack)
                return GetBackpackItemAtCell(slot.BackpackIndex, out _);

            return GetEquipmentItemAtSlot(
                slot.Character,
                slot.EquipmentSlot,
                out _);
        }

        public bool IsItemAnchor(PlanningItemSlotView slot, ItemInstance item)
        {
            if (slot == null || item == null)
                return false;

            if (slot.IsBackpack)
            {
                return GetBackpackItemAtCell(slot.BackpackIndex, out int start) == item &&
                       start == slot.BackpackIndex;
            }

            return GetEquipmentItemAtSlot(
                       slot.Character,
                       slot.EquipmentSlot,
                       out EquipmentSlotId anchor) == item &&
                   anchor == slot.EquipmentSlot;
        }

        public bool CanItemUseSlot(PlanningItemSlotView slot, ItemInstance item)
        {
            if (slot == null || item?.Definition == null)
                return false;
            if (slot.IsBackpack)
                return true;

            return SlotAcceptsDefinition(slot.Kind, item.Definition);
        }

        public float ItemVisualHorizontalDirection(
            PlanningItemSlotView anchorView,
            ItemInstance item)
        {
            if (anchorView == null ||
                anchorView.IsBackpack ||
                item?.Definition == null ||
                item.Definition.SlotWidth <= 1)
            {
                return 1f;
            }

            if (!TryGetEquipmentCells(
                    anchorView.Character,
                    anchorView.EquipmentSlot,
                    item,
                    out EquipmentSlotId[] cells) ||
                cells.Length < 2)
            {
                return 1f;
            }

            RectTransform anchorRect =
                anchorView.GetComponent<RectTransform>();
            if (anchorRect == null)
                return 1f;

            foreach (PlanningItemSlotView candidate in _slotViews)
            {
                if (candidate == null ||
                    candidate.IsBackpack ||
                    !ReferenceEquals(candidate.Character, anchorView.Character) ||
                    candidate.EquipmentSlot != cells[1] ||
                    candidate.EquipmentViewRoot != anchorView.EquipmentViewRoot)
                {
                    continue;
                }

                RectTransform candidateRect =
                    candidate.GetComponent<RectTransform>();
                if (candidateRect == null)
                    continue;

                float anchorX =
                    anchorRect.TransformPoint(anchorRect.rect.center).x;
                float candidateX =
                    candidateRect.TransformPoint(candidateRect.rect.center).x;
                return candidateX < anchorX ? -1f : 1f;
            }

            return 1f;
        }

        public bool TryGetItemVisualLocalBounds(
            PlanningItemSlotView anchorView,
            ItemInstance item,
            out Vector2 localMin,
            out Vector2 localMax)
        {
            localMin = Vector2.zero;
            localMax = Vector2.zero;
            if (anchorView == null || item?.Definition == null)
                return false;

            RectTransform anchorRect =
                anchorView.GetComponent<RectTransform>();
            if (anchorRect == null)
                return false;

            if (anchorView.IsBackpack)
            {
                // Backpack cells have a fixed grid footprint. Measuring adjacent
                // RectTransforms here is unreliable during the same frame that a
                // party member is removed because GridLayoutGroup has not always
                // placed those cells yet. Derive the visual footprint directly
                // from the item's stored width so a multi-slot item can never
                // briefly collapse to a one-cell graphic.
                int width = Mathf.Clamp(item.Definition.SlotWidth, 1, 3);
                localMin = anchorRect.rect.min;
                localMax =
                    localMin +
                    new Vector2(
                        width * BackpackCellSize +
                        (width - 1) * BackpackCellSpacing,
                        BackpackCellSize);
                return true;
            }

            List<PlanningItemSlotView> occupiedViews =
                new List<PlanningItemSlotView>();
            if (!TryGetEquipmentCells(
                    anchorView.Character,
                    anchorView.EquipmentSlot,
                    item,
                    out EquipmentSlotId[] cells))
            {
                return false;
            }

            for (int index = 0; index < cells.Length; index++)
            {
                EquipmentSlotId cell = cells[index];
                PlanningItemSlotView cellView = _slotViews.Find(
                    candidate =>
                        candidate != null &&
                        !candidate.IsBackpack &&
                        ReferenceEquals(
                            candidate.Character,
                            anchorView.Character) &&
                        candidate.EquipmentSlot == cell &&
                        candidate.EquipmentViewRoot ==
                        anchorView.EquipmentViewRoot);
                if (cellView == null)
                    return false;
                occupiedViews.Add(cellView);
            }

            Vector3[] corners = new Vector3[4];
            localMin = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            localMax = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            foreach (PlanningItemSlotView occupiedView in occupiedViews)
            {
                RectTransform occupiedRect =
                    occupiedView.GetComponent<RectTransform>();
                if (occupiedRect == null)
                    return false;

                occupiedRect.GetWorldCorners(corners);
                for (int cornerIndex = 0;
                     cornerIndex < corners.Length;
                     cornerIndex++)
                {
                    Vector3 local =
                        anchorRect.InverseTransformPoint(corners[cornerIndex]);
                    localMin = Vector2.Min(localMin, local);
                    localMax = Vector2.Max(localMax, local);
                }
            }

            return
                !float.IsInfinity(localMin.x) &&
                localMax.x > localMin.x &&
                localMax.y > localMin.y;
        }

        public bool TryPlaceBackpackItemVisual(
            PlanningItemSlotView anchorView,
            ItemInstance item,
            RectTransform visual,
            float inset)
        {
            if (_backpackItemLayer == null ||
                anchorView == null ||
                !anchorView.IsBackpack ||
                item?.Definition == null ||
                visual == null)
            {
                return false;
            }

            int start = anchorView.BackpackIndex;
            int width = Mathf.Clamp(item.Definition.SlotWidth, 1, 3);
            int column = start % BackpackColumns;
            int row = start / BackpackColumns;
            if (column + width > BackpackColumns)
                return false;

            if (visual.parent != _backpackItemLayer)
                visual.SetParent(_backpackItemLayer, false);

            float visualWidth =
                width * BackpackCellSize +
                (width - 1) * BackpackCellSpacing -
                inset * 2f;
            float visualHeight = BackpackCellSize - inset * 2f;
            PlaceTopLeft(
                visual,
                column * (BackpackCellSize + BackpackCellSpacing) + inset,
                row * (BackpackCellSize + BackpackCellSpacing) + inset,
                visualWidth,
                visualHeight);
            visual.localScale = Vector3.one;
            visual.localRotation = Quaternion.identity;
            visual.SetAsLastSibling();
            return true;
        }

        public bool TryMoveItem(
            PlanningItemSlotView source,
            PlanningItemSlotView target,
            ItemInstance expectedItem = null)
        {
            if (source == null || target == null || source == target)
                return false;

            if (_inventoryLocked)
            {
                RefreshAllItemSlots();
                ShowMessage(
                    "EQUIPMENT LOCKED",
                    "You may inspect the backpack during combat, but equipment cannot be changed until the journey ends.",
                    Red);
                return false;
            }

            ItemInstance movingItem = GetItem(source);

            if (expectedItem != null && !ReferenceEquals(movingItem, expectedItem))
            {
                RefreshAllItemSlots();
                ShowMessage(
                    "ITEM MOVE CANCELLED",
                    "The source changed during the drag, so the loadout was refreshed without moving anything.",
                    Red);
                return false;
            }

            if (movingItem == null)
            {
                return false;
            }

            if (!TryPlanItemMove(
                    source,
                    target,
                    movingItem,
                    out ItemPlacement movingDestination,
                    out ItemInstance displacedItem,
                    out ItemPlacement displacedDestination,
                    out string placementError))
            {
                ShowMessage(
                    "ITEM DOES NOT FIT",
                    placementError,
                    Red);
                return false;
            }

            InventorySnapshot snapshot = CaptureInventorySnapshot();
            RemoveItemEverywhere(movingItem);
            if (displacedItem != null)
                RemoveItemEverywhere(displacedItem);
            PlaceItem(movingDestination, movingItem);
            if (displacedItem != null)
                PlaceItem(displacedDestination, displacedItem);

            if (!ValidateInventoryIntegrity(out string integrityError))
            {
                RestoreInventorySnapshot(snapshot);
                RefreshAllItemSlots();
                Debug.LogError($"[Equinox] Inventory transaction rolled back: {integrityError}");
                ShowMessage(
                    "ITEM MOVE CANCELLED",
                    "The inventory safety check restored the previous loadout.",
                    Red);
                return false;
            }

            RefreshCharacterAfterEquipmentChange(source.Character);
            if (!ReferenceEquals(source.Character, target.Character))
                RefreshCharacterAfterEquipmentChange(target.Character);
            if (_partyManagementOpen)
                RebuildPartyManagement();

            RefreshAllItemSlots();
            RebuildShop();
            HideTooltip();
            return true;
        }

        public bool TryMoveItemToBackpack(
            PlanningItemSlotView source,
            ItemInstance expectedItem)
        {
            if (source == null || expectedItem?.Definition == null)
                return false;

            if (_inventoryLocked)
            {
                RefreshAllItemSlots();
                ShowMessage(
                    "EQUIPMENT LOCKED",
                    "Equipment cannot be changed during combat.",
                    Red);
                return false;
            }

            ItemInstance movingItem = GetItem(source);
            if (!ReferenceEquals(movingItem, expectedItem))
            {
                RefreshAllItemSlots();
                ShowMessage(
                    "ITEM MOVE CANCELLED",
                    "The source changed during the drag, so the loadout was refreshed.",
                    Red);
                return false;
            }

            if (source.IsBackpack)
            {
                HideTooltip();
                return true;
            }

            int backpackStart =
                FirstBackpackPlacement(movingItem.Definition.SlotWidth);
            if (backpackStart < 0)
            {
                ShowMessage(
                    "BACKPACK IS FULL",
                    $"{movingItem.Definition.Name} needs " +
                    $"{movingItem.Definition.SlotWidth} adjacent horizontal " +
                    $"{(movingItem.Definition.SlotWidth == 1 ? "space" : "spaces")}.",
                    Red);
                return false;
            }

            InventorySnapshot snapshot = CaptureInventorySnapshot();
            CharacterState previousOwner = source.Character;
            RemoveItemEverywhere(movingItem);
            _backpack[backpackStart] = movingItem;
            if (!ValidateInventoryIntegrity(out string integrityError))
            {
                RestoreInventorySnapshot(snapshot);
                RefreshAllItemSlots();
                Debug.LogError(
                    $"[Equinox] Backpack-icon transfer rolled back: {integrityError}");
                ShowMessage(
                    "ITEM MOVE CANCELLED",
                    "The inventory safety check restored the previous loadout.",
                    Red);
                return false;
            }

            RefreshCharacterAfterEquipmentChange(previousOwner);
            if (_partyManagementOpen)
                RebuildPartyManagement();
            RefreshAllItemSlots();
            RebuildShop();
            HideTooltip();
            return true;
        }

        public void BeginItemDrag(PlanningDraggableItemView item)
        {
            if (_inventoryLocked || item == null)
                return;

            DraggingItem = item;
            RemoveDeadSlotReferences();

            foreach (PlanningItemSlotView slot in _slotViews)
            {
                bool compatible =
                    slot == item.SourceSlot ||
                    TryPlanItemMove(
                        item.SourceSlot,
                        slot,
                        item.Item,
                        out _,
                        out _,
                        out _,
                        out _);
                slot.SetHighlight(true, compatible);
            }

            HideTooltip();
        }

        public void EndItemDrag(PlanningDraggableItemView item)
        {
            if (DraggingItem == item)
                DraggingItem = null;

            RemoveDeadSlotReferences();
            foreach (PlanningItemSlotView slot in _slotViews)
                slot.SetHighlight(false, false);

            if (RootCanvas != null)
            {
                PlanningBackpackDropTarget[] backpackTargets =
                    RootCanvas.GetComponentsInChildren<PlanningBackpackDropTarget>(true);
                foreach (PlanningBackpackDropTarget target in backpackTargets)
                    target.ResetHighlight();
            }

            HideTooltip();
        }

        public void BeginCharacterDrag(PlanningCharacterDragView character)
        {
            DraggingCharacter = character;
            HideTooltip();
        }

        public void EndCharacterDrag(PlanningCharacterDragView character)
        {
            if (DraggingCharacter == character)
                DraggingCharacter = null;

            if (RootCanvas == null)
                return;

            PlanningCharacterDropZone[] zones =
                RootCanvas.GetComponentsInChildren<PlanningCharacterDropZone>(true);
            foreach (PlanningCharacterDropZone zone in zones)
                zone.ResetHighlight();
        }

        public bool TryPlaceCharacter(
            CharacterState character,
            PlanningCharacterDropZone target)
        {
            if (character == null || target == null)
                return false;

            bool currentlyActive = _party.Contains(character);
            if (target.Destination == CharacterDropDestination.Reserve)
            {
                if (!currentlyActive)
                    return false;

                if (!TryStoreCharacterEquipmentInBackpack(
                        character,
                        out string storageError))
                {
                    ShowMessage(
                        "NOT ENOUGH BACKPACK SPACE",
                        storageError,
                        Red);
                    return false;
                }

                _party.Remove(character);
                RefreshPartyAfterCharacterDrop();
                return true;
            }

            CharacterState anchor = target.AnchorCharacter;
            if (anchor == character)
                return false;

            if (!currentlyActive &&
                PartyUsedCapacity() + character.Definition.FormationSize >
                FormationCapacity)
            {
                ShowMessage(
                    "FORMATION IS FULL",
                    $"{character.Definition.Name} needs {character.Definition.FormationSize} spaces. " +
                    $"The party can use at most {FormationCapacity}.",
                    Red);
                return false;
            }

            if (currentlyActive)
                _party.Remove(character);

            int targetIndex = anchor != null ? _party.IndexOf(anchor) : _party.Count;
            if (targetIndex < 0)
                targetIndex = _party.Count;
            _party.Insert(targetIndex, character);

            RefreshPartyAfterCharacterDrop();
            return true;
        }

        private bool TryStoreCharacterEquipmentInBackpack(
            CharacterState character,
            out string error)
        {
            error = null;
            if (character == null || character.Equipment.Count == 0)
                return true;

            InventorySnapshot snapshot = CaptureInventorySnapshot();
            HashSet<ItemInstance> uniqueEquippedItems =
                new HashSet<ItemInstance>(character.Equipment.Values);
            List<ItemInstance> equippedItems =
                new List<ItemInstance>(uniqueEquippedItems);
            equippedItems.Sort(
                (left, right) =>
                    (right?.Definition?.SlotWidth ?? 0).CompareTo(
                        left?.Definition?.SlotWidth ?? 0));
            foreach (ItemInstance item in equippedItems)
            {
                if (item?.Definition == null)
                    continue;

                int backpackStart =
                    FirstBackpackPlacement(item.Definition.SlotWidth);
                if (backpackStart < 0)
                {
                    RestoreInventorySnapshot(snapshot);
                    error =
                        $"{character.Definition.Name} keeps their place in the party. " +
                        $"Make room for {item.Definition.Name}, which needs " +
                        $"{item.Definition.SlotWidth} adjacent horizontal " +
                        $"{(item.Definition.SlotWidth == 1 ? "space" : "spaces")}.";
                    return false;
                }

                RemoveItemEverywhere(item);
                _backpack[backpackStart] = item;
            }

            if (!ValidateInventoryIntegrity(out string integrityError))
            {
                RestoreInventorySnapshot(snapshot);
                Debug.LogError(
                    $"[Equinox] Party-removal inventory transaction rolled back: " +
                    integrityError);
                error =
                    "The inventory safety check restored the previous party and loadout.";
                return false;
            }

            character.ClampCurrentResources();
            return true;
        }

        #endregion

        #region Tooltip interaction

        public void ShowItemInfo(ItemInstance item, Vector2 screenPosition)
        {
            if (item == null)
            {
                HideTooltip();
                return;
            }

            List<string> details = new List<string>
            {
                $"RARITY  //  {item.Definition.Rarity.ToString().ToUpperInvariant()}",
                $"TAGS  //  {ItemTagsText(item.Definition)}",
                $"SIZE  //  {item.Definition.SlotWidth} HORIZONTAL " +
                $"{(item.Definition.SlotWidth == 1 ? "SLOT" : "SLOTS")}"
            };
            if (item.Definition.Usable != null)
                details.Add($"USABLE  //  {item.Definition.Usable.Description}");
            if (item.Definition.Active != null)
                details.Add($"ACTIVE  //  {item.Definition.Active.Description}");
            if (item.Definition.Passive != null)
                details.Add($"PASSIVE  //  {item.Definition.Passive.Description}");
            details.Add(
                $"VALUE  //  {item.Definition.GoldValue} GOLD  ·  SELL " +
                $"{SellValue(item.Definition)}");

            ShowTooltip(
                item.Definition.Name.ToUpperInvariant(),
                string.Join("\n", details),
                item.Definition.Accent,
                screenPosition);
        }

        public void ShowSkillInfo(
            SkillDefinition skill,
            Vector2 screenPosition)
        {
            if (skill == null)
            {
                HideTooltip();
                return;
            }

            string target;
            switch (skill.TargetMode)
            {
                case SkillTargetMode.AllEnemies:
                    target = "ALL ENEMIES";
                    break;
                case SkillTargetMode.EnemyInFront:
                    target = "ENEMY IN FRONT";
                    break;
                default:
                    target = "SELF";
                    break;
            }

            List<string> details = new List<string>
            {
                $"RARITY  //  {skill.Rarity.ToString().ToUpperInvariant()} SKILL",
                $"EFFECT  //  {skill.Effect}",
                $"TARGET  //  {target}",
                $"CAST  //  {SkillTimingAndCost(skill)}",
                "AFTER USE  //  DISCARD, THEN DRAW THE NEXT SKILL"
            };
            ShowTooltip(
                $"{skill.Name.ToUpperInvariant()}  //  SKILL",
                string.Join("\n", details),
                skill.Accent,
                screenPosition);
        }

        public void ShowStatusInfo(
            string title,
            string body,
            Color accent,
            Vector2 screenPosition)
        {
            if (string.IsNullOrEmpty(title))
            {
                HideTooltip();
                return;
            }

            ShowTooltip(title, body ?? string.Empty, accent, screenPosition);
        }

        public void RestoreDefaultInfo()
        {
            HideTooltip();
        }

        public void HideTooltip()
        {
            _tooltipHideAt = 0f;
            if (_tooltipRoot != null)
                _tooltipRoot.gameObject.SetActive(false);
        }

        public void UpdateTooltipPosition(Vector2 screenPosition)
        {
            _lastPointerScreenPosition = screenPosition;
            if (_tooltipRoot == null || !_tooltipRoot.gameObject.activeSelf)
                return;

            PositionTooltip(screenPosition);
        }

        #endregion

        #region Root UI construction

        private void InitializeModel()
        {
            _characters = PlanningCatalog.CreateCharacters();
            _party = new List<CharacterState> { _characters[0], _characters[1], _characters[2] };
            _backpack = new List<ItemInstance>(new ItemInstance[BackpackCapacity]);
            _week = 1;
            _gold = 100;

            List<ItemInstance> items = PlanningCatalog.CreateItems();
            _itemDefinitions = new Dictionary<string, ItemDefinition>();
            foreach (ItemInstance item in items)
                _itemDefinitions[item.Definition.Id] = item.Definition;

            _shopStock = new List<ItemDefinition>
            {
                _itemDefinitions["wooden_sword"],
                _itemDefinitions["short_sword"],
                _itemDefinitions["two_handed_axe"],
                _itemDefinitions["sharpening_stone"],
                _itemDefinitions["heavy_gloves"],
                _itemDefinitions["light_armor"],
                _itemDefinitions["light_helmet"],
                _itemDefinitions["strength_gem"]
            };

            Equip(_characters[0], EquipmentSlotId.Hand1, Take(items, "wooden_sword"));
            Equip(_characters[0], EquipmentSlotId.Head, Take(items, "light_helmet"));
            Equip(_characters[1], EquipmentSlotId.Hand1, Take(items, "short_sword"));
            Equip(
                _characters[2],
                EquipmentSlotId.Trinket1,
                Take(items, "sharpening_stone"));
            Equip(_characters[2], EquipmentSlotId.Hand1, Take(items, "two_handed_axe"));
            Equip(_characters[2], EquipmentSlotId.Armor, Take(items, "light_armor"));
            Equip(
                _characters[2],
                EquipmentSlotId.Trinket3,
                Take(items, "heavy_gloves"));
            Equip(
                _characters[2],
                EquipmentSlotId.Trinket4,
                Take(items, "leather_boots"));

            _backpack[0] = Take(items, "strength_gem");
            _expectedItemCount = CountOwnedItems();
        }

        private void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null)
                return;

            GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));
            InputSystemUIInputModule module =
                eventSystemObject.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        private void BuildScreen()
        {
            GameObject canvasObject = new GameObject(
                "Planning Canvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);

            RootCanvas = canvasObject.GetComponent<Canvas>();
            RootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            RootCanvas.sortingOrder = 100;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            _planningRoot = CreatePanel("Background", canvasRect, Background);
            Stretch(_planningRoot);

            _partyRoot = CreateRect("Hero Formation", _planningRoot);
            PlaceTopLeft(_partyRoot, 20f, 20f, 820f, 1040f);
            VerticalLayoutGroup partyLayout =
                _partyRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            partyLayout.spacing = 8f;
            partyLayout.childAlignment = TextAnchor.UpperLeft;
            partyLayout.childControlWidth = false;
            partyLayout.childControlHeight = false;
            partyLayout.childForceExpandWidth = false;
            partyLayout.childForceExpandHeight = false;

            RectTransform management = CreatePanel(
                "Between Quest Management",
                _planningRoot,
                Management);
            PlaceTopLeft(management, 870f, 20f, 1030f, 1040f);
            BuildManagementPanel(management);
            BuildBackpackOverlay(canvasRect);
            BuildResourceCounters(canvasRect);

            GameObject dragLayerObject = new GameObject("Drag Layer", typeof(RectTransform));
            DragLayer = dragLayerObject.GetComponent<RectTransform>();
            DragLayer.SetParent(canvasRect, false);
            Stretch(DragLayer);
            DragLayer.SetAsLastSibling();

            BuildTooltip(canvasRect);

            BuildBackpack();
            RebuildParty();
        }

        private void BuildManagementPanel(RectTransform parent)
        {
            _managementTitle = CreateText(
                "ScreenTitle",
                parent,
                "EQUINOX  //  BETWEEN QUESTS",
                26,
                Ink,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            PlaceTopLeft(_managementTitle.rectTransform, 24f, 16f, 710f, 42f);

            _partyCountText = CreateText(
                "PartyCount",
                parent,
                string.Empty,
                14,
                Teal,
                TextAnchor.MiddleRight,
                FontStyle.Bold);
            PlaceTopLeft(_partyCountText.rectTransform, 650f, 20f, 240f, 34f);

            Button lodgeButton = CreateButton(
                "Lodge",
                parent,
                "LODGE",
                12,
                Ink,
                NavigationSurface,
                ShowMainHub);
            ConfigureStableButtonSurface(lodgeButton, NavigationSurface);
            PlaceTopLeft(
                lodgeButton.GetComponent<RectTransform>(),
                904f,
                16f,
                102f,
                42f);

            _managementContent = CreateRect("Screen Content", parent);
            PlaceTopLeft(_managementContent, 24f, 78f, 982f, 936f);
            ShowMainHub();
        }

        #endregion

        #region Lodge navigation

        private void ShowMainHub()
        {
            _partyManagementOpen = false;
            _shopOpen = false;
            _formationLane = null;
            _reserveGrid = null;
            _shopStockRoot = null;
            _shopSellRoot = null;
            _shopWalletText = null;
            _partyCapacityText = null;
            ClearChildren(_managementContent);
            _managementTitle.text = "EQUINOX  //  COMPANY LODGE";

            Text heading = CreateText(
                "Heading",
                _managementContent,
                "WHAT DO YOU WANT TO DO?",
                24,
                Ink,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            PlaceTopLeft(heading.rectTransform, 40f, 34f, 902f, 48f);

            Text subtitle = CreateText(
                "Subtitle",
                _managementContent,
                "The company waits between expeditions.",
                15,
                Muted,
                TextAnchor.MiddleCenter,
                FontStyle.Italic);
            PlaceTopLeft(subtitle.rectTransform, 40f, 82f, 902f, 34f);

            CreateHubButton(
                "Manage Party",
                "Arrange heroes by dragging portraits. Capacity: 10.",
                142f,
                Teal,
                ShowPartyManagement);
            CreateHubButton(
                "Shop",
                "Buy equipment and sell items from the shared backpack.",
                278f,
                Gold,
                ShowShop);
            CreateHubButton(
                "Smith",
                "Upgrade and reforge items. Work in progress.",
                414f,
                new Color32(205, 113, 67, 255),
                () => ShowWorkInProgress("SMITH"));
            CreateHubButton(
                "Go on Journey",
                "Take the company into its first automatic battle.",
                550f,
                new Color32(96, 151, 209, 255),
                ShowJourneySelection);

            Text backpackHint = CreateText(
                "BackpackHint",
                _managementContent,
                "The backpack is always available from the lower-right corner.",
                14,
                Muted,
                TextAnchor.MiddleCenter,
                FontStyle.Italic);
            PlaceTopLeft(backpackHint.rectTransform, 80f, 716f, 822f, 36f);
            UpdatePartyCount();
        }

        private void CreateHubButton(
            string title,
            string description,
            float y,
            Color accent,
            Action action)
        {
            Button button = CreateButton(
                title,
                _managementContent,
                string.Empty,
                14,
                Ink,
                NavigationSurface,
                action);
            ConfigureStableButtonSurface(button, NavigationSurface);
            RectTransform rect = button.GetComponent<RectTransform>();
            PlaceTopLeft(rect, 100f, y, 782f, 112f);

            RectTransform stripe = CreatePanel("Accent", rect, accent);
            PlaceTopLeft(stripe, 0f, 0f, 8f, 112f);

            Text heading = CreateText(
                "Title",
                rect,
                title.ToUpperInvariant(),
                21,
                Ink,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            PlaceTopLeft(heading.rectTransform, 30f, 18f, 720f, 34f);

            Text body = CreateText(
                "Description",
                rect,
                description,
                14,
                Muted,
                TextAnchor.MiddleLeft,
                FontStyle.Normal);
            PlaceTopLeft(body.rectTransform, 30f, 56f, 720f, 34f);
        }

        #endregion

        #region Spellbook inspection

        private void ShowSpellbook(CharacterState character)
        {
            if (character == null ||
                _inventoryLocked ||
                _planningRoot == null ||
                !_planningRoot.gameObject.activeInHierarchy)
            {
                return;
            }

            _partyManagementOpen = false;
            _shopOpen = false;
            _formationLane = null;
            _reserveGrid = null;
            _shopStockRoot = null;
            _shopSellRoot = null;
            _shopWalletText = null;
            _partyCapacityText = null;
            ClearChildren(_managementContent);
            _managementTitle.text =
                $"EQUINOX  //  {character.Definition.Name.ToUpperInvariant()} SPELLBOOK";

            int castingSlots = Mathf.Clamp(
                character.Definition.FormationSize - 1,
                1,
                3);
            Text heading = CreateText(
                "Spellbook Heading",
                _managementContent,
                $"{character.Definition.Name.ToUpperInvariant()}  //  " +
                $"{character.Spellbook.Count} SKILLS  //  " +
                $"{castingSlots} ACTIVE SKILL " +
                $"{(castingSlots == 1 ? "SLOT" : "SLOTS")}",
                19,
                Ink,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            PlaceTopLeft(heading.rectTransform, 0f, 0f, 730f, 42f);

            Text hint = CreateText(
                "Spellbook Hint",
                _managementContent,
                "Five copies of each common skill and one green uncommon skill. " +
                "Used skills enter the discard pile; an empty draw pile reshuffles automatically.",
                12,
                Muted,
                TextAnchor.UpperLeft,
                FontStyle.Italic);
            PlaceTopLeft(hint.rectTransform, 0f, 42f, 760f, 42f);

            Button close = CreateButton(
                "Close Spellbook",
                _managementContent,
                "BACK TO LODGE",
                12,
                Ink,
                NavigationSurface,
                ShowMainHub);
            ConfigureStableButtonSurface(close, NavigationSurface);
            PlaceTopLeft(
                close.GetComponent<RectTransform>(),
                786f,
                4f,
                196f,
                48f);

            RectTransform grid = CreatePanel(
                "Spellbook Skills",
                _managementContent,
                new Color32(14, 18, 24, 255));
            PlaceTopLeft(grid, 0f, 92f, 982f, 820f);
            GridLayoutGroup layout =
                grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.cellSize = new Vector2(232f, 258f);
            layout.spacing = new Vector2(8f, 8f);
            layout.startCorner = GridLayoutGroup.Corner.UpperLeft;
            layout.startAxis = GridLayoutGroup.Axis.Horizontal;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 4;

            Dictionary<SkillDefinition, int> copyNumbers =
                new Dictionary<SkillDefinition, int>();
            foreach (SkillDefinition skill in character.Spellbook)
            {
                if (skill == null)
                    continue;

                copyNumbers.TryGetValue(skill, out int copyNumber);
                copyNumber++;
                copyNumbers[skill] = copyNumber;
                CreateSpellbookSkill(grid, skill, copyNumber);
            }
        }

        private void ShowCombatSpellbook(CharacterState character)
        {
            if (character == null ||
                !_inventoryLocked ||
                _battleRoot == null ||
                !_battleRoot.gameObject.activeInHierarchy)
            {
                return;
            }

            if (_combatSpellbookPanel != null &&
                _combatSpellbookPanel.gameObject.activeSelf &&
                ReferenceEquals(_combatSpellbookCharacter, character))
            {
                CloseCombatSpellbook();
                return;
            }

            if (_combatSpellbookPanel == null)
                BuildCombatSpellbookOverlay();
            if (_combatSpellbookPanel == null ||
                _combatSpellbookContent == null)
            {
                return;
            }

            if (_backpackPanel != null)
                _backpackPanel.gameObject.SetActive(false);

            _combatSpellbookCharacter = character;
            _combatSpellbookTitle.text =
                $"{character.Definition.Name.ToUpperInvariant()}  //  SPELLBOOK";
            _combatSpellbookPanel.gameObject.SetActive(true);
            _combatSpellbookPanel.SetAsLastSibling();
            _combatSpellbookRenderedDrawCount = -1;
            _combatSpellbookRenderedDiscardCount = -1;
            _combatSpellbookRenderedActiveCount = -1;
            RefreshCombatSpellbookView(true);
            HideTooltip();
        }

        private void RefreshCombatSpellbookView(bool force = false)
        {
            if (_combatSpellbookSubtitle == null ||
                _combatSpellbookContent == null ||
                _combatSpellbookCharacter == null)
            {
                return;
            }

            CharacterState character = _combatSpellbookCharacter;
            CombatantRuntimeState runtime = FindCombatant(character);
            CombatSpellbookRuntimeState spellbook = runtime?.Spellbook;
            int activeCount = 0;
            if (spellbook != null)
            {
                foreach (CombatSkillSlotRuntimeState active
                         in spellbook.ActiveSlots)
                {
                    if (active?.Skill != null)
                        activeCount++;
                }
            }

            int drawCount = spellbook?.DrawPileCount ?? 0;
            int discardCount = spellbook?.DiscardPileCount ?? 0;
            _combatSpellbookSubtitle.text =
                $"IN SPELLBOOK {drawCount}  //  " +
                $"CASTING {activeCount}  //  " +
                $"PLAYED {discardCount}  //  " +
                "READ-ONLY DURING COMBAT";

            if (!force &&
                drawCount == _combatSpellbookRenderedDrawCount &&
                discardCount == _combatSpellbookRenderedDiscardCount &&
                activeCount == _combatSpellbookRenderedActiveCount)
            {
                return;
            }

            _combatSpellbookRenderedDrawCount = drawCount;
            _combatSpellbookRenderedDiscardCount = discardCount;
            _combatSpellbookRenderedActiveCount = activeCount;
            ClearChildren(_combatSpellbookContent);

            Dictionary<SkillDefinition, int> copyNumbers =
                new Dictionary<SkillDefinition, int>();
            if (spellbook == null)
            {
                foreach (SkillDefinition skill in character.Spellbook)
                {
                    AddCombatSpellbookCard(
                        skill,
                        copyNumbers,
                        "IN SPELLBOOK",
                        new Color32(88, 201, 178, 255));
                }
                return;
            }

            foreach (SkillDefinition skill in spellbook.DrawPile)
            {
                AddCombatSpellbookCard(
                    skill,
                    copyNumbers,
                    "IN SPELLBOOK",
                    new Color32(88, 201, 178, 255));
            }
            foreach (CombatSkillSlotRuntimeState active in spellbook.ActiveSlots)
            {
                AddCombatSpellbookCard(
                    active?.Skill,
                    copyNumbers,
                    "CASTING",
                    new Color32(229, 181, 79, 255));
            }
            foreach (SkillDefinition skill in spellbook.DiscardPile)
            {
                AddCombatSpellbookCard(
                    skill,
                    copyNumbers,
                    "PLAYED",
                    new Color32(139, 151, 173, 255));
            }
        }

        private void AddCombatSpellbookCard(
            SkillDefinition skill,
            Dictionary<SkillDefinition, int> copyNumbers,
            string state,
            Color stateColor)
        {
            if (skill == null)
                return;

            copyNumbers.TryGetValue(skill, out int copyNumber);
            copyNumber++;
            copyNumbers[skill] = copyNumber;
            CreateSpellbookSkill(
                _combatSpellbookContent,
                skill,
                copyNumber,
                state,
                stateColor);
        }

        private void BuildCombatSpellbookOverlay()
        {
            if (_battleRoot == null)
                return;

            _combatSpellbookPanel = CreatePanel(
                "Combat Spellbook Popup",
                _battleRoot,
                new Color32(20, 25, 33, 252));
            PlaceTopLeft(
                _combatSpellbookPanel,
                456f,
                70f,
                1008f,
                940f);
            Canvas canvas =
                _combatSpellbookPanel.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = CombatSpellbookSortingOrder;
            _combatSpellbookPanel.gameObject.AddComponent<GraphicRaycaster>();

            Outline outline =
                _combatSpellbookPanel.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(0, 0, 0, 230);
            outline.effectDistance = new Vector2(5f, -5f);

            _combatSpellbookTitle = CreateText(
                "Title",
                _combatSpellbookPanel,
                string.Empty,
                20,
                Ink,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            PlaceTopLeft(
                _combatSpellbookTitle.rectTransform,
                22f,
                10f,
                760f,
                34f);

            _combatSpellbookSubtitle = CreateText(
                "State",
                _combatSpellbookPanel,
                string.Empty,
                11,
                Muted,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            PlaceTopLeft(
                _combatSpellbookSubtitle.rectTransform,
                22f,
                46f,
                850f,
                28f);

            Button close = CreateButton(
                "Close Combat Spellbook",
                _combatSpellbookPanel,
                "CLOSE",
                11,
                Ink,
                PanelRaised,
                CloseCombatSpellbook);
            PlaceTopLeft(
                close.GetComponent<RectTransform>(),
                892f,
                12f,
                94f,
                36f);

            _combatSpellbookContent = CreatePanel(
                "Skills",
                _combatSpellbookPanel,
                new Color32(14, 18, 24, 255));
            PlaceTopLeft(
                _combatSpellbookContent,
                13f,
                92f,
                982f,
                820f);
            GridLayoutGroup layout =
                _combatSpellbookContent.gameObject
                    .AddComponent<GridLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.cellSize = new Vector2(232f, 258f);
            layout.spacing = new Vector2(8f, 8f);
            layout.startCorner = GridLayoutGroup.Corner.UpperLeft;
            layout.startAxis = GridLayoutGroup.Axis.Horizontal;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 4;

            _combatSpellbookPanel.gameObject.SetActive(false);
        }

        private void CloseCombatSpellbook()
        {
            if (_combatSpellbookPanel != null)
                _combatSpellbookPanel.gameObject.SetActive(false);
            _combatSpellbookCharacter = null;
            _combatSpellbookRenderedDrawCount = -1;
            _combatSpellbookRenderedDiscardCount = -1;
            _combatSpellbookRenderedActiveCount = -1;
            HideTooltip();
        }

        private CombatantRuntimeState FindCombatant(
            CharacterState character)
        {
            if (_battle == null || character == null)
                return null;

            foreach (CombatantRuntimeState combatant in _battle.Players)
            {
                if (ReferenceEquals(combatant.Character, character))
                    return combatant;
            }
            foreach (CombatantRuntimeState combatant in _battle.Enemies)
            {
                if (ReferenceEquals(combatant.Character, character))
                    return combatant;
            }

            return null;
        }

        private void CreateSpellbookSkill(
            RectTransform parent,
            SkillDefinition skill,
            int copyNumber,
            string combatState = null,
            Color? combatStateColor = null)
        {
            bool uncommon = skill.Rarity == SkillRarity.Uncommon;
            Color outer = uncommon
                ? (Color)new Color32(55, 105, 65, 255)
                : (Color)new Color32(93, 94, 91, 255);
            Color parchment = uncommon
                ? (Color)new Color32(184, 211, 163, 255)
                : (Color)new Color32(215, 204, 174, 255);
            Color ink = new Color32(46, 38, 29, 255);
            if (combatStateColor.HasValue)
                outer = Color.Lerp(outer, combatStateColor.Value, 0.22f);

            RectTransform cardRoot = CreatePanel(
                string.IsNullOrEmpty(combatState)
                    ? $"{skill.Name} {copyNumber}"
                    : $"{combatState} // {skill.Name} {copyNumber}",
                parent,
                outer);
            Outline border = cardRoot.gameObject.AddComponent<Outline>();
            border.effectColor = uncommon
                ? (Color)new Color32(112, 218, 126, 255)
                : (Color)new Color32(158, 154, 142, 255);
            border.effectDistance = new Vector2(2f, -2f);

            RectTransform page = CreatePanel(
                "Parchment",
                cardRoot,
                parchment);
            Stretch(page, 7f);

            Image art = CreateImage(
                "Printed Illustration",
                page,
                LoadSprite(skill.IconResource),
                Color.white,
                true);
            PlaceTopLeft(art.rectTransform, 10f, 10f, 198f, 90f);
            art.raycastTarget = false;

            RectTransform wash = CreatePanel(
                "Ink Wash",
                art.rectTransform,
                new Color(
                    skill.Accent.r,
                    skill.Accent.g,
                    skill.Accent.b,
                    0.14f));
            Stretch(wash);
            wash.GetComponent<Image>().raycastTarget = false;

            Text rarity = CreateText(
                "Rarity",
                page,
                string.IsNullOrEmpty(combatState)
                    ? (uncommon
                        ? "UNCOMMON SKILL"
                        : $"COMMON SKILL  //  COPY {copyNumber}")
                    : $"{combatState}  //  " +
                      (uncommon
                          ? "UNCOMMON"
                          : $"COMMON #{copyNumber}"),
                9,
                combatStateColor ??
                    (uncommon
                        ? (Color)new Color32(31, 103, 45, 255)
                        : (Color)new Color32(87, 79, 67, 255)),
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            PlaceTopLeft(rarity.rectTransform, 10f, 102f, 198f, 20f);

            Text name = CreateText(
                "Name",
                page,
                skill.Name.ToUpperInvariant(),
                15,
                ink,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            PlaceTopLeft(name.rectTransform, 8f, 122f, 202f, 34f);
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 11;
            name.resizeTextMaxSize = 15;

            Text effect = CreateText(
                "Effect",
                page,
                skill.Effect,
                11,
                ink,
                TextAnchor.UpperCenter,
                FontStyle.Normal);
            PlaceTopLeft(effect.rectTransform, 12f, 158f, 194f, 58f);

            Text timing = CreateText(
                "Timing and Cost",
                page,
                SkillTimingAndCost(skill),
                11,
                new Color32(69, 54, 38, 255),
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            PlaceTopLeft(timing.rectTransform, 10f, 218f, 198f, 24f);
        }

        private static string SkillTimingAndCost(
            SkillDefinition skill)
        {
            if (skill == null)
                return string.Empty;

            string cost = string.Empty;
            if (skill.StaminaCost > 0)
                cost = $"{skill.StaminaCost} SP";
            if (skill.ManaCost > 0)
            {
                cost =
                    string.IsNullOrEmpty(cost)
                        ? $"{skill.ManaCost} MP"
                        : $"{cost} + {skill.ManaCost} MP";
            }

            return string.IsNullOrEmpty(cost)
                ? $"{skill.Seconds:0.#}s  //  NO COST"
                : $"{skill.Seconds:0.#}s  //  {cost}";
        }

        #endregion

        #region Shop

        private void ShowShop()
        {
            _partyManagementOpen = false;
            _shopOpen = true;
            _formationLane = null;
            _reserveGrid = null;
            _partyCapacityText = null;
            ClearChildren(_managementContent);
            _managementTitle.text = "EQUINOX  //  SHOP";

            Text stockTitle = CreateText(
                "StockTitle",
                _managementContent,
                "MERCHANT STOCK",
                18,
                Gold,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            PlaceTopLeft(stockTitle.rectTransform, 0f, 0f, 380f, 30f);

            _shopWalletText = CreateText(
                "ShopWallet",
                _managementContent,
                string.Empty,
                15,
                Gold,
                TextAnchor.MiddleRight,
                FontStyle.Bold);
            PlaceTopLeft(_shopWalletText.rectTransform, 620f, 0f, 362f, 30f);

            Text stockHint = CreateText(
                "StockHint",
                _managementContent,
                "Every item uses its real horizontal footprint. Purchases need matching contiguous backpack space.",
                12,
                Muted,
                TextAnchor.MiddleLeft,
                FontStyle.Normal);
            PlaceTopLeft(stockHint.rectTransform, 0f, 30f, 982f, 26f);

            _shopStockRoot = CreatePanel(
                "Merchant Stock",
                _managementContent,
                new Color32(15, 20, 27, 255));
            PlaceTopLeft(_shopStockRoot, 0f, 62f, 982f, 348f);
            GridLayoutGroup stockGrid = _shopStockRoot.gameObject.AddComponent<GridLayoutGroup>();
            stockGrid.padding = new RectOffset(10, 10, 10, 10);
            stockGrid.cellSize = new Vector2(234f, 158f);
            stockGrid.spacing = new Vector2(8f, 12f);
            stockGrid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            stockGrid.startAxis = GridLayoutGroup.Axis.Horizontal;
            stockGrid.childAlignment = TextAnchor.UpperLeft;
            stockGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            stockGrid.constraintCount = 4;

            Text sellTitle = CreateText(
                "SellTitle",
                _managementContent,
                "SELL FROM BACKPACK  //  HALF VALUE",
                18,
                Teal,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            PlaceTopLeft(sellTitle.rectTransform, 0f, 434f, 540f, 30f);

            Text sellHint = CreateText(
                "SellHint",
                _managementContent,
                "Only items currently in the backpack can be sold. Unequip an item first if you want to sell it.",
                12,
                Muted,
                TextAnchor.MiddleLeft,
                FontStyle.Normal);
            PlaceTopLeft(sellHint.rectTransform, 0f, 464f, 982f, 26f);

            _shopSellRoot = CreatePanel(
                "Backpack Sale",
                _managementContent,
                new Color32(15, 20, 27, 255));
            PlaceTopLeft(_shopSellRoot, 0f, 496f, 982f, 360f);
            GridLayoutGroup sellGrid = _shopSellRoot.gameObject.AddComponent<GridLayoutGroup>();
            sellGrid.padding = new RectOffset(8, 8, 8, 8);
            sellGrid.cellSize = new Vector2(234f, 104f);
            sellGrid.spacing = new Vector2(10f, 10f);
            sellGrid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            sellGrid.startAxis = GridLayoutGroup.Axis.Horizontal;
            sellGrid.childAlignment = TextAnchor.UpperLeft;
            sellGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            sellGrid.constraintCount = 4;

            RebuildShop();
        }

        private void RebuildShop()
        {
            if (!_shopOpen || _shopStockRoot == null || _shopSellRoot == null)
                return;

            ClearChildren(_shopStockRoot);
            ClearChildren(_shopSellRoot);

            if (_shopWalletText != null)
            {
                _shopWalletText.text =
                    $"{_gold} GOLD  //  {BackpackFreeSlots()} BACKPACK SPACES FREE";
            }

            foreach (ItemDefinition definition in _shopStock)
                CreateShopStockCard(definition);

            int itemsForSale = 0;
            for (int index = 0; index < _backpack.Count; index++)
            {
                ItemInstance item = _backpack[index];
                if (item == null)
                    continue;

                CreateShopSaleCard(item, index);
                itemsForSale++;
            }

            if (itemsForSale == 0)
            {
                Text empty = CreateText(
                    "NothingToSell",
                    _shopSellRoot,
                    "The backpack is empty.",
                    15,
                    Muted,
                    TextAnchor.MiddleCenter,
                    FontStyle.Italic);
                empty.rectTransform.sizeDelta = new Vector2(950f, 104f);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_shopStockRoot);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_shopSellRoot);
        }

        private void CreateShopStockCard(ItemDefinition definition)
        {
            RectTransform card = CreatePanel(
                $"Buy {definition.Name}",
                _shopStockRoot,
                PanelRaised);

            RectTransform accent = CreatePanel("Accent", card, definition.Accent);
            PlaceTopLeft(accent, 0f, 0f, 5f, 158f);

            float iconWidth = 48f + (definition.SlotWidth - 1) * 26f;
            RectTransform iconFrame = CreatePanel(
                "IconFrame",
                card,
                ItemBaseColor(definition.Rarity));
            PlaceTopLeft(iconFrame, 12f, 12f, iconWidth, 82f);
            Outline iconBorder = iconFrame.gameObject.AddComponent<Outline>();
            iconBorder.effectColor = ItemBorderColor(definition.Rarity);
            iconBorder.effectDistance = new Vector2(2f, -2f);
            iconBorder.useGraphicAlpha = false;
            Image icon = CreateImage(
                "Icon",
                iconFrame,
                LoadSprite(definition.IconResource),
                Color.white,
                true);
            Stretch(icon.rectTransform, 7f);
            icon.raycastTarget = false;

            Text name = CreateText(
                "Name",
                card,
                definition.Name.ToUpperInvariant(),
                15,
                Ink,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            float textLeft = 20f + iconWidth;
            float textWidth = 224f - textLeft;
            PlaceTopLeft(name.rectTransform, textLeft, 8f, textWidth, 28f);

            Text effect = CreateText(
                "Effect",
                card,
                CompactItemEffect(definition),
                10,
                definition.Accent,
                TextAnchor.UpperLeft,
                FontStyle.Bold);
            PlaceTopLeft(effect.rectTransform, textLeft, 38f, textWidth, 38f);

            Text slot = CreateText(
                "Slot",
                card,
                $"{definition.SlotWidth} {(definition.SlotWidth == 1 ? "SLOT" : "SLOTS")}  //  " +
                ItemTagsText(definition),
                9,
                Muted,
                TextAnchor.MiddleLeft,
                FontStyle.Normal);
            PlaceTopLeft(slot.rectTransform, textLeft, 78f, textWidth, 20f);

            ItemDefinition captured = definition;
            Button buy = CreateButton(
                "Buy",
                card,
                $"BUY  //  {definition.GoldValue} GOLD",
                12,
                Ink,
                new Color32(74, 60, 34, 255),
                () => BuyItem(captured));
            PlaceTopLeft(buy.GetComponent<RectTransform>(), 12f, 112f, 210f, 34f);
        }

        private void CreateShopSaleCard(ItemInstance item, int backpackIndex)
        {
            ItemDefinition definition = item.Definition;
            RectTransform card = CreatePanel(
                $"Sell {definition.Name} {item.Serial}",
                _shopSellRoot,
                PanelRaised);

            RectTransform accent = CreatePanel("Accent", card, definition.Accent);
            PlaceTopLeft(accent, 0f, 0f, 4f, 104f);

            float iconWidth = 54f + (definition.SlotWidth - 1) * 22f;
            RectTransform iconFrame = CreatePanel(
                "IconFrame",
                card,
                ItemBaseColor(definition.Rarity));
            PlaceTopLeft(iconFrame, 10f, 12f, iconWidth, 80f);
            Outline iconBorder = iconFrame.gameObject.AddComponent<Outline>();
            iconBorder.effectColor = ItemBorderColor(definition.Rarity);
            iconBorder.effectDistance = new Vector2(2f, -2f);
            iconBorder.useGraphicAlpha = false;
            Image icon = CreateImage(
                "Icon",
                iconFrame,
                LoadSprite(definition.IconResource),
                Color.white,
                true);
            Stretch(icon.rectTransform, 5f);
            icon.raycastTarget = false;

            Text name = CreateText(
                "Name",
                card,
                definition.Name.ToUpperInvariant(),
                12,
                Ink,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            float textLeft = 20f + iconWidth;
            float textWidth = 224f - textLeft;
            PlaceTopLeft(name.rectTransform, textLeft, 7f, textWidth, 24f);

            Text effect = CreateText(
                "Effect",
                card,
                CompactItemEffect(definition),
                10,
                definition.Accent,
                TextAnchor.UpperLeft,
                FontStyle.Bold);
            PlaceTopLeft(effect.rectTransform, textLeft, 30f, textWidth, 28f);

            int capturedIndex = backpackIndex;
            Button sell = CreateButton(
                "Sell",
                card,
                $"SELL  //  {SellValue(definition)} GOLD",
                10,
                Ink,
                new Color32(38, 76, 67, 255),
                () => SellBackpackItem(capturedIndex));
            PlaceTopLeft(
                sell.GetComponent<RectTransform>(),
                textLeft,
                66f,
                textWidth - 2f,
                28f);
        }

        private void BuyItem(ItemDefinition definition)
        {
            if (definition == null)
                return;

            int emptySlot = FirstBackpackPlacement(definition.SlotWidth);
            if (emptySlot < 0)
            {
                ShowMessage(
                    "NO CONTIGUOUS SPACE",
                    $"{definition.Name} needs {definition.SlotWidth} adjacent horizontal " +
                    $"{(definition.SlotWidth == 1 ? "cell" : "cells")} in one backpack row.",
                    Red);
                return;
            }

            if (_gold < definition.GoldValue)
            {
                ShowMessage(
                    "NOT ENOUGH GOLD",
                    $"{definition.Name} costs {definition.GoldValue} gold. You have {_gold}.",
                    Red);
                return;
            }

            ItemInstance purchasedItem = new ItemInstance(definition);
            _backpack[emptySlot] = purchasedItem;
            _expectedItemCount++;
            if (!ValidateInventoryIntegrity(out string integrityError))
            {
                _backpack[emptySlot] = null;
                _expectedItemCount--;
                Debug.LogError($"[Equinox] Purchase rolled back: {integrityError}");
                ShowMessage(
                    "PURCHASE CANCELLED",
                    "The inventory safety check restored your backpack.",
                    Red);
                return;
            }

            _gold -= definition.GoldValue;
            RefreshAllItemSlots();
            UpdateResourceCounters();
            RebuildShop();
            ShowMessage(
                "PURCHASED",
                $"{definition.Name} was placed in the backpack using " +
                $"{definition.SlotWidth} horizontal " +
                $"{(definition.SlotWidth == 1 ? "cell" : "cells")}.",
                definition.Accent);
        }

        private void SellBackpackItem(int backpackIndex)
        {
            if (backpackIndex < 0 || backpackIndex >= _backpack.Count)
                return;

            ItemInstance item = _backpack[backpackIndex];
            if (item == null)
            {
                RebuildShop();
                return;
            }

            _backpack[backpackIndex] = null;
            _expectedItemCount--;
            if (!ValidateInventoryIntegrity(out string integrityError))
            {
                _backpack[backpackIndex] = item;
                _expectedItemCount++;
                Debug.LogError($"[Equinox] Sale rolled back: {integrityError}");
                ShowMessage(
                    "SALE CANCELLED",
                    "The inventory safety check restored your backpack.",
                    Red);
                return;
            }

            int salePrice = SellValue(item.Definition);
            _gold += salePrice;
            RefreshAllItemSlots();
            UpdateResourceCounters();
            RebuildShop();
            ShowMessage(
                "ITEM SOLD",
                $"{item.Definition.Name} sold for {salePrice} gold.",
                Gold);
        }

        #endregion

        #region Journey and combat presentation

        private void ShowJourneySelection()
        {
            _partyManagementOpen = false;
            _shopOpen = false;
            _shopStockRoot = null;
            _shopSellRoot = null;
            _shopWalletText = null;
            ClearChildren(_managementContent);
            _managementTitle.text = "EQUINOX  //  JOURNEYS";

            Text heading = CreateText(
                "Heading",
                _managementContent,
                "FIRST JOURNEY  //  ROADSIDE AMBUSH",
                23,
                Ink,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            PlaceTopLeft(heading.rectTransform, 20f, 10f, 700f, 40f);

            Text difficulty = CreateText(
                "Difficulty",
                _managementContent,
                "LOW RISK",
                14,
                Teal,
                TextAnchor.MiddleRight,
                FontStyle.Bold);
            PlaceTopLeft(difficulty.rectTransform, 720f, 12f, 242f, 36f);

            Text description = CreateText(
                "Description",
                _managementContent,
                "A pack of corrupted beasts blocks the old marsh road. Item effects fire automatically; " +
                "the fight ends only when every character on one side has fallen.",
                14,
                Muted,
                TextAnchor.UpperLeft,
                FontStyle.Normal);
            PlaceTopLeft(description.rectTransform, 20f, 58f, 942f, 58f);

            RectTransform encounter = CreatePanel(
                "Encounter",
                _managementContent,
                new Color32(15, 20, 27, 255));
            PlaceTopLeft(encounter, 20f, 132f, 942f, 486f);

            Text enemyTitle = CreateText(
                "EnemyTitle",
                encounter,
                "ENEMY FORMATION  //  9 OF 10 SPACES",
                16,
                Red,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            PlaceTopLeft(enemyTitle.rectTransform, 22f, 14f, 898f, 32f);

            List<CharacterState> previewEnemies = PlanningCatalog.CreateFirstJourneyEnemies();
            for (int index = 0; index < previewEnemies.Count; index++)
            {
                CharacterState enemy = previewEnemies[index];
                CharacterDefinition definition = enemy.Definition;
                RectTransform card = CreatePanel(
                    $"Preview {definition.Name}",
                    encounter,
                    PanelRaised);
                PlaceTopLeft(card, 22f + index * 298f, 62f, 280f, 224f);

                Image portrait = CreateImage(
                    "Portrait",
                    card,
                    LoadSprite(definition.PortraitResource),
                    Color.white,
                    true);
                PlaceTopLeft(portrait.rectTransform, 10f, 10f, 94f, 142f);
                portrait.raycastTarget = false;

                Text name = CreateText(
                    "Name",
                    card,
                    definition.Name.ToUpperInvariant(),
                    14,
                    Ink,
                    TextAnchor.UpperLeft,
                    FontStyle.Bold);
                PlaceTopLeft(name.rectTransform, 114f, 12f, 154f, 42f);

                CharacterDerivedStats stats = enemy.GetDerivedStats();
                Text data = CreateText(
                    "Data",
                    card,
                    $"SIZE {definition.FormationSize}  //  LVL {enemy.Level}\n" +
                    $"HP {stats.MaxHealth}  ARMOR {stats.DamageReduction}\n" +
                    $"STR {stats.Strength}  AGI {stats.Agility}",
                    11,
                    Muted,
                    TextAnchor.UpperLeft,
                    FontStyle.Normal);
                PlaceTopLeft(data.rectTransform, 114f, 62f, 154f, 82f);

                Text equipment = CreateText(
                    "Equipment",
                    card,
                    EnemyEquipmentSummary(enemy),
                    10,
                    definition.FormationSize == 4 ? Gold : Red,
                    TextAnchor.UpperLeft,
                    FontStyle.Bold);
                PlaceTopLeft(equipment.rectTransform, 10f, 164f, 258f, 48f);
            }

            Text rules = CreateText(
                "Rules",
                encounter,
                $"COMPANY CAPACITY  {PartyUsedCapacity()} / {FormationCapacity}\n" +
                $"VICTORY REWARD  {FirstJourneyGoldReward} GOLD\n" +
                "HP, MP, and SP remaining after combat persist when the company returns.",
                14,
                Ink,
                TextAnchor.UpperLeft,
                FontStyle.Bold);
            PlaceTopLeft(rules.rectTransform, 24f, 322f, 894f, 104f);

            int living = CountLivingCharacters(_party);
            Text readiness = CreateText(
                "Readiness",
                _managementContent,
                $"{living} OF {_party.Count} PARTY MEMBERS ARE READY",
                14,
                living > 0 ? Teal : Red,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            PlaceTopLeft(readiness.rectTransform, 210f, 648f, 562f, 34f);

            Button begin = CreateButton(
                "BeginJourney",
                _managementContent,
                "BEGIN JOURNEY",
                17,
                Ink,
                NavigationSurface,
                StartFirstJourney);
            ConfigureStableButtonSurface(begin, NavigationSurface);
            PlaceTopLeft(begin.GetComponent<RectTransform>(), 271f, 704f, 440f, 68f);

            Text warning = CreateText(
                "Warning",
                _managementContent,
                "Equipment is locked once combat begins. The backpack remains available for inspection.",
                12,
                Muted,
                TextAnchor.MiddleCenter,
                FontStyle.Italic);
            PlaceTopLeft(warning.rectTransform, 100f, 792f, 782f, 34f);
        }

        private void StartFirstJourney()
        {
            if (_party.Count == 0 || CountLivingCharacters(_party) == 0)
            {
                ShowMessage(
                    "NO LIVING PARTY",
                    "Add at least one living hero before beginning the journey.",
                    Red);
                return;
            }

            if (PartyUsedCapacity() > FormationCapacity)
            {
                ShowMessage(
                    "FORMATION TOO LARGE",
                    $"The company may use at most {FormationCapacity} formation spaces.",
                    Red);
                return;
            }

            CaptureLivePartyHealth();
            _journeyEnemies = PlanningCatalog.CreateFirstJourneyEnemies();
            if (FormationRules.UsedCapacity(_journeyEnemies) > FormationCapacity)
            {
                Debug.LogError("[Equinox] First journey enemy formation exceeds ten spaces.");
                return;
            }

            if (_backpackPanel != null)
                _backpackPanel.gameObject.SetActive(false);
            HideTooltip();
            _inventoryLocked = true;
            _journeyResolved = false;
            _battlePaused = false;
            _battleLogHistory.Clear();
            _enemyExitAnimations.Clear();
            _enemyReflowAnimations.Clear();
            _planningRoot.gameObject.SetActive(false);
            SetPersistentHudCombatPosition(true);

            _battle = new JourneyBattleState(_party, _journeyEnemies);
            _battle.EventRaised += OnBattleEvent;
            BuildBattleScreen();
            _battleRunning = _battle.Outcome == JourneyBattleOutcome.Running;
            UpdateBattlePresentation();

            if (!_battleRunning)
                TryFinishResolvedBattle();
        }

        private void BuildBattleScreen()
        {
            RectTransform canvasRect = RootCanvas.GetComponent<RectTransform>();
            _battleRoot = CreatePanel("First Journey Battle", canvasRect, Background);
            Stretch(_battleRoot);
            _battleRoot.SetSiblingIndex(_planningRoot.GetSiblingIndex() + 1);
            BuildCombatEffectsLayer();

            // The lodge formation is the visual backbone of the game. Move the
            // actual party hierarchy into combat instead of rebuilding scaled
            // copies, preserving every character's exact screen position.
            _partyRoot.SetParent(_battleRoot, false);
            PlaceTopLeft(_partyRoot, 20f, 20f, 820f, 1040f);
            _battlePlayerRoot = _partyRoot;

            _battleEnemyRoot = CreateRect(
                "Enemy Formation",
                _battleRoot);
            PlaceTopLeft(_battleEnemyRoot, 1080f, 20f, 820f, 1040f);
            ConfigureCombatFormationLayout(
                _battleEnemyRoot,
                TextAnchor.UpperRight);

            RectTransform status = CreatePanel(
                "Battle Status",
                _battleRoot,
                new Color32(18, 23, 31, 255));
            PlaceTopLeft(status, 852f, 20f, 216f, 136f);

            Text title = CreateText(
                "Title",
                status,
                "FIRST JOURNEY\nROADSIDE AMBUSH",
                16,
                Ink,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            PlaceTopLeft(title.rectTransform, 8f, 5f, 200f, 44f);

            _battleClockText = CreateText(
                "BattleClock",
                status,
                "00:00",
                23,
                Gold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            PlaceTopLeft(_battleClockText.rectTransform, 8f, 52f, 96f, 36f);

            _battlePauseButton = CreateButton(
                "PauseBattle",
                status,
                "PAUSE",
                11,
                Ink,
                new Color32(55, 64, 78, 255),
                ToggleBattlePause);
            PlaceTopLeft(
                _battlePauseButton.GetComponent<RectTransform>(),
                112f,
                53f,
                96f,
                34f);
            _battlePauseLabel =
                _battlePauseButton.GetComponentInChildren<Text>();

            _battleStateText = CreateText(
                "BattleState",
                status,
                string.Empty,
                10,
                Teal,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            PlaceTopLeft(_battleStateText.rectTransform, 8f, 92f, 200f, 34f);

            RectTransform center = CreatePanel(
                "Battle Feed",
                _battleRoot,
                new Color32(18, 23, 31, 245));
            PlaceTopLeft(center, 852f, 168f, 216f, 698f);

            Text feedTitle = CreateText(
                "FeedTitle",
                center,
                "BATTLE FEED",
                12,
                Gold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            PlaceTopLeft(feedTitle.rectTransform, 10f, 8f, 196f, 26f);

            _battleLogText = CreateText(
                "BattleLog",
                center,
                "Items and skills are charging...",
                10,
                Ink,
                TextAnchor.UpperLeft,
                FontStyle.Normal);
            _battleLogText.verticalOverflow = VerticalWrapMode.Truncate;
            PlaceTopLeft(_battleLogText.rectTransform, 12f, 40f, 192f, 642f);

            RectTransform battleResources = CreatePanel(
                "Battle Resources",
                _battleRoot,
                new Color32(18, 23, 31, 245));
            PlaceTopLeft(battleResources, 852f, 878f, 216f, 70f);

            _battleWeekText = CreateText(
                "Battle Week",
                battleResources,
                string.Empty,
                13,
                Teal,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            PlaceTopLeft(_battleWeekText.rectTransform, 8f, 8f, 96f, 54f);

            RectTransform divider = CreatePanel(
                "Resource Divider",
                battleResources,
                new Color32(62, 71, 84, 255));
            PlaceTopLeft(divider, 107f, 11f, 2f, 48f);

            _battleGoldText = CreateText(
                "Battle Gold",
                battleResources,
                string.Empty,
                13,
                Gold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            PlaceTopLeft(_battleGoldText.rectTransform, 112f, 8f, 96f, 54f);
            UpdateResourceCounters();

            foreach (CombatantRuntimeState enemy in _battle.Enemies)
                CreateCombatCharacterView(enemy, _battleEnemyRoot, true);
            foreach (CombatantRuntimeState player in _battle.Players)
                BindExistingPartyCombatantView(player);

            RebuildBattleItemPresentationAfterLayout();
            // The nested prefab layout groups finish resolving at the end of the
            // frame. Repeat twice after that point so multi-slot item bounds use
            // the final combat-prefab geometry, rather than one-cell placeholders.
            _battleLayoutRefreshFramesRemaining = 2;
        }

        private void BindExistingPartyCombatantView(
            CombatantRuntimeState combatant)
        {
            if (combatant?.Character == null ||
                !_characterObjects.TryGetValue(
                    combatant.Character,
                    out GameObject instance) ||
                instance == null)
            {
                Debug.LogError(
                    "[Equinox] The lodge party view was unavailable when combat began.");
                return;
            }

            _combatantObjects[combatant] = instance;
            CanvasGroup group = EnsureCanvasGroup(instance);
            if (group != null)
                group.alpha = combatant.IsAlive ? 1f : 0.48f;

            BindCharacterData(instance, combatant.Character);
            foreach (PlanningItemSlotView view in _partySlotViews)
            {
                if (view != null &&
                    ReferenceEquals(view.Character, combatant.Character) &&
                    !_battleSlotViews.Contains(view))
                {
                    _battleSlotViews.Add(view);
                }
            }
            BindCombatSkillSlots(instance, combatant);

            if (!combatant.IsAlive)
                SetCombatantFallen(combatant);
        }

        private static void ConfigureCombatFormationLayout(
            RectTransform root,
            TextAnchor alignment)
        {
            VerticalLayoutGroup layout = root.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = CombatFormationSpacing;
            layout.childAlignment = alignment;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
        }

        private void CreateCombatCharacterView(
            CombatantRuntimeState combatant,
            RectTransform parent,
            bool useEnemyPrefab)
        {
            CharacterState character = combatant.Character;
            int size = FormationSizeFor(character);
            string resourcePath =
                PlanningResourcePaths.CharacterPrefab(
                    useEnemyPrefab,
                    size);
            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null)
            {
                ShowMissingPrefab(parent, $"Missing combat prefab: {resourcePath}");
                return;
            }

            // Every one of the ten targeting lanes has the same screen height.
            // The formation never expands or contracts according to party size;
            // unused lanes remain visibly empty.
            float scaledHeight = size * CombatFormationSlotHeight;
            RectTransform wrapper = CreateRect(
                $"Formation Wrapper {character.Definition.Name}",
                parent);
            wrapper.sizeDelta = new Vector2(820f, scaledHeight);
            AddLayoutElement(wrapper, 820f, scaledHeight);

            GameObject instance = Instantiate(prefab, wrapper, false);
            instance.name =
                $"{character.Definition.Name} // " +
                $"{(useEnemyPrefab ? "Enemy" : "Hero")} {size}";
            CanvasGroup combatCanvasGroup = EnsureCanvasGroup(instance);
            if (combatCanvasGroup != null)
                combatCanvasGroup.alpha = combatant.IsAlive ? 1f : 0.48f;

            RectTransform rootRect = instance.GetComponent<RectTransform>();
            if (rootRect != null)
            {
                rootRect.anchorMin = useEnemyPrefab
                    ? new Vector2(1f, 1f)
                    : new Vector2(0f, 1f);
                rootRect.anchorMax = rootRect.anchorMin;
                rootRect.pivot = rootRect.anchorMin;
                rootRect.anchoredPosition = Vector2.zero;
                rootRect.localScale = new Vector3(
                    CombatFormationVisualScale,
                    CombatFormationVisualScale,
                    1f);
                rootRect.sizeDelta = new Vector2(820f, size * 100f);
            }

            _combatantObjects[combatant] = instance;
            BindCharacterData(instance, character);
            BindCombatItemSlots(instance, combatant);
            BindCombatSkillSlots(instance, combatant);
            if (!combatant.IsAlive)
                SetCombatantFallen(combatant);
        }

        private void BindCombatItemSlots(
            GameObject characterObject,
            CombatantRuntimeState combatant)
        {
            InventorySlot[] slots =
                characterObject.GetComponentsInChildren<InventorySlot>(true);
            List<PlanningItemSlotView> characterViews =
                new List<PlanningItemSlotView>();
            int trinketIndex = 0;
            foreach (InventorySlot narviaSlot in slots)
            {
                string slotName = narviaSlot.gameObject.name;
                if (slotName.IndexOf("Dark", StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;

                if (!TryDescribeEquipmentSlot(
                        slotName,
                        ref trinketIndex,
                        out EquipmentSlotId slotId,
                        out ItemSlotKind kind,
                        out string label))
                {
                    continue;
                }

                PlanningItemSlotView view =
                    narviaSlot.GetComponent<PlanningItemSlotView>();
                if (view == null)
                    view = narviaSlot.gameObject.AddComponent<PlanningItemSlotView>();
                view.ConfigurePrefabEquipment(
                    this,
                    combatant.Character,
                    slotId,
                    kind,
                    label);
                characterViews.Add(view);
                _battleSlotViews.Add(view);
                _slotViews.Add(view);
            }

            ApplySizeTwoEquipmentLayout(combatant.Character, characterViews);
            foreach (PlanningItemSlotView view in characterViews)
                view.Refresh();
        }

        private void BindCombatSkillSlots(
            GameObject characterObject,
            CombatantRuntimeState combatant)
        {
            if (characterObject == null || combatant?.Spellbook == null)
                return;

            Transform itemsCards =
                FindTransform(characterObject.transform, "ItemsCards");
            if (itemsCards == null)
                return;

            List<RectTransform> darkSlots = new List<RectTransform>();
            Transform book = FindTransform(itemsCards, "CardsDeckImage");
            for (int index = 0; index < itemsCards.childCount; index++)
            {
                Transform child = itemsCards.GetChild(index);
                if (child == book)
                    continue;

                RectTransform rect = child as RectTransform;
                if (rect == null ||
                    child.GetComponentInChildren<Image>(true) == null)
                    continue;

                // CharacterBasic defines ItemsCards as the book followed by
                // one direct dark slot per active skill. The slot's Image is
                // deliberately nested in the slot prefab, so requiring an
                // Image on this root incorrectly rejects every valid slot.
                darkSlots.Add(rect);
            }

            int count = Mathf.Min(
                darkSlots.Count,
                combatant.Spellbook.ActiveSlots.Count);
            for (int index = 0; index < count; index++)
            {
                CombatSkillSlotRuntimeState action =
                    combatant.Spellbook.ActiveSlots[index];
                CreateCombatSkillIndicator(darkSlots[index], action);
            }

            if (count < combatant.Spellbook.ActiveSlots.Count)
            {
                Debug.LogWarning(
                    $"[Equinox] {combatant.Character.Definition.Name} exposes " +
                    $"{darkSlots.Count} dark skill slots but needs " +
                    $"{combatant.Spellbook.ActiveSlots.Count}.");
            }
        }

        private void CreateCombatSkillIndicator(
            RectTransform slot,
            CombatSkillSlotRuntimeState action)
        {
            if (slot == null || action == null)
                return;

            RectTransform root = CreatePanel(
                $"Active Skill {action.SlotIndex + 1}",
                slot,
                new Color32(104, 99, 89, 255));
            Stretch(root, 4f);
            Canvas canvas = root.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = CombatSkillSortingOrder;
            root.gameObject.AddComponent<GraphicRaycaster>();
            CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>();
            group.interactable = true;
            group.blocksRaycasts = true;
            PlanningSkillView inspection =
                root.gameObject.AddComponent<PlanningSkillView>();
            inspection.Configure(this, action);

            Image art = CreateImage(
                "Printed Art",
                root,
                null,
                Color.white,
                true);
            PlaceTopLeft(art.rectTransform, 6f, 5f, 80f, 51f);
            art.raycastTarget = false;

            Image fill = CreatePanel(
                "Cast Timer",
                root,
                new Color32(100, 205, 184, 95)).GetComponent<Image>();
            fill.raycastTarget = false;
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;

            Text name = CreateText(
                "Skill Name",
                root,
                string.Empty,
                10,
                new Color32(43, 35, 27, 255),
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            PlaceTopLeft(name.rectTransform, 4f, 56f, 84f, 19f);
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 7;
            name.resizeTextMaxSize = 10;

            Text cost = CreateText(
                "Skill Cost",
                root,
                string.Empty,
                8,
                new Color32(57, 47, 36, 255),
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            PlaceTopLeft(cost.rectTransform, 4f, 75f, 84f, 14f);

            Text charge = CreateText(
                "Cast Percentage",
                root,
                string.Empty,
                11,
                Color.white,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            Stretch(charge.rectTransform, 2f);
            Outline outline = charge.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(0, 0, 0, 235);
            outline.effectDistance = new Vector2(1f, -1f);

            CombatSkillIndicator indicator = new CombatSkillIndicator
            {
                Action = action,
                Root = root,
                Background = root.GetComponent<Image>(),
                Art = art,
                Fill = fill,
                Name = name,
                Cost = cost,
                Charge = charge
            };
            _combatSkillIndicators[action] = indicator;
            UpdateCombatSkillIndicator(indicator);
        }

        private void UpdateCombatSkillIndicator(
            CombatSkillIndicator indicator)
        {
            if (indicator?.Action == null || indicator.Root == null)
                return;

            SkillDefinition skill = indicator.Action.Skill;
            bool ownerAlive = indicator.Action.Owner.IsAlive;
            indicator.Root.gameObject.SetActive(skill != null);
            if (skill == null)
                return;

            if (!ReferenceEquals(indicator.DisplayedSkill, skill))
            {
                indicator.DisplayedSkill = skill;
                bool uncommon =
                    skill.Rarity == SkillRarity.Uncommon;
                indicator.Background.color = uncommon
                    ? (Color)new Color32(112, 164, 102, 255)
                    : (Color)new Color32(184, 174, 148, 255);
                indicator.Art.sprite = LoadSprite(skill.IconResource);
                indicator.Name.text = skill.Name.ToUpperInvariant();
                indicator.Cost.text = SkillShortCost(skill);
            }

            float charge = ownerAlive
                ? Mathf.Clamp01(indicator.Action.Charge01)
                : 0f;
            RectTransform fillRect = indicator.Fill.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = new Vector2(1f, charge);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            bool canPay =
                indicator.Action.Owner.Character.CanSpendResources(
                    skill.ManaCost,
                    skill.StaminaCost);
            bool flashing =
                ownerAlive &&
                _battle != null &&
                _battle.ElapsedSeconds - indicator.Action.LastCastTime <= 0.18f;
            Color fillColor = flashing
                ? Color.white
                : canPay
                    ? skill.Accent
                    : Red;
            fillColor.a = flashing ? 0.78f : 0.42f;
            indicator.Fill.color = fillColor;
            indicator.Charge.text =
                !ownerAlive
                    ? "INACTIVE"
                    : charge >= 0.999f && !canPay
                        ? $"NEEDS\n{SkillShortCost(skill)}"
                        : $"{Mathf.RoundToInt(charge * 100f)}%";
        }

        private static string SkillShortCost(
            SkillDefinition skill)
        {
            if (skill == null)
                return string.Empty;
            if (skill.ManaCost > 0 && skill.StaminaCost > 0)
                return $"{skill.ManaCost}MP+{skill.StaminaCost}SP";
            if (skill.ManaCost > 0)
                return $"{skill.ManaCost} MP";
            if (skill.StaminaCost > 0)
                return $"{skill.StaminaCost} SP";
            return "FREE";
        }

        private void ClearCombatSkillIndicators()
        {
            foreach (CombatSkillIndicator indicator
                     in _combatSkillIndicators.Values)
            {
                if (indicator?.Root == null)
                    continue;
                indicator.Root.gameObject.SetActive(false);
                Destroy(indicator.Root.gameObject);
            }
            _combatSkillIndicators.Clear();
        }

        private void RebuildBattleItemPresentationAfterLayout()
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_battleEnemyRoot);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_battlePlayerRoot);
            foreach (GameObject combatantObject in _combatantObjects.Values)
            {
                if (combatantObject != null &&
                    combatantObject.transform is RectTransform characterRect)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(characterRect);
                }
            }
            Canvas.ForceUpdateCanvases();

            ClearCombatItemIndicators();
            foreach (PlanningItemSlotView view in _battleSlotViews)
            {
                if (view == null)
                    continue;

                view.Refresh();
                ItemInstance item = view.CurrentItem;
                if (item == null || !IsItemAnchor(view, item))
                    continue;

                CombatItemRuntimeState action = FindCombatItemAction(item);
                if (action != null)
                    CreateCombatItemIndicator(view, action);
            }
        }

        private void ClearCombatItemIndicators()
        {
            foreach (CombatItemIndicator indicator in _combatIndicators.Values)
            {
                if (indicator?.Root == null)
                    continue;

                indicator.Root.gameObject.SetActive(false);
                Destroy(indicator.Root.gameObject);
            }

            _combatIndicators.Clear();
        }

        private CombatItemRuntimeState FindCombatItemAction(ItemInstance item)
        {
            if (_battle == null || item == null)
                return null;

            CombatItemRuntimeState action =
                FindCombatItemAction(_battle.Players, item);
            return action ?? FindCombatItemAction(_battle.Enemies, item);
        }

        private static CombatItemRuntimeState FindCombatItemAction(
            IReadOnlyList<CombatantRuntimeState> combatants,
            ItemInstance item)
        {
            if (combatants == null)
                return null;

            for (int combatantIndex = 0;
                 combatantIndex < combatants.Count;
                 combatantIndex++)
            {
                CombatItemRuntimeState action =
                    combatants[combatantIndex].ItemActions.Find(
                        candidate => ReferenceEquals(candidate.Item, item));
                if (action != null)
                    return action;
            }

            return null;
        }

        private void CreateCombatItemIndicator(
            PlanningItemSlotView slotView,
            CombatItemRuntimeState action)
        {
            RectTransform overlay = CreateRect(
                "Usage Percentage",
                slotView.transform);
            RectTransform slotRect =
                slotView.GetComponent<RectTransform>();
            if (slotRect != null &&
                TryGetItemVisualLocalBounds(
                    slotView,
                    action.Item,
                    out Vector2 localMin,
                    out Vector2 localMax))
            {
                ApplyLocalBounds(
                    overlay,
                    slotRect,
                    localMin,
                    localMax,
                    5f);
            }
            else
            {
                Stretch(overlay, 5f);
                int width = Mathf.Max(1, action.Item.Definition.SlotWidth);
                float direction =
                    ItemVisualHorizontalDirection(slotView, action.Item);
                if (direction >= 0f)
                    overlay.anchorMax = new Vector2(width, 1f);
                else
                {
                    overlay.anchorMin = new Vector2(1f - width, 0f);
                    overlay.anchorMax = Vector2.one;
                }
            }
            Canvas overlayCanvas = overlay.gameObject.AddComponent<Canvas>();
            overlayCanvas.overrideSorting = true;
            overlayCanvas.sortingOrder = CombatIndicatorSortingOrder;
            CanvasGroup group = overlay.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            Color fillColor = action.Item.Definition.Accent;
            fillColor.a = 0.48f;
            RectTransform fill = CreatePanel("Charge Fill", overlay, fillColor);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(1f, action.Charge01);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            Image fillImage = fill.GetComponent<Image>();
            fillImage.raycastTarget = false;

            Text percent = CreateText(
                "Charge Percent",
                overlay,
                string.Empty,
                12,
                Color.white,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            Stretch(percent.rectTransform, 2f);
            percent.resizeTextForBestFit = true;
            percent.resizeTextMinSize = 8;
            percent.resizeTextMaxSize = 12;
            Outline outline = percent.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(0, 0, 0, 230);
            outline.effectDistance = new Vector2(1f, -1f);

            CombatItemIndicator indicator = new CombatItemIndicator
            {
                Action = action,
                Root = overlay,
                Fill = fillImage,
                Label = percent,
                Accent = action.Item.Definition.Accent
            };
            _combatIndicators[action] = indicator;
            UpdateCombatItemIndicator(indicator);
        }

        private void UpdateBattle(float deltaSeconds)
        {
            if (_battle == null || _journeyResolved)
                return;

            _battle.Step(deltaSeconds);
            UpdateBattlePresentation();
            if (_battle.Outcome != JourneyBattleOutcome.Running)
            {
                _battleRunning = false;
                TryFinishResolvedBattle();
            }
        }

        private void TryFinishResolvedBattle()
        {
            if (_battle == null ||
                _journeyResolved ||
                _battle.Outcome == JourneyBattleOutcome.Running ||
                _enemyExitAnimations.Count > 0 ||
                _floatingDamageAnimations.Count > 0 ||
                _combatItemProjectileAnimations.Count > 0)
            {
                return;
            }

            FinishJourney(_battle.Outcome);
        }

        private void UpdateBattlePresentation()
        {
            if (_battle == null)
                return;

            if (_battleClockText != null)
                _battleClockText.text = FormatBattleTime(_battle.ElapsedSeconds);
            if (_battleStateText != null && _battlePaused)
            {
                _battleStateText.text =
                    "PAUSED  //  HOVER CHARACTERS AND ITEMS TO INSPECT";
            }
            else if (_battleStateText != null)
            {
                _battleStateText.text =
                    $"COMPANY {CountLivingCombatants(_battle.Players)} / {_battle.Players.Count}   " +
                    $"•   ENEMIES {CountLivingCombatants(_battle.Enemies)} / {_battle.Enemies.Count}";
            }

            foreach (CombatItemIndicator indicator in _combatIndicators.Values)
                UpdateCombatItemIndicator(indicator);
            foreach (CombatSkillIndicator indicator
                     in _combatSkillIndicators.Values)
            {
                UpdateCombatSkillIndicator(indicator);
            }
            RefreshCombatSpellbookBadges();
            if (_combatSpellbookPanel != null &&
                _combatSpellbookPanel.gameObject.activeSelf)
            {
                RefreshCombatSpellbookView();
            }
        }

        private void ToggleBattlePause()
        {
            if (_battle == null ||
                !_battleRunning ||
                _journeyResolved ||
                _battle.Outcome != JourneyBattleOutcome.Running)
            {
                return;
            }

            _battlePaused = !_battlePaused;
            if (_battlePauseLabel != null)
                _battlePauseLabel.text = _battlePaused ? "RESUME" : "PAUSE";
            UpdateBattlePresentation();
        }

        private void UpdateCombatItemIndicator(CombatItemIndicator indicator)
        {
            if (indicator == null || indicator.Action == null || indicator.Fill == null)
                return;

            bool ownerActive = indicator.Action.Owner.IsAlive;
            float charge = ownerActive
                ? Mathf.Clamp01(indicator.Action.Charge01)
                : 0f;
            RectTransform fillRect = indicator.Fill.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = new Vector2(1f, charge);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            bool flashing =
                ownerActive &&
                _battle != null &&
                _battle.ElapsedSeconds - indicator.Action.LastUseTime <= 0.18f;
            Color color = flashing ? Color.white : indicator.Accent;
            color.a = flashing ? 0.82f : 0.48f;
            indicator.Fill.color = color;
            if (indicator.Label != null)
            {
                if (!ownerActive)
                {
                    indicator.Label.text = "INACTIVE";
                }
                else if (indicator.Action.IsHitCounter)
                {
                    indicator.Label.text =
                        $"{indicator.Action.CounterValue}/" +
                        $"{indicator.Action.Active.WeaponHitsRequired}\nHITS";
                }
                else
                {
                    indicator.Label.text = indicator.Action.IsPassive
                        ? "PASSIVE"
                        : $"{Mathf.RoundToInt(charge * 100f)}%";
                }
            }
        }

        private void OnBattleEvent(JourneyCombatEvent combatEvent)
        {
            if (combatEvent == null)
                return;

            if (combatEvent.Kind == JourneyCombatEventKind.Attack &&
                combatEvent.Target != null)
            {
                float projectileImpactDelay =
                    SpawnCombatItemProjectile(
                        combatEvent.ItemAction,
                        combatEvent.Target);
                if (combatEvent.Amount > 0)
                {
                    SpawnFloatingDamageNumber(
                        combatEvent.Target,
                        combatEvent.Amount,
                        projectileImpactDelay);
                }
            }

            string line =
                $"[{FormatBattleTime(combatEvent.Time)}] {combatEvent.Message}";
            _battleLogHistory.Add(line);
            RefreshVisibleBattleLog();

            RefreshCombatantView(combatEvent.Target);
            if (!ReferenceEquals(combatEvent.Actor, combatEvent.Target))
                RefreshCombatantView(combatEvent.Actor);
            if (combatEvent.Kind == JourneyCombatEventKind.Fallen)
                SetCombatantFallen(combatEvent.Target);
        }

        private void BuildCombatEffectsLayer()
        {
            if (_battleRoot == null)
                return;

            _combatEffectsLayer = CreateRect("Combat Effects", _battleRoot);
            Stretch(_combatEffectsLayer);
            Canvas canvas = _combatEffectsLayer.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = CombatEffectSortingOrder;
            CanvasGroup group =
                _combatEffectsLayer.gameObject.AddComponent<CanvasGroup>();
            group.ignoreParentGroups = true;
            group.interactable = false;
            group.blocksRaycasts = false;
        }

        private float SpawnCombatItemProjectile(
            CombatItemRuntimeState action,
            CombatantRuntimeState target)
        {
            if (_combatEffectsLayer == null ||
                action?.Item?.Definition == null ||
                target == null ||
                !TryGetCombatItemCenter(action, out Vector2 start) ||
                !TryGetCombatantPortraitCenter(target, out Vector2 end))
            {
                return 0f;
            }

            Sprite sprite = LoadSprite(action.Item.Definition.IconResource);
            if (sprite == null)
                return 0f;

            Image projectile = CreateImage(
                $"Thrown {action.Item.Definition.Name}",
                _combatEffectsLayer,
                sprite,
                Color.white,
                true);
            projectile.raycastTarget = false;
            RectTransform projectileRect = projectile.rectTransform;
            projectileRect.anchorMin = new Vector2(0.5f, 0.5f);
            projectileRect.anchorMax = new Vector2(0.5f, 0.5f);
            projectileRect.pivot = new Vector2(0.5f, 0.5f);
            projectileRect.anchoredPosition = start;
            int itemWidth = Mathf.Clamp(
                action.Item.Definition.SlotWidth,
                1,
                3);
            projectileRect.sizeDelta =
                new Vector2(52f + (itemWidth - 1) * 14f, 52f);
            CanvasGroup group =
                projectile.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            float distance = Vector2.Distance(start, end);
            float duration = Mathf.Clamp(
                distance / 2200f,
                CombatProjectileMinimumDuration,
                CombatProjectileMaximumDuration);
            float horizontalDirection = end.x >= start.x ? 1f : -1f;
            _combatItemProjectileAnimations.Add(
                new CombatItemProjectileAnimation
                {
                    Root = projectileRect,
                    CanvasGroup = group,
                    StartPosition = start,
                    EndPosition = end,
                    ArcHeight = Mathf.Clamp(
                        42f + distance * 0.025f,
                        48f,
                        76f),
                    Duration = duration,
                    SpinDegrees = -horizontalDirection * 105f
                });
            return duration * 0.82f;
        }

        private void SpawnFloatingDamageNumber(
            CombatantRuntimeState target,
            int amount,
            float delay)
        {
            if (_combatEffectsLayer == null ||
                amount <= 0 ||
                !TryGetCombatantPortraitCenter(target, out Vector2 center))
            {
                return;
            }

            int fontSize = Mathf.Clamp(
                22 + Mathf.RoundToInt(amount * 0.85f),
                25,
                50);
            Text damage = CreateText(
                "Normal Damage",
                _combatEffectsLayer,
                $"-{amount}",
                fontSize,
                Color.white,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            damage.horizontalOverflow = HorizontalWrapMode.Overflow;
            damage.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform damageRect = damage.rectTransform;
            damageRect.anchorMin = new Vector2(0.5f, 0.5f);
            damageRect.anchorMax = new Vector2(0.5f, 0.5f);
            damageRect.pivot = new Vector2(0.5f, 0.5f);
            damageRect.anchoredPosition = center;
            damageRect.sizeDelta = new Vector2(180f, 76f);
            damageRect.localScale = Vector3.one * 0.68f;

            Outline outline = damage.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(0, 0, 0, 245);
            outline.effectDistance = new Vector2(2f, -2f);
            CanvasGroup group = damage.gameObject.AddComponent<CanvasGroup>();
            group.alpha = delay > 0f ? 0f : 1f;
            group.interactable = false;
            group.blocksRaycasts = false;

            _floatingDamageAnimations.Add(
                new FloatingDamageAnimation
                {
                    Root = damageRect,
                    CanvasGroup = group,
                    StartPosition = center,
                    Delay = Mathf.Max(0f, delay)
                });
        }

        private bool TryGetCombatItemCenter(
            CombatItemRuntimeState action,
            out Vector2 center)
        {
            center = Vector2.zero;
            if (action?.Item == null)
                return false;

            PlanningItemSlotView source = _battleSlotViews.Find(
                view =>
                    view != null &&
                    ReferenceEquals(view.Character, action.Owner.Character) &&
                    ReferenceEquals(view.CurrentItem, action.Item) &&
                    IsItemAnchor(view, action.Item));
            if (source == null)
            {
                source = _battleSlotViews.Find(
                    view =>
                        view != null &&
                        ReferenceEquals(view.Character, action.Owner.Character) &&
                        view.EquipmentSlot == action.OriginSlot);
            }

            RectTransform sourceRect = null;
            if (source?.Draggable != null)
                sourceRect = source.Draggable.GetComponent<RectTransform>();
            if (sourceRect == null && source != null)
                sourceRect = source.GetComponent<RectTransform>();

            if (TryGetCombatEffectCenter(sourceRect, out center))
                return true;
            return TryGetCombatantPortraitCenter(action.Owner, out center);
        }

        private bool TryGetCombatantPortraitCenter(
            CombatantRuntimeState combatant,
            out Vector2 center)
        {
            center = Vector2.zero;
            if (combatant == null ||
                !_combatantObjects.TryGetValue(
                    combatant,
                    out GameObject characterObject) ||
                characterObject == null)
            {
                return false;
            }

            Image portrait =
                FindImage(characterObject.transform, "AvatarImage");
            RectTransform targetRect =
                portrait != null
                    ? portrait.rectTransform
                    : characterObject.GetComponent<RectTransform>();
            return TryGetCombatEffectCenter(targetRect, out center);
        }

        private bool TryGetCombatEffectCenter(
            RectTransform target,
            out Vector2 center)
        {
            center = Vector2.zero;
            if (_combatEffectsLayer == null ||
                target == null ||
                !target.gameObject.activeInHierarchy)
            {
                return false;
            }

            Bounds bounds =
                RectTransformUtility.CalculateRelativeRectTransformBounds(
                    _combatEffectsLayer,
                    target);
            center = new Vector2(bounds.center.x, bounds.center.y);
            return true;
        }

        private void UpdateCombatEffects(float deltaSeconds)
        {
            if (deltaSeconds <= 0f)
                return;

            UpdateCombatItemProjectiles(deltaSeconds);
            UpdateFloatingDamageNumbers(deltaSeconds);
            TryFinishResolvedBattle();
        }

        private void UpdateCombatItemProjectiles(float deltaSeconds)
        {
            for (int index =
                     _combatItemProjectileAnimations.Count - 1;
                 index >= 0;
                 index--)
            {
                CombatItemProjectileAnimation animation =
                    _combatItemProjectileAnimations[index];
                if (animation?.Root == null)
                {
                    _combatItemProjectileAnimations.RemoveAt(index);
                    continue;
                }

                animation.Elapsed += deltaSeconds;
                float progress = Mathf.Clamp01(
                    animation.Elapsed /
                    Mathf.Max(0.01f, animation.Duration));
                float eased = Mathf.SmoothStep(0f, 1f, progress);
                Vector2 position = Vector2.Lerp(
                    animation.StartPosition,
                    animation.EndPosition,
                    eased);
                position += Vector2.up *
                            (Mathf.Sin(progress * Mathf.PI) *
                             animation.ArcHeight);
                animation.Root.anchoredPosition = position;
                animation.Root.localRotation = Quaternion.Euler(
                    0f,
                    0f,
                    animation.SpinDegrees * eased);

                float scale = progress < 0.55f
                    ? Mathf.Lerp(0.72f, 1f, progress / 0.55f)
                    : Mathf.Lerp(1f, 0.48f, (progress - 0.55f) / 0.45f);
                animation.Root.localScale = Vector3.one * scale;
                if (animation.CanvasGroup != null)
                {
                    animation.CanvasGroup.alpha =
                        progress < 0.78f
                            ? 1f
                            : 1f - Mathf.InverseLerp(
                                0.78f,
                                1f,
                                progress);
                }

                if (progress < 1f)
                    continue;

                animation.Root.gameObject.SetActive(false);
                Destroy(animation.Root.gameObject);
                _combatItemProjectileAnimations.RemoveAt(index);
            }
        }

        private void UpdateFloatingDamageNumbers(float deltaSeconds)
        {
            for (int index = _floatingDamageAnimations.Count - 1;
                 index >= 0;
                 index--)
            {
                FloatingDamageAnimation animation =
                    _floatingDamageAnimations[index];
                if (animation?.Root == null)
                {
                    _floatingDamageAnimations.RemoveAt(index);
                    continue;
                }

                animation.Elapsed += deltaSeconds;
                float activeTime = animation.Elapsed - animation.Delay;
                if (activeTime < 0f)
                {
                    if (animation.CanvasGroup != null)
                        animation.CanvasGroup.alpha = 0f;
                    continue;
                }

                float progress = Mathf.Clamp01(
                    activeTime / FloatingDamageDuration);
                float eased = Mathf.SmoothStep(0f, 1f, progress);
                animation.Root.anchoredPosition =
                    animation.StartPosition +
                    Vector2.up * (FloatingDamageRise * eased);

                float scale = progress < 0.16f
                    ? Mathf.Lerp(0.68f, 1.14f, progress / 0.16f)
                    : Mathf.Lerp(
                        1.14f,
                        1f,
                        Mathf.InverseLerp(0.16f, 1f, progress));
                animation.Root.localScale = Vector3.one * scale;
                if (animation.CanvasGroup != null)
                {
                    animation.CanvasGroup.alpha =
                        progress < 0.48f
                            ? 1f
                            : 1f - Mathf.InverseLerp(
                                0.48f,
                                1f,
                                progress);
                }

                if (progress < 1f)
                    continue;

                animation.Root.gameObject.SetActive(false);
                Destroy(animation.Root.gameObject);
                _floatingDamageAnimations.RemoveAt(index);
            }
        }

        private void ClearCombatEffects()
        {
            foreach (FloatingDamageAnimation animation
                     in _floatingDamageAnimations)
            {
                if (animation?.Root != null)
                    Destroy(animation.Root.gameObject);
            }
            _floatingDamageAnimations.Clear();

            foreach (CombatItemProjectileAnimation animation
                     in _combatItemProjectileAnimations)
            {
                if (animation?.Root != null)
                    Destroy(animation.Root.gameObject);
            }
            _combatItemProjectileAnimations.Clear();
        }

        private void RefreshVisibleBattleLog()
        {
            if (_battleLogText == null)
                return;
            if (_battleLogHistory.Count == 0)
            {
                _battleLogText.text = "Items and skills are charging...";
                return;
            }

            RectTransform rect = _battleLogText.rectTransform;
            float width = rect.rect.width > 1f ? rect.rect.width : 192f;
            float height = rect.rect.height > 1f ? rect.rect.height : 642f;
            string visible = string.Empty;
            for (int index = _battleLogHistory.Count - 1;
                 index >= 0;
                 index--)
            {
                string candidate =
                    string.IsNullOrEmpty(visible)
                        ? _battleLogHistory[index]
                        : _battleLogHistory[index] + "\n\n" + visible;
                float preferredHeight =
                    PreferredTextHeight(_battleLogText, candidate, width);
                if (preferredHeight > height && !string.IsNullOrEmpty(visible))
                    break;

                visible = candidate;
                if (preferredHeight > height)
                    break;
            }

            _battleLogText.text = visible;
        }

        private static float PreferredTextHeight(
            Text text,
            string value,
            float width)
        {
            if (text == null)
                return 0f;

            TextGenerationSettings settings =
                text.GetGenerationSettings(new Vector2(width, 0f));
            return text.cachedTextGeneratorForLayout.GetPreferredHeight(
                value ?? string.Empty,
                settings);
        }

        private void RefreshCombatantView(CombatantRuntimeState combatant)
        {
            if (combatant != null &&
                _combatantObjects.TryGetValue(combatant, out GameObject view) &&
                view != null)
            {
                BindCharacterData(view, combatant.Character);
            }
        }

        private void SetCombatantFallen(CombatantRuntimeState combatant)
        {
            if (combatant == null ||
                !_combatantObjects.TryGetValue(combatant, out GameObject view) ||
                view == null)
            {
                return;
            }

            AddFallenOverlay(view);
            if (!combatant.IsPlayer)
                BeginEnemyExitAnimation(combatant, view);
        }

        private void AddFallenOverlay(GameObject view)
        {
            if (view == null || view.transform.Find("Fallen Overlay") != null)
                return;

            CanvasGroup group = EnsureCanvasGroup(view);
            if (group != null)
            {
                group.alpha = 0.48f;
                group.blocksRaycasts = false;
                group.interactable = false;
            }

            RectTransform overlay = CreatePanel(
                "Fallen Overlay",
                view.transform,
                new Color32(70, 14, 17, 180));
            Stretch(overlay, 5f);
            Canvas fallenCanvas = overlay.gameObject.AddComponent<Canvas>();
            fallenCanvas.overrideSorting = true;
            fallenCanvas.sortingOrder = FallenOverlaySortingOrder;
            Text fallen = CreateText(
                "Fallen",
                overlay,
                "FALLEN",
                24,
                Ink,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            Stretch(fallen.rectTransform, 8f);
        }

        private void BeginEnemyExitAnimation(
            CombatantRuntimeState combatant,
            GameObject view)
        {
            if (combatant == null || view == null)
                return;

            foreach (EnemyExitAnimation animation in _enemyExitAnimations)
            {
                if (ReferenceEquals(animation.Combatant, combatant))
                    return;
            }

            foreach (CombatItemRuntimeState action in combatant.ItemActions)
            {
                if (_combatIndicators.TryGetValue(
                        action,
                        out CombatItemIndicator indicator) &&
                    indicator?.Root != null)
                {
                    indicator.Root.gameObject.SetActive(false);
                }
            }
            if (combatant.Spellbook != null)
            {
                foreach (CombatSkillSlotRuntimeState action
                         in combatant.Spellbook.ActiveSlots)
                {
                    if (_combatSkillIndicators.TryGetValue(
                            action,
                            out CombatSkillIndicator indicator) &&
                        indicator?.Root != null)
                    {
                        indicator.Root.gameObject.SetActive(false);
                    }
                }
            }

            RectTransform viewRect = view.GetComponent<RectTransform>();
            RectTransform wrapper =
                viewRect != null ? viewRect.parent as RectTransform : null;
            if (viewRect == null || wrapper == null)
                return;

            CanvasGroup group = EnsureCanvasGroup(view);
            _enemyExitAnimations.Add(
                new EnemyExitAnimation
                {
                    Combatant = combatant,
                    Wrapper = wrapper,
                    View = viewRect,
                    CanvasGroup = group,
                    StartPosition = viewRect.anchoredPosition,
                    StartAlpha = group != null ? group.alpha : 1f
                });
        }

        private void UpdateEnemyExitAnimations(float deltaSeconds)
        {
            if (_enemyExitAnimations.Count == 0 || deltaSeconds <= 0f)
                return;

            for (int index = _enemyExitAnimations.Count - 1; index >= 0; index--)
            {
                EnemyExitAnimation animation = _enemyExitAnimations[index];
                if (animation?.View == null || animation.Wrapper == null)
                {
                    _enemyExitAnimations.RemoveAt(index);
                    continue;
                }

                animation.Elapsed += deltaSeconds;
                float progress = Mathf.Clamp01(
                    animation.Elapsed / EnemyExitDuration);
                float eased = Mathf.SmoothStep(0f, 1f, progress);
                animation.View.anchoredPosition =
                    animation.StartPosition +
                    Vector2.right * (EnemyExitDistance * eased);
                if (animation.CanvasGroup != null)
                {
                    animation.CanvasGroup.alpha =
                        Mathf.Lerp(animation.StartAlpha, 0f, progress);
                }

                if (progress < 1f)
                    continue;

                _enemyExitAnimations.RemoveAt(index);
                CompleteEnemyExit(animation);
            }

            TryFinishResolvedBattle();
        }

        private void CompleteEnemyExit(EnemyExitAnimation animation)
        {
            if (animation?.Wrapper == null)
                return;

            Dictionary<RectTransform, Vector3> survivorWorldPositions =
                new Dictionary<RectTransform, Vector3>();
            if (_battle != null)
            {
                foreach (CombatantRuntimeState enemy in _battle.Enemies)
                {
                    if (!enemy.IsAlive ||
                        !_combatantObjects.TryGetValue(
                            enemy,
                            out GameObject survivor) ||
                        survivor == null)
                    {
                        continue;
                    }

                    RectTransform survivorRect =
                        survivor.GetComponent<RectTransform>();
                    if (survivorRect != null &&
                        survivorRect.gameObject.activeInHierarchy)
                    {
                        survivorWorldPositions[survivorRect] =
                            survivorRect.position;
                    }
                }
            }

            LayoutElement layout =
                animation.Wrapper.GetComponent<LayoutElement>();
            if (layout != null)
                layout.ignoreLayout = true;
            animation.Wrapper.gameObject.SetActive(false);

            if (_battleEnemyRoot != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(_battleEnemyRoot);
                Canvas.ForceUpdateCanvases();
            }

            foreach (KeyValuePair<RectTransform, Vector3> survivor
                     in survivorWorldPositions)
            {
                RectTransform view = survivor.Key;
                if (view == null || view.parent == null)
                    continue;

                Vector3 oldLocal =
                    view.parent.InverseTransformPoint(survivor.Value);
                Vector3 newLocal =
                    view.parent.InverseTransformPoint(view.position);
                Vector2 offset =
                    new Vector2(
                        oldLocal.x - newLocal.x,
                        oldLocal.y - newLocal.y);
                view.anchoredPosition += offset;
                _enemyReflowAnimations[view] =
                    new EnemyReflowAnimation
                    {
                        View = view,
                        StartPosition = view.anchoredPosition
                    };
            }
        }

        private void UpdateEnemyReflowAnimations(float deltaSeconds)
        {
            if (_enemyReflowAnimations.Count == 0 || deltaSeconds <= 0f)
                return;

            List<RectTransform> completed = null;
            foreach (KeyValuePair<RectTransform, EnemyReflowAnimation> entry
                     in _enemyReflowAnimations)
            {
                EnemyReflowAnimation animation = entry.Value;
                if (animation?.View == null)
                {
                    if (completed == null)
                        completed = new List<RectTransform>();
                    completed.Add(entry.Key);
                    continue;
                }

                animation.Elapsed += deltaSeconds;
                float progress = Mathf.Clamp01(
                    animation.Elapsed / EnemyReflowDuration);
                float eased = Mathf.SmoothStep(0f, 1f, progress);
                animation.View.anchoredPosition =
                    Vector2.Lerp(
                        animation.StartPosition,
                        Vector2.zero,
                        eased);
                if (progress >= 1f)
                {
                    if (completed == null)
                        completed = new List<RectTransform>();
                    completed.Add(entry.Key);
                }
            }

            if (completed == null)
                return;

            foreach (RectTransform view in completed)
                _enemyReflowAnimations.Remove(view);
        }

        private static CanvasGroup EnsureCanvasGroup(GameObject target)
        {
            if (target == null)
                return null;

            CanvasGroup group = target.GetComponent<CanvasGroup>();
            if (group == null)
                group = target.AddComponent<CanvasGroup>();
            return group;
        }

        private void FinishJourney(JourneyBattleOutcome outcome)
        {
            if (_journeyResolved)
                return;

            CloseCombatSpellbook();
            _journeyResolved = true;
            _battleRunning = false;
            _battlePaused = false;
            _battleLayoutRefreshFramesRemaining = 0;
            ClearCombatItemIndicators();
            ClearCombatSkillIndicators();
            ClearCombatEffects();
            if (_battlePauseButton != null)
                _battlePauseButton.interactable = false;
            int completedWeek = _week;
            int reward = outcome == JourneyBattleOutcome.Victory
                ? FirstJourneyGoldReward
                : 0;
            _gold += reward;
            AdvanceWeek();
            ShowBattleSummary(outcome, completedWeek, reward);
        }

        private void ShowBattleSummary(
            JourneyBattleOutcome outcome,
            int completedWeek,
            int reward)
        {
            RectTransform veil = CreatePanel(
                "Journey Summary Veil",
                _battleRoot,
                new Color32(5, 7, 10, 220));
            Stretch(veil);
            Canvas summaryCanvas = veil.gameObject.AddComponent<Canvas>();
            summaryCanvas.overrideSorting = true;
            summaryCanvas.sortingOrder = BattleSummarySortingOrder;
            veil.gameObject.AddComponent<GraphicRaycaster>();

            RectTransform summary = CreatePanel(
                "Journey Summary",
                veil,
                new Color32(27, 33, 43, 255));
            PlaceTopLeft(summary, 570f, 148f, 780f, 744f);
            Outline outline = summary.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(0, 0, 0, 220);
            outline.effectDistance = new Vector2(5f, -5f);

            bool victory = outcome == JourneyBattleOutcome.Victory;
            Text result = CreateText(
                "Result",
                summary,
                victory ? "VICTORY" : "DEFEAT",
                38,
                victory ? Teal : Red,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            PlaceTopLeft(result.rectTransform, 40f, 28f, 700f, 58f);

            Text journey = CreateText(
                "Journey",
                summary,
                $"ROADSIDE AMBUSH  //  {FormatBattleTime(_battle.ElapsedSeconds)}\n" +
                $"WEEK {completedWeek} COMPLETE  //  REWARD {reward} GOLD",
                15,
                Ink,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            PlaceTopLeft(journey.rectTransform, 60f, 92f, 660f, 62f);

            Text stateTitle = CreateText(
                "StateTitle",
                summary,
                "COMPANY STATE CARRIED HOME",
                15,
                Gold,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            PlaceTopLeft(stateTitle.rectTransform, 50f, 178f, 680f, 30f);

            float y = 220f;
            foreach (CharacterState character in _party)
            {
                CharacterDerivedStats stats = character.GetDerivedStats();
                RectTransform row = CreatePanel(
                    $"Summary {character.Definition.Name}",
                    summary,
                    character.CurrentHealth > 0
                        ? new Color32(36, 44, 55, 255)
                        : new Color32(61, 32, 37, 255));
                PlaceTopLeft(row, 50f, y, 680f, 52f);

                Text name = CreateText(
                    "Name",
                    row,
                    character.Definition.Name,
                    14,
                    Ink,
                    TextAnchor.MiddleLeft,
                    FontStyle.Bold);
                PlaceTopLeft(name.rectTransform, 16f, 5f, 260f, 42f);

                Text resources = CreateText(
                    "Resources",
                    row,
                    $"HP {character.CurrentHealth}/{stats.MaxHealth}   " +
                    $"MP {character.CurrentMana}/{stats.MaxMana}   " +
                    $"SP {character.CurrentStamina}/{stats.MaxStamina}",
                    13,
                    character.CurrentHealth > 0 ? Teal : Red,
                    TextAnchor.MiddleRight,
                    FontStyle.Bold);
                PlaceTopLeft(resources.rectTransform, 280f, 5f, 382f, 42f);
                y += 58f;
            }

            Text persistence = CreateText(
                "Persistence",
                summary,
                $"The company enters Week {_week} with these exact current values. " +
                "Maximum-resource equipment has not restored any spent HP, MP, or SP.",
                13,
                Muted,
                TextAnchor.MiddleCenter,
                FontStyle.Italic);
            PlaceTopLeft(
                persistence.rectTransform,
                70f,
                Mathf.Max(482f, y + 12f),
                640f,
                58f);

            RectTransform battleHistory =
                CreateBattleHistoryOverlay(veil);
            Button historyButton = CreateButton(
                "View Battle History",
                summary,
                "VIEW COMPLETE BATTLE FEED",
                14,
                Ink,
                new Color32(48, 62, 78, 255),
                () =>
                {
                    battleHistory.gameObject.SetActive(true);
                    battleHistory.SetAsLastSibling();
                });
            PlaceTopLeft(
                historyButton.GetComponent<RectTransform>(),
                50f,
                626f,
                320f,
                66f);

            Button leave = CreateButton(
                "Return",
                summary,
                "RETURN TO COMPANY LODGE",
                16,
                Ink,
                victory
                    ? new Color32(38, 76, 67, 255)
                    : new Color32(78, 56, 54, 255),
                ReturnFromJourney);
            PlaceTopLeft(
                leave.GetComponent<RectTransform>(),
                410f,
                626f,
                320f,
                66f);
        }

        private RectTransform CreateBattleHistoryOverlay(
            RectTransform parent)
        {
            RectTransform overlay = CreatePanel(
                "Complete Battle History",
                parent,
                new Color32(20, 25, 33, 255));
            PlaceTopLeft(overlay, 220f, 60f, 1480f, 960f);
            Outline outline = overlay.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(0, 0, 0, 230);
            outline.effectDistance = new Vector2(5f, -5f);

            Text title = CreateText(
                "History Title",
                overlay,
                $"COMPLETE BATTLE FEED  //  {_battleLogHistory.Count} INTERACTIONS",
                22,
                Gold,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            PlaceTopLeft(title.rectTransform, 30f, 18f, 1120f, 46f);

            Button close = CreateButton(
                "Close History",
                overlay,
                "BACK TO SUMMARY",
                13,
                Ink,
                new Color32(55, 64, 78, 255),
                () => overlay.gameObject.SetActive(false));
            PlaceTopLeft(
                close.GetComponent<RectTransform>(),
                1210f,
                18f,
                240f,
                46f);

            RectTransform viewport = CreatePanel(
                "History Scroll View",
                overlay,
                new Color32(12, 16, 22, 255));
            const float historyViewportHeight = 842f;
            const float historyViewportWidth = 1368f;
            const float historyViewportWidthWithoutScrollbar = 1420f;
            PlaceTopLeft(
                viewport,
                30f,
                82f,
                historyViewportWidth,
                historyViewportHeight);
            viewport.gameObject.AddComponent<RectMask2D>();
            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 34f;
            scroll.viewport = viewport;

            string completeHistory =
                _battleLogHistory.Count > 0
                    ? string.Join("\n\n", _battleLogHistory)
                    : "No combat interactions were recorded.";
            Text history = CreateText(
                "All Interactions",
                viewport,
                completeHistory,
                13,
                Ink,
                TextAnchor.UpperLeft,
                FontStyle.Normal);
            history.verticalOverflow = VerticalWrapMode.Overflow;
            history.horizontalOverflow = HorizontalWrapMode.Wrap;
            RectTransform historyRect = history.rectTransform;
            historyRect.anchorMin = new Vector2(0f, 1f);
            historyRect.anchorMax = new Vector2(1f, 1f);
            historyRect.pivot = new Vector2(0.5f, 1f);
            historyRect.anchoredPosition = new Vector2(0f, -14f);
            float preferredHeight =
                PreferredTextHeight(
                    history,
                    completeHistory,
                    historyViewportWidth - 32f) + 28f;
            bool needsScrollbar =
                preferredHeight > historyViewportHeight + 0.5f;
            if (!needsScrollbar)
            {
                PlaceTopLeft(
                    viewport,
                    30f,
                    82f,
                    historyViewportWidthWithoutScrollbar,
                    historyViewportHeight);
                preferredHeight =
                    PreferredTextHeight(
                        history,
                        completeHistory,
                        historyViewportWidthWithoutScrollbar - 32f) + 28f;
            }

            float contentHeight = Mathf.Max(
                historyViewportHeight,
                preferredHeight);
            historyRect.sizeDelta = new Vector2(-32f, contentHeight);
            scroll.content = historyRect;

            RectTransform scrollbarRoot = CreatePanel(
                "History Scrollbar",
                overlay,
                new Color32(35, 42, 52, 255));
            PlaceTopLeft(scrollbarRoot, 1410f, 82f, 40f, 842f);
            Scrollbar scrollbar =
                scrollbarRoot.gameObject.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;

            RectTransform handleArea =
                CreateRect("Handle Area", scrollbarRoot);
            Stretch(handleArea, 4f);
            RectTransform handle = CreatePanel(
                "Handle",
                handleArea,
                new Color32(116, 132, 151, 255));
            Stretch(handle);
            scrollbar.handleRect = handle;
            scrollbar.targetGraphic = handle.GetComponent<Image>();
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility =
                ScrollRect.ScrollbarVisibility.Permanent;
            scrollbarRoot.gameObject.SetActive(needsScrollbar);
            scroll.verticalNormalizedPosition = 1f;

            overlay.gameObject.SetActive(false);
            return overlay;
        }

        private void ReturnFromJourney()
        {
            if (_battle != null)
                _battle.EventRaised -= OnBattleEvent;

            foreach (PlanningItemSlotView slot in _battleSlotViews)
                _slotViews.Remove(slot);
            _battleSlotViews.Clear();
            _combatantObjects.Clear();
            ClearCombatItemIndicators();
            ClearCombatSkillIndicators();
            ClearCombatEffects();
            _enemyExitAnimations.Clear();
            _enemyReflowAnimations.Clear();
            _battleLogHistory.Clear();

            if (_partyRoot != null &&
                _planningRoot != null &&
                _partyRoot.parent == _battleRoot)
            {
                _partyRoot.SetParent(_planningRoot, false);
                PlaceTopLeft(_partyRoot, 20f, 20f, 820f, 1040f);
            }

            if (_battleRoot != null)
            {
                _battleRoot.gameObject.SetActive(false);
                Destroy(_battleRoot.gameObject);
            }

            _battleRoot = null;
            _battleEnemyRoot = null;
            _battlePlayerRoot = null;
            _combatEffectsLayer = null;
            _combatSpellbookPanel = null;
            _combatSpellbookContent = null;
            _combatSpellbookTitle = null;
            _combatSpellbookSubtitle = null;
            _combatSpellbookCharacter = null;
            _combatSpellbookRenderedDrawCount = -1;
            _combatSpellbookRenderedDiscardCount = -1;
            _combatSpellbookRenderedActiveCount = -1;
            _battleClockText = null;
            _battleStateText = null;
            _battleLogText = null;
            _battleWeekText = null;
            _battleGoldText = null;
            _battlePauseButton = null;
            _battlePauseLabel = null;
            _battle = null;
            _journeyEnemies = null;
            _battleRunning = false;
            _battlePaused = false;
            _battleLayoutRefreshFramesRemaining = 0;
            _journeyResolved = false;
            _inventoryLocked = false;
            SetPersistentHudCombatPosition(false);
            if (_backpackPanel != null)
                _backpackPanel.gameObject.SetActive(false);
            _planningRoot.gameObject.SetActive(true);
            RebuildParty();
            ShowMainHub();
            UpdateResourceCounters();
        }

        #endregion

        #region Persistent HUD

        private void SetPersistentHudCombatPosition(bool combat)
        {
            if (_backpackButtonRect != null)
            {
                if (combat)
                    PlaceTopLeft(_backpackButtonRect, 917f, 962f, 86f, 86f);
                else
                    PlaceBottomRight(_backpackButtonRect, 24f, 24f, 86f, 86f);

                Button backpackButton =
                    _backpackButtonRect.GetComponent<Button>();
                ConfigureStableButtonSurface(
                    backpackButton,
                    combat ? BattleHudSurface : NavigationSurface);
            }

            if (_resourceRoot != null)
            {
                _resourceRoot.gameObject.SetActive(!combat);
                if (!combat)
                    PlaceBottomRight(_resourceRoot, 122f, 24f, 370f, 86f);
            }

            if (_backpackPanel != null)
            {
                PlaceBottomRight(_backpackPanel, 24f, 126f, 500f, 404f);
            }

            if (_backpackCanvas != null && !combat)
                _backpackCanvas.overrideSorting = false;
        }

        private void CaptureLivePartyHealth()
        {
            foreach (CharacterState character in _party)
            {
                if (_characterObjects.TryGetValue(character, out GameObject characterObject) &&
                    characterObject != null)
                {
                    CharacterHealth health = characterObject.GetComponent<CharacterHealth>();
                    if (health != null)
                        character.SetCurrentHealth(health.CurrentHp);
                }
                character.ClampCurrentResources();
            }
        }

        private static int CountLivingCharacters(IReadOnlyList<CharacterState> characters)
        {
            int living = 0;
            if (characters == null)
                return living;
            for (int index = 0; index < characters.Count; index++)
            {
                if (characters[index] != null && characters[index].CurrentHealth > 0)
                    living++;
            }
            return living;
        }

        private static int CountLivingCombatants(
            IReadOnlyList<CombatantRuntimeState> combatants)
        {
            int living = 0;
            if (combatants == null)
                return living;
            for (int index = 0; index < combatants.Count; index++)
            {
                if (combatants[index] != null && combatants[index].IsAlive)
                    living++;
            }
            return living;
        }

        private static string FormatBattleTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{total / 60:00}:{total % 60:00}";
        }

        private static string EnemyEquipmentSummary(CharacterState enemy)
        {
            List<string> names = new List<string>();
            foreach (ItemInstance item in enemy.Equipment.Values)
            {
                if (item != null)
                    names.Add(item.Definition.Name);
            }
            return names.Count == 0 ? "NO ITEMS" : string.Join("  •  ", names);
        }

        private void ShowWorkInProgress(string feature)
        {
            _partyManagementOpen = false;
            _shopOpen = false;
            _shopStockRoot = null;
            _shopSellRoot = null;
            _shopWalletText = null;
            ClearChildren(_managementContent);
            _managementTitle.text = $"EQUINOX  //  {feature}";

            Text title = CreateText(
                "WorkInProgress",
                _managementContent,
                $"{feature}\n\nWORK IN PROGRESS",
                30,
                Ink,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            PlaceTopLeft(title.rectTransform, 120f, 190f, 742f, 180f);

            Text text = CreateText(
                "Description",
                _managementContent,
                "This service is reserved for the next development pass. " +
                "Your current formation and equipment remain unchanged.",
                16,
                Muted,
                TextAnchor.MiddleCenter,
                FontStyle.Normal);
            PlaceTopLeft(text.rectTransform, 170f, 390f, 642f, 100f);

            Button back = CreateButton(
                "Back",
                _managementContent,
                "BACK TO LODGE",
                15,
                Ink,
                PanelRaised,
                ShowMainHub);
            PlaceTopLeft(back.GetComponent<RectTransform>(), 321f, 540f, 340f, 62f);
        }

        private void BuildBackpackOverlay(RectTransform canvasRect)
        {
            _backpackPanel = CreatePanel(
                "Backpack Popup",
                canvasRect,
                new Color32(20, 25, 33, 252));
            PlaceBottomRight(_backpackPanel, 24f, 126f, 500f, 404f);
            _backpackCanvas = _backpackPanel.gameObject.AddComponent<Canvas>();
            _backpackCanvas.overrideSorting = false;
            _backpackCanvas.sortingOrder = CombatBackpackSortingOrder;
            _backpackPanel.gameObject.AddComponent<GraphicRaycaster>();

            Outline outline = _backpackPanel.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(0, 0, 0, 210);
            outline.effectDistance = new Vector2(4f, -4f);

            Text title = CreateText(
                "Title",
                _backpackPanel,
                "SHARED BACKPACK  //  6 × 4",
                18,
                Ink,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            PlaceTopLeft(title.rectTransform, 22f, 12f, 340f, 36f);

            Button close = CreateButton(
                "Close",
                _backpackPanel,
                "CLOSE",
                11,
                Muted,
                PanelRaised,
                ToggleBackpack);
            PlaceTopLeft(close.GetComponent<RectTransform>(), 390f, 12f, 88f, 34f);

            _backpackGrid = CreateRect("Backpack Slots", _backpackPanel);
            PlaceTopLeft(_backpackGrid, 24f, 64f, 452f, 324f);
            GridLayoutGroup grid = _backpackGrid.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(BackpackCellSize, BackpackCellSize);
            grid.spacing = new Vector2(BackpackCellSpacing, BackpackCellSpacing);
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.UpperLeft;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = BackpackColumns;

            // Item graphics live above the cell grid instead of inside an
            // individual cell. This lets two- and three-slot visuals cross cell
            // boundaries without a later cell background drawing over them.
            _backpackItemLayer = CreateRect(
                "Backpack Item Visual Layer",
                _backpackPanel);
            PlaceTopLeft(_backpackItemLayer, 24f, 64f, 452f, 324f);

            Button backpackButton = CreateButton(
                "Backpack Button",
                canvasRect,
                string.Empty,
                12,
                Ink,
                NavigationSurface,
                ToggleBackpack);
            ConfigureStableButtonSurface(
                backpackButton,
                NavigationSurface);
            _backpackButtonRect = backpackButton.GetComponent<RectTransform>();
            PlaceBottomRight(_backpackButtonRect, 24f, 24f, 86f, 86f);
            PlanningBackpackDropTarget backpackDrop =
                backpackButton.gameObject.AddComponent<PlanningBackpackDropTarget>();
            backpackDrop.Configure(this);

            Image icon = CreateImage(
                "Backpack Icon",
                _backpackButtonRect,
                LoadSprite("Art/UI/Backpack"),
                Color.white,
                true);
            Stretch(icon.rectTransform, 9f);
            icon.raycastTarget = false;

            _backpackPanel.gameObject.SetActive(false);
        }

        private void BuildResourceCounters(RectTransform canvasRect)
        {
            _resourceRoot = CreatePanel(
                "Company Resources",
                canvasRect,
                new Color32(28, 34, 43, 252));
            PlaceBottomRight(_resourceRoot, 122f, 24f, 370f, 86f);

            Outline outline = _resourceRoot.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(0, 0, 0, 180);
            outline.effectDistance = new Vector2(3f, -3f);

            RectTransform calendarIcon = CreatePanel(
                "Calendar Icon",
                _resourceRoot,
                new Color32(48, 59, 72, 255));
            PlaceTopLeft(calendarIcon, 12f, 14f, 54f, 58f);

            Text calendarPage = CreateText(
                "Calendar Page",
                calendarIcon,
                "W",
                24,
                Teal,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            Stretch(calendarPage.rectTransform, 2f);

            Text calendarLabel = CreateText(
                "Calendar Label",
                _resourceRoot,
                "CALENDAR",
                10,
                Muted,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            PlaceTopLeft(calendarLabel.rectTransform, 76f, 12f, 92f, 20f);

            _weekText = CreateText(
                "Week",
                _resourceRoot,
                string.Empty,
                18,
                Ink,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            PlaceTopLeft(_weekText.rectTransform, 76f, 31f, 92f, 38f);

            RectTransform divider = CreatePanel(
                "Divider",
                _resourceRoot,
                new Color32(65, 73, 85, 255));
            PlaceTopLeft(divider, 178f, 12f, 2f, 62f);

            RectTransform coinFrame = CreatePanel(
                "Gold Token",
                _resourceRoot,
                new Color32(50, 42, 25, 255));
            PlaceTopLeft(coinFrame, 192f, 14f, 54f, 58f);

            Text coin = CreateText(
                "Coin",
                coinFrame,
                "●",
                39,
                Gold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            Stretch(coin.rectTransform, 0f);

            Text coinMark = CreateText(
                "Coin Mark",
                coinFrame,
                "G",
                15,
                new Color32(78, 54, 18, 255),
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            Stretch(coinMark.rectTransform, 0f);

            Text goldLabel = CreateText(
                "Gold Label",
                _resourceRoot,
                "TREASURY",
                10,
                Muted,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            PlaceTopLeft(goldLabel.rectTransform, 256f, 12f, 104f, 20f);

            _goldText = CreateText(
                "Gold",
                _resourceRoot,
                string.Empty,
                18,
                Gold,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            PlaceTopLeft(_goldText.rectTransform, 256f, 31f, 104f, 38f);

            UpdateResourceCounters();
        }

        public void AdvanceWeek()
        {
            _week++;
            UpdateResourceCounters();
        }

        private void UpdateResourceCounters()
        {
            if (_weekText != null)
                _weekText.text = $"WEEK {_week}";
            if (_goldText != null)
                _goldText.text = $"{_gold} GOLD";
            if (_battleWeekText != null)
                _battleWeekText.text = $"WEEK\n{_week}";
            if (_battleGoldText != null)
                _battleGoldText.text = $"GOLD\n{_gold}";
            if (_shopWalletText != null)
            {
                _shopWalletText.text =
                    $"{_gold} GOLD  //  {BackpackFreeSlots()} BACKPACK SPACES FREE";
            }
        }

        private void ToggleBackpack()
        {
            if (_backpackPanel == null)
                return;

            bool show = !_backpackPanel.gameObject.activeSelf;
            if (show)
                CloseCombatSpellbook();
            if (_backpackCanvas != null)
            {
                _backpackCanvas.overrideSorting = show && _inventoryLocked;
                _backpackCanvas.sortingOrder = CombatBackpackSortingOrder;
            }
            _backpackPanel.gameObject.SetActive(show);
            if (show)
            {
                _backpackPanel.SetAsLastSibling();
                RefreshAllItemSlots();
            }
            HideTooltip();
        }

        #endregion

        #region Party management

        private void ShowPartyManagement()
        {
            _partyManagementOpen = true;
            _shopOpen = false;
            _shopStockRoot = null;
            _shopSellRoot = null;
            _shopWalletText = null;
            ClearChildren(_managementContent);
            _managementTitle.text = "EQUINOX  //  MANAGE PARTY";

            _partyCapacityText = CreateText(
                "Capacity",
                _managementContent,
                string.Empty,
                18,
                Teal,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            PlaceTopLeft(_partyCapacityText.rectTransform, 0f, 2f, 430f, 34f);

            Text instruction = CreateText(
                "Instruction",
                _managementContent,
                "Drag a reserve portrait into formation. Drop on a party member to insert before them, " +
                "on empty formation space to append, or back into reserve to remove.",
                13,
                Muted,
                TextAnchor.MiddleLeft,
                FontStyle.Normal);
            PlaceTopLeft(instruction.rectTransform, 0f, 38f, 982f, 42f);

            _formationLane = CreatePanel(
                "Ten Slot Formation",
                _managementContent,
                new Color32(15, 20, 27, 255));
            PlaceTopLeft(_formationLane, 0f, 88f, 982f, 166f);
            PlanningCharacterDropZone formationDrop =
                _formationLane.gameObject.AddComponent<PlanningCharacterDropZone>();
            formationDrop.Configure(this, CharacterDropDestination.FormationEnd);

            Text reserveTitle = CreateText(
                "ReserveTitle",
                _managementContent,
                "AVAILABLE HEROES  //  RESERVE CHARACTERS DO NOT USE EQUIPMENT",
                14,
                Gold,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            PlaceTopLeft(reserveTitle.rectTransform, 0f, 278f, 982f, 30f);

            _reserveGrid = CreatePanel(
                "Reserve Roster",
                _managementContent,
                new Color32(16, 21, 28, 255));
            PlaceTopLeft(_reserveGrid, 0f, 316f, 982f, 550f);
            PlanningCharacterDropZone reserveDrop =
                _reserveGrid.gameObject.AddComponent<PlanningCharacterDropZone>();
            reserveDrop.Configure(this, CharacterDropDestination.Reserve);

            GridLayoutGroup grid = _reserveGrid.gameObject.AddComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(10, 10, 10, 10);
            grid.cellSize = new Vector2(306f, 174f);
            grid.spacing = new Vector2(12f, 12f);
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.UpperLeft;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;

            Text hint = CreateText(
                "BackpackHint",
                _managementContent,
                "Removing a hero stores all of their equipment in the backpack. " +
                "The removal is cancelled if those items do not fit.",
                13,
                Muted,
                TextAnchor.MiddleLeft,
                FontStyle.Italic);
            PlaceTopLeft(hint.rectTransform, 0f, 880f, 850f, 30f);

            RebuildPartyManagement();
        }

        private void RebuildPartyManagement()
        {
            if (!_partyManagementOpen || _formationLane == null || _reserveGrid == null)
                return;

            ClearChildren(_formationLane);
            ClearChildren(_reserveGrid);

            for (int unit = 0; unit < FormationCapacity; unit++)
            {
                RectTransform marker = CreatePanel(
                    $"Formation Space {unit + 1}",
                    _formationLane,
                    unit % 2 == 0
                        ? new Color32(30, 37, 47, 255)
                        : new Color32(35, 42, 53, 255));
                PlaceTopLeft(
                    marker,
                    10f + unit * FormationUnitWidth,
                    26f,
                    FormationUnitWidth - 4f,
                    122f);

                Text number = CreateText(
                    "Number",
                    marker,
                    (unit + 1).ToString(),
                    11,
                    new Color32(92, 103, 119, 255),
                    TextAnchor.LowerCenter,
                    FontStyle.Bold);
                Stretch(number.rectTransform, 4f);
            }

            int occupied = 0;
            foreach (CharacterState character in _party)
            {
                CreateFormationCard(character, occupied);
                occupied += character.Definition.FormationSize;
            }

            int reserveCount = 0;
            foreach (CharacterState character in _characters)
            {
                if (_party.Contains(character))
                    continue;

                CreateReserveCharacterCard(character);
                reserveCount++;
            }

            if (reserveCount == 0)
            {
                Text empty = CreateText(
                    "EmptyReserve",
                    _reserveGrid,
                    "All available heroes are currently in formation.",
                    15,
                    Muted,
                    TextAnchor.MiddleCenter,
                    FontStyle.Italic);
                empty.rectTransform.sizeDelta = new Vector2(306f, 174f);
            }

            UpdatePartyCount();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_reserveGrid);
        }

        private void CreateFormationCard(CharacterState character, int firstUnit)
        {
            CharacterDefinition definition = character.Definition;
            CharacterDerivedStats stats = character.GetDerivedStats();
            float width = definition.FormationSize * FormationUnitWidth - 4f;
            RectTransform card = CreatePanel(
                $"Active {definition.Name}",
                _formationLane,
                new Color32(48, 57, 70, 255));
            PlaceTopLeft(
                card,
                10f + firstUnit * FormationUnitWidth,
                26f,
                width,
                122f);

            Image portrait = CreateImage(
                "Portrait",
                card,
                LoadSprite(definition.PortraitResource),
                Color.white,
                true);
            PlaceTopLeft(portrait.rectTransform, 8f, 9f, 84f, 104f);
            portrait.raycastTarget = false;

            Text name = CreateText(
                "Name",
                card,
                definition.Name,
                14,
                Ink,
                TextAnchor.UpperLeft,
                FontStyle.Bold);
            PlaceTopLeft(name.rectTransform, 102f, 12f, Mathf.Max(64f, width - 112f), 40f);
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 9;
            name.resizeTextMaxSize = 14;

            Text data = CreateText(
                "Data",
                card,
                $"SIZE {definition.FormationSize}  //  LVL {character.Level}\n" +
                $"HP {stats.MaxHealth}  MP {stats.MaxMana}  SP {stats.MaxStamina}\n" +
                $"STR {stats.Strength}  AGI {stats.Agility}  INT {stats.Intelligence}",
                11,
                Muted,
                TextAnchor.UpperLeft,
                FontStyle.Normal);
            PlaceTopLeft(data.rectTransform, 102f, 48f, Mathf.Max(64f, width - 112f), 66f);
            data.resizeTextForBestFit = true;
            data.resizeTextMinSize = 8;
            data.resizeTextMaxSize = 11;

            PlanningCharacterDropZone drop =
                card.gameObject.AddComponent<PlanningCharacterDropZone>();
            drop.Configure(this, CharacterDropDestination.FormationBefore, character);

            PlanningCharacterDragView drag =
                card.gameObject.AddComponent<PlanningCharacterDragView>();
            drag.Configure(this, character);
        }

        private void CreateReserveCharacterCard(CharacterState character)
        {
            CharacterDefinition definition = character.Definition;
            RectTransform card = CreatePanel(
                $"Reserve {definition.Name}",
                _reserveGrid,
                PanelRaised);
            card.sizeDelta = new Vector2(306f, 174f);

            Image portrait = CreateImage(
                "Portrait",
                card,
                LoadSprite(definition.PortraitResource),
                Color.white,
                true);
            PlaceTopLeft(portrait.rectTransform, 10f, 10f, 112f, 154f);
            portrait.raycastTarget = false;

            Text name = CreateText(
                "Name",
                card,
                definition.Name,
                15,
                Ink,
                TextAnchor.UpperLeft,
                FontStyle.Bold);
            PlaceTopLeft(name.rectTransform, 134f, 12f, 160f, 42f);
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 10;
            name.resizeTextMaxSize = 15;

            Text role = CreateText(
                "Role",
                card,
                definition.Role.ToUpperInvariant(),
                11,
                Gold,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            PlaceTopLeft(role.rectTransform, 134f, 48f, 160f, 24f);

            Text resources = CreateText(
                "Resources",
                card,
                $"LVL {character.Level}  //  SIZE {definition.FormationSize}\n" +
                $"HP {definition.Health}   MP {definition.Mana}   SP {definition.Stamina}",
                11,
                Ink,
                TextAnchor.UpperLeft,
                FontStyle.Normal);
            PlaceTopLeft(resources.rectTransform, 134f, 76f, 160f, 48f);

            Text stats = CreateText(
                "Stats",
                card,
                $"STR {definition.Strength}   AGI {definition.Agility}   INT {definition.Intelligence}",
                10,
                Muted,
                TextAnchor.UpperLeft,
                FontStyle.Bold);
            PlaceTopLeft(stats.rectTransform, 134f, 130f, 160f, 30f);
            stats.resizeTextForBestFit = true;
            stats.resizeTextMinSize = 8;
            stats.resizeTextMaxSize = 10;

            PlanningCharacterDragView drag =
                card.gameObject.AddComponent<PlanningCharacterDragView>();
            drag.Configure(this, character);
        }

        private void RefreshPartyAfterCharacterDrop()
        {
            RebuildParty();
            RebuildPartyManagement();
            HideTooltip();
        }

        #endregion

        #region Shared overlays and character presentation

        private void BuildTooltip(RectTransform canvasRect)
        {
            _tooltipRoot = CreatePanel(
                "Hover Item Tooltip",
                canvasRect,
                new Color32(22, 27, 35, 248));
            _tooltipRoot.anchorMin = new Vector2(0.5f, 0.5f);
            _tooltipRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _tooltipRoot.pivot = new Vector2(0f, 1f);
            _tooltipRoot.sizeDelta =
                new Vector2(TooltipWidth, TooltipMinimumHeight);

            Canvas tooltipCanvas = _tooltipRoot.gameObject.AddComponent<Canvas>();
            tooltipCanvas.overrideSorting = true;
            tooltipCanvas.sortingOrder = TooltipSortingOrder;
            CanvasGroup group = _tooltipRoot.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            Outline outline = _tooltipRoot.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(0, 0, 0, 210);
            outline.effectDistance = new Vector2(3f, -3f);

            _tooltipAccent =
                CreatePanel("Accent", _tooltipRoot, Gold).GetComponent<Image>();
            PlaceTopLeft(
                _tooltipAccent.rectTransform,
                0f,
                0f,
                6f,
                TooltipMinimumHeight);

            _tooltipTitle = CreateText(
                "Title",
                _tooltipRoot,
                string.Empty,
                18,
                Ink,
                TextAnchor.UpperLeft,
                FontStyle.Bold);
            PlaceTopLeft(
                _tooltipTitle.rectTransform,
                18f,
                11f,
                TooltipWidth - 32f,
                28f);

            _tooltipBody = CreateText(
                "Body",
                _tooltipRoot,
                string.Empty,
                13,
                Ink,
                TextAnchor.UpperLeft,
                FontStyle.Normal);
            _tooltipBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            _tooltipBody.verticalOverflow = VerticalWrapMode.Overflow;
            PlaceTopLeft(
                _tooltipBody.rectTransform,
                18f,
                43f,
                TooltipWidth - 32f,
                TooltipMinimumHeight - 52f);

            _tooltipRoot.SetAsLastSibling();
            _tooltipRoot.gameObject.SetActive(false);
        }

        private void BuildBackpack()
        {
            GameObject prefab = Resources.Load<GameObject>(
                PlanningResourcePaths.BackpackSlotPrefab);
            if (prefab == null)
            {
                Debug.LogError(
                    "[Equinox] Missing backpack slot prefab at Resources/" +
                    PlanningResourcePaths.BackpackSlotPrefab + ".");
                ShowMissingPrefab(
                    _backpackGrid,
                    "Backpack slot prefab is missing.");
                return;
            }

            for (int index = 0; index < _backpack.Count; index++)
            {
                GameObject slotObject = Instantiate(prefab, _backpackGrid, false);
                slotObject.name = $"Backpack Slot {index + 1:00}";
                RectTransform rect = slotObject.GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.sizeDelta = new Vector2(BackpackCellSize, BackpackCellSize);
                    rect.localScale = Vector3.one;
                }

                Image[] slotImages =
                    slotObject.GetComponentsInChildren<Image>(true);
                foreach (Image slotImage in slotImages)
                {
                    RectTransform imageRect = slotImage.rectTransform;
                    if (imageRect == rect)
                        continue;

                    imageRect.anchorMin = Vector2.zero;
                    imageRect.anchorMax = Vector2.one;
                    imageRect.offsetMin = Vector2.zero;
                    imageRect.offsetMax = Vector2.zero;
                    imageRect.localScale = Vector3.one;
                    slotImage.preserveAspect = false;
                }

                PlanningItemSlotView view =
                    slotObject.GetComponent<PlanningItemSlotView>();
                if (view == null)
                    view = slotObject.AddComponent<PlanningItemSlotView>();
                view.ConfigurePrefabBackpack(
                    this,
                    index,
                    $"Backpack slot {index + 1}");
                _slotViews.Add(view);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_backpackGrid);
            RefreshAllItemSlots();
        }

        private void RebuildParty()
        {
            UnregisterPartySlots();
            _characterObjects.Clear();
            _characterStatusOverlays.Clear();
            ClearChildren(_partyRoot);

            foreach (CharacterState character in _party)
                CreateCharacterFromPrefab(character);

            LayoutRebuilder.ForceRebuildLayoutImmediate(_partyRoot);
            RefreshAllItemSlots();
            UpdatePartyCount();
        }

        private void CreateCharacterFromPrefab(CharacterState character)
        {
            int size = FormationSizeFor(character);
            string resourcePath =
                PlanningResourcePaths.CharacterPrefab(false, size);
            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null)
            {
                Debug.LogError(
                    $"[Equinox] Missing character prefab at Resources/{resourcePath}.");
                RectTransform message = CreatePanel(
                    $"Missing {character.Definition.Name}",
                    _partyRoot,
                    Panel);
                message.sizeDelta = new Vector2(820f, size * 100f);
                AddLayoutElement(message, 820f, size * 100f);
                Text text = CreateText(
                    "Error",
                    message,
                    $"Missing CharacterHero{size} Variant prefab",
                    18,
                    Red,
                    TextAnchor.MiddleCenter,
                    FontStyle.Bold);
                Stretch(text.rectTransform, 12f);
                return;
            }

            GameObject instance = Instantiate(prefab, _partyRoot, false);
            instance.name = $"{character.Definition.Name} // Hero {size}";
            _characterObjects[character] = instance;

            RectTransform rootRect = instance.GetComponent<RectTransform>();
            if (rootRect != null)
            {
                rootRect.localScale = Vector3.one;
                rootRect.sizeDelta = new Vector2(820f, size * 100f);
                AddLayoutElement(rootRect, 820f, size * 100f);
            }

            BindCharacterData(instance, character);
            BindCharacterItemSlots(instance, character);
        }

        private void BindCharacterData(GameObject characterObject, CharacterState character)
        {
            CharacterDefinition definition = character.Definition;
            CharacterDerivedStats stats = character.GetDerivedStats();

            Image portrait = FindImage(characterObject.transform, "AvatarImage");
            if (portrait != null)
            {
                portrait.sprite = LoadSprite(definition.PortraitResource);
                portrait.color =
                    character.CurrentHealth <= 0
                        ? (Color)new Color32(150, 150, 150, 255)
                        : Color.white;
                // Size-four portraits are authored for the 3:4 avatar frame,
                // so they can fill it naturally without distorting the artwork.
                portrait.preserveAspect = true;
            }

            CharacterHealth health = characterObject.GetComponent<CharacterHealth>();
            if (health != null)
                health.SetHealth(character.CurrentHealth, stats.MaxHealth);

            TMP_Text[] texts = characterObject.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text text in texts)
            {
                if (text.gameObject.name == "NameText")
                    text.text = definition.Name;
                else if (text.gameObject.name == "LevelText")
                    text.text = character.Level.ToString();
                else if (text.gameObject.name == "StatsText")
                    BindStatText(text, stats);
                else if (text.gameObject.name == "Text (TMP)")
                    BindResourceText(text, character, stats);
            }

            BindResourceBarFill(
                characterObject.transform,
                "BarMP",
                character.CurrentMana,
                stats.MaxMana);
            BindResourceBarFill(
                characterObject.transform,
                "BarSP",
                character.CurrentStamina,
                stats.MaxStamina);
            BindExperience(characterObject.transform, definition.Experience01);
            BindSpellbookButton(characterObject, character);
            RefreshCharacterStatuses(characterObject, character, stats);
        }

        private void BindSpellbookButton(
            GameObject characterObject,
            CharacterState character)
        {
            if (characterObject == null || character == null)
                return;

            Image book =
                FindImage(characterObject.transform, "CardsDeckImage");
            if (book == null)
                return;

            Button button = book.GetComponent<Button>();
            if (button == null)
                button = book.gameObject.AddComponent<Button>();
            button.targetGraphic = book;
            button.onClick.RemoveAllListeners();

            bool enemyView =
                characterObject.name.IndexOf(
                    "Enemy",
                    StringComparison.OrdinalIgnoreCase) >= 0;
            bool inCombat =
                _inventoryLocked &&
                _battleRoot != null &&
                _battleRoot.gameObject.activeInHierarchy;
            bool canOpen = inCombat || (!_inventoryLocked && !enemyView);
            button.interactable = canOpen;
            if (canOpen)
            {
                CharacterState captured = character;
                if (inCombat)
                {
                    button.onClick.AddListener(
                        () => ShowCombatSpellbook(captured));
                }
                else
                {
                    button.onClick.AddListener(
                        () => ShowSpellbook(captured));
                }
            }

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor =
                new Color32(255, 239, 174, 255);
            colors.pressedColor =
                new Color32(210, 180, 105, 255);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = Color.white;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            Transform badgeTransform =
                book.transform.Find("Equinox Spellbook Count");
            Text count = null;
            if (badgeTransform != null)
                count = badgeTransform.GetComponentInChildren<Text>(true);
            if (count == null)
            {
                RectTransform badge = CreatePanel(
                    "Equinox Spellbook Count",
                    book.transform,
                    new Color32(33, 27, 21, 235));
                PlaceBottomRight(badge, 3f, 3f, 36f, 24f);
                Outline badgeOutline =
                    badge.gameObject.AddComponent<Outline>();
                badgeOutline.effectColor =
                    new Color32(226, 190, 88, 255);
                badgeOutline.effectDistance = new Vector2(1f, -1f);

                count = CreateText(
                    "Count",
                    badge,
                    string.Empty,
                    12,
                    Ink,
                    TextAnchor.MiddleCenter,
                    FontStyle.Bold);
                Stretch(count.rectTransform, 1f);
            }

            count.text = DisplayedSpellbookCount(character).ToString();
            count.raycastTarget = false;
        }

        private int DisplayedSpellbookCount(CharacterState character)
        {
            if (character == null)
                return 0;

            bool inCombat =
                _inventoryLocked &&
                _battleRoot != null &&
                _battleRoot.gameObject.activeInHierarchy;
            CombatantRuntimeState runtime =
                inCombat ? FindRuntimeCombatant(character) : null;
            return runtime?.Spellbook?.DrawPileCount ??
                character.Spellbook.Count;
        }

        private void RefreshCombatSpellbookBadges()
        {
            foreach (KeyValuePair<CombatantRuntimeState, GameObject> pair
                     in _combatantObjects)
            {
                CharacterState character = pair.Key?.Character;
                GameObject characterObject = pair.Value;
                if (character == null || characterObject == null)
                    continue;

                Image book =
                    FindImage(characterObject.transform, "CardsDeckImage");
                Transform badge =
                    book != null
                        ? book.transform.Find("Equinox Spellbook Count")
                        : null;
                Text count =
                    badge != null
                        ? badge.GetComponentInChildren<Text>(true)
                        : null;
                if (count != null)
                {
                    count.text =
                        DisplayedSpellbookCount(character).ToString();
                }
            }
        }

        private void RefreshCharacterStatuses(
            GameObject characterObject,
            CharacterState character,
            CharacterDerivedStats stats)
        {
            if (characterObject == null || character == null || stats == null)
                return;

            CharacterStatusOverlay overlay =
                GetOrCreateCharacterStatusOverlay(characterObject);
            if (overlay == null || overlay.Root == null)
                return;

            bool hasDamageReduction = stats.DamageReduction > 0;
            bool hasDamageBonus = stats.FlatDamageBonus > 0;
            CombatantRuntimeState combatant =
                FindRuntimeCombatant(character);
            int guard = combatant != null ? combatant.Guard : 0;
            bool hasGuard = guard > 0;
            bool hasFatigue = character.CurrentHealth <= 0;

            SetCharacterStatus(
                overlay,
                CharacterStatusKind.DamageReduction,
                hasDamageReduction,
                stats.DamageReduction,
                "\u26E8",
                new Color32(121, 184, 218, 255),
                true,
                "DAMAGE REDUCTION",
                $"Reduces every incoming damage instance by " +
                $"{stats.DamageReduction}. Damage can be reduced to 0.");
            SetCharacterStatus(
                overlay,
                CharacterStatusKind.DamageBonus,
                hasDamageBonus,
                stats.FlatDamageBonus,
                "\u2694",
                new Color32(225, 133, 78, 255),
                true,
                "DAMAGE BONUS",
                $"Adds {stats.FlatDamageBonus} damage to every damaging hit " +
                "dealt by this character.");
            SetCharacterStatus(
                overlay,
                CharacterStatusKind.Guard,
                hasGuard,
                guard,
                "\u25C8",
                new Color32(92, 202, 232, 255),
                true,
                "GUARD",
                $"Blocks up to {guard} incoming damage while spending the " +
                "same amount of stamina.");
            SetCharacterStatus(
                overlay,
                CharacterStatusKind.Fatigue,
                hasFatigue,
                1,
                "\u2620",
                new Color32(222, 214, 187, 255),
                false,
                "FATIGUED",
                "This character has fallen. Normal items, skills, and " +
                "passives are inactive until the fight is resolved.");

            bool hasAnyStatus =
                hasDamageReduction || hasDamageBonus || hasGuard || hasFatigue;
            overlay.Root.gameObject.SetActive(hasAnyStatus);
            if (hasAnyStatus)
                LayoutRebuilder.MarkLayoutForRebuild(overlay.Root);
        }

        private CombatantRuntimeState FindRuntimeCombatant(
            CharacterState character)
        {
            if (_battle == null || character == null)
                return null;

            foreach (CombatantRuntimeState combatant in _battle.Players)
            {
                if (ReferenceEquals(combatant.Character, character))
                    return combatant;
            }
            foreach (CombatantRuntimeState combatant in _battle.Enemies)
            {
                if (ReferenceEquals(combatant.Character, character))
                    return combatant;
            }
            return null;
        }

        private CharacterStatusOverlay GetOrCreateCharacterStatusOverlay(
            GameObject characterObject)
        {
            if (_characterStatusOverlays.TryGetValue(
                    characterObject,
                    out CharacterStatusOverlay existing) &&
                existing?.Root != null)
            {
                return existing;
            }

            RectTransform conditions = null;
            foreach (RectTransform rect in
                     characterObject.GetComponentsInChildren<RectTransform>(true))
            {
                if (rect.gameObject.name == "ConditionsContainer")
                {
                    conditions = rect;
                    break;
                }
            }

            if (conditions == null)
            {
                Image portrait =
                    FindImage(characterObject.transform, "AvatarImage");
                Transform parent =
                    portrait != null
                        ? portrait.rectTransform.parent
                        : characterObject.transform;
                conditions = CreateRect("ConditionsContainer", parent);
                Stretch(conditions);
            }

            conditions.SetAsLastSibling();
            GridLayoutGroup grid =
                conditions.GetComponent<GridLayoutGroup>();
            if (grid == null)
                grid = conditions.gameObject.AddComponent<GridLayoutGroup>();

            bool mirrored =
                characterObject.name.IndexOf(
                    "Enemy",
                    StringComparison.OrdinalIgnoreCase) >= 0;
            grid.padding = new RectOffset(7, 7, 7, 7);
            grid.cellSize = new Vector2(44f, 44f);
            grid.spacing = new Vector2(3f, 3f);
            grid.startCorner =
                mirrored
                    ? GridLayoutGroup.Corner.LowerLeft
                    : GridLayoutGroup.Corner.LowerRight;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment =
                mirrored ? TextAnchor.LowerLeft : TextAnchor.LowerRight;
            grid.constraint = GridLayoutGroup.Constraint.Flexible;

            Canvas canvas = conditions.GetComponent<Canvas>();
            if (canvas == null)
                canvas = conditions.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = CharacterStatusSortingOrder;
            if (conditions.GetComponent<GraphicRaycaster>() == null)
                conditions.gameObject.AddComponent<GraphicRaycaster>();

            CanvasGroup group = conditions.GetComponent<CanvasGroup>();
            if (group == null)
                group = conditions.gameObject.AddComponent<CanvasGroup>();
            group.ignoreParentGroups = true;
            group.blocksRaycasts = true;
            group.interactable = true;

            CharacterStatusOverlay overlay = new CharacterStatusOverlay
            {
                Root = conditions
            };
            _characterStatusOverlays[characterObject] = overlay;
            conditions.gameObject.SetActive(false);
            return overlay;
        }

        private void SetCharacterStatus(
            CharacterStatusOverlay overlay,
            CharacterStatusKind kind,
            bool visible,
            int value,
            string glyph,
            Color accent,
            bool showValue,
            string title,
            string description)
        {
            if (overlay == null || overlay.Root == null)
                return;

            if (!overlay.Badges.TryGetValue(
                    kind,
                    out CharacterStatusBadge badge))
            {
                badge = CreateCharacterStatusBadge(
                    overlay.Root,
                    kind,
                    glyph,
                    accent);
                overlay.Badges[kind] = badge;
            }

            if (badge?.Root == null)
                return;

            badge.Root.gameObject.SetActive(visible);
            badge.Root.SetSiblingIndex((int)kind);
            if (!visible)
                return;

            badge.Icon.text = glyph;
            badge.Icon.color = accent;
            badge.Value.text = Mathf.Max(0, value).ToString();
            badge.Value.color = accent;
            badge.Value.gameObject.SetActive(showValue);
            badge.Inspection?.Configure(
                this,
                title,
                description,
                accent);
        }

        private CharacterStatusBadge CreateCharacterStatusBadge(
            RectTransform parent,
            CharacterStatusKind kind,
            string glyph,
            Color accent)
        {
            RectTransform badge = CreateRect($"Status {kind}", parent);
            Image hitArea = badge.gameObject.AddComponent<Image>();
            hitArea.color = Color.clear;
            hitArea.raycastTarget = true;

            Text icon = CreateText(
                "Icon",
                badge,
                glyph,
                30,
                accent,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            icon.font = _symbolFont;
            icon.resizeTextForBestFit = true;
            icon.resizeTextMinSize = 18;
            icon.resizeTextMaxSize = 30;
            PlaceTopLeft(icon.rectTransform, 1f, 1f, 40f, 40f);
            AddStatusTextOutline(icon);

            Text amount = CreateText(
                "Amount",
                badge,
                "0",
                12,
                accent,
                TextAnchor.LowerRight,
                FontStyle.Bold);
            PlaceTopLeft(amount.rectTransform, 25f, 25f, 18f, 18f);
            AddStatusTextOutline(amount);

            PlanningStatusView inspection =
                badge.gameObject.AddComponent<PlanningStatusView>();
            inspection.Configure(this, kind.ToString(), string.Empty, accent);

            return new CharacterStatusBadge
            {
                Root = badge,
                Icon = icon,
                Value = amount,
                Inspection = inspection
            };
        }

        private static void AddStatusTextOutline(Text text)
        {
            if (text == null)
                return;

            Outline outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(0, 0, 0, 235);
            outline.effectDistance = new Vector2(1f, -1f);
        }

        private void RefreshCharacterAfterEquipmentChange(CharacterState character)
        {
            if (character == null)
                return;

            if (_characterObjects.TryGetValue(character, out GameObject characterObject) &&
                characterObject != null)
            {
                CharacterHealth liveHealth = characterObject.GetComponent<CharacterHealth>();
                if (liveHealth != null)
                    character.SetCurrentHealth(liveHealth.CurrentHp);

                character.ClampCurrentResources();
                BindCharacterData(characterObject, character);
                return;
            }

            character.ClampCurrentResources();
        }

        private static void BindStatText(TMP_Text text, CharacterDerivedStats stats)
        {
            if (HasAncestorStartingWith(text.transform, "StatsStr"))
                text.text = stats.Strength.ToString();
            else if (HasAncestorStartingWith(text.transform, "StatsAgi"))
                text.text = stats.Agility.ToString();
            else if (HasAncestorStartingWith(text.transform, "StatsInt"))
                text.text = stats.Intelligence.ToString();
        }

        private static void BindResourceText(
            TMP_Text text,
            CharacterState character,
            CharacterDerivedStats stats)
        {
            if (HasAncestorStartingWith(text.transform, "BarHP"))
                text.text = $"{character.CurrentHealth}/{stats.MaxHealth}";
            else if (HasAncestorStartingWith(text.transform, "BarMP"))
                text.text = $"{character.CurrentMana}/{stats.MaxMana}";
            else if (HasAncestorStartingWith(text.transform, "BarSP"))
                text.text = $"{character.CurrentStamina}/{stats.MaxStamina}";
        }

        private static void BindResourceBarFill(
            Transform root,
            string resourcePrefix,
            int current,
            int maximum)
        {
            Transform resource = null;
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name.StartsWith(resourcePrefix, StringComparison.Ordinal))
                {
                    resource = child;
                    break;
                }
            }

            if (resource == null)
                return;

            RectTransform front = null;
            foreach (RectTransform rect in resource.GetComponentsInChildren<RectTransform>(true))
            {
                if (rect.gameObject.name == "BarFront")
                {
                    front = rect;
                    break;
                }
            }

            if (front == null)
                return;

            float ratio = maximum > 0 ? Mathf.Clamp01((float)current / maximum) : 0f;
            Image frontImage = front.GetComponent<Image>();
            if (frontImage != null)
                frontImage.enabled = ratio > 0f;

            RectTransform container = front.parent as RectTransform;
            float barHeight =
                container != null && container.rect.height > 0.01f
                    ? container.rect.height
                    : 300f;
            Vector2 offsetMax = front.offsetMax;
            offsetMax.y = -Mathf.Lerp(barHeight, 0f, ratio);
            front.offsetMax = offsetMax;
        }

        private static void BindExperience(Transform root, float experience01)
        {
            List<Transform> points = new List<Transform>();
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name.StartsWith("ExpirencePoint", StringComparison.Ordinal))
                    points.Add(child);
            }

            int filled = Mathf.Clamp(
                Mathf.RoundToInt(Mathf.Clamp01(experience01) * points.Count),
                0,
                points.Count);
            for (int index = 0; index < points.Count; index++)
            {
                Image full = FindImage(points[index], "XPFull");
                if (full != null)
                    full.enabled = index < filled;
            }
        }

        private void BindCharacterItemSlots(GameObject characterObject, CharacterState character)
        {
            InventorySlot[] slots =
                characterObject.GetComponentsInChildren<InventorySlot>(true);
            List<PlanningItemSlotView> characterViews =
                new List<PlanningItemSlotView>();
            int trinketIndex = 0;

            foreach (InventorySlot narviaSlot in slots)
            {
                string slotName = narviaSlot.gameObject.name;
                if (slotName.IndexOf("Dark", StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;

                if (!TryDescribeEquipmentSlot(
                        slotName,
                        ref trinketIndex,
                        out EquipmentSlotId slotId,
                        out ItemSlotKind kind,
                        out string label))
                {
                    continue;
                }

                PlanningItemSlotView view =
                    narviaSlot.GetComponent<PlanningItemSlotView>();
                if (view == null)
                    view = narviaSlot.gameObject.AddComponent<PlanningItemSlotView>();
                view.ConfigurePrefabEquipment(
                    this,
                    character,
                    slotId,
                    kind,
                    label);
                characterViews.Add(view);
                _partySlotViews.Add(view);
                _slotViews.Add(view);
            }

            ApplySizeTwoEquipmentLayout(character, characterViews);
            foreach (PlanningItemSlotView view in characterViews)
                view.Refresh();
        }

        private static void ApplySizeTwoEquipmentLayout(
            CharacterState character,
            List<PlanningItemSlotView> views)
        {
            if (character?.Definition == null ||
                character.Definition.FormationSize != 2 ||
                views == null)
            {
                return;
            }

            PlanningItemSlotView armor = views.Find(
                view => view != null &&
                        view.EquipmentSlot == EquipmentSlotId.Armor);
            PlanningItemSlotView firstTrinket = views.Find(
                view => view != null &&
                        view.EquipmentSlot == EquipmentSlotId.Trinket1);
            RectTransform armorRect =
                armor != null ? armor.GetComponent<RectTransform>() : null;
            RectTransform trinketRect =
                firstTrinket != null
                    ? firstTrinket.GetComponent<RectTransform>()
                    : null;
            if (armorRect == null || trinketRect == null)
                return;

            RectTransformLayoutState armorLayout =
                CaptureRectTransformLayout(armorRect);
            RectTransformLayoutState trinketLayout =
                CaptureRectTransformLayout(trinketRect);

            armorRect.SetParent(trinketLayout.Parent, false);
            trinketRect.SetParent(armorLayout.Parent, false);
            ApplyRectTransformLayout(armorRect, trinketLayout);
            ApplyRectTransformLayout(trinketRect, armorLayout);
        }

        private static RectTransformLayoutState CaptureRectTransformLayout(
            RectTransform rect)
        {
            return new RectTransformLayoutState
            {
                Parent = rect.parent,
                SiblingIndex = rect.GetSiblingIndex(),
                AnchorMin = rect.anchorMin,
                AnchorMax = rect.anchorMax,
                AnchoredPosition3D = rect.anchoredPosition3D,
                SizeDelta = rect.sizeDelta,
                Pivot = rect.pivot,
                LocalScale = rect.localScale,
                LocalRotation = rect.localRotation
            };
        }

        private static void ApplyRectTransformLayout(
            RectTransform rect,
            RectTransformLayoutState layout)
        {
            rect.anchorMin = layout.AnchorMin;
            rect.anchorMax = layout.AnchorMax;
            rect.anchoredPosition3D = layout.AnchoredPosition3D;
            rect.sizeDelta = layout.SizeDelta;
            rect.pivot = layout.Pivot;
            rect.localScale = layout.LocalScale;
            rect.localRotation = layout.LocalRotation;
            rect.SetSiblingIndex(
                Mathf.Clamp(
                    layout.SiblingIndex,
                    0,
                    Mathf.Max(0, rect.parent.childCount - 1)));
        }

        private static bool TryDescribeEquipmentSlot(
            string name,
            ref int trinketIndex,
            out EquipmentSlotId slotId,
            out ItemSlotKind kind,
            out string label)
        {
            if (name.IndexOf("Helmet", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                slotId = EquipmentSlotId.Head;
                kind = ItemSlotKind.Head;
                label = "Helmet slot";
                return true;
            }

            if (name.IndexOf("LHand", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                slotId = EquipmentSlotId.Hand1;
                kind = ItemSlotKind.Hand;
                label = "Left-hand slot";
                return true;
            }

            if (name.IndexOf("RHand", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                slotId = EquipmentSlotId.Hand2;
                kind = ItemSlotKind.Hand;
                label = "Right-hand slot";
                return true;
            }

            if (name.IndexOf("Armor", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                slotId = EquipmentSlotId.Armor;
                kind = ItemSlotKind.Armor;
                label = "Armor slot";
                return true;
            }

            if (name.IndexOf("Trinket", StringComparison.OrdinalIgnoreCase) >= 0 &&
                trinketIndex < 6)
            {
                slotId = TrinketSlotAt(trinketIndex);
                trinketIndex++;
                kind = ItemSlotKind.Trinket;
                label = $"Trinket slot {trinketIndex}";
                return true;
            }

            slotId = default;
            kind = default;
            label = null;
            return false;
        }


        private void UpdatePartyCount()
        {
            int used = PartyUsedCapacity();
            string value = $"PARTY  {used} / {FormationCapacity} SPACES";
            Color color = used <= FormationCapacity ? Teal : Red;

            if (_partyCountText != null)
            {
                _partyCountText.text = value;
                _partyCountText.color = color;
            }

            if (_partyCapacityText != null)
            {
                _partyCapacityText.text =
                    $"FORMATION CAPACITY  //  {used} OF {FormationCapacity} USED";
                _partyCapacityText.color = color;
            }
        }

        #endregion

        #region Feedback and tooltip presentation

        private void ShowMessage(string title, string body, Color accent)
        {
            Vector2 position = _lastPointerScreenPosition.sqrMagnitude > 0.01f
                ? _lastPointerScreenPosition
                : new Vector2(Screen.width * 0.72f, Screen.height * 0.55f);
            ShowTooltip(title, body, accent, position);
            _tooltipHideAt = Time.unscaledTime + 2.5f;
        }

        private void ShowTooltip(
            string title,
            string body,
            Color accent,
            Vector2 screenPosition)
        {
            if (_tooltipRoot == null)
                return;

            _lastPointerScreenPosition = screenPosition;
            _tooltipHideAt = 0f;
            _tooltipTitle.text = title;
            _tooltipBody.text = body;
            _tooltipAccent.color = accent;

            int explicitLines =
                Mathf.Max(1, body.Split(new[] { '\n' }).Length);
            int estimatedWrappedLines =
                Mathf.Max(explicitLines, Mathf.CeilToInt(body.Length / 45f));
            float height = Mathf.Clamp(
                56f + estimatedWrappedLines * 18f,
                TooltipMinimumHeight,
                TooltipMaximumHeight);
            _tooltipRoot.sizeDelta = new Vector2(TooltipWidth, height);
            PlaceTopLeft(_tooltipAccent.rectTransform, 0f, 0f, 6f, height);
            PlaceTopLeft(
                _tooltipBody.rectTransform,
                18f,
                43f,
                TooltipWidth - 32f,
                height - 52f);

            _tooltipRoot.gameObject.SetActive(true);
            _tooltipRoot.SetAsLastSibling();
            PositionTooltip(screenPosition);
        }

        private void PositionTooltip(Vector2 screenPosition)
        {
            if (_tooltipRoot == null || RootCanvas == null)
                return;

            RectTransform canvasRect = RootCanvas.GetComponent<RectTransform>();
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    canvasRect,
                    screenPosition,
                    null,
                    out Vector2 localPoint))
            {
                return;
            }

            Rect bounds = canvasRect.rect;
            float width = _tooltipRoot.rect.width;
            float height = _tooltipRoot.rect.height;
            float x = Mathf.Clamp(
                localPoint.x + 18f,
                bounds.xMin + 8f,
                bounds.xMax - width - 8f);
            float y = Mathf.Clamp(
                localPoint.y - 18f,
                bounds.yMin + height + 8f,
                bounds.yMax - 8f);
            _tooltipRoot.anchoredPosition = new Vector2(x, y);
        }

        private void ShowMissingPrefab(RectTransform parent, string message)
        {
            Text text = CreateText(
                "MissingPrefab",
                parent,
                message,
                16,
                Red,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            RectTransform rect = text.rectTransform;
            rect.sizeDelta = new Vector2(420f, 100f);
        }

        #endregion

        #region Inventory placement model

        private bool TryPlanItemMove(
            PlanningItemSlotView source,
            PlanningItemSlotView target,
            ItemInstance movingItem,
            out ItemPlacement movingDestination,
            out ItemInstance displacedItem,
            out ItemPlacement displacedDestination,
            out string error)
        {
            movingDestination = null;
            displacedItem = null;
            displacedDestination = null;

            if (source == null || target == null || movingItem?.Definition == null)
            {
                error = "The dragged item or destination is no longer available.";
                return false;
            }

            if (!TryCreatePlacement(movingItem, target, out movingDestination, out error))
                return false;

            HashSet<ItemInstance> ignoredItems = new HashSet<ItemInstance>
            {
                movingItem
            };
            List<ItemInstance> targetItems =
                GetOverlappingItems(movingDestination, ignoredItems);
            if (targetItems.Count > 1)
            {
                error =
                    $"{movingItem.Definition.Name} would overlap more than one item.";
                return false;
            }

            if (targetItems.Count == 1)
            {
                displacedItem = targetItems[0];
                ignoredItems.Add(displacedItem);
                if (!TryCreatePlacement(
                        displacedItem,
                        source,
                        out displacedDestination,
                        out string displacedError))
                {
                    error =
                        $"{displacedItem.Definition.Name} cannot move into the vacated space. " +
                        displacedError;
                    return false;
                }

                if (GetOverlappingItems(displacedDestination, ignoredItems).Count > 0)
                {
                    error =
                        $"{displacedItem.Definition.Name} needs more free adjacent space at the source.";
                    return false;
                }

                if (PlacementsOverlap(movingDestination, displacedDestination))
                {
                    error =
                        "Those two footprints would overlap after the swap. Use an empty backpack area.";
                    return false;
                }
            }

            error = null;
            return true;
        }

        private bool TryCreatePlacement(
            ItemInstance item,
            PlanningItemSlotView target,
            out ItemPlacement placement,
            out string error)
        {
            placement = null;
            if (item?.Definition == null || target == null)
            {
                error = "The item or destination is missing.";
                return false;
            }

            int width = Mathf.Clamp(item.Definition.SlotWidth, 1, 3);
            if (target.IsBackpack)
            {
                int start = target.BackpackIndex;
                int column = start % BackpackColumns;
                if (start < 0 ||
                    start >= _backpack.Count ||
                    column + width > BackpackColumns ||
                    start + width > _backpack.Count)
                {
                    error =
                        $"{item.Definition.Name} needs {width} horizontal backpack cells " +
                        "and cannot wrap onto the next row.";
                    return false;
                }

                int[] cells = new int[width];
                for (int index = 0; index < width; index++)
                    cells[index] = start + index;
                placement = new ItemPlacement
                {
                    IsBackpack = true,
                    BackpackStart = start,
                    BackpackCells = cells
                };
                error = null;
                return true;
            }

            if (target.Character == null ||
                !SlotAcceptsDefinition(target.Kind, item.Definition))
            {
                error =
                    $"{item.Definition.Name} does not satisfy the tag rules for {target.Label}.";
                return false;
            }

            if (!TryFindEquipmentCellsForTarget(
                    target.Character,
                    target.EquipmentSlot,
                    item,
                    out EquipmentSlotId[] occupied))
            {
                error =
                    $"{item.Definition.Name} needs {width} compatible horizontal slots, " +
                    $"but no valid adjacent footprint includes {target.Label}.";
                return false;
            }

            placement = new ItemPlacement
            {
                IsBackpack = false,
                Character = target.Character,
                EquipmentAnchor = occupied[0],
                EquipmentCells = occupied
            };
            error = null;
            return true;
        }

        private ItemInstance GetBackpackItemAtCell(int cell, out int anchor)
        {
            anchor = -1;
            if (_backpack == null || cell < 0 || cell >= _backpack.Count)
                return null;

            for (int start = 0; start < _backpack.Count; start++)
            {
                ItemInstance item = _backpack[start];
                if (item?.Definition == null)
                    continue;

                int width = Mathf.Clamp(item.Definition.SlotWidth, 1, 3);
                if (start % BackpackColumns + width > BackpackColumns)
                    continue;
                if (cell >= start && cell < start + width)
                {
                    anchor = start;
                    return item;
                }
            }

            return null;
        }

        private static ItemInstance GetEquipmentItemAtSlot(
            CharacterState character,
            EquipmentSlotId slot,
            out EquipmentSlotId anchor)
        {
            anchor = default;
            if (character == null)
                return null;

            foreach (KeyValuePair<EquipmentSlotId, ItemInstance> entry in
                     character.Equipment)
            {
                if (!TryGetEquipmentCells(
                        character,
                        entry.Key,
                        entry.Value,
                        out EquipmentSlotId[] cells))
                {
                    continue;
                }

                for (int index = 0; index < cells.Length; index++)
                {
                    if (cells[index] == slot)
                    {
                        anchor = entry.Key;
                        return entry.Value;
                    }
                }
            }

            return null;
        }

        private List<ItemInstance> GetOverlappingItems(
            ItemPlacement placement,
            HashSet<ItemInstance> ignoredItems)
        {
            List<ItemInstance> items = new List<ItemInstance>();
            if (placement == null)
                return items;

            if (placement.IsBackpack)
            {
                for (int index = 0; index < placement.BackpackCells.Length; index++)
                {
                    ItemInstance item = GetBackpackItemAtCell(
                        placement.BackpackCells[index],
                        out _);
                    AddDistinctItem(items, item, ignoredItems);
                }
            }
            else
            {
                for (int index = 0; index < placement.EquipmentCells.Length; index++)
                {
                    ItemInstance item = GetEquipmentItemAtSlot(
                        placement.Character,
                        placement.EquipmentCells[index],
                        out _);
                    AddDistinctItem(items, item, ignoredItems);
                }
            }

            return items;
        }

        private static void AddDistinctItem(
            List<ItemInstance> destination,
            ItemInstance item,
            HashSet<ItemInstance> ignoredItems)
        {
            if (item == null ||
                ignoredItems.Contains(item) ||
                destination.Contains(item))
            {
                return;
            }

            destination.Add(item);
        }

        private static bool PlacementsOverlap(
            ItemPlacement left,
            ItemPlacement right)
        {
            if (left == null ||
                right == null ||
                left.IsBackpack != right.IsBackpack)
            {
                return false;
            }

            if (left.IsBackpack)
            {
                for (int leftIndex = 0;
                     leftIndex < left.BackpackCells.Length;
                     leftIndex++)
                {
                    for (int rightIndex = 0;
                         rightIndex < right.BackpackCells.Length;
                         rightIndex++)
                    {
                        if (left.BackpackCells[leftIndex] ==
                            right.BackpackCells[rightIndex])
                        {
                            return true;
                        }
                    }
                }

                return false;
            }

            if (!ReferenceEquals(left.Character, right.Character))
                return false;
            for (int leftIndex = 0;
                 leftIndex < left.EquipmentCells.Length;
                 leftIndex++)
            {
                for (int rightIndex = 0;
                     rightIndex < right.EquipmentCells.Length;
                     rightIndex++)
                {
                    if (left.EquipmentCells[leftIndex] ==
                        right.EquipmentCells[rightIndex])
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void RemoveItemEverywhere(ItemInstance item)
        {
            if (item == null)
                return;

            for (int index = 0; index < _backpack.Count; index++)
            {
                if (ReferenceEquals(_backpack[index], item))
                    _backpack[index] = null;
            }

            foreach (CharacterState character in _characters)
            {
                EquipmentSlotId? remove = null;
                foreach (KeyValuePair<EquipmentSlotId, ItemInstance> entry in
                         character.Equipment)
                {
                    if (ReferenceEquals(entry.Value, item))
                    {
                        remove = entry.Key;
                        break;
                    }
                }

                if (remove.HasValue)
                    character.Equipment.Remove(remove.Value);
            }
        }

        private void PlaceItem(ItemPlacement placement, ItemInstance item)
        {
            if (placement == null || item == null)
                return;

            if (placement.IsBackpack)
                _backpack[placement.BackpackStart] = item;
            else
                placement.Character.Equipment[placement.EquipmentAnchor] = item;
        }

        private InventorySnapshot CaptureInventorySnapshot()
        {
            InventorySnapshot snapshot = new InventorySnapshot
            {
                Backpack = new List<ItemInstance>(_backpack),
                Equipment =
                    new Dictionary<CharacterState,
                        Dictionary<EquipmentSlotId, ItemInstance>>()
            };
            foreach (CharacterState character in _characters)
            {
                snapshot.Equipment[character] =
                    new Dictionary<EquipmentSlotId, ItemInstance>(
                        character.Equipment);
            }

            return snapshot;
        }

        private void RestoreInventorySnapshot(InventorySnapshot snapshot)
        {
            if (snapshot == null)
                return;

            _backpack.Clear();
            _backpack.AddRange(snapshot.Backpack);
            foreach (CharacterState character in _characters)
            {
                character.Equipment.Clear();
                if (!snapshot.Equipment.TryGetValue(
                        character,
                        out Dictionary<EquipmentSlotId, ItemInstance> equipment))
                {
                    continue;
                }

                foreach (KeyValuePair<EquipmentSlotId, ItemInstance> entry in
                         equipment)
                {
                    character.Equipment[entry.Key] = entry.Value;
                }
            }
        }

        private static bool TryFindEquipmentCellsForTarget(
            CharacterState character,
            EquipmentSlotId target,
            ItemInstance item,
            out EquipmentSlotId[] cells)
        {
            cells = Array.Empty<EquipmentSlotId>();
            if (character == null || item?.Definition == null)
                return false;

            ItemSlotKind targetKind = SlotKindFor(target);
            if (!SlotAcceptsDefinition(targetKind, item.Definition))
                return false;

            EquipmentSlotId[] row =
                EquipmentRowGroup(character, targetKind, target);
            int targetIndex = Array.IndexOf(row, target);
            int width = Mathf.Clamp(item.Definition.SlotWidth, 1, 3);
            if (targetIndex < 0 || width > row.Length)
                return false;

            // Prefer using the dropped-on slot as the left edge. If that would
            // enter an incompatible slot (for example a weapon from Hand 2 into
            // Trinket 1), move the footprint left while keeping the target
            // inside it. A Trinket item such as Sharpening Stone can therefore
            // legitimately occupy Hand 2 + Trinket 1.
            int firstStart = Mathf.Min(targetIndex, row.Length - width);
            int lastStart = Mathf.Max(0, targetIndex - width + 1);
            for (int start = firstStart; start >= lastStart; start--)
            {
                bool compatible = true;
                for (int offset = 0; offset < width; offset++)
                {
                    if (!SlotAcceptsDefinition(
                            SlotKindFor(row[start + offset]),
                            item.Definition))
                    {
                        compatible = false;
                        break;
                    }
                }

                if (!compatible)
                    continue;

                cells = new EquipmentSlotId[width];
                Array.Copy(row, start, cells, 0, width);
                return true;
            }

            return false;
        }

        private static bool TryGetEquipmentCells(
            CharacterState character,
            EquipmentSlotId anchor,
            ItemInstance item,
            out EquipmentSlotId[] cells)
        {
            cells = Array.Empty<EquipmentSlotId>();
            if (character == null || item?.Definition == null)
                return false;

            ItemSlotKind kind = SlotKindFor(anchor);
            if (!SlotAcceptsDefinition(kind, item.Definition))
                return false;

            EquipmentSlotId[] group =
                EquipmentRowGroup(character, kind, anchor);
            int start = Array.IndexOf(group, anchor);
            int width = Mathf.Clamp(item.Definition.SlotWidth, 1, 3);
            if (start < 0 || start + width > group.Length)
                return false;

            cells = new EquipmentSlotId[width];
            for (int index = 0; index < width; index++)
            {
                if (!SlotAcceptsDefinition(
                        SlotKindFor(group[start + index]),
                        item.Definition))
                {
                    cells = Array.Empty<EquipmentSlotId>();
                    return false;
                }

                cells[index] = group[start + index];
            }
            return true;
        }

        private static EquipmentSlotId[] EquipmentRowGroup(
            CharacterState character,
            ItemSlotKind kind,
            EquipmentSlotId anchor)
        {
            if (character?.Definition != null &&
                character.Definition.FormationSize == 2 &&
                (kind == ItemSlotKind.Hand || kind == ItemSlotKind.Trinket))
            {
                int trinketCount = Mathf.Min(
                    2,
                    Mathf.Clamp(character.Definition.TrinketSlots, 0, 6));
                EquipmentSlotId[] combinedRow =
                    new EquipmentSlotId[2 + trinketCount];
                combinedRow[0] = EquipmentSlotId.Hand1;
                combinedRow[1] = EquipmentSlotId.Hand2;
                for (int index = 0; index < trinketCount; index++)
                    combinedRow[index + 2] = TrinketSlotAt(index);
                return combinedRow;
            }

            switch (kind)
            {
                case ItemSlotKind.Head:
                    return new[] { EquipmentSlotId.Head };
                case ItemSlotKind.Hand:
                    return new[] { EquipmentSlotId.Hand1, EquipmentSlotId.Hand2 };
                case ItemSlotKind.Armor:
                    return new[] { EquipmentSlotId.Armor };
                case ItemSlotKind.Trinket:
                {
                    int count = character != null
                        ? Mathf.Clamp(character.Definition.TrinketSlots, 1, 6)
                        : 0;
                    int anchorIndex =
                        (int)anchor - (int)EquipmentSlotId.Trinket1;
                    if (anchorIndex < 0 || anchorIndex >= count)
                        return Array.Empty<EquipmentSlotId>();

                    const int trinketsPerRow = 3;
                    int rowStart =
                        anchorIndex / trinketsPerRow * trinketsPerRow;
                    int rowCount =
                        Mathf.Min(trinketsPerRow, count - rowStart);
                    EquipmentSlotId[] trinkets =
                        new EquipmentSlotId[rowCount];
                    for (int index = 0; index < rowCount; index++)
                        trinkets[index] = TrinketSlotAt(rowStart + index);
                    return trinkets;
                }
                default:
                    return Array.Empty<EquipmentSlotId>();
            }
        }

        private static ItemSlotKind SlotKindFor(EquipmentSlotId slot)
        {
            switch (slot)
            {
                case EquipmentSlotId.Head:
                    return ItemSlotKind.Head;
                case EquipmentSlotId.Hand1:
                case EquipmentSlotId.Hand2:
                    return ItemSlotKind.Hand;
                case EquipmentSlotId.Armor:
                    return ItemSlotKind.Armor;
                default:
                    return ItemSlotKind.Trinket;
            }
        }

        private static bool SlotAcceptsDefinition(
            ItemSlotKind kind,
            ItemDefinition definition)
        {
            if (definition == null)
                return false;

            switch (kind)
            {
                case ItemSlotKind.Backpack:
                    return true;
                case ItemSlotKind.Head:
                    return definition.HasTag(ItemTagId.Helmet);
                case ItemSlotKind.Armor:
                    return definition.HasTag(ItemTagId.Armor);
                case ItemSlotKind.Trinket:
                    return definition.HasTag(ItemTagId.Trinket);
                case ItemSlotKind.Hand:
                    return !definition.HasTag(ItemTagId.Helmet) &&
                           !definition.HasTag(ItemTagId.Armor);
                default:
                    return false;
            }
        }

        private void RefreshAllItemSlots()
        {
            RemoveDeadSlotReferences();
            foreach (PlanningItemSlotView slot in _slotViews)
                slot.Refresh();
        }

        private void UnregisterPartySlots()
        {
            foreach (PlanningItemSlotView slot in _partySlotViews)
                _slotViews.Remove(slot);
            _partySlotViews.Clear();
        }

        private void RemoveDeadSlotReferences()
        {
            _slotViews.RemoveAll(slot => slot == null);
            _partySlotViews.RemoveAll(slot => slot == null);
        }

        private int CountOwnedItems()
        {
            int count = 0;
            foreach (ItemInstance item in _backpack)
            {
                if (item != null)
                    count++;
            }

            foreach (CharacterState character in _characters)
            {
                foreach (ItemInstance item in character.Equipment.Values)
                {
                    if (item != null)
                        count++;
                }
            }

            return count;
        }

        private int FirstBackpackPlacement(int slotWidth)
        {
            int width = Mathf.Clamp(slotWidth, 1, 3);
            for (int start = 0; start < _backpack.Count; start++)
            {
                if (start % BackpackColumns + width > BackpackColumns ||
                    start + width > _backpack.Count)
                {
                    continue;
                }

                bool free = true;
                for (int offset = 0; offset < width; offset++)
                {
                    if (GetBackpackItemAtCell(start + offset, out _) != null)
                    {
                        free = false;
                        break;
                    }
                }

                if (free)
                    return start;
            }

            return -1;
        }

        private int BackpackFreeSlots()
        {
            int free = 0;
            for (int cell = 0; cell < _backpack.Count; cell++)
            {
                if (GetBackpackItemAtCell(cell, out _) == null)
                    free++;
            }

            return free;
        }

        private static int SellValue(ItemDefinition definition)
        {
            return definition == null ? 0 : Mathf.Max(1, definition.GoldValue / 2);
        }

        private int PartyUsedCapacity()
        {
            return FormationRules.UsedCapacity(_party);
        }

        private bool ValidateInventoryIntegrity(out string error)
        {
            Dictionary<int, bool> serials = new Dictionary<int, bool>();
            int count = 0;

            bool[] occupiedBackpackCells = new bool[_backpack.Count];
            for (int start = 0; start < _backpack.Count; start++)
            {
                ItemInstance item = _backpack[start];
                if (!ValidateOwnedItem(item, serials, ref count, out error))
                    return false;
                if (item == null)
                    continue;

                int width = item.Definition.SlotWidth;
                if (start % BackpackColumns + width > BackpackColumns ||
                    start + width > _backpack.Count)
                {
                    error =
                        $"{item.Definition.Name} wraps outside its backpack row.";
                    return false;
                }

                for (int offset = 0; offset < width; offset++)
                {
                    int cell = start + offset;
                    if (occupiedBackpackCells[cell])
                    {
                        error = $"Two items overlap backpack cell {cell + 1}.";
                        return false;
                    }

                    occupiedBackpackCells[cell] = true;
                }
            }

            foreach (CharacterState character in _characters)
            {
                HashSet<EquipmentSlotId> occupiedEquipmentSlots =
                    new HashSet<EquipmentSlotId>();
                foreach (KeyValuePair<EquipmentSlotId, ItemInstance> entry in
                         character.Equipment)
                {
                    ItemInstance item = entry.Value;
                    if (!ValidateOwnedItem(item, serials, ref count, out error))
                        return false;
                    if (item == null)
                        continue;

                    if (!TryGetEquipmentCells(
                            character,
                            entry.Key,
                            item,
                            out EquipmentSlotId[] cells))
                    {
                        error =
                            $"{item.Definition.Name} has an invalid footprint on " +
                            $"{character.Definition.Name}.";
                        return false;
                    }

                    for (int index = 0; index < cells.Length; index++)
                    {
                        if (!occupiedEquipmentSlots.Add(cells[index]))
                        {
                            error =
                                $"Two items overlap {cells[index]} on " +
                                $"{character.Definition.Name}.";
                            return false;
                        }
                    }
                }
            }

            if (count != _expectedItemCount)
            {
                error = $"Expected {_expectedItemCount} items but found {count}.";
                return false;
            }

            error = null;
            return true;
        }

        private static bool ValidateOwnedItem(
            ItemInstance item,
            Dictionary<int, bool> serials,
            ref int count,
            out string error)
        {
            if (item == null)
            {
                error = null;
                return true;
            }

            count++;
            if (item.Definition == null)
            {
                error = $"Item {item.Serial} has no definition.";
                return false;
            }

            if (item.Definition.SlotWidth < 1 ||
                item.Definition.SlotWidth > 3 ||
                item.Definition.Tags == null ||
                item.Definition.Tags.Length == 0)
            {
                error = $"Item {item.Serial} has invalid tags or footprint.";
                return false;
            }

            if (serials.ContainsKey(item.Serial))
            {
                error = $"Item {item.Serial} is present in two slots.";
                return false;
            }

            serials[item.Serial] = true;
            error = null;
            return true;
        }

        private static ItemInstance Take(List<ItemInstance> items, string id)
        {
            ItemInstance found = items.Find(item => item.Definition.Id == id);
            if (found != null)
                items.Remove(found);
            return found;
        }

        private static void Equip(
            CharacterState character,
            EquipmentSlotId slot,
            ItemInstance item)
        {
            if (character != null && item != null)
                character.Equipment[slot] = item;
        }

        private static int FormationSizeFor(CharacterState character)
        {
            return Mathf.Clamp(character.Definition.FormationSize, 2, 4);
        }

        private static EquipmentSlotId TrinketSlotAt(int index)
        {
            switch (index)
            {
                case 0: return EquipmentSlotId.Trinket1;
                case 1: return EquipmentSlotId.Trinket2;
                case 2: return EquipmentSlotId.Trinket3;
                case 3: return EquipmentSlotId.Trinket4;
                case 4: return EquipmentSlotId.Trinket5;
                default: return EquipmentSlotId.Trinket6;
            }
        }

        #endregion

        #region Formatting, resource lookup, and UI primitives

        private static string ItemTagsText(ItemDefinition definition)
        {
            if (definition?.Tags == null || definition.Tags.Length == 0)
                return "NONE";

            string[] tags = new string[definition.Tags.Length];
            for (int index = 0; index < definition.Tags.Length; index++)
                tags[index] =
                    definition.Tags[index].ToString().ToUpperInvariant();
            return string.Join(", ", tags);
        }

        private static string CompactItemEffect(ItemDefinition definition)
        {
            if (definition?.Usable != null)
            {
                return
                    $"{definition.Usable.Damage} DAMAGE / " +
                    $"{definition.Usable.CooldownSeconds:0.#}s";
            }

            if (definition?.Active != null)
            {
                return
                    $"EVERY {definition.Active.WeaponHitsRequired}TH WEAPON HIT  " +
                    $"+{definition.Active.BonusDamagePercent}%";
            }

            return definition?.Passive != null
                ? definition.Passive.Description
                : "NO COMPONENT";
        }

        private static Image FindImage(Transform root, string objectName)
        {
            foreach (Image image in root.GetComponentsInChildren<Image>(true))
            {
                if (image.gameObject.name == objectName)
                    return image;
            }

            return null;
        }

        private static Transform FindTransform(
            Transform root,
            string objectName)
        {
            if (root == null)
                return null;

            foreach (Transform child
                     in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.gameObject.name == objectName)
                    return child;
            }
            return null;
        }

        private static bool HasAncestorStartingWith(Transform transform, string prefix)
        {
            Transform current = transform;
            while (current != null)
            {
                if (current.name.StartsWith(prefix, StringComparison.Ordinal))
                    return true;
                current = current.parent;
            }

            return false;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static RectTransform CreatePanel(string name, Transform parent, Color color)
        {
            RectTransform rect = CreateRect(name, parent);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return rect;
        }

        private static Image CreateImage(
            string name,
            Transform parent,
            Sprite sprite,
            Color color,
            bool preserveAspect)
        {
            RectTransform rect = CreateRect(name, parent);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.preserveAspect = preserveAspect;
            return image;
        }

        private Text CreateText(
            string name,
            Transform parent,
            string value,
            int size,
            Color color,
            TextAnchor alignment,
            FontStyle style)
        {
            RectTransform rect = CreateRect(name, parent);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = _font;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = style;
            text.text = value;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        private Button CreateButton(
            string name,
            Transform parent,
            string label,
            int fontSize,
            Color textColor,
            Color backgroundColor,
            Action onClick)
        {
            RectTransform rect = CreatePanel(name, parent, backgroundColor);
            Image image = rect.GetComponent<Image>();
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ConfigureButtonColors(button, backgroundColor);
            if (onClick != null)
                button.onClick.AddListener(() => onClick());

            Text text = CreateText(
                "Label",
                rect,
                label,
                fontSize,
                textColor,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            Stretch(text.rectTransform, 3f);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 8;
            text.resizeTextMaxSize = fontSize;
            return button;
        }

        private static void ConfigureButtonColors(Button button, Color normal)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = normal;
            colors.highlightedColor = Color.Lerp(normal, Color.white, 0.15f);
            colors.pressedColor = Color.Lerp(normal, Color.black, 0.22f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(normal.r, normal.g, normal.b, 0.36f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
        }

        private static void ConfigureStableButtonSurface(
            Button button,
            Color normal)
        {
            if (button == null || button.targetGraphic == null)
                return;

            Color highlighted = Color.Lerp(normal, Color.white, 0.12f);
            Color pressed = Color.Lerp(normal, Color.black, 0.18f);
            button.targetGraphic.color = highlighted;

            ColorBlock colors = button.colors;
            colors.normalColor = DivideColor(normal, highlighted);
            colors.highlightedColor = Color.white;
            colors.pressedColor = DivideColor(pressed, highlighted);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(
                colors.normalColor.r,
                colors.normalColor.g,
                colors.normalColor.b,
                0.36f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            // New Button components start with a white renderer tint. Apply
            // the normal tint immediately so their color does not change after
            // the first hover or click.
            button.targetGraphic.canvasRenderer.SetColor(colors.normalColor);
        }

        private static Color DivideColor(Color desired, Color basis)
        {
            return new Color(
                basis.r > 0f ? desired.r / basis.r : 0f,
                basis.g > 0f ? desired.g / basis.g : 0f,
                basis.b > 0f ? desired.b / basis.b : 0f,
                basis.a > 0f ? desired.a / basis.a : 0f);
        }

        private static void ClearChildren(RectTransform parent)
        {
            if (parent == null)
                return;

            for (int index = parent.childCount - 1; index >= 0; index--)
            {
                GameObject child = parent.GetChild(index).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }

        private static void AddLayoutElement(
            RectTransform rect,
            float preferredWidth,
            float preferredHeight)
        {
            LayoutElement layout =
                rect.GetComponent<LayoutElement>() ??
                rect.gameObject.AddComponent<LayoutElement>();
            if (preferredWidth >= 0f)
                layout.preferredWidth = preferredWidth;
            layout.preferredHeight = preferredHeight;
            layout.flexibleWidth = preferredWidth < 0f ? 1f : 0f;
            layout.flexibleHeight = 0f;
        }

        private static void PlaceTopLeft(
            RectTransform rect,
            float x,
            float y,
            float width,
            float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void PlaceBottomRight(
            RectTransform rect,
            float right,
            float bottom,
            float width,
            float height)
        {
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-right, bottom);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void SetAnchors(
            RectTransform rect,
            float minX,
            float minY,
            float maxX,
            float maxY,
            float inset)
        {
            rect.anchorMin = new Vector2(minX, minY);
            rect.anchorMax = new Vector2(maxX, maxY);
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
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

        #endregion
    }
}
