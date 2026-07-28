using System;
using System.Collections.Generic;
using UnityEngine;

namespace Equinox.Planning
{
    public enum ItemSlotKind
    {
        Backpack,
        Head,
        Hand,
        Armor,
        Trinket
    }

    public enum ItemTagId
    {
        Weapon,
        Wooden,
        Metal,
        Stone,
        Trinket,
        Leather,
        Armor,
        Helmet,
        Gem
    }

    public enum ItemRarity
    {
        Common,
        Rare,
        Epic,
        Legendary
    }

    public enum SpellCardRarity
    {
        Common,
        Uncommon
    }

    public enum SpellCardEffectKind
    {
        Damage,
        Guard,
        HealHealth,
        RestoreStamina,
        RestoreMana
    }

    public enum SpellCardTargetMode
    {
        Self,
        EnemyInFront,
        AllEnemies
    }

    public enum ItemTargetDistance
    {
        Nearest,
        Furthest
    }

    public enum ItemTargetTieBreak
    {
        Upward,
        Downward
    }

    [Serializable]
    public sealed class ItemTargetingRule
    {
        public ItemTargetDistance Distance;
        public ItemTargetTieBreak TieBreak;
        public int TargetCount;

        public ItemTargetingRule(
            ItemTargetDistance distance = ItemTargetDistance.Nearest,
            ItemTargetTieBreak tieBreak = ItemTargetTieBreak.Upward,
            int targetCount = 1)
        {
            Distance = distance;
            TieBreak = tieBreak;
            TargetCount = Mathf.Max(1, targetCount);
        }
    }

    public enum EquipmentSlotId
    {
        Head,
        Hand1,
        Hand2,
        Armor,
        Trinket1,
        Trinket2,
        Trinket3,
        Trinket4,
        Trinket5,
        Trinket6
    }

    [Serializable]
    public sealed class ItemModifiers
    {
        public int MaxHealth;
        public int MaxMana;
        public int MaxStamina;
        public int Strength;
        public int Agility;
        public int Intelligence;
        public int DamageReduction;
        public int FlatDamageBonus;

        public ItemModifiers(
            int maxHealth = 0,
            int maxMana = 0,
            int maxStamina = 0,
            int strength = 0,
            int agility = 0,
            int intelligence = 0,
            int damageReduction = 0,
            int flatDamageBonus = 0)
        {
            MaxHealth = maxHealth;
            MaxMana = maxMana;
            MaxStamina = maxStamina;
            Strength = strength;
            Agility = agility;
            Intelligence = intelligence;
            DamageReduction = damageReduction;
            FlatDamageBonus = flatDamageBonus;
        }
    }

    [Serializable]
    public sealed class ItemUsableComponent
    {
        public int Damage;
        public float CooldownSeconds;
        public string Description;
        public ItemTargetingRule Targeting;

        public ItemUsableComponent(
            int damage,
            float cooldownSeconds,
            string description,
            ItemTargetingRule targeting = null)
        {
            Damage = Mathf.Max(0, damage);
            CooldownSeconds = Mathf.Max(0f, cooldownSeconds);
            Description = description;
            Targeting = targeting ?? new ItemTargetingRule();
        }
    }

    [Serializable]
    public sealed class ItemActiveComponent
    {
        public int WeaponHitsRequired;
        public int BonusDamagePercent;
        public string Description;

        public ItemActiveComponent(
            int weaponHitsRequired,
            int bonusDamagePercent,
            string description)
        {
            WeaponHitsRequired = Mathf.Max(0, weaponHitsRequired);
            BonusDamagePercent = Mathf.Max(0, bonusDamagePercent);
            Description = description;
        }
    }

    [Serializable]
    public sealed class ItemPassiveComponent
    {
        public ItemModifiers Modifiers;
        public string Description;

        public ItemPassiveComponent(ItemModifiers modifiers, string description)
        {
            Modifiers = modifiers ?? new ItemModifiers();
            Description = description;
        }
    }

    [Serializable]
    public sealed class ItemDefinition
    {
        public string Id;
        public string Name;
        public string IconResource;
        public Color Accent;
        public int GoldValue;
        public int SlotWidth;
        public ItemRarity Rarity;
        public ItemTagId[] Tags;
        public ItemUsableComponent Usable;
        public ItemActiveComponent Active;
        public ItemPassiveComponent Passive;

        public ItemDefinition(
            string id,
            string name,
            string iconResource,
            Color accent,
            int goldValue,
            int slotWidth,
            ItemTagId[] tags,
            ItemUsableComponent usable = null,
            ItemActiveComponent active = null,
            ItemPassiveComponent passive = null,
            ItemRarity rarity = ItemRarity.Common)
        {
            Id = id;
            Name = name;
            IconResource = iconResource;
            Accent = accent;
            GoldValue = Mathf.Max(1, goldValue);
            SlotWidth = Mathf.Clamp(slotWidth, 1, 3);
            Rarity = rarity;
            Tags = tags ?? Array.Empty<ItemTagId>();
            Usable = usable;
            Active = active;
            Passive = passive;
        }

        public bool HasTag(ItemTagId tag)
        {
            for (int index = 0; index < Tags.Length; index++)
            {
                if (Tags[index] == tag)
                    return true;
            }

            return false;
        }
    }

    [Serializable]
    public sealed class ItemInstance
    {
        private static int s_nextSerial = 1;

        public int Serial { get; }
        public ItemDefinition Definition { get; }

