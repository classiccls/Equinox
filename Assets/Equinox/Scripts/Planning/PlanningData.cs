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
        public string Name;
        public string Effect;
        public float Seconds;
        public Color Accent;

        public SpellCardDefinition(string name, string effect, float seconds, Color accent)
        {
            Name = name;
            Effect = effect;
            Seconds = seconds;
            Accent = accent;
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
                    new[]
                    {
                        new SpellCardDefinition("Kick", "Deal 10 damage to the enemy directly in front.", 3f, Red),
                        new SpellCardDefinition("Riposte", "Gain 4 guard, then retaliate for 6 damage.", 4f, Gold),
                        new SpellCardDefinition("Thrust", "Deal 7 damage. Ignores 2 armor.", 2.5f, Red),
                        new SpellCardDefinition("Rally", "Restore 8 stamina to all allies.", 5f, Green)
                    },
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
                    new[]
                    {
                        new SpellCardDefinition("Fireball", "Deal 3 damage to every enemy.", 3f, Red),
                        new SpellCardDefinition("Mocking Word", "The front enemy deals 3 less damage on its next hit.", 3.5f, Violet),
                        new SpellCardDefinition("Smoke Veil", "All allies gain 2 guard.", 4f, Blue),
                        new SpellCardDefinition("Quick Wit", "Draw and immediately play the next card.", 5f, Teal)
                    },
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
                    new[]
                    {
                        new SpellCardDefinition("Sweeping Blow", "Deal 5 damage to the first two enemies.", 4f, Red),
                        new SpellCardDefinition("Brace", "Gain 8 guard.", 3f, Blue),
                        new SpellCardDefinition("Overhead Strike", "Deal 13 damage to the front enemy.", 5f, Gold),
                        new SpellCardDefinition("Last Stand", "Gain 12 guard while below half health.", 6f, Green)
                    },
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
                    new[]
                    {
                        new SpellCardDefinition("Bite", "Deal 6 damage to the front enemy.", 2f, Red),
                        new SpellCardDefinition("Pounce", "Deal 8 damage to the weakest enemy.", 3.5f, Green),
                        new SpellCardDefinition("Howl", "All allies gain 2 strength for 5 seconds.", 5f, Blue),
                        new SpellCardDefinition("Maul", "Deal 11 damage. Apply bleed 2.", 5f, Red)
                    },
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
                    new[]
                    {
                        new SpellCardDefinition("Gore", "Deal 8 damage to the front enemy.", 3f, Red),
                        new SpellCardDefinition("Trample", "Deal 4 damage to the first two enemies.", 4f, Gold),
                        new SpellCardDefinition("Dig In", "Gain 7 guard.", 4f, Blue),
                        new SpellCardDefinition("Wild Rush", "Deal 11 damage and lose 2 guard.", 5f, Red)
                    },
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
                    new[]
                    {
                        new SpellCardDefinition("Crushing Gore", "Deal 14 damage to the front enemy.", 5f, Red),
                        new SpellCardDefinition("Bristle Wall", "Gain 12 guard.", 5f, Blue),
                        new SpellCardDefinition("Earthshaker", "Deal 5 damage to all enemies.", 6f, Gold),
                        new SpellCardDefinition("Relentless Step", "Deal 8 damage and gain 4 guard.", 5f, Green)
                    },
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
                Array.Empty<SpellCardDefinition>(),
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
                Array.Empty<SpellCardDefinition>(),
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
                Array.Empty<SpellCardDefinition>(),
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

        private static PassiveDefinition[] SixPassives(
            PassiveDefinition first,
            PassiveDefinition second,
            PassiveDefinition third)
        {
            return new[] { first, second, third, null, null, null };
        }
    }
}
