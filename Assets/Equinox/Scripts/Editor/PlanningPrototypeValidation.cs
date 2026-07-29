#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Equinox.Planning.Editor
{
    [InitializeOnLoad]
    public static class PlanningPrototypeValidation
    {
        private const string RunningKey = "Equinox.Planning.Validation.Running";
        private const string StageKey = "Equinox.Planning.Validation.Stage";
        private const string OutputKey = "Equinox.Planning.Validation.Output";
        private const string BatchKey = "Equinox.Planning.Validation.Batch";

        private static int s_playFrames;
        private static bool s_inventoryValidated;

        static PlanningPrototypeValidation()
        {
            EditorApplication.update -= ContinueValidation;
            EditorApplication.update += ContinueValidation;
        }

        [MenuItem("Equinox/Capture Planning Prototype Preview", priority = 20)]
        public static void CaptureFromMenu()
        {
            string output = Path.GetFullPath(
                Path.Combine(Application.dataPath, "..", "PlanningPrototypePreview.png"));
            StartValidation(output, false);
        }

        public static void RunBatch()
        {
            string output = ReadArgument(
                "--equinox-preview-path",
                Path.GetFullPath(Path.Combine(Application.dataPath, "..", "PlanningPrototypePreview.png")));
            StartValidation(output, true);
        }

        private static void StartValidation(string outputPath, bool batch)
        {
            string directory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            SessionState.SetBool(RunningKey, true);
            SessionState.SetInt(StageKey, 1);
            SessionState.SetString(OutputKey, outputPath);
            SessionState.SetBool(BatchKey, batch);
            s_playFrames = 0;
            s_inventoryValidated = false;

            EditorSceneManager.OpenScene(
                PlanningPrototypeEditorMenu.PlanningScenePath);
            EditorApplication.isPlaying = true;
        }

        private static void ContinueValidation()
        {
            if (!SessionState.GetBool(RunningKey, false))
                return;

            int stage = SessionState.GetInt(StageKey, 0);
            bool batch = SessionState.GetBool(BatchKey, false);

            if (EditorApplication.isPlaying)
            {
                s_playFrames++;
                if (!s_inventoryValidated && s_playFrames >= 3)
                {
                    ValidateCatalogModifiers();
                    ValidateFirstJourneySimulation();
                    ValidateInventoryDragLifecycle();
                    s_inventoryValidated = true;
                }

                if (stage < 2 && s_playFrames >= 8)
                {
                    string output = SessionState.GetString(OutputKey, string.Empty);
                    Screen.SetResolution(1920, 1080, false);
                    ScreenCapture.CaptureScreenshot(output);
                    SessionState.SetInt(StageKey, 2);
                    Debug.Log($"[Equinox Validation] Preview capture requested at {output}");
                }

                if (SessionState.GetInt(StageKey, 0) == 2 && s_playFrames >= 45)
                {
                    SessionState.SetInt(StageKey, 3);
                    EditorApplication.isPlaying = false;
                }

                return;
            }

            if (stage != 3)
                return;

            string screenshot = SessionState.GetString(OutputKey, string.Empty);
            bool screenshotExists = File.Exists(screenshot);
            SessionState.SetBool(RunningKey, false);
            SessionState.SetInt(StageKey, 0);
            Debug.Log(
                screenshotExists
                    ? $"[Equinox Validation] Passed. Preview saved to {screenshot}"
                    : "[Equinox Validation] Inventory checks passed, but Unity did not create the preview image.");

            if (batch)
                EditorApplication.Exit(screenshotExists ? 0 : 2);
        }

        private static void ValidateCatalogModifiers()
        {
            CharacterState hero = PlanningCatalog.CreateCharacters()[0];
            List<ItemInstance> items = PlanningCatalog.CreateItems();
            if (items.Count != 9)
                throw new InvalidOperationException(
                    "The current catalog must contain exactly nine items.");

            foreach (ItemInstance item in items)
            {
                if (item.Definition.Tags == null ||
                    item.Definition.Tags.Length == 0 ||
                    item.Definition.SlotWidth < 1 ||
                    item.Definition.SlotWidth > 3 ||
                    item.Definition.Rarity != ItemRarity.Common)
                {
                    throw new InvalidOperationException(
                        $"{item.Definition.Name} has invalid tags, footprint, or initial rarity.");
                }
            }

            ValidateWeaponTags(items);
            ValidateFixedCombatFormationSizing();
            ValidateBattleFeedInfrastructure();
            ValidateCharacterStatusInfrastructure();
            ValidateCombatAnimationInfrastructure();
            ValidateSpellbookCatalogAndRuntime();
            ValidateGuardStaminaBlocking();
            ValidateDamageReductionCanFullyBlock();
            ValidatePortraitAspect("Art/Portraits/Podbipieta", "Longinus Podbipieta");
            ValidatePortraitAspect("Art/Portraits/IronTuskAlpha", "Iron-Tusk Alpha");

            ItemInstance helmet = FindCatalogItem(items, "light_helmet");
            hero.Equipment[EquipmentSlotId.Head] = helmet;
            CharacterDerivedStats stats = hero.GetDerivedStats();
            if (stats.MaxHealth != 102 || hero.CurrentHealth != 92)
            {
                throw new InvalidOperationException(
                    "Light Helmet must add 10 maximum HP without changing current HP.");
            }

            hero.Equipment.Remove(EquipmentSlotId.Head);
            hero.ClampCurrentResources();
            stats = hero.GetDerivedStats();
            if (stats.MaxHealth != 92 || hero.CurrentHealth != 92)
                throw new InvalidOperationException("Removing Light Helmet did not restore the HP cap.");

            hero.Equipment[EquipmentSlotId.Trinket1] =
                FindCatalogItem(items, "strength_gem");
            ItemInstance gloves =
                FindCatalogItem(items, "heavy_gloves");
            ItemInstance armor =
                FindCatalogItem(items, "light_armor");
            hero.Equipment[EquipmentSlotId.Hand2] = gloves;
            hero.Equipment[EquipmentSlotId.Armor] = armor;
            stats = hero.GetDerivedStats();
            if (stats.Strength != 15 ||
                stats.FlatDamageBonus != 2 ||
                stats.DamageReduction != 3)
            {
                throw new InvalidOperationException(
                    "The new passive components did not produce the expected live stats.");
            }

            hero.Equipment[EquipmentSlotId.Trinket2] =
                new ItemInstance(gloves.Definition);
            hero.Equipment[EquipmentSlotId.Trinket3] =
                FindCatalogItem(items, "leather_boots");
            stats = hero.GetDerivedStats();
            if (stats.FlatDamageBonus != 4 ||
                stats.DamageReduction != 4)
            {
                throw new InvalidOperationException(
                    "Equivalent status modifiers must sum before the portrait status bar is refreshed.");
            }

            ItemDefinition axe =
                FindCatalogItem(items, "two_handed_axe").Definition;
            ItemDefinition stone =
                FindCatalogItem(items, "sharpening_stone").Definition;
            if (axe.SlotWidth != 2 ||
                axe.Usable?.Damage != 15 ||
                Mathf.Abs(axe.Usable.CooldownSeconds - 7f) > 0.001f ||
                stone.SlotWidth != 2 ||
                stone.Active?.WeaponHitsRequired != 4 ||
                stone.Active.BonusDamagePercent != 50)
            {
                throw new InvalidOperationException(
                    "The multi-slot usable/active item definitions are incorrect.");
            }
        }

        private static void ValidateWeaponTags(List<ItemInstance> items)
        {
            ItemDefinition woodenSword =
                FindCatalogItem(items, "wooden_sword").Definition;
            ItemDefinition shortSword =
                FindCatalogItem(items, "short_sword").Definition;
            ItemDefinition axe =
                FindCatalogItem(items, "two_handed_axe").Definition;
            ItemDefinition boots =
                FindCatalogItem(items, "leather_boots").Definition;
            if (woodenSword.Tags.Length != 2 ||
                !woodenSword.HasTag(ItemTagId.Weapon) ||
                !woodenSword.HasTag(ItemTagId.Wooden) ||
                shortSword.Tags.Length != 2 ||
                !shortSword.HasTag(ItemTagId.Weapon) ||
                !shortSword.HasTag(ItemTagId.Metal) ||
                axe.Tags.Length != 2 ||
                !axe.HasTag(ItemTagId.Weapon) ||
                !axe.HasTag(ItemTagId.Metal) ||
                boots.SlotWidth != 1 ||
                boots.Tags.Length != 2 ||
                !boots.HasTag(ItemTagId.Trinket) ||
                !boots.HasTag(ItemTagId.Leather) ||
                boots.Passive?.Modifiers?.DamageReduction != 1)
            {
                throw new InvalidOperationException(
                    "Weapon tags or the Leather Boots definition are incorrect.");
            }
        }

        private static void ValidatePortraitAspect(string resourcePath, string label)
        {
            Sprite sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite == null)
            {
                Sprite[] sprites = Resources.LoadAll<Sprite>(resourcePath);
                if (sprites != null && sprites.Length > 0)
                    sprite = sprites[0];
            }

            if (sprite == null ||
                Mathf.Abs(sprite.rect.width / sprite.rect.height - 0.75f) > 0.001f)
            {
                throw new InvalidOperationException(
                    $"{label}'s portrait must import as a full 3:4 sprite.");
            }
        }

        private static ItemInstance FindCatalogItem(
            List<ItemInstance> items,
            string definitionId)
        {
            ItemInstance item =
                items.Find(candidate => candidate.Definition.Id == definitionId);
            if (item == null)
                throw new InvalidOperationException($"Missing catalog item: {definitionId}");
            return item;
        }

        private static void ValidateFirstJourneySimulation()
        {
            for (int size = 2; size <= 4; size++)
            {
                string resourcePath =
                    PlanningResourcePaths.CharacterPrefab(true, size);
                if (Resources.Load<GameObject>(resourcePath) == null)
                {
                    throw new InvalidOperationException(
                        $"Missing enemy character prefab: {resourcePath}");
                }
            }

            List<CharacterState> roster = PlanningCatalog.CreateCharacters();
            List<CharacterState> party = new List<CharacterState>
            {
                roster[0],
                roster[1],
                roster[2]
            };
            List<ItemInstance> items = PlanningCatalog.CreateItems();
            party[0].Equipment[EquipmentSlotId.Hand1] =
                FindCatalogItem(items, "wooden_sword");
            party[0].Equipment[EquipmentSlotId.Head] =
                FindCatalogItem(items, "light_helmet");
            party[1].Equipment[EquipmentSlotId.Hand1] =
                FindCatalogItem(items, "short_sword");
            party[2].Equipment[EquipmentSlotId.Armor] =
                FindCatalogItem(items, "light_armor");
            party[2].Equipment[EquipmentSlotId.Hand1] =
                FindCatalogItem(items, "two_handed_axe");
            party[2].Equipment[EquipmentSlotId.Hand2] =
                party[2].Equipment[EquipmentSlotId.Hand1];
            party[2].Equipment[EquipmentSlotId.Trinket1] =
                FindCatalogItem(items, "sharpening_stone");
            party[2].Equipment[EquipmentSlotId.Trinket2] =
                party[2].Equipment[EquipmentSlotId.Trinket1];
            party[2].Equipment[EquipmentSlotId.Trinket3] =
                FindCatalogItem(items, "heavy_gloves");

            List<CharacterState> enemies = PlanningCatalog.CreateFirstJourneyEnemies();
            if (FormationRules.UsedCapacity(party) > FormationRules.MaxCapacity ||
                FormationRules.UsedCapacity(enemies) > FormationRules.MaxCapacity)
            {
                throw new InvalidOperationException(
                    "A first-journey formation exceeds the ten-space capacity.");
            }
            foreach (CharacterState enemy in enemies)
            {
                foreach (ItemInstance item in enemy.Equipment.Values)
                {
                    if (!item.Definition.HasTag(ItemTagId.Weapon) &&
                        item.Definition.Id != "leather_boots")
                    {
                        throw new InvalidOperationException(
                            $"{enemy.Definition.Name} has an unexpected non-weapon item equipped.");
                    }
                }
            }
            CharacterState bootedEnemy = enemies.Find(
                enemy => enemy.Equipment.ContainsKey(EquipmentSlotId.Trinket1));
            if (bootedEnemy == null ||
                bootedEnemy.Equipment[EquipmentSlotId.Trinket1]
                    .Definition.Id != "leather_boots" ||
                bootedEnemy.GetDerivedStats().DamageReduction != 1)
            {
                throw new InvalidOperationException(
                    "The first journey must include one enemy wearing Leather Boots.");
            }

            ClearSpellbooksForItemIsolation(party, enemies);
            JourneyBattleState battle = new JourneyBattleState(party, enemies);
            ValidateTargetingSystem(battle);
            for (int index = 0; index < 30; index++)
                battle.Step(0.1f);
            CombatItemRuntimeState sword = battle.Players[0].ItemActions.Find(
                action => action.Item.Definition.Id == "wooden_sword");
            if (sword == null || Mathf.Abs(sword.Charge01 - 0.5f) > 0.02f)
            {
                throw new InvalidOperationException(
                    "A six-second item must display approximately 50% charge after three seconds.");
            }

            int firstAxeDamage = -1;
            bool sharpeningTriggered = false;
            battle.EventRaised += combatEvent =>
            {
                if (combatEvent.Kind != JourneyCombatEventKind.Attack ||
                    combatEvent.ItemAction?.Item.Definition.Id != "two_handed_axe")
                {
                    return;
                }

                if (firstAxeDamage < 0)
                    firstAxeDamage = combatEvent.Amount;
                if (combatEvent.Message.Contains("FOURTH HIT"))
                    sharpeningTriggered = true;
            };
            for (int index = 0; index < 260; index++)
                battle.Step(0.1f);
            if (firstAxeDamage != 17 || !sharpeningTriggered)
            {
                throw new InvalidOperationException(
                    "Heavy Gloves or Sharpening Stone did not modify weapon hits correctly.");
            }

            roster = PlanningCatalog.CreateCharacters();
            party = new List<CharacterState> { roster[0], roster[1], roster[2] };
            items = PlanningCatalog.CreateItems();
            party[0].Equipment[EquipmentSlotId.Hand1] =
                FindCatalogItem(items, "wooden_sword");
            party[0].Equipment[EquipmentSlotId.Head] =
                FindCatalogItem(items, "light_helmet");
            party[1].Equipment[EquipmentSlotId.Hand1] =
                FindCatalogItem(items, "short_sword");
            party[2].Equipment[EquipmentSlotId.Armor] =
                FindCatalogItem(items, "light_armor");
            party[2].Equipment[EquipmentSlotId.Hand1] =
                FindCatalogItem(items, "two_handed_axe");
            party[2].Equipment[EquipmentSlotId.Hand2] =
                party[2].Equipment[EquipmentSlotId.Hand1];
            party[2].Equipment[EquipmentSlotId.Trinket1] =
                FindCatalogItem(items, "sharpening_stone");
            party[2].Equipment[EquipmentSlotId.Trinket2] =
                party[2].Equipment[EquipmentSlotId.Trinket1];
            party[2].Equipment[EquipmentSlotId.Trinket3] =
                FindCatalogItem(items, "heavy_gloves");
            enemies = PlanningCatalog.CreateFirstJourneyEnemies();

            ClearSpellbooksForItemIsolation(party, enemies);
            battle = new JourneyBattleState(party, enemies);
            int safetySteps = 0;
            while (battle.Outcome == JourneyBattleOutcome.Running && safetySteps < 6000)
            {
                battle.Step(0.05f);
                safetySteps++;
            }

            if (battle.Outcome != JourneyBattleOutcome.Victory ||
                enemies.Exists(enemy => enemy.CurrentHealth > 0) ||
                !party.Exists(hero => hero.CurrentHealth < hero.Definition.Health))
            {
                throw new InvalidOperationException(
                    "The default first journey did not resolve with persistent player damage.");
            }

            Debug.Log(
                $"[Equinox Validation] First journey resolved in " +
                $"{battle.ElapsedSeconds:0.0}s with item charge and persistent HP verified.");
        }

        private static void ClearSpellbooksForItemIsolation(
            IReadOnlyList<CharacterState> first,
            IReadOnlyList<CharacterState> second)
        {
            if (first != null)
            {
                foreach (CharacterState character in first)
                    character?.Spellbook.Clear();
            }
            if (second != null)
            {
                foreach (CharacterState character in second)
                    character?.Spellbook.Clear();
            }
        }

        private static void ValidateTargetingSystem(JourneyBattleState battle)
        {
            CombatItemRuntimeState playerTop =
                FindCombatAction(battle.Players[0], "wooden_sword");
            CombatItemRuntimeState playerMiddle =
                FindCombatAction(battle.Players[1], "short_sword");
            CombatItemRuntimeState playerBottom =
                FindCombatAction(battle.Players[2], "two_handed_axe");
            CombatItemRuntimeState enemyTop =
                FindCombatAction(battle.Enemies[0], "wooden_sword");
            CombatItemRuntimeState enemyMiddle =
                FindCombatAction(battle.Enemies[1], "short_sword");
            CombatItemRuntimeState enemyBottom =
                FindCombatAction(battle.Enemies[2], "two_handed_axe");

            if (playerTop.OriginFormationSlot != 1 ||
                playerMiddle.OriginFormationSlot != 4 ||
                playerBottom.OriginFormationSlot != 6 ||
                enemyTop.OriginFormationSlot != 1 ||
                enemyMiddle.OriginFormationSlot != 3 ||
                enemyBottom.OriginFormationSlot != 6)
            {
                throw new InvalidOperationException(
                    "Combat item rows do not map to the expected formation slots.");
            }

            AssertTarget(playerTop, battle.Enemies, "bog_hound");
            AssertTarget(playerMiddle, battle.Enemies, "marsh_boar");
            AssertTarget(playerBottom, battle.Enemies, "iron_tusk_alpha");
            AssertTarget(enemyTop, battle.Players, "skrzetuski");
            AssertTarget(enemyMiddle, battle.Players, "zagloba");
            AssertTarget(enemyBottom, battle.Players, "podbipieta");

            int axeActions = battle.Players[2].ItemActions.FindAll(
                action => action.Item.Definition.Id == "two_handed_axe").Count;
            int stoneActions = battle.Players[2].ItemActions.FindAll(
                action => action.Item.Definition.Id == "sharpening_stone").Count;
            if (axeActions != 1 || stoneActions != 1)
            {
                throw new InvalidOperationException(
                    "Multi-slot items must create exactly one combat action.");
            }

            ValidateFallenTargetsAndEnemyReflow();
        }

        private static CombatItemRuntimeState FindCombatAction(
            CombatantRuntimeState combatant,
            string definitionId)
        {
            CombatItemRuntimeState action = combatant.ItemActions.Find(
                candidate => candidate.Item.Definition.Id == definitionId);
            if (action == null)
            {
                throw new InvalidOperationException(
                    $"Missing combat action: {definitionId}");
            }

            return action;
        }

        private static void AssertTarget(
            CombatItemRuntimeState action,
            IReadOnlyList<CombatantRuntimeState> opponents,
            string expectedCharacterId)
        {
            CombatantRuntimeState target =
                CombatTargetSelector.SelectTarget(action, opponents);
            if (target?.Character.Definition.Id != expectedCharacterId)
            {
                throw new InvalidOperationException(
                    $"{action.Item.Definition.Name} targeted " +
                    $"{target?.Character.Definition.Name ?? "nothing"} instead of " +
                    $"{expectedCharacterId} from formation slot " +
                    $"{action.OriginFormationSlot}.");
            }
        }

        private static void ValidateFallenTargetsAndEnemyReflow()
        {
            ItemDefinition finisherDefinition = new ItemDefinition(
                "validation_finisher",
                "Validation Finisher",
                string.Empty,
                Color.white,
                1,
                1,
                new[] { ItemTagId.Weapon, ItemTagId.Metal },
                usable: new ItemUsableComponent(
                    999,
                    0.25f,
                    "Validation-only strike."));

            CharacterState attacker = PlanningCatalog.CreateCharacters()[0];
            ItemInstance finisher = new ItemInstance(finisherDefinition);
            attacker.Equipment[EquipmentSlotId.Hand1] = finisher;
            List<CharacterState> enemies =
                PlanningCatalog.CreateFirstJourneyEnemies();
            JourneyBattleState reflowBattle = new JourneyBattleState(
                new List<CharacterState> { attacker },
                enemies);
            bool firstEnemyFell = false;
            reflowBattle.EventRaised += combatEvent =>
            {
                if (combatEvent.Kind == JourneyCombatEventKind.Fallen &&
                    combatEvent.Target?.Character.Definition.Id == "bog_hound")
                {
                    firstEnemyFell = true;
                }
            };

            reflowBattle.Step(0.25f);
            CombatItemRuntimeState finisherAction =
                FindCombatAction(reflowBattle.Players[0], "validation_finisher");
            CombatantRuntimeState nextTarget =
                CombatTargetSelector.SelectTarget(
                    finisherAction,
                    reflowBattle.Enemies);
            if (!firstEnemyFell ||
                enemies[0].CurrentHealth != 0 ||
                reflowBattle.Enemies[1].FormationStart != 0 ||
                reflowBattle.Enemies[2].FormationStart != 3 ||
                nextTarget?.Character.Definition.Id != "marsh_boar")
            {
                throw new InvalidOperationException(
                    "Living enemies did not reflow upward after the first enemy fell.");
            }

            List<CharacterState> deadHeroRoster =
                PlanningCatalog.CreateCharacters();
            CharacterState deadHero = deadHeroRoster[0];
            CharacterState livingHero = deadHeroRoster[1];
            deadHero.Equipment[EquipmentSlotId.Hand1] =
                new ItemInstance(finisherDefinition);
            deadHero.SetCurrentHealth(0);
            JourneyBattleState fallenHeroBattle = new JourneyBattleState(
                new List<CharacterState> { deadHero, livingHero },
                PlanningCatalog.CreateFirstJourneyEnemies());
            int deadHeroAttacks = 0;
            fallenHeroBattle.EventRaised += combatEvent =>
            {
                if (combatEvent.Kind == JourneyCombatEventKind.Attack &&
                    ReferenceEquals(combatEvent.Actor?.Character, deadHero))
                {
                    deadHeroAttacks++;
                }
            };
            fallenHeroBattle.Step(0.25f);
            CombatItemRuntimeState deadHeroAction =
                FindCombatAction(
                    fallenHeroBattle.Players[0],
                    "validation_finisher");
            if (deadHeroAttacks != 0 || deadHeroAction.Elapsed > 0f)
            {
                throw new InvalidOperationException(
                    "A fallen player hero charged or used an item.");
            }

            List<CharacterState> upperSource =
                PlanningCatalog.CreateFirstJourneyEnemies();
            List<CharacterState> lowerSource =
                PlanningCatalog.CreateFirstJourneyEnemies();
            CharacterState upper = upperSource[0];
            CharacterState fallenMiddle = upperSource[1];
            CharacterState lower = lowerSource[0];
            fallenMiddle.SetCurrentHealth(0);
            JourneyBattleState fixedHeroFormation = new JourneyBattleState(
                new List<CharacterState> { upper, fallenMiddle, lower },
                new List<CharacterState> { lowerSource[1] });
            List<CombatantRuntimeState> upward =
                CombatTargetSelector.SelectTargetsAtSlot(
                    3,
                    fixedHeroFormation.Players,
                    new ItemTargetingRule(
                        ItemTargetDistance.Nearest,
                        ItemTargetTieBreak.Upward,
                        2));
            List<CombatantRuntimeState> downward =
                CombatTargetSelector.SelectTargetsAtSlot(
                    3,
                    fixedHeroFormation.Players,
                    new ItemTargetingRule(
                        ItemTargetDistance.Nearest,
                        ItemTargetTieBreak.Downward,
                        1));
            if (fixedHeroFormation.Players[2].FormationStart != 5 ||
                upward.Count != 2 ||
                !ReferenceEquals(upward[0].Character, upper) ||
                !ReferenceEquals(upward[1].Character, lower) ||
                downward.Count != 1 ||
                !ReferenceEquals(downward[0].Character, lower))
            {
                throw new InvalidOperationException(
                    "Fallen heroes must leave fixed gaps, with upward tie-breaking by default.");
            }
        }

        private static void ValidateInventoryDragLifecycle()
        {
            PlanningPrototypeController controller =
                UnityEngine.Object.FindAnyObjectByType<PlanningPrototypeController>();
            if (controller == null)
                throw new InvalidOperationException("Planning controller was not created in Play Mode.");

            FieldInfo slotsField = typeof(PlanningPrototypeController).GetField(
                "_slotViews",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (slotsField == null)
                throw new MissingFieldException("Could not inspect planning item slots.");

            List<PlanningItemSlotView> slots =
                slotsField.GetValue(controller) as List<PlanningItemSlotView>;
            if (slots == null)
                throw new InvalidOperationException("Planning item slots were not initialized.");

            ValidateSizeTwoEquipmentLayout(slots);

            PlanningItemSlotView axeAnchor = null;
            PlanningItemSlotView longHand1 = null;
            PlanningItemSlotView backpackCell3 = null;
            PlanningItemSlotView backpackCell4 = null;
            int axeOccupiedHands = 0;
            int stoneOccupiedTrinkets = 0;
            foreach (PlanningItemSlotView slot in slots)
            {
                ItemInstance item = slot.CurrentItem;
                if (!slot.IsBackpack &&
                    slot.Character?.Definition.Id == "podbipieta" &&
                    slot.Kind == ItemSlotKind.Hand)
                {
                    if (slot.EquipmentSlot == EquipmentSlotId.Hand1)
                        longHand1 = slot;
                    if (item?.Definition.Id == "two_handed_axe")
                    {
                        axeOccupiedHands++;
                        if (controller.IsItemAnchor(slot, item))
                            axeAnchor = slot;
                    }
                }

                if (!slot.IsBackpack &&
                    slot.Character?.Definition.Id == "podbipieta" &&
                    slot.Kind == ItemSlotKind.Trinket &&
                    item?.Definition.Id == "sharpening_stone")
                {
                    stoneOccupiedTrinkets++;
                }

                if (slot.IsBackpack && slot.BackpackIndex == 2)
                    backpackCell3 = slot;
                if (slot.IsBackpack && slot.BackpackIndex == 3)
                    backpackCell4 = slot;
            }

            if (axeOccupiedHands != 2 ||
                stoneOccupiedTrinkets != 2 ||
                axeAnchor == null ||
                longHand1 == null ||
                backpackCell3 == null ||
                backpackCell4 == null)
            {
                throw new InvalidOperationException(
                    "Initial two-slot equipment footprints were not reserved correctly.");
            }

            ItemInstance axeItem = axeAnchor.CurrentItem;
            PlanningDraggableItemView axeVisual =
                axeAnchor.Draggable;
            ValidateMultiSlotVisual(controller, axeAnchor, axeItem);
            SimulateDrag(axeVisual, backpackCell3);
            if (!ReferenceEquals(backpackCell3.CurrentItem, axeItem) ||
                !ReferenceEquals(backpackCell4.CurrentItem, axeItem) ||
                longHand1.CurrentItem != null)
            {
                throw new InvalidOperationException(
                    "The two-slot axe did not move atomically into adjacent backpack cells.");
            }
            ValidateMultiSlotVisual(controller, backpackCell3, axeItem);

            PlanningDraggableItemView backpackAxeVisual =
                backpackCell3.Draggable;
            SimulateDrag(backpackAxeVisual, longHand1);
            if (!ReferenceEquals(longHand1.CurrentItem, axeItem))
            {
                throw new InvalidOperationException(
                    "The two-slot axe did not return to both hand slots.");
            }
            ValidateMultiSlotVisual(controller, longHand1, axeItem);
            ValidateTrinketRowBoundary(controller, slots);
            ValidateSmallHandTrinketBridge(controller, slots);
            ValidateBackpackIconTransfer(controller, slots);

            PlanningItemSlotView backpackHand = null;
            PlanningItemSlotView emptyEquipmentHand = null;
            foreach (PlanningItemSlotView slot in slots)
            {
                ItemInstance item = slot.CurrentItem;
                if (backpackHand == null &&
                    slot.IsBackpack &&
                    item != null &&
                    item.Definition.Id == "strength_gem")
                {
                    backpackHand = slot;
                }

                if (emptyEquipmentHand == null &&
                    !slot.IsBackpack &&
                    slot.Kind == ItemSlotKind.Hand &&
                    item == null)
                {
                    emptyEquipmentHand = slot;
                }
            }

            if (backpackHand == null || emptyEquipmentHand == null)
                throw new InvalidOperationException("Could not find hand slots for the drag lifecycle test.");

            ItemInstance movedItem = backpackHand.CurrentItem;
            PlanningDraggableItemView sourceVisual =
                backpackHand.Draggable;
            PlanningDraggableItemView targetVisual =
                emptyEquipmentHand.Draggable;
            if (sourceVisual == null || targetVisual == null)
                throw new InvalidOperationException("Persistent item visuals were not created.");

            SimulateDrag(sourceVisual, emptyEquipmentHand);
            if (backpackHand.CurrentItem != null ||
                !ReferenceEquals(emptyEquipmentHand.CurrentItem, movedItem))
            {
                throw new InvalidOperationException("Item did not move from backpack to equipment.");
            }

            if (!ReferenceEquals(
                    sourceVisual,
                    backpackHand.Draggable) ||
                !ReferenceEquals(
                    targetVisual,
                    emptyEquipmentHand.Draggable))
            {
                throw new InvalidOperationException("A slot visual was destroyed or replaced during drag.");
            }

            SimulateDrag(targetVisual, backpackHand);
            if (!ReferenceEquals(backpackHand.CurrentItem, movedItem) ||
                emptyEquipmentHand.CurrentItem != null)
            {
                throw new InvalidOperationException("Item did not return to its original backpack slot.");
            }

            PlanningItemSlotView incompatibleHead = null;
            foreach (PlanningItemSlotView slot in slots)
            {
                if (!slot.IsBackpack && slot.Kind == ItemSlotKind.Head && slot.CurrentItem == null)
                {
                    incompatibleHead = slot;
                    break;
                }
            }

            if (incompatibleHead == null)
                throw new InvalidOperationException("Could not find an incompatible slot for validation.");

            SimulateDrag(sourceVisual, incompatibleHead);
            if (!ReferenceEquals(backpackHand.CurrentItem, movedItem) ||
                incompatibleHead.CurrentItem != null)
            {
                throw new InvalidOperationException("An incompatible item transfer changed inventory state.");
            }

            ValidateLiveCoreStatRefresh(controller, slots);
            ValidateCombatInspectionLock(controller, backpackHand, incompatibleHead);
            ValidatePartyEquipmentStorage(controller, slots);
            Debug.Log(
                "[Equinox Validation] Item and party inventory lifecycle passed.");
        }

        private static void ValidateSizeTwoEquipmentLayout(
            List<PlanningItemSlotView> slots)
        {
            Dictionary<EquipmentSlotId, Vector2> centers =
                new Dictionary<EquipmentSlotId, Vector2>();
            foreach (PlanningItemSlotView slot in slots)
            {
                if (slot.IsBackpack ||
                    slot.Character?.Definition.Id != "zagloba")
                {
                    continue;
                }

                RectTransform rect = slot.GetComponent<RectTransform>();
                if (rect != null)
                    centers[slot.EquipmentSlot] =
                        rect.TransformPoint(rect.rect.center);
            }

            EquipmentSlotId[] expected =
            {
                EquipmentSlotId.Head,
                EquipmentSlotId.Armor,
                EquipmentSlotId.Hand1,
                EquipmentSlotId.Hand2,
                EquipmentSlotId.Trinket1,
                EquipmentSlotId.Trinket2
            };
            foreach (EquipmentSlotId slot in expected)
            {
                if (!centers.ContainsKey(slot))
                {
                    throw new InvalidOperationException(
                        $"Missing size-two equipment slot: {slot}");
                }
            }

            const float rowTolerance = 3f;
            Vector2 head = centers[EquipmentSlotId.Head];
            Vector2 armor = centers[EquipmentSlotId.Armor];
            Vector2 hand1 = centers[EquipmentSlotId.Hand1];
            Vector2 hand2 = centers[EquipmentSlotId.Hand2];
            Vector2 trinket1 = centers[EquipmentSlotId.Trinket1];
            Vector2 trinket2 = centers[EquipmentSlotId.Trinket2];
            if (Mathf.Abs(head.y - armor.y) > rowTolerance ||
                Mathf.Abs(hand1.y - hand2.y) > rowTolerance ||
                Mathf.Abs(hand1.y - trinket1.y) > rowTolerance ||
                Mathf.Abs(hand1.y - trinket2.y) > rowTolerance ||
                head.x >= armor.x ||
                hand1.x >= hand2.x ||
                hand2.x >= trinket1.x ||
                trinket1.x >= trinket2.x)
            {
                throw new InvalidOperationException(
                    "Size-two slots must be Head/Armor above Hand1/Hand2/Trinket1/Trinket2.");
            }
        }

        private static void ValidateBackpackIconTransfer(
            PlanningPrototypeController controller,
            List<PlanningItemSlotView> slots)
        {
            PlanningItemSlotView armor = null;
            PlanningItemSlotView firstFreeBackpackCell = null;
            foreach (PlanningItemSlotView slot in slots)
            {
                if (armor == null &&
                    !slot.IsBackpack &&
                    slot.Character?.Definition.Id == "podbipieta" &&
                    slot.EquipmentSlot == EquipmentSlotId.Armor)
                {
                    armor = slot;
                }

                if (slot.IsBackpack && slot.BackpackIndex == 1)
                    firstFreeBackpackCell = slot;
            }

            ItemInstance item = armor?.CurrentItem;
            if (item?.Definition.Id != "light_armor" ||
                firstFreeBackpackCell == null ||
                firstFreeBackpackCell.CurrentItem != null)
            {
                throw new InvalidOperationException(
                    "Could not prepare the backpack-icon transfer check.");
            }

            if (!controller.TryMoveItemToBackpack(armor, item) ||
                !ReferenceEquals(firstFreeBackpackCell.CurrentItem, item) ||
                armor.CurrentItem != null)
            {
                throw new InvalidOperationException(
                    "Dropping equipment on the backpack icon did not use the first free cell.");
            }

            if (!controller.TryMoveItem(firstFreeBackpackCell, armor, item) ||
                !ReferenceEquals(armor.CurrentItem, item) ||
                firstFreeBackpackCell.CurrentItem != null)
            {
                throw new InvalidOperationException(
                    "The backpack-icon transfer could not restore the original loadout.");
            }
        }

        private static void ValidatePartyEquipmentStorage(
            PlanningPrototypeController controller,
            List<PlanningItemSlotView> slots)
        {
            CharacterState longinus = null;
            foreach (PlanningItemSlotView slot in slots)
            {
                if (!slot.IsBackpack &&
                    slot.Character?.Definition.Id == "podbipieta")
                {
                    longinus = slot.Character;
                    break;
                }
            }

            if (longinus == null || longinus.Equipment.Count == 0)
            {
                throw new InvalidOperationException(
                    "Could not prepare party equipment storage validation.");
            }

            Type controllerType = typeof(PlanningPrototypeController);
            MethodInfo capture = controllerType.GetMethod(
                "CaptureInventorySnapshot",
                BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo restore = controllerType.GetMethod(
                "RestoreInventorySnapshot",
                BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo store = controllerType.GetMethod(
                "TryStoreCharacterEquipmentInBackpack",
                BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo refresh = controllerType.GetMethod(
                "RefreshAllItemSlots",
                BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo backpackField = controllerType.GetField(
                "_backpack",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (capture == null ||
                restore == null ||
                store == null ||
                refresh == null ||
                backpackField == null)
            {
                throw new MissingMemberException(
                    "Could not inspect party equipment storage.");
            }

            object snapshot = capture.Invoke(controller, null);
            HashSet<ItemInstance> equipped =
                new HashSet<ItemInstance>(longinus.Equipment.Values);
            try
            {
                object[] arguments = { longinus, null };
                bool stored = (bool)store.Invoke(controller, arguments);
                List<ItemInstance> backpack =
                    backpackField.GetValue(controller) as List<ItemInstance>;
                if (!stored ||
                    longinus.Equipment.Count != 0 ||
                    backpack == null)
                {
                    throw new InvalidOperationException(
                        "Removing a party member did not clear their equipment.");
                }

                foreach (ItemInstance item in equipped)
                {
                    if (!backpack.Contains(item))
                    {
                        throw new InvalidOperationException(
                            $"{item.Definition.Name} was not stored in the backpack.");
                    }
                }

                refresh.Invoke(controller, null);
                foreach (ItemInstance item in equipped)
                {
                    if (item.Definition.SlotWidth <= 1)
                        continue;

                    PlanningItemSlotView anchor = slots.Find(
                        slot =>
                            slot != null &&
                            slot.IsBackpack &&
                            ReferenceEquals(slot.CurrentItem, item) &&
                            controller.IsItemAnchor(slot, item));
                    if (anchor == null)
                    {
                        throw new InvalidOperationException(
                            $"{item.Definition.Name} lost its backpack anchor after party removal.");
                    }

                    ValidateMultiSlotVisual(controller, anchor, item);
                }
            }
            finally
            {
                restore.Invoke(controller, new[] { snapshot });
                refresh.Invoke(controller, null);
            }
        }

        private static void ValidateCombatInspectionLock(
            PlanningPrototypeController controller,
            PlanningItemSlotView source,
            PlanningItemSlotView target)
        {
            FieldInfo lockedField =
                typeof(PlanningPrototypeController).GetField(
                    "_inventoryLocked",
                    BindingFlags.Instance | BindingFlags.NonPublic);
            if (lockedField == null ||
                source?.CurrentItem == null ||
                source.Draggable == null ||
                target == null)
            {
                throw new InvalidOperationException(
                    "Could not prepare combat inspection-lock validation.");
            }

            ItemInstance item = source.CurrentItem;
            bool previous = (bool)lockedField.GetValue(controller);
            try
            {
                lockedField.SetValue(controller, true);
                PointerEventData pointer = new PointerEventData(EventSystem.current)
                {
                    position =
                        new Vector2(Screen.width * 0.5f, Screen.height * 0.5f)
                };
                source.Draggable.OnBeginDrag(pointer);
                source.Draggable.SetPendingTarget(target);
                source.Draggable.OnEndDrag(pointer);
                if (controller.DraggingItem != null ||
                    !ReferenceEquals(source.CurrentItem, item))
                {
                    throw new InvalidOperationException(
                        "Combat backpack inspection started an item drag.");
                }

                if (PlanningPrototypeController.CombatBackpackSortingOrder <=
                        PlanningPrototypeController.CombatIndicatorSortingOrder ||
                    PlanningPrototypeController.CombatBackpackItemSortingOrder <=
                        PlanningPrototypeController.CombatBackpackSortingOrder ||
                    PlanningPrototypeController.CombatBackpackItemSortingOrder >=
                        PlanningPrototypeController.TooltipSortingOrder)
                {
                    throw new InvalidOperationException(
                        "Combat backpack sorting does not stay above item indicators and below tooltips.");
                }
            }
            finally
            {
                lockedField.SetValue(controller, previous);
            }
        }

        private static void ValidateFixedCombatFormationSizing()
        {
            Type controllerType = typeof(PlanningPrototypeController);
            FieldInfo slotHeightField = controllerType.GetField(
                "CombatFormationSlotHeight",
                BindingFlags.Static | BindingFlags.NonPublic);
            FieldInfo visualScaleField = controllerType.GetField(
                "CombatFormationVisualScale",
                BindingFlags.Static | BindingFlags.NonPublic);
            FieldInfo spacingField = controllerType.GetField(
                "CombatFormationSpacing",
                BindingFlags.Static | BindingFlags.NonPublic);
            MethodInfo dynamicScaleMethod = controllerType.GetMethod(
                "CombatFormationScale",
                BindingFlags.Static | BindingFlags.NonPublic);
            if (slotHeightField == null ||
                visualScaleField == null ||
                spacingField == null ||
                dynamicScaleMethod != null)
            {
                throw new InvalidOperationException(
                    "Combat formations must use fixed lane sizing without a party-dependent scale.");
            }

            float slotHeight =
                Convert.ToSingle(slotHeightField.GetRawConstantValue());
            float visualScale =
                Convert.ToSingle(visualScaleField.GetRawConstantValue());
            float spacing =
                Convert.ToSingle(spacingField.GetRawConstantValue());
            if (Mathf.Abs(slotHeight - 100f) > 0.001f ||
                Mathf.Abs(visualScale - 1f) > 0.001f ||
                Mathf.Abs(spacing - 8f) > 0.001f)
            {
                throw new InvalidOperationException(
                    "Combat must preserve the lodge's 100-pixel lanes and eight-pixel gaps.");
            }
        }

        private static void ValidateBattleFeedInfrastructure()
        {
            Type controllerType = typeof(PlanningPrototypeController);
            FieldInfo historyField = controllerType.GetField(
                "_battleLogHistory",
                BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo weekField = controllerType.GetField(
                "_battleWeekText",
                BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo goldField = controllerType.GetField(
                "_battleGoldText",
                BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo refreshMethod = controllerType.GetMethod(
                "RefreshVisibleBattleLog",
                BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo historyOverlayMethod = controllerType.GetMethod(
                "CreateBattleHistoryOverlay",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (historyField == null ||
                historyField.FieldType != typeof(List<string>) ||
                weekField == null ||
                goldField == null ||
                refreshMethod == null ||
                historyOverlayMethod == null)
            {
                throw new InvalidOperationException(
                    "Battle feed history, fitted live rendering, summary history, or combat resources are missing.");
            }
        }

        private static void ValidateCharacterStatusInfrastructure()
        {
            GameObject avatar =
                Resources.Load<GameObject>(
                    PlanningResourcePaths.AvatarPrefab);
            RectTransform conditions = null;
            if (avatar != null)
            {
                foreach (RectTransform rect in
                         avatar.GetComponentsInChildren<RectTransform>(true))
                {
                    if (rect.gameObject.name == "ConditionsContainer")
                    {
                        conditions = rect;
                        break;
                    }
                }
            }

            Type controllerType = typeof(PlanningPrototypeController);
            MethodInfo refreshMethod = controllerType.GetMethod(
                "RefreshCharacterStatuses",
                BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo overlayField = controllerType.GetField(
                "_characterStatusOverlays",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (conditions == null ||
                conditions.GetComponent<GridLayoutGroup>() == null ||
                refreshMethod == null ||
                overlayField == null ||
                !typeof(IPointerEnterHandler).IsAssignableFrom(
                    typeof(PlanningStatusView)) ||
                !typeof(IPointerMoveHandler).IsAssignableFrom(
                    typeof(PlanningStatusView)) ||
                !typeof(IPointerExitHandler).IsAssignableFrom(
                    typeof(PlanningStatusView)))
            {
                throw new InvalidOperationException(
                    "The portrait conditions layer, status binding, or hover inspection is missing.");
            }

            if (PlanningPrototypeController.CharacterStatusSortingOrder <=
                    PlanningPrototypeController.FallenOverlaySortingOrder ||
                PlanningPrototypeController.CharacterStatusSortingOrder >=
                    PlanningPrototypeController.DragGhostSortingOrder)
            {
                throw new InvalidOperationException(
                    "Character statuses must render above fallen overlays and below drag visuals.");
            }
        }

        private static void ValidateCombatAnimationInfrastructure()
        {
            Type controllerType = typeof(PlanningPrototypeController);
            FieldInfo effectsLayer = controllerType.GetField(
                "_combatEffectsLayer",
                BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo damageAnimations = controllerType.GetField(
                "_floatingDamageAnimations",
                BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo projectileAnimations = controllerType.GetField(
                "_combatItemProjectileAnimations",
                BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo damageMethod = controllerType.GetMethod(
                "SpawnFloatingDamageNumber",
                BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo projectileMethod = controllerType.GetMethod(
                "SpawnCombatItemProjectile",
                BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo updateMethod = controllerType.GetMethod(
                "UpdateCombatEffects",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (effectsLayer == null ||
                damageAnimations == null ||
                projectileAnimations == null ||
                damageMethod == null ||
                projectileMethod == null ||
                updateMethod == null)
            {
                throw new InvalidOperationException(
                    "Combat damage-number or item-projectile animation infrastructure is missing.");
            }

            if (PlanningPrototypeController.CombatEffectSortingOrder <=
                    PlanningPrototypeController.CharacterStatusSortingOrder ||
                PlanningPrototypeController.CombatEffectSortingOrder >=
                    PlanningPrototypeController.CombatBackpackSortingOrder)
            {
                throw new InvalidOperationException(
                    "Combat effects must render above character statuses and below the open backpack.");
            }
        }

        private static void ValidateSpellbookCatalogAndRuntime()
        {
            ValidateCharacterSkillSlotPrefabs();

            string[] artResources =
            {
                "Art/Skills/Strike",
                "Art/Skills/Guard",
                "Art/Skills/Heal",
                "Art/Skills/RestoreStamina",
                "Art/Skills/RestoreMana",
                "Art/Skills/Fireball"
            };
            foreach (string artResource in artResources)
            {
                Sprite art = Resources.Load<Sprite>(artResource);
                if (art == null)
                {
                    Sprite[] sprites =
                        Resources.LoadAll<Sprite>(artResource);
                    if (sprites != null && sprites.Length > 0)
                        art = sprites[0];
                }
                if (art == null)
                {
                    throw new InvalidOperationException(
                        $"Missing skill artwork: {artResource}");
                }
            }

            List<CharacterState> all =
                PlanningCatalog.CreateCharacters();
            all.AddRange(PlanningCatalog.CreateFirstJourneyEnemies());
            foreach (CharacterState character in all)
            {
                if (character.Spellbook.Count != 11)
                {
                    throw new InvalidOperationException(
                        $"{character.Definition.Name} must begin with exactly 11 skills.");
                }

                int common = 0;
                int uncommon = 0;
                Dictionary<string, int> copies =
                    new Dictionary<string, int>();
                foreach (SkillDefinition skill in character.Spellbook)
                {
                    if (skill == null ||
                        skill.Seconds <= 0f ||
                        string.IsNullOrWhiteSpace(skill.IconResource))
                    {
                        throw new InvalidOperationException(
                            $"{character.Definition.Name} has an incomplete skill.");
                    }

                    if (skill.Rarity == SkillRarity.Uncommon)
                        uncommon++;
                    else
                        common++;
                    copies.TryGetValue(skill.Id, out int count);
                    copies[skill.Id] = count + 1;
                }

                int commonGroupsWithFive = 0;
                int uncommonGroupsWithOne = 0;
                foreach (KeyValuePair<string, int> entry in copies)
                {
                    SkillDefinition representative =
                        character.Spellbook.Find(
                            skill => skill.Id == entry.Key);
                    if (representative.Rarity == SkillRarity.Uncommon &&
                        entry.Value == 1)
                    {
                        uncommonGroupsWithOne++;
                    }
                    else if (representative.Rarity == SkillRarity.Common &&
                             entry.Value == 5)
                    {
                        commonGroupsWithFive++;
                    }
                }

                if (common != 10 ||
                    uncommon != 1 ||
                    commonGroupsWithFive != 2 ||
                    uncommonGroupsWithOne != 1)
                {
                    throw new InvalidOperationException(
                        $"{character.Definition.Name}'s starting deck must be 5 + 5 common skills and 1 uncommon skill.");
                }

                CombatantRuntimeState runtime =
                    new CombatantRuntimeState(character, true, 0);
                int expectedSlots = Mathf.Clamp(
                    character.Definition.FormationSize - 1,
                    1,
                    3);
                if (runtime.Spellbook.ActiveSlots.Count != expectedSlots)
                {
                    throw new InvalidOperationException(
                        $"{character.Definition.Name} received the wrong number of casting slots.");
                }
            }

            CharacterState cycleCaster =
                PlanningCatalog.CreateCharacters()[1];
            cycleCaster.Spellbook.Clear();
            SkillDefinition commonGuard = new SkillDefinition(
                "validation_guard",
                "Validation Guard",
                "Gain 1 guard.",
                0.25f,
                Color.cyan,
                SkillRarity.Common,
                "Art/Skills/Guard",
                SkillEffectKind.Guard,
                SkillTargetMode.Self,
                1);
            SkillDefinition uncommonGuard = new SkillDefinition(
                "validation_green_guard",
                "Validation Green Guard",
                "Gain 2 guard.",
                0.25f,
                Color.green,
                SkillRarity.Uncommon,
                "Art/Skills/Guard",
                SkillEffectKind.Guard,
                SkillTargetMode.Self,
                2);
            for (int index = 0; index < 10; index++)
                cycleCaster.Spellbook.Add(commonGuard);
            cycleCaster.Spellbook.Add(uncommonGuard);

            CharacterState passiveTarget = new CharacterState(
                new CharacterDefinition(
                    "spellbook_validation_target",
                    "Spellbook Validation Target",
                    "Target",
                    string.Empty,
                    1,
                    999,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0f,
                    2,
                    2,
                    Array.Empty<PassiveDefinition>(),
                    Array.Empty<SkillDefinition>(),
                    Array.Empty<SkillDefinition>()));
            JourneyBattleState cycleBattle = new JourneyBattleState(
                new List<CharacterState> { cycleCaster },
                new List<CharacterState> { passiveTarget });
            int cardCasts = 0;
            cycleBattle.EventRaised += combatEvent =>
            {
                if (combatEvent.SkillAction != null &&
                    combatEvent.Kind == JourneyCombatEventKind.Guard)
                {
                    cardCasts++;
                }
            };
            for (int index = 0; index < 12; index++)
                cycleBattle.Step(0.25f);

            CombatSpellbookRuntimeState runtimeBook =
                cycleBattle.Players[0].Spellbook;
            if (cardCasts != 12 ||
                runtimeBook.ShuffleCount < 1 ||
                runtimeBook.ActiveSlots.Count != 1 ||
                runtimeBook.DrawPile.Count != runtimeBook.DrawPileCount ||
                runtimeBook.DiscardPile.Count !=
                    runtimeBook.DiscardPileCount ||
                runtimeBook.DrawPileCount +
                    runtimeBook.DiscardPileCount +
                    runtimeBook.ActiveSlots.FindAll(
                        slot => slot.Skill != null).Count != 11)
            {
                throw new InvalidOperationException(
                    "Skills did not activate, discard, refill, and reshuffle as a complete deck.");
            }

            Type controllerType = typeof(PlanningPrototypeController);
            if (controllerType.GetMethod(
                    "ShowSpellbook",
                    BindingFlags.Instance | BindingFlags.NonPublic) == null ||
                controllerType.GetMethod(
                    "ShowCombatSpellbook",
                    BindingFlags.Instance | BindingFlags.NonPublic) == null ||
                controllerType.GetMethod(
                    "ShowSkillInfo",
                    BindingFlags.Instance | BindingFlags.Public) == null ||
                controllerType.GetMethod(
                    "BindCombatSkillSlots",
                    BindingFlags.Instance | BindingFlags.NonPublic) == null ||
                controllerType.GetField(
                    "_combatSkillIndicators",
                    BindingFlags.Instance | BindingFlags.NonPublic) == null)
            {
                throw new InvalidOperationException(
                    "Lodge/combat spellbook inspection or active-skill presentation is missing.");
            }
            if (PlanningPrototypeController.CombatSkillSortingOrder <=
                    PlanningPrototypeController.ItemVisualSortingOrder ||
                PlanningPrototypeController.CombatSkillSortingOrder >=
                    PlanningPrototypeController.CombatIndicatorSortingOrder)
            {
                throw new InvalidOperationException(
                    "Active skills must render above item art and below item charge indicators.");
            }
            if (PlanningPrototypeController.CombatSpellbookSortingOrder <=
                    PlanningPrototypeController.CombatBackpackItemSortingOrder ||
                PlanningPrototypeController.CombatSpellbookSortingOrder >=
                    PlanningPrototypeController.TooltipSortingOrder)
            {
                throw new InvalidOperationException(
                    "The combat spellbook must render above backpack items and below tooltips.");
            }
            if (!typeof(IPointerEnterHandler).IsAssignableFrom(
                    typeof(PlanningSkillView)) ||
                !typeof(IPointerMoveHandler).IsAssignableFrom(
                    typeof(PlanningSkillView)) ||
                !typeof(IPointerExitHandler).IsAssignableFrom(
                    typeof(PlanningSkillView)))
            {
                throw new InvalidOperationException(
                    "Active skills must expose read-only pointer inspection.");
            }
        }

        private static void ValidateCharacterSkillSlotPrefabs()
        {
            string[] roots =
            {
                PlanningResourcePaths.HeroPrefabRoot,
                PlanningResourcePaths.EnemyPrefabRoot
            };
            foreach (string root in roots)
            {
                for (int size = 2; size <= 4; size++)
                {
                    string path = $"{root}{size} Variant";
                    GameObject prefab = Resources.Load<GameObject>(path);
                    Transform itemsCards = prefab != null
                        ? FindNamedTransform(
                            prefab.transform,
                            "ItemsCards")
                        : null;
                    if (itemsCards == null)
                    {
                        throw new InvalidOperationException(
                            $"Missing ItemsCards hierarchy in {path}.");
                    }

                    Transform book = FindNamedTransform(
                        itemsCards,
                        "CardsDeckImage");
                    int skillSlots = 0;
                    for (int index = 0;
                         index < itemsCards.childCount;
                         index++)
                    {
                        Transform child = itemsCards.GetChild(index);
                        if (child != book &&
                            child.GetComponentInChildren<Image>(true) != null)
                        {
                            skillSlots++;
                        }
                    }

                    int required = size - 1;
                    if (skillSlots < required)
                    {
                        throw new InvalidOperationException(
                            $"{path} exposes {skillSlots} skill slots but needs {required}.");
                    }
                }
            }
        }

        private static Transform FindNamedTransform(
            Transform root,
            string name)
        {
            if (root == null)
                return null;
            if (root.name == name)
                return root;

            for (int index = 0; index < root.childCount; index++)
            {
                Transform found = FindNamedTransform(
                    root.GetChild(index),
                    name);
                if (found != null)
                    return found;
            }

            return null;
        }

        private static void ValidateGuardStaminaBlocking()
        {
            CharacterState defender = new CharacterState(
                new CharacterDefinition(
                    "guard_validation_defender",
                    "Guard Validation Defender",
                    "Defender",
                    string.Empty,
                    1,
                    50,
                    0,
                    8,
                    0,
                    0,
                    0,
                    0f,
                    2,
                    2,
                    Array.Empty<PassiveDefinition>(),
                    Array.Empty<SkillDefinition>(),
                    Array.Empty<SkillDefinition>()));
            CharacterState attacker = new CharacterState(
                new CharacterDefinition(
                    "guard_validation_attacker",
                    "Guard Validation Attacker",
                    "Attacker",
                    string.Empty,
                    1,
                    50,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0f,
                    2,
                    2,
                    Array.Empty<PassiveDefinition>(),
                    Array.Empty<SkillDefinition>(),
                    Array.Empty<SkillDefinition>()));
            attacker.Equipment[EquipmentSlotId.Hand1] =
                new ItemInstance(
                    new ItemDefinition(
                        "guard_validation_hit",
                        "Guard Validation Hit",
                        string.Empty,
                        Color.white,
                        1,
                        1,
                        new[] { ItemTagId.Weapon },
                        usable: new ItemUsableComponent(
                            10,
                            0.25f,
                            "Deal 10 damage.")));

            JourneyBattleState battle = new JourneyBattleState(
                new List<CharacterState> { defender },
                new List<CharacterState> { attacker });
            battle.Players[0].GainGuard(8);
            battle.Step(0.25f);
            if (defender.CurrentHealth != 48 ||
                defender.CurrentStamina != 0 ||
                battle.Players[0].Guard != 0)
            {
                throw new InvalidOperationException(
                    "Eight guard must spend eight stamina and reduce a ten-damage hit to two HP.");
            }
        }

        private static void ValidateDamageReductionCanFullyBlock()
        {
            CharacterState defender = new CharacterState(
                new CharacterDefinition(
                    "armor_validation_defender",
                    "Armor Validation Defender",
                    "Defender",
                    string.Empty,
                    1,
                    50,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0f,
                    2,
                    2,
                    Array.Empty<PassiveDefinition>(),
                    Array.Empty<SkillDefinition>(),
                    Array.Empty<SkillDefinition>()));
            defender.Equipment[EquipmentSlotId.Armor] =
                new ItemInstance(
                    new ItemDefinition(
                        "armor_validation_plate",
                        "Armor Validation Plate",
                        string.Empty,
                        Color.white,
                        1,
                        1,
                        new[] { ItemTagId.Armor },
                        passive: new ItemPassiveComponent(
                            new ItemModifiers(damageReduction: 5),
                            "Validation-only damage reduction.")));

            CharacterState attacker = new CharacterState(
                new CharacterDefinition(
                    "armor_validation_attacker",
                    "Armor Validation Attacker",
                    "Attacker",
                    string.Empty,
                    1,
                    50,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0f,
                    2,
                    2,
                    Array.Empty<PassiveDefinition>(),
                    Array.Empty<SkillDefinition>(),
                    Array.Empty<SkillDefinition>()));
            attacker.Equipment[EquipmentSlotId.Hand1] =
                new ItemInstance(
                    new ItemDefinition(
                        "armor_validation_hit",
                        "Armor Validation Hit",
                        string.Empty,
                        Color.white,
                        1,
                        1,
                        new[] { ItemTagId.Weapon },
                        usable: new ItemUsableComponent(
                            5,
                            0.25f,
                            "Deal 5 damage.")));

            JourneyBattleState battle = new JourneyBattleState(
                new List<CharacterState> { defender },
                new List<CharacterState> { attacker });
            int reportedDamage = -1;
            battle.EventRaised += combatEvent =>
            {
                if (combatEvent.Kind == JourneyCombatEventKind.Attack &&
                    ReferenceEquals(combatEvent.Target?.Character, defender))
                {
                    reportedDamage = combatEvent.Amount;
                }
            };
            battle.Step(0.25f);
            if (defender.CurrentHealth != 50 || reportedDamage != 0)
            {
                throw new InvalidOperationException(
                    "Damage reduction equal to a hit must prevent all HP damage.");
            }
        }

        private static void ValidateTrinketRowBoundary(
            PlanningPrototypeController controller,
            List<PlanningItemSlotView> slots)
        {
            PlanningItemSlotView trinket1 = null;
            PlanningItemSlotView trinket2 = null;
            PlanningItemSlotView trinket3 = null;
            PlanningItemSlotView trinket4 = null;
            PlanningItemSlotView backpackCell2 = null;
            foreach (PlanningItemSlotView slot in slots)
            {
                if (slot.IsBackpack && slot.BackpackIndex == 1)
                {
                    backpackCell2 = slot;
                    continue;
                }

                if (slot.IsBackpack ||
                    slot.Character?.Definition.Id != "podbipieta")
                {
                    continue;
                }

                switch (slot.EquipmentSlot)
                {
                    case EquipmentSlotId.Trinket1:
                        trinket1 = slot;
                        break;
                    case EquipmentSlotId.Trinket2:
                        trinket2 = slot;
                        break;
                    case EquipmentSlotId.Trinket3:
                        trinket3 = slot;
                        break;
                    case EquipmentSlotId.Trinket4:
                        trinket4 = slot;
                        break;
                }
            }

            ItemInstance stone = trinket1?.CurrentItem;
            ItemInstance gloves = trinket3?.CurrentItem;
            if (stone?.Definition.Id != "sharpening_stone" ||
                gloves?.Definition.Id != "heavy_gloves" ||
                trinket2 == null ||
                trinket4 == null ||
                backpackCell2 == null ||
                backpackCell2.CurrentItem != null)
            {
                throw new InvalidOperationException(
                    "Could not prepare the trinket row-boundary regression test.");
            }

            SimulateDrag(
                trinket3.Draggable,
                backpackCell2);
            SimulateDrag(
                trinket1.Draggable,
                trinket3);
            if (trinket1.CurrentItem != null ||
                !ReferenceEquals(trinket2.CurrentItem, stone) ||
                !ReferenceEquals(trinket3.CurrentItem, stone) ||
                ReferenceEquals(trinket4.CurrentItem, stone))
            {
                throw new InvalidOperationException(
                    "A two-slot trinket wrapped into Longinus's next trinket row.");
            }
            ValidateMultiSlotVisual(controller, trinket2, stone);

            SimulateDrag(
                trinket2.Draggable,
                trinket1);
            SimulateDrag(
                backpackCell2.Draggable,
                trinket3);
            if (!ReferenceEquals(trinket1.CurrentItem, stone) ||
                !ReferenceEquals(trinket2.CurrentItem, stone) ||
                !ReferenceEquals(trinket3.CurrentItem, gloves))
            {
                throw new InvalidOperationException(
                    "The trinket row-boundary test did not restore the original equipment.");
            }
        }

        private static void ValidateSmallHandTrinketBridge(
            PlanningPrototypeController controller,
            List<PlanningItemSlotView> slots)
        {
            PlanningItemSlotView stoneAnchor = null;
            PlanningItemSlotView smallHand1 = null;
            PlanningItemSlotView smallHand2 = null;
            PlanningItemSlotView smallTrinket1 = null;
            foreach (PlanningItemSlotView slot in slots)
            {
                ItemInstance item = slot.CurrentItem;
                if (!slot.IsBackpack &&
                    item?.Definition.Id == "sharpening_stone" &&
                    controller.IsItemAnchor(slot, item))
                {
                    stoneAnchor = slot;
                }

                if (slot.IsBackpack ||
                    slot.Character?.Definition.Id != "zagloba")
                {
                    continue;
                }

                switch (slot.EquipmentSlot)
                {
                    case EquipmentSlotId.Hand1:
                        smallHand1 = slot;
                        break;
                    case EquipmentSlotId.Hand2:
                        smallHand2 = slot;
                        break;
                    case EquipmentSlotId.Trinket1:
                        smallTrinket1 = slot;
                        break;
                }
            }

            ItemInstance stone = stoneAnchor?.CurrentItem;
            ItemInstance originalHandItem = smallHand1?.CurrentItem;
            if (stone == null ||
                smallHand1 == null ||
                smallHand2 == null ||
                smallTrinket1 == null ||
                smallHand2.CurrentItem != null ||
                smallTrinket1.CurrentItem != null)
            {
                throw new InvalidOperationException(
                    "Could not prepare the small hand/trinket bridge regression test.");
            }

            SimulateDrag(stoneAnchor.Draggable, smallHand2);
            if (!ReferenceEquals(smallHand2.CurrentItem, stone) ||
                !ReferenceEquals(smallTrinket1.CurrentItem, stone) ||
                !ReferenceEquals(smallHand1.CurrentItem, originalHandItem))
            {
                throw new InvalidOperationException(
                    "Sharpening Stone did not bridge Hand 2 and Trinket 1.");
            }
            ValidateMultiSlotVisual(controller, smallHand2, stone);

            SimulateDrag(smallHand2.Draggable, stoneAnchor);
            if (!ReferenceEquals(stoneAnchor.CurrentItem, stone) ||
                !ReferenceEquals(smallHand1.CurrentItem, originalHandItem) ||
                smallHand2.CurrentItem != null ||
                smallTrinket1.CurrentItem != null)
            {
                throw new InvalidOperationException(
                    "The hand/trinket bridge test did not restore the loadout.");
            }
        }

        private static void ValidateMultiSlotVisual(
            PlanningPrototypeController controller,
            PlanningItemSlotView anchor,
            ItemInstance item)
        {
            PlanningDraggableItemView visual =
                anchor.Draggable;
            RectTransform visualRect =
                visual != null ? visual.GetComponent<RectTransform>() : null;
            RectTransform slotRect = anchor.GetComponent<RectTransform>();
            Canvas visualCanvas =
                visual != null ? visual.GetComponent<Canvas>() : null;
            Image baseImage =
                visual != null ? visual.GetComponent<Image>() : null;
            if (visual == null ||
                visualRect == null ||
                slotRect == null ||
                visualRect.rect.width < slotRect.rect.width * 1.75f ||
                visualRect.rect.width > slotRect.rect.width * 2.25f ||
                visualRect.rect.height > slotRect.rect.height * 1.25f ||
                visualCanvas == null ||
                !visualCanvas.overrideSorting ||
                visualCanvas.sortingOrder <= controller.RootCanvas.sortingOrder ||
                baseImage == null)
            {
                throw new InvalidOperationException(
                    $"{item.Definition.Name} does not have a visible two-slot base.");
            }

            if (anchor.IsBackpack && visualRect.parent == anchor.transform)
            {
                throw new InvalidOperationException(
                    $"{item.Definition.Name} is still nested inside one backpack cell and may be clipped.");
            }

            Color expected =
                PlanningPrototypeController.ItemBaseColor(item.Definition.Rarity);
            Color actual = baseImage.color;
            if (Mathf.Abs(actual.r - expected.r) > 0.01f ||
                Mathf.Abs(actual.g - expected.g) > 0.01f ||
                Mathf.Abs(actual.b - expected.b) > 0.01f ||
                Mathf.Abs(actual.a - expected.a) > 0.01f)
            {
                throw new InvalidOperationException(
                    $"{item.Definition.Name} does not use its rarity background color.");
            }
        }

        private static void ValidateLiveCoreStatRefresh(
            PlanningPrototypeController controller,
            List<PlanningItemSlotView> slots)
        {
            PlanningItemSlotView backpackGem = null;
            PlanningItemSlotView emptyTrinket = null;
            foreach (PlanningItemSlotView slot in slots)
            {
                if (backpackGem == null &&
                    slot.IsBackpack &&
                    slot.CurrentItem?.Definition.Id == "strength_gem")
                {
                    backpackGem = slot;
                }

                if (emptyTrinket == null &&
                    !slot.IsBackpack &&
                    slot.Kind == ItemSlotKind.Trinket &&
                    slot.CurrentItem == null)
                {
                    emptyTrinket = slot;
                }
            }

            if (backpackGem == null || emptyTrinket == null)
            {
                throw new InvalidOperationException(
                    "Could not find Strength Gem and an empty trinket slot.");
            }

            CharacterState character = emptyTrinket.Character;
            CharacterDerivedStats before = character.GetDerivedStats();
            PlanningDraggableItemView backpackVisual =
                backpackGem.Draggable;
            PlanningDraggableItemView equipmentVisual =
                emptyTrinket.Draggable;

            SimulateDrag(backpackVisual, emptyTrinket);
            CharacterDerivedStats equipped = character.GetDerivedStats();
            if (equipped.Strength != before.Strength + 3 ||
                equipped.Agility != before.Agility)
            {
                throw new InvalidOperationException(
                    "Equipping Strength Gem did not update live character stats.");
            }

            FieldInfo objectsField = typeof(PlanningPrototypeController).GetField(
                "_characterObjects",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Dictionary<CharacterState, GameObject> characterObjects =
                objectsField?.GetValue(controller) as Dictionary<CharacterState, GameObject>;
            if (characterObjects == null ||
                !characterObjects.TryGetValue(character, out GameObject characterObject))
            {
                throw new InvalidOperationException("Could not inspect the live character panel.");
            }

            string strengthText = FindDisplayedStat(characterObject, "StatsStr");
            string agilityText = FindDisplayedStat(characterObject, "StatsAgi");
            if (strengthText != equipped.Strength.ToString() ||
                agilityText != equipped.Agility.ToString())
            {
                throw new InvalidOperationException(
                    "The character panel did not refresh its displayed statistics.");
            }

            SimulateDrag(equipmentVisual, backpackGem);
            CharacterDerivedStats removed = character.GetDerivedStats();
            if (removed.Strength != before.Strength ||
                removed.Agility != before.Agility)
            {
                throw new InvalidOperationException(
                    "Removing Strength Gem did not restore live character stats.");
            }
        }

        private static string FindDisplayedStat(GameObject characterObject, string ancestorPrefix)
        {
            foreach (TMP_Text text in characterObject.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.gameObject.name != "StatsText")
                    continue;

                Transform current = text.transform;
                while (current != null && current != characterObject.transform.parent)
                {
                    if (current.name.StartsWith(ancestorPrefix, StringComparison.Ordinal))
                        return text.text;
                    current = current.parent;
                }
            }

            return null;
        }

        private static void SimulateDrag(
            PlanningDraggableItemView draggable,
            PlanningItemSlotView target)
        {
            PointerEventData pointer = new PointerEventData(EventSystem.current)
            {
                position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f)
            };
            draggable.OnBeginDrag(pointer);
            target.OnDrop(pointer);
            draggable.OnEndDrag(pointer);
        }

        private static string ReadArgument(string name, string fallback)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            }

            return fallback;
        }
    }
}
#endif