        public ItemInstance(ItemDefinition definition)
        {
            Serial = s_nextSerial++;
            Definition = definition;
        }
    }

    [Serializable]
    public sealed class PassiveDefinition
    {
        public string Name;
        public string Description;
        public Color Accent;

        public PassiveDefinition(string name, string description, Color accent)
        {
            Name = name;
            Description = description;
            Accent = accent;
        }
    }

    [Serializable]
    public sealed class SpellCardDefinition
    {
        public string Id;
        public string Name;
        public string Effect;
        public float Seconds;
        public Color Accent;
        public SpellCardRarity Rarity;
        public string IconResource;
        public SpellCardEffectKind EffectKind;
        public SpellCardTargetMode TargetMode;
        public int Power;
        public int ManaCost;
        public int StaminaCost;

        public SpellCardDefinition(string name, string effect, float seconds, Color accent)
            : this(
                name.ToLowerInvariant().Replace(" ", "_"),
                name,
                effect,
                seconds,
                accent,
                SpellCardRarity.Common,
                InferIcon(effect),
                InferEffectKind(effect),
                InferTargetMode(effect),
                FirstNumber(effect),
                0,
                0)
        {
        }

        public SpellCardDefinition(
            string id,
            string name,
            string effect,
            float seconds,
            Color accent,
            SpellCardRarity rarity,
            string iconResource,
            SpellCardEffectKind effectKind,
            SpellCardTargetMode targetMode,
            int power,
            int manaCost = 0,
            int staminaCost = 0)
        {
            Id = id;
            Name = name;
            Effect = effect;
            Seconds = Mathf.Max(0.1f, seconds);
            Accent = accent;
            Rarity = rarity;
            IconResource = iconResource;
            EffectKind = effectKind;
            TargetMode = targetMode;
            Power = Mathf.Max(0, power);
            ManaCost = Mathf.Max(0, manaCost);
            StaminaCost = Mathf.Max(0, staminaCost);
        }

        private static SpellCardEffectKind InferEffectKind(string effect)
        {
            string value = effect ?? string.Empty;
            if (value.IndexOf(
                    "restore",
                    StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (value.IndexOf(
                        "stamina",
                        StringComparison.OrdinalIgnoreCase) >= 0)
                    return SpellCardEffectKind.RestoreStamina;
                if (value.IndexOf(
                        "mana",
                        StringComparison.OrdinalIgnoreCase) >= 0)
                    return SpellCardEffectKind.RestoreMana;
                return SpellCardEffectKind.HealHealth;
            }
            if (value.IndexOf(
                    "guard",
                    StringComparison.OrdinalIgnoreCase) >= 0 &&
                value.IndexOf(
                    "gain",
                    StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return SpellCardEffectKind.Guard;
            }
            return SpellCardEffectKind.Damage;
        }

        private static SpellCardTargetMode InferTargetMode(string effect)
        {
            SpellCardEffectKind kind = InferEffectKind(effect);
            if (kind != SpellCardEffectKind.Damage)
                return SpellCardTargetMode.Self;

            string value = effect ?? string.Empty;
            return value.IndexOf(
                       "all enem",
                       StringComparison.OrdinalIgnoreCase) >= 0
                ? SpellCardTargetMode.AllEnemies
                : SpellCardTargetMode.EnemyInFront;
        }

        private static string InferIcon(string effect)
        {
            switch (InferEffectKind(effect))
            {
                case SpellCardEffectKind.Guard:
                    return "Art/Spellcards/Guard";
                case SpellCardEffectKind.HealHealth:
                    return "Art/Spellcards/Heal";
                case SpellCardEffectKind.RestoreStamina:
                    return "Art/Spellcards/RestoreStamina";
                case SpellCardEffectKind.RestoreMana:
                    return "Art/Spellcards/RestoreMana";
                default:
                    return InferTargetMode(effect) ==
                           SpellCardTargetMode.AllEnemies
                        ? "Art/Spellcards/Fireball"
                        : "Art/Spellcards/Strike";
            }
        }

        private static int FirstNumber(string value)
        {
            if (string.IsNullOrEmpty(value))
                return 0;

            int number = 0;
            bool found = false;
            for (int index = 0; index < value.Length; index++)
            {
                char character = value[index];
                if (character >= '0' && character <= '9')
                {
                    number = number * 10 + (character - '0');
                    found = true;
                }
                else if (found)
                {
                    break;
                }
            }
            return number;
        }
    }

    [Serializable]
    public sealed class CharacterDefinition
    {
        public string Id;
        public string Name;
        public string Role;
        public string PortraitResource;
        public int Level;
        public int Health;
        public int Mana;
        public int Stamina;
        public int Strength;
        public int Agility;
        public int Intelligence;
        public float Experience01;
        public int FormationSize;
        public int TrinketSlots;
        public PassiveDefinition[] Passives;
        public SpellCardDefinition[] Spellbook;
        public SpellCardDefinition[] CardRewardPool;

        public CharacterDefinition(
            string id,
            string name,
            string role,
            string portraitResource,
            int level,
            int health,
            int mana,
            int stamina,
            int strength,
            int agility,
            int intelligence,
            float experience01,
            int formationSize,
            int trinketSlots,
            PassiveDefinition[] passives,
            SpellCardDefinition[] spellbook,
            SpellCardDefinition[] cardRewardPool)
        {
            Id = id;
            Name = name;
            Role = role;
            PortraitResource = portraitResource;
            Level = level;
            Health = health;
            Mana = mana;
            Stamina = stamina;
            Strength = strength;
            Agility = agility;
            Intelligence = intelligence;
            Experience01 = experience01;
            FormationSize = Mathf.Clamp(formationSize, 1, 10);
            TrinketSlots = Mathf.Clamp(trinketSlots, 1, 6);
            Passives = passives;
            Spellbook = spellbook;
            CardRewardPool = cardRewardPool;
        }
    }

    [Serializable]
    public sealed class CharacterDerivedStats
    {
        public int MaxHealth;
        public int MaxMana;
        public int MaxStamina;
        public int Strength;
        public int Agility;
        public int Intelligence;
        public int DamageReduction;
        public int FlatDamageBonus;

        public CharacterDerivedStats(CharacterDefinition definition)
        {
            MaxHealth = Mathf.Max(1, definition.Health);
            MaxMana = Mathf.Max(0, definition.Mana);
            MaxStamina = Mathf.Max(0, definition.Stamina);
            Strength = Mathf.Max(0, definition.Strength);
            Agility = Mathf.Max(0, definition.Agility);
            Intelligence = Mathf.Max(0, definition.Intelligence);
        }

        public void Apply(ItemModifiers modifiers)
        {
            if (modifiers == null)
                return;

            MaxHealth = Mathf.Max(1, MaxHealth + modifiers.MaxHealth);
            MaxMana = Mathf.Max(0, MaxMana + modifiers.MaxMana);
            MaxStamina = Mathf.Max(0, MaxStamina + modifiers.MaxStamina);
            Strength = Mathf.Max(0, Strength + modifiers.Strength);
            Agility = Mathf.Max(0, Agility + modifiers.Agility);
            Intelligence = Mathf.Max(0, Intelligence + modifiers.Intelligence);
            DamageReduction += modifiers.DamageReduction;
            FlatDamageBonus += modifiers.FlatDamageBonus;
        }
    }

    [Serializable]
    public sealed class CharacterState
    {
        public CharacterDefinition Definition { get; }
        public Dictionary<EquipmentSlotId, ItemInstance> Equipment { get; } =
            new Dictionary<EquipmentSlotId, ItemInstance>();
        public List<SpellCardDefinition> Spellbook { get; } =
            new List<SpellCardDefinition>();
        public int Level { get; private set; }
        public int CurrentHealth { get; private set; }
        public int CurrentMana { get; private set; }
        public int CurrentStamina { get; private set; }

        public CharacterState(CharacterDefinition definition)
        {
            Definition = definition;
            Level = definition.Level;
            CurrentHealth = Mathf.Max(1, definition.Health);
            CurrentMana = Mathf.Max(0, definition.Mana);
            CurrentStamina = Mathf.Max(0, definition.Stamina);
            if (definition.Spellbook != null)
                Spellbook.AddRange(definition.Spellbook);
        }

        public CharacterDerivedStats GetDerivedStats()
        {
            CharacterDerivedStats stats = new CharacterDerivedStats(Definition);
            foreach (ItemInstance item in Equipment.Values)
            {
                if (item?.Definition?.Passive != null)
                    stats.Apply(item.Definition.Passive.Modifiers);
            }

            return stats;
        }

        public void ClampCurrentResources()
        {
            CharacterDerivedStats stats = GetDerivedStats();
            CurrentHealth = Mathf.Clamp(CurrentHealth, 0, stats.MaxHealth);
            CurrentMana = Mathf.Clamp(CurrentMana, 0, stats.MaxMana);
            CurrentStamina = Mathf.Clamp(CurrentStamina, 0, stats.MaxStamina);
        }

        public void SetCurrentResources(int health, int mana, int stamina)
        {
            CharacterDerivedStats stats = GetDerivedStats();
            CurrentHealth = Mathf.Clamp(health, 0, stats.MaxHealth);
            CurrentMana = Mathf.Clamp(mana, 0, stats.MaxMana);
            CurrentStamina = Mathf.Clamp(stamina, 0, stats.MaxStamina);
        }

        public void SetCurrentHealth(int health)
        {
            CharacterDerivedStats stats = GetDerivedStats();
            CurrentHealth = Mathf.Clamp(health, 0, stats.MaxHealth);
        }

        public int TakeDamage(int amount)
        {
            int applied = Mathf.Min(CurrentHealth, Mathf.Max(0, amount));
            CurrentHealth -= applied;
            return applied;
        }

        public int HealCurrentHealth(int amount)
        {
            if (CurrentHealth <= 0)
                return 0;

            CharacterDerivedStats stats = GetDerivedStats();
            int previous = CurrentHealth;
            CurrentHealth = Mathf.Clamp(CurrentHealth + Mathf.Max(0, amount), 0, stats.MaxHealth);
            return CurrentHealth - previous;
        }

        public bool CanSpendResources(int mana, int stamina)
        {
            return CurrentMana >= Mathf.Max(0, mana) &&
                   CurrentStamina >= Mathf.Max(0, stamina);
        }

        public bool TrySpendResources(int mana, int stamina)
        {
            int manaCost = Mathf.Max(0, mana);
            int staminaCost = Mathf.Max(0, stamina);
            if (!CanSpendResources(manaCost, staminaCost))
                return false;

            CurrentMana -= manaCost;
            CurrentStamina -= staminaCost;
            return true;
        }

        public int SpendCurrentStamina(int amount)
        {
            int spent = Mathf.Min(CurrentStamina, Mathf.Max(0, amount));
            CurrentStamina -= spent;
            return spent;
        }

        public int RestoreCurrentMana(int amount)
        {
            CharacterDerivedStats stats = GetDerivedStats();
            int previous = CurrentMana;
            CurrentMana = Mathf.Clamp(
                CurrentMana + Mathf.Max(0, amount),
                0,
                stats.MaxMana);
            return CurrentMana - previous;
        }

        public int RestoreCurrentStamina(int amount)
        {
            CharacterDerivedStats stats = GetDerivedStats();
            int previous = CurrentStamina;
            CurrentStamina = Mathf.Clamp(
                CurrentStamina + Mathf.Max(0, amount),
                0,
                stats.MaxStamina);
            return CurrentStamina - previous;
        }

        public void CompleteLevel(SpellCardDefinition chosenCard)
        {
            Level++;
            if (chosenCard != null)
                Spellbook.Add(chosenCard);
        }
    }

    public static class FormationRules
    {
        // Shared by player formations now and enemy formations when combat is added.
        public const int MaxCapacity = 10;

        public static int UsedCapacity(IReadOnlyList<CharacterState> characters)
        {
            int used = 0;
            if (characters == null)
                return used;

            for (int index = 0; index < characters.Count; index++)
            {
                CharacterState character = characters[index];
                if (character != null)
                    used += character.Definition.FormationSize;
            }

            return used;
        }
    }

    public static class PlanningCatalog
    {
        private static readonly Color Gold = new Color32(224, 174, 74, 255);
        private static readonly Color Red = new Color32(220, 76, 70, 255);
        private static readonly Color Green = new Color32(82, 191, 116, 255);
        private static readonly Color Blue = new Color32(86, 153, 232, 255);
        private static readonly Color Teal = new Color32(57, 211, 190, 255);
        private static readonly Color Violet = new Color32(163, 105, 219, 255);

        public static List<CharacterState> CreateCharacters()
        {
            return new List<CharacterState>
            {
                new CharacterState(new CharacterDefinition(
                    "skrzetuski",
                    "Jan Skrzetuski",
                    "Vanguard",
                    "Art/Portraits/Skrzetuski",
                    4, 92, 38, 74, 12, 8, 5, 0.62f, 3, 3,
                    SixPassives(
                        new PassiveDefinition("Duelist's Focus", "The first attack in each fight is 30% faster.", Red),
                        new PassiveDefinition("Steadfast", "Gain 2 guard while below half health.", Gold),
                        new PassiveDefinition("Commanding Voice", "Allies gain 1 strength for the opening 6 seconds.", Blue)),
                    StartingSpellbook(
                        DefineSpell(
                            "skrzetuski_strike",
                            "Strike",
                            "Spend 3 stamina to deal 5 damage to the enemy in front.",
                            2f,
                            Red,
                            SpellCardEffectKind.Damage,
                            SpellCardTargetMode.EnemyInFront,
                            5,
                            staminaCost: 3),
                        DefineSpell(
                            "skrzetuski_cover",
                            "Cover",
                            "Gain 5 guard.",
                            2f,
                            Blue,
                            SpellCardEffectKind.Guard,
                            SpellCardTargetMode.Self,
                            5),
                        DefineSpell(
                            "skrzetuski_fireball",
                            "Fireball",
                            "Spend 10 mana to deal 8 damage to every enemy.",
                            5f,
                            Red,
                            SpellCardEffectKind.Damage,
                            SpellCardTargetMode.AllEnemies,
                            8,
                            manaCost: 10,
                            rarity: SpellCardRarity.Uncommon)),
                    new[]
                    {
                        new SpellCardDefinition("Shield Bash", "Deal 5 damage and gain 5 guard.", 4f, Blue),
                        new SpellCardDefinition("Lunge", "Deal 9 damage to the second enemy.", 3.5f, Red),
                        new SpellCardDefinition("Banner Call", "All allies gain 2 strength for 4 seconds.", 5f, Gold),
                        new SpellCardDefinition("Pommel Strike", "Deal 4 damage and play the next card 1 second sooner.", 2f, Teal),
                        new SpellCardDefinition("Second Wind", "Restore 10 health when below half health.", 6f, Green)
                    })),

                new CharacterState(new CharacterDefinition(
                    "zagloba",
                    "Onufry Zagłoba",
                    "Trickster",
                    "Art/Portraits/Zagloba",
                    3, 76, 66, 58, 7, 9, 13, 0.34f, 2, 2,
                    SixPassives(
                        new PassiveDefinition("Silver Tongue", "The first enemy spell is delayed by 1 second.", Blue),
                        new PassiveDefinition("Bottomless Flask", "After every third card, restore 4 health.", Green),
                        new PassiveDefinition("Quick Study", "Start each fight with 8 additional mana.", Violet)),
                    StartingSpellbook(
                        DefineSpell(
                            "zagloba_cutting_remark",
                            "Cutting Remark",
                            "Spend 3 mana to deal 4 damage to the enemy in front.",
                            2.5f,
                            Violet,
                            SpellCardEffectKind.Damage,
                            SpellCardTargetMode.EnemyInFront,
                            4,
                            manaCost: 3),
                        DefineSpell(
                            "zagloba_meditate",
                            "Meditate",
                            "Restore 8 mana.",
                            3f,
                            Blue,
                            SpellCardEffectKind.RestoreMana,
                            SpellCardTargetMode.Self,
                            8),
                        DefineSpell(
                            "zagloba_healing_draught",
                            "Healing Draught",
                            "Spend 8 mana to restore 12 HP.",
                            5f,
                            Green,
                            SpellCardEffectKind.HealHealth,
                            SpellCardTargetMode.Self,
                            12,
                            manaCost: 8,
                            rarity: SpellCardRarity.Uncommon)),
                    new[]
                    {
                        new SpellCardDefinition("Arc Spark", "Deal 6 damage to a random enemy twice.", 3f, Blue),
                        new SpellCardDefinition("Hex", "The strongest enemy loses 3 strength for 5 seconds.", 4f, Violet),
                        new SpellCardDefinition("Mirage", "Avoid the next hit and gain 3 mana.", 4.5f, Teal),
                        new SpellCardDefinition("Mana Draught", "Restore 14 mana.", 5f, Green),
                        new SpellCardDefinition("Chain Fire", "Deal 4 damage to all enemies; repeat against burning enemies.", 5.5f, Red)
                    })),

                new CharacterState(new CharacterDefinition(
                    "podbipieta",
                    "Longinus Podbipieta",
                    "Bulwark · Wide",
                    "Art/Portraits/Podbipieta",
                    5, 128, 24, 82, 15, 5, 6, 0.81f, 4, 6,
                    SixPassives(
                        new PassiveDefinition("Iron Oath", "Reduce all incoming damage by 1.", Gold),
                        new PassiveDefinition("Long Reach", "Hand attacks may target the second enemy.", Red),
                        new PassiveDefinition("Unmoving", "Cannot be pushed out of party order.", Green)),
                    StartingSpellbook(
                        DefineSpell(
                            "podbipieta_spear_thrust",
                            "Spear Thrust",
                            "Spend 5 stamina to deal 9 damage to the enemy in front.",
                            3f,
                            Red,
                            SpellCardEffectKind.Damage,
                            SpellCardTargetMode.EnemyInFront,
                            9,
                            staminaCost: 5),
                        DefineSpell(
                            "podbipieta_brace",
                            "Brace",
                            "Gain 8 guard.",
                            3f,
                            Blue,
                            SpellCardEffectKind.Guard,
                            SpellCardTargetMode.Self,
                            8),
                        DefineSpell(
                            "podbipieta_battle_prayer",
                            "Battle Prayer",
                            "Spend 8 mana to restore 14 HP.",
                            5f,
                            Green,
                            SpellCardEffectKind.HealHealth,
                            SpellCardTargetMode.Self,
                            14,
                            manaCost: 8,
                            rarity: SpellCardRarity.Uncommon)),
                    new[]
                    {
                        new SpellCardDefinition("Ground Slam", "Deal 7 damage to all enemies and delay them by 0.5 seconds.", 5f, Red),
                        new SpellCardDefinition("Fortress", "Gain 14 guard, then lose 2 agility for 4 seconds.", 5f, Blue),
                        new SpellCardDefinition("Spear Wall", "Deal 6 damage whenever the front enemy attacks for 5 seconds.", 6f, Gold),
                        new SpellCardDefinition("Challenge", "Force the front enemy to target this hero and gain 6 guard.", 4f, Green),
                        new SpellCardDefinition("Crushing Step", "Deal 15 damage to the front enemy.", 6.5f, Red)
                    })),

                new CharacterState(new CharacterDefinition(
                    "ogar",
                    "Ogar",
                    "Hunter",
                    "Art/Portraits/Ogar",
                    2, 84, 18, 96, 10, 14, 3, 0.18f, 2, 2,
                    SixPassives(
                        new PassiveDefinition("Keen Scent", "Mark the weakest enemy at the start of combat.", Green),
                        new PassiveDefinition("Guard Dog", "Intercept the first hit aimed at the back ally.", Gold),
                        new PassiveDefinition("Predator", "Deal 2 extra damage to wounded enemies.", Red)),
                    StartingSpellbook(
                        DefineSpell(
                            "ogar_bite",
                            "Bite",
                            "Spend 3 stamina to deal 6 damage to the enemy in front.",
                            2f,
                            Red,
                            SpellCardEffectKind.Damage,
                            SpellCardTargetMode.EnemyInFront,
                            6,
                            staminaCost: 3),
                        DefineSpell(
                            "ogar_lick_wounds",
                            "Lick Wounds",
                            "Restore 4 HP.",
                            3f,
                            Green,
                            SpellCardEffectKind.HealHealth,
                            SpellCardTargetMode.Self,
                            4),
                        DefineSpell(
                            "ogar_hunting_howl",
                            "Hunting Howl",
                            "Restore 14 stamina.",
                            5f,
                            Gold,
                            SpellCardEffectKind.RestoreStamina,
                            SpellCardTargetMode.Self,
                            14,
                            rarity: SpellCardRarity.Uncommon)),
                    new[]
                    {
                        new SpellCardDefinition("Rend", "Deal 7 damage and apply bleed 3.", 3.5f, Red),
                        new SpellCardDefinition("Pack Tactics", "The next two allied attacks deal 3 extra damage.", 4f, Gold),
                        new SpellCardDefinition("Hamstring", "Deal 5 damage and delay the target by 1.5 seconds.", 3f, Green),
                        new SpellCardDefinition("Blood Scent", "Play the next card immediately if any enemy is wounded.", 5f, Teal),
                        new SpellCardDefinition("Savage Leap", "Deal 12 damage to the weakest enemy.", 5.5f, Red)
                    })),

                new CharacterState(new CharacterDefinition(
                    "boruta",
                    "Boruta",
                    "Wildguard",
                    "Art/Portraits/Dzik",
                    2, 105, 12, 88, 13, 7, 3, 0.20f, 3, 3,
                    SixPassives(
                        new PassiveDefinition("Thick Hide", "Reduce the first physical hit by 3.", Gold),
                        new PassiveDefinition("Wild Charge", "The opening attack is played 1 second sooner.", Red),
                        new PassiveDefinition("Forager", "Restore 3 health after every fight.", Green)),
                    StartingSpellbook(
                        DefineSpell(
                            "boruta_gore",
                            "Gore",
                            "Spend 4 stamina to deal 8 damage to the enemy in front.",
                            3f,
                            Red,
                            SpellCardEffectKind.Damage,
                            SpellCardTargetMode.EnemyInFront,
                            8,
                            staminaCost: 4),
                        DefineSpell(
                            "boruta_dig_in",
                            "Dig In",
                            "Gain 7 guard.",
                            3f,
                            Blue,
                            SpellCardEffectKind.Guard,
                            SpellCardTargetMode.Self,
                            7),
                        DefineSpell(
                            "boruta_mud_bath",
                            "Mud Bath",
                            "Restore 12 HP.",
                            5f,
                            Green,
                            SpellCardEffectKind.HealHealth,
                            SpellCardTargetMode.Self,
                            12,
                            rarity: SpellCardRarity.Uncommon)),
                    new[]
                    {
                        new SpellCardDefinition("Mud Armor", "Gain 10 guard.", 5f, Blue),
                        new SpellCardDefinition("Stampede", "Deal 6 damage to all enemies.", 6f, Red)
                    })),

                new CharacterState(new CharacterDefinition(
                    "zelazny_kiel",
                    "Żelazny Kieł",
                    "Breaker",
                    "Narvia/Art/Portraits/dzik_elita",
                    4, 142, 8, 70, 17, 4, 2, 0.55f, 4, 6,
                    SixPassives(
                        new PassiveDefinition("Iron Bristles", "Reduce all incoming damage by 1.", Gold),
                        new PassiveDefinition("Unstoppable", "Cannot be moved from formation order.", Red),
                        new PassiveDefinition("Heavy Hooves", "Deal 2 extra damage to armored targets.", Green)),
                    StartingSpellbook(
                        DefineSpell(
                            "zelazny_kiel_crushing_gore",
                            "Crushing Gore",
                            "Spend 6 stamina to deal 12 damage to the enemy in front.",
                            4f,
                            Red,
                            SpellCardEffectKind.Damage,
                            SpellCardTargetMode.EnemyInFront,
                            12,
                            staminaCost: 6),
                        DefineSpell(
                            "zelazny_kiel_bristle_wall",
                            "Bristle Wall",
                            "Gain 10 guard.",
                            4f,
                            Blue,
                            SpellCardEffectKind.Guard,
                            SpellCardTargetMode.Self,
                            10),
                        DefineSpell(
                            "zelazny_kiel_iron_stampede",
                            "Iron Stampede",
                            "Spend 12 stamina to deal 7 damage to every enemy.",
                            6f,
                            Gold,
                            SpellCardEffectKind.Damage,
                            SpellCardTargetMode.AllEnemies,
                            7,
                            staminaCost: 12,
                            rarity: SpellCardRarity.Uncommon)),
                    new[]
                    {
                        new SpellCardDefinition("Iron Stampede", "Deal 9 damage to every enemy.", 7f, Red),
                        new SpellCardDefinition("Stonehide", "Gain 16 guard.", 7f, Blue)
                    }))
            };
        }

        public static List<ItemInstance> CreateItems()
        {
            List<ItemInstance> items = new List<ItemInstance>();
            foreach (ItemDefinition definition in CreateItemDefinitions())
                items.Add(new ItemInstance(definition));
            return items;
        }

        public static List<ItemDefinition> CreateItemDefinitions()
        {
            return new List<ItemDefinition>
            {
                DefineItem(
                    "wooden_sword",
                    "Wooden Sword",
                    "Art/Items/Reworked/WoodenSword",
                    Gold,
                    12,
                    1,
                    new[] { ItemTagId.Weapon, ItemTagId.Wooden },
                    usable: new ItemUsableComponent(
                        6,
                        6f,
                        "Deal 6 damage to the enemy in front every 6 seconds.")),
                DefineItem(
                    "short_sword",
                    "Short Sword",
                    "Art/Items/Reworked/ShortSword",
                    Teal,
                    24,
                    1,
                    new[] { ItemTagId.Weapon, ItemTagId.Metal },
                    usable: new ItemUsableComponent(
                        10,
                        8f,
                        "Deal 10 damage to the enemy in front every 8 seconds.")),
                DefineItem(
                    "two_handed_axe",
                    "Two-Handed Axe",
                    "Art/Items/Reworked/TwoHandedAxe",
                    Red,
                    52,
                    2,
                    new[] { ItemTagId.Weapon, ItemTagId.Metal },
                    usable: new ItemUsableComponent(
                        15,
                        7f,
                        "Deal 15 damage to the enemy in front every 7 seconds.")),
                DefineItem(
                    "sharpening_stone",
                    "Sharpening Stone",
                    "Art/Items/Reworked/SharpeningStone",
                    Blue,
                    40,
                    2,
                    new[] { ItemTagId.Stone, ItemTagId.Trinket },
                    active: new ItemActiveComponent(
                        4,
                        50,
                        "Every fourth weapon hit deals 50% more damage.")),
                DefineItem(
                    "heavy_gloves",
                    "Heavy Gloves",
                    "Art/Items/Reworked/HeavyGloves",
                    Gold,
                    30,
                    1,
                    new[] { ItemTagId.Trinket, ItemTagId.Leather },
                    passive: new ItemPassiveComponent(
                        new ItemModifiers(flatDamageBonus: 2),
                        "Increase every hit dealt by this character by 2.")),
                DefineItem(
                    "leather_boots",
                    "Leather Boots",
                    "Art/Items/Reworked/LeatherBoots",
                    Gold,
                    22,
                    1,
                    new[] { ItemTagId.Trinket, ItemTagId.Leather },
                    passive: new ItemPassiveComponent(
                        new ItemModifiers(damageReduction: 1),
                        "Reduce every damage instance taken by 1, to a minimum of 1.")),
                DefineItem(
                    "light_armor",
                    "Light Armor",
                    "Art/Items/Reworked/LightArmor",
                    Green,
                    42,
                    1,
                    new[] { ItemTagId.Armor, ItemTagId.Leather },
                    passive: new ItemPassiveComponent(
                        new ItemModifiers(damageReduction: 3),
                        "Reduce every damage instance taken by 3, to a minimum of 1.")),
                DefineItem(
                    "light_helmet",
                    "Light Helmet",
                    "Art/Items/Reworked/LightHelmet",
                    Blue,
                    26,
                    1,
                    new[] { ItemTagId.Helmet, ItemTagId.Leather },
                    passive: new ItemPassiveComponent(
                        new ItemModifiers(maxHealth: 10),
                        "Increase maximum HP by 10.")),
                DefineItem(
                    "strength_gem",
                    "Strength Gem",
                    "Art/Items/Reworked/StrengthGem",
                    Violet,
                    38,
                    1,
                    new[] { ItemTagId.Trinket, ItemTagId.Gem },
                    passive: new ItemPassiveComponent(
                        new ItemModifiers(strength: 3),
                        "Increase strength by 3."))
            };
        }

        public static List<CharacterState> CreateFirstJourneyEnemies()
        {
            List<ItemDefinition> itemDefinitions = CreateItemDefinitions();

            CharacterState hound = new CharacterState(new CharacterDefinition(
                "bog_hound",
                "Bog Hound",
                "Skirmisher",
                "Art/Portraits/Ogar",
                1, 32, 0, 40, 7, 11, 1, 0f, 2, 2,
                SixPassives(
                    new PassiveDefinition("Pack Hunter", "Prefers the enemy at the front.", Red),
                    new PassiveDefinition("Low Profile", "Occupies two formation spaces.", Green),
                    null),
                StartingSpellbook(
                    DefineSpell(
                        "bog_hound_bite",
                        "Bite",
                        "Spend 2 stamina to deal 5 damage to the enemy in front.",
                        2f,
                        Red,
                        SpellCardEffectKind.Damage,
                        SpellCardTargetMode.EnemyInFront,
                        5,
                        staminaCost: 2),
                    DefineSpell(
                        "bog_hound_pant",
                        "Pant",
                        "Restore 5 stamina.",
                        2.5f,
                        Gold,
                        SpellCardEffectKind.RestoreStamina,
                        SpellCardTargetMode.Self,
                        5),
                    DefineSpell(
                        "bog_hound_pack_pounce",
                        "Pack Pounce",
                        "Spend 5 stamina to deal 9 damage to the enemy in front.",
                        4f,
                        Green,
                        SpellCardEffectKind.Damage,
                        SpellCardTargetMode.EnemyInFront,
                        9,
                        staminaCost: 5,
                        rarity: SpellCardRarity.Uncommon)),
                Array.Empty<SpellCardDefinition>()));
            hound.Equipment[EquipmentSlotId.Hand1] =
                new ItemInstance(FindDefinition(itemDefinitions, "wooden_sword"));
            hound.Equipment[EquipmentSlotId.Trinket1] =
                new ItemInstance(FindDefinition(itemDefinitions, "leather_boots"));

            CharacterState boar = new CharacterState(new CharacterDefinition(
                "marsh_boar",
                "Marsh Boar",
                "Brute",
                "Art/Portraits/Dzik",
                2, 48, 0, 52, 10, 6, 1, 0f, 3, 3,
                SixPassives(
                    new PassiveDefinition("Thick Hide", "Reduces incoming damage.", Gold),
                    new PassiveDefinition("Gore", "Attacks with heavy tusks.", Red),
                    null),
                StartingSpellbook(
                    DefineSpell(
                        "marsh_boar_gore",
                        "Gore",
                        "Spend 3 stamina to deal 7 damage to the enemy in front.",
                        3f,
                        Red,
                        SpellCardEffectKind.Damage,
                        SpellCardTargetMode.EnemyInFront,
                        7,
                        staminaCost: 3),
                    DefineSpell(
                        "marsh_boar_dig_in",
                        "Dig In",
                        "Gain 6 guard.",
                        3f,
                        Blue,
                        SpellCardEffectKind.Guard,
                        SpellCardTargetMode.Self,
                        6),
                    DefineSpell(
                        "marsh_boar_trample",
                        "Trample",
                        "Spend 8 stamina to deal 4 damage to every enemy.",
                        5f,
                        Gold,
                        SpellCardEffectKind.Damage,
                        SpellCardTargetMode.AllEnemies,
                        4,
                        staminaCost: 8,
                        rarity: SpellCardRarity.Uncommon)),
                Array.Empty<SpellCardDefinition>()));
            boar.Equipment[EquipmentSlotId.Hand1] =
                new ItemInstance(FindDefinition(itemDefinitions, "short_sword"));

            CharacterState alpha = new CharacterState(new CharacterDefinition(
                "iron_tusk_alpha",
                "Iron-Tusk Alpha",
                "Pack Leader",
                "Art/Portraits/IronTuskAlpha",
                3, 72, 0, 64, 13, 5, 2, 0f, 4, 6,
                SixPassives(
                    new PassiveDefinition("Iron Bristles", "Reduces incoming damage.", Gold),
                    new PassiveDefinition("Blood Scent", "Its items never stop charging.", Red),
                    new PassiveDefinition("Unyielding", "Occupies four formation spaces.", Green)),
                StartingSpellbook(
                    DefineSpell(
                        "iron_tusk_tusk_slam",
                        "Tusk Slam",
                        "Spend 5 stamina to deal 11 damage to the enemy in front.",
                        4f,
                        Red,
                        SpellCardEffectKind.Damage,
                        SpellCardTargetMode.EnemyInFront,
                        11,
                        staminaCost: 5),
                    DefineSpell(
                        "iron_tusk_stonehide",
                        "Stonehide",
                        "Gain 10 guard.",
                        4f,
                        Blue,
                        SpellCardEffectKind.Guard,
                        SpellCardTargetMode.Self,
                        10),
                    DefineSpell(
                        "iron_tusk_stampede",
                        "Iron Stampede",
                        "Spend 10 stamina to deal 7 damage to every enemy.",
                        6f,
                        Gold,
                        SpellCardEffectKind.Damage,
                        SpellCardTargetMode.AllEnemies,
                        7,
                        staminaCost: 10,
                        rarity: SpellCardRarity.Uncommon)),
                Array.Empty<SpellCardDefinition>()));
            alpha.Equipment[EquipmentSlotId.Hand1] =
                new ItemInstance(FindDefinition(itemDefinitions, "two_handed_axe"));

            return new List<CharacterState> { hound, boar, alpha };
        }

        private static ItemDefinition DefineItem(
            string id,
            string name,
            string icon,
            Color accent,
            int goldValue,
            int slotWidth,
            ItemTagId[] tags,
            ItemUsableComponent usable = null,
            ItemActiveComponent active = null,
            ItemPassiveComponent passive = null,
            ItemRarity rarity = ItemRarity.Common)
        {
            return new ItemDefinition(
                id,
                name,
                icon,
                accent,
                goldValue,
                slotWidth,
                tags,
                usable,
                active,
                passive,
                rarity);
        }

        private static ItemDefinition FindDefinition(
            List<ItemDefinition> definitions,
            string id)
        {
            ItemDefinition definition =
                definitions.Find(candidate => candidate.Id == id);
            if (definition == null)
                throw new InvalidOperationException($"Missing item definition '{id}'.");
            return definition;
        }

        private static SpellCardDefinition DefineSpell(
            string id,
            string name,
            string effect,
            float seconds,
            Color accent,
            SpellCardEffectKind effectKind,
            SpellCardTargetMode targetMode,
            int power,
            int manaCost = 0,
            int staminaCost = 0,
            SpellCardRarity rarity = SpellCardRarity.Common,
            string icon = null)
        {
            string resolvedIcon = icon;
            if (string.IsNullOrWhiteSpace(resolvedIcon))
            {
                switch (effectKind)
                {
                    case SpellCardEffectKind.Guard:
                        resolvedIcon = "Art/Spellcards/Guard";
                        break;
                    case SpellCardEffectKind.HealHealth:
                        resolvedIcon = "Art/Spellcards/Heal";
                        break;
                    case SpellCardEffectKind.RestoreStamina:
                        resolvedIcon = "Art/Spellcards/RestoreStamina";
                        break;
                    case SpellCardEffectKind.RestoreMana:
                        resolvedIcon = "Art/Spellcards/RestoreMana";
                        break;
                    default:
                        resolvedIcon =
                            targetMode == SpellCardTargetMode.AllEnemies
                                ? "Art/Spellcards/Fireball"
                                : "Art/Spellcards/Strike";
                        break;
                }
            }

            return new SpellCardDefinition(
                id,
                name,
                effect,
                seconds,
                accent,
                rarity,
                resolvedIcon,
                effectKind,
                targetMode,
                power,
                manaCost,
                staminaCost);
        }

        private static SpellCardDefinition[] StartingSpellbook(
            SpellCardDefinition firstCommon,
            SpellCardDefinition secondCommon,
            SpellCardDefinition uncommon)
        {
            SpellCardDefinition[] deck = new SpellCardDefinition[11];
            for (int index = 0; index < 5; index++)
                deck[index] = firstCommon;
            for (int index = 5; index < 10; index++)
                deck[index] = secondCommon;
            deck[10] = uncommon;
            return deck;
        }

        private static PassiveDefinition[] SixPassives(
            PassiveDefinition first,
            PassiveDefinition second,
            PassiveDefinition third)
        {
            return new[] { first, second, third, null, null, null };
        }
    }
}
