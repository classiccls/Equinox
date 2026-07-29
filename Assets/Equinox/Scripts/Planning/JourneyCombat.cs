using System;
using System.Collections.Generic;
using UnityEngine;

namespace Equinox.Planning
{
    public enum JourneyBattleOutcome
    {
        Running,
        Victory,
        Defeat
    }

    public enum JourneyCombatEventKind
    {
        Attack,
        Guard,
        Heal,
        Restore,
        Fallen
    }

    public sealed class JourneyCombatEvent
    {
        public float Time { get; }
        public JourneyCombatEventKind Kind { get; }
        public CombatantRuntimeState Actor { get; }
        public CombatantRuntimeState Target { get; }
        public CombatItemRuntimeState ItemAction { get; }
        public CombatSkillSlotRuntimeState SkillAction { get; }
        public int Amount { get; }
        public string Message { get; }

        public JourneyCombatEvent(
            float time,
            JourneyCombatEventKind kind,
            CombatantRuntimeState actor,
            CombatantRuntimeState target,
            CombatItemRuntimeState itemAction,
            CombatSkillSlotRuntimeState skillAction,
            int amount,
            string message)
        {
            Time = time;
            Kind = kind;
            Actor = actor;
            Target = target;
            ItemAction = itemAction;
            SkillAction = skillAction;
            Amount = amount;
            Message = message;
        }
    }

    public static class CombatFormationSlots
    {
        public static int ItemRow(
            CharacterState character,
            EquipmentSlotId equipmentSlot)
        {
            int formationSize = Mathf.Max(
                1,
                character?.Definition?.FormationSize ?? 1);
            if (formationSize == 1)
                return 0;

            if (formationSize == 2)
            {
                return equipmentSlot == EquipmentSlotId.Head ||
                       equipmentSlot == EquipmentSlotId.Armor
                    ? 0
                    : 1;
            }

            switch (equipmentSlot)
            {
                case EquipmentSlotId.Head:
                    return 0;
                case EquipmentSlotId.Hand1:
                case EquipmentSlotId.Hand2:
                case EquipmentSlotId.Armor:
                    return 1;
                default:
                {
                    int trinketIndex =
                        Mathf.Max(
                            0,
                            (int)equipmentSlot -
                            (int)EquipmentSlotId.Trinket1);
                    return Mathf.Min(
                        formationSize - 1,
                        2 + trinketIndex / 3);
                }
            }
        }
    }

    public sealed class CombatItemRuntimeState
    {
        public CombatantRuntimeState Owner { get; }
        public ItemInstance Item { get; }
        public EquipmentSlotId OriginSlot { get; }
        public float Elapsed { get; internal set; }
        public float Charge01 { get; internal set; }
        public float LastUseTime { get; internal set; } = -100f;
        public int CounterValue { get; internal set; }

        public ItemUsableComponent Usable => Item.Definition.Usable;
        public ItemActiveComponent Active => Item.Definition.Active;

        public CombatItemRuntimeState(
            CombatantRuntimeState owner,
            ItemInstance item,
            EquipmentSlotId originSlot)
        {
            Owner = owner;
            Item = item;
            OriginSlot = originSlot;
            Charge01 = IsPassive ? 1f : 0f;
        }

        public int OriginFormationSlot =>
            Owner.FormationStart +
            CombatFormationSlots.ItemRow(Owner.Character, OriginSlot);

        public bool IsHitCounter =>
            Active != null && Active.WeaponHitsRequired > 0;

        public bool IsPassive => Usable == null && !IsHitCounter;

        public float BaseCooldown => Usable != null ? Usable.CooldownSeconds : 0f;

        public float EffectiveCooldown => BaseCooldown;
    }

    public sealed class CombatSkillSlotRuntimeState
    {
        public CombatantRuntimeState Owner { get; }
        public int SlotIndex { get; }
        public SkillDefinition Skill { get; internal set; }
        public float Elapsed { get; internal set; }
        public float Charge01 { get; internal set; }
        public float LastCastTime { get; internal set; } = -100f;

        public int OriginFormationSlot =>
            Owner.FormationStart +
            Mathf.Clamp(
                SlotIndex + 1,
                0,
                Mathf.Max(0, Owner.Character.Definition.FormationSize - 1));

        public CombatSkillSlotRuntimeState(
            CombatantRuntimeState owner,
            int slotIndex,
            SkillDefinition skill)
        {
            Owner = owner;
            SlotIndex = Mathf.Max(0, slotIndex);
            Skill = skill;
        }
    }

    public sealed class CombatSpellbookRuntimeState
    {
        private readonly System.Random _random;
        private readonly List<SkillDefinition> _drawPile =
            new List<SkillDefinition>();
        private readonly List<SkillDefinition> _discardPile =
            new List<SkillDefinition>();

        public CombatantRuntimeState Owner { get; }
        public List<CombatSkillSlotRuntimeState> ActiveSlots { get; } =
            new List<CombatSkillSlotRuntimeState>();
        public IReadOnlyList<SkillDefinition> DrawPile => _drawPile;
        public IReadOnlyList<SkillDefinition> DiscardPile => _discardPile;
        public int DrawPileCount => _drawPile.Count;
        public int DiscardPileCount => _discardPile.Count;
        public int ShuffleCount { get; private set; }

        public CombatSpellbookRuntimeState(CombatantRuntimeState owner)
        {
            Owner = owner;
            _random = new System.Random(StableSeed(owner));
            if (owner?.Character?.Spellbook != null)
            {
                foreach (SkillDefinition skill
                         in owner.Character.Spellbook)
                {
                    if (skill != null)
                        _drawPile.Add(skill);
                }
            }

            Shuffle(_drawPile);
            int castingSlots = Mathf.Clamp(
                (owner?.Character?.Definition?.FormationSize ?? 2) - 1,
                1,
                3);
            for (int index = 0; index < castingSlots; index++)
            {
                ActiveSlots.Add(
                    new CombatSkillSlotRuntimeState(
                        owner,
                        index,
                        DrawSkill()));
            }
        }

        public void DiscardAndDraw(CombatSkillSlotRuntimeState slot)
        {
            if (slot == null || !ActiveSlots.Contains(slot))
                return;

            if (slot.Skill != null)
                _discardPile.Add(slot.Skill);
            slot.Skill = null;
            if (_drawPile.Count > 0)
            {
                slot.Skill = DrawSkill();
                return;
            }

            foreach (CombatSkillSlotRuntimeState active in ActiveSlots)
            {
                if (active.Skill != null)
                    return;
            }

            if (_discardPile.Count == 0)
                return;

            _drawPile.AddRange(_discardPile);
            _discardPile.Clear();
            Shuffle(_drawPile);
            ShuffleCount++;
            foreach (CombatSkillSlotRuntimeState active in ActiveSlots)
                active.Skill = DrawSkill();
        }

        private SkillDefinition DrawSkill()
        {
            if (_drawPile.Count == 0)
                return null;

            int last = _drawPile.Count - 1;
            SkillDefinition skill = _drawPile[last];
            _drawPile.RemoveAt(last);
            return skill;
        }

        private void Shuffle(List<SkillDefinition> skills)
        {
            for (int index = skills.Count - 1; index > 0; index--)
            {
                int other = _random.Next(index + 1);
                SkillDefinition swap = skills[index];
                skills[index] = skills[other];
                skills[other] = swap;
            }
        }

        private static int StableSeed(CombatantRuntimeState owner)
        {
            unchecked
            {
                int seed = owner?.IsPlayer == true ? 37 : 73;
                string id = owner?.Character?.Definition?.Id ?? string.Empty;
                for (int index = 0; index < id.Length; index++)
                    seed = seed * 31 + id[index];
                seed = seed * 31 + (owner?.FormationStart ?? 0);
                return seed;
            }
        }
    }

    public sealed class CombatantRuntimeState
    {
        public CharacterState Character { get; }
        public bool IsPlayer { get; }
        public int FormationStart { get; internal set; }
        public int Guard { get; internal set; }
        public bool FirstHitProtectionAvailable { get; internal set; } = true;
        public List<CombatItemRuntimeState> ItemActions { get; } =
            new List<CombatItemRuntimeState>();
        public CombatSpellbookRuntimeState Spellbook { get; }

        public bool IsAlive => Character.CurrentHealth > 0;

        public int GainGuard(int amount)
        {
            int gained = Mathf.Max(0, amount);
            Guard += gained;
            return gained;
        }

        public CombatantRuntimeState(
            CharacterState character,
            bool isPlayer,
            int formationStart)
        {
            Character = character;
            IsPlayer = isPlayer;
            FormationStart = Mathf.Max(0, formationStart);

            List<KeyValuePair<EquipmentSlotId, ItemInstance>> equipment =
                new List<KeyValuePair<EquipmentSlotId, ItemInstance>>(character.Equipment);
            equipment.Sort((left, right) => left.Key.CompareTo(right.Key));
            HashSet<ItemInstance> addedItems = new HashSet<ItemInstance>();
            foreach (KeyValuePair<EquipmentSlotId, ItemInstance> entry in equipment)
            {
                if (entry.Value != null && addedItems.Add(entry.Value))
                {
                    ItemActions.Add(
                        new CombatItemRuntimeState(
                            this,
                            entry.Value,
                            entry.Key));
                }
            }

            Spellbook = new CombatSpellbookRuntimeState(this);
        }
    }

    public static class CombatTargetSelector
    {
        private sealed class Candidate
        {
            public CombatantRuntimeState Target;
            public int Distance;
            public int ClosestSlot;
        }

        public static CombatantRuntimeState SelectTarget(
            CombatItemRuntimeState action,
            IReadOnlyList<CombatantRuntimeState> opponents)
        {
            List<CombatantRuntimeState> targets =
                SelectTargets(action, opponents);
            return targets.Count > 0 ? targets[0] : null;
        }

        public static List<CombatantRuntimeState> SelectTargets(
            CombatItemRuntimeState action,
            IReadOnlyList<CombatantRuntimeState> opponents)
        {
            if (action == null)
                return new List<CombatantRuntimeState>();

            ItemTargetingRule rule =
                action.Usable?.Targeting ?? new ItemTargetingRule();
            return SelectTargetsAtSlot(
                action.OriginFormationSlot,
                opponents,
                rule);
        }

        public static List<CombatantRuntimeState> SelectTargetsAtSlot(
            int originSlot,
            IReadOnlyList<CombatantRuntimeState> opponents,
            ItemTargetingRule rule)
        {
            List<Candidate> candidates = new List<Candidate>();
            if (opponents == null)
                return new List<CombatantRuntimeState>();

            ItemTargetingRule resolvedRule = rule ?? new ItemTargetingRule();
            for (int index = 0; index < opponents.Count; index++)
            {
                CombatantRuntimeState target = opponents[index];
                if (target == null || !target.IsAlive)
                    continue;

                int start = target.FormationStart;
                int end =
                    start +
                    Mathf.Max(1, target.Character.Definition.FormationSize) -
                    1;
                int closest = Mathf.Clamp(originSlot, start, end);
                candidates.Add(
                    new Candidate
                    {
                        Target = target,
                        Distance = Mathf.Abs(originSlot - closest),
                        ClosestSlot = closest
                    });
            }

            candidates.Sort(
                (left, right) =>
                {
                    int distanceOrder =
                        left.Distance.CompareTo(right.Distance);
                    if (resolvedRule.Distance == ItemTargetDistance.Furthest)
                        distanceOrder = -distanceOrder;
                    if (distanceOrder != 0)
                        return distanceOrder;

                    int slotOrder =
                        left.ClosestSlot.CompareTo(right.ClosestSlot);
                    if (resolvedRule.TieBreak == ItemTargetTieBreak.Downward)
                        slotOrder = -slotOrder;
                    if (slotOrder != 0)
                        return slotOrder;

                    return left.Target.FormationStart.CompareTo(
                        right.Target.FormationStart);
                });

            int targetCount =
                Mathf.Min(resolvedRule.TargetCount, candidates.Count);
            List<CombatantRuntimeState> result =
                new List<CombatantRuntimeState>(targetCount);
            for (int index = 0; index < targetCount; index++)
                result.Add(candidates[index].Target);
            return result;
        }
    }

    public sealed class JourneyBattleState
    {
        public List<CombatantRuntimeState> Players { get; } =
            new List<CombatantRuntimeState>();
        public List<CombatantRuntimeState> Enemies { get; } =
            new List<CombatantRuntimeState>();
        public float ElapsedSeconds { get; private set; }
        public JourneyBattleOutcome Outcome { get; private set; } =
            JourneyBattleOutcome.Running;

        public event Action<JourneyCombatEvent> EventRaised;

        public JourneyBattleState(
            IReadOnlyList<CharacterState> players,
            IReadOnlyList<CharacterState> enemies)
        {
            AddCombatants(players, true, Players);
            AddCombatants(enemies, false, Enemies);
            ReflowLivingEnemies();
            EvaluateOutcome();
            RefreshAllCharges();
        }

        public void Step(float deltaSeconds)
        {
            if (Outcome != JourneyBattleOutcome.Running || deltaSeconds <= 0f)
                return;

            float step = Mathf.Min(deltaSeconds, 0.25f);
            ElapsedSeconds += step;
            ProcessSide(Players, Enemies, step);
            if (Outcome == JourneyBattleOutcome.Running)
                ProcessSide(Enemies, Players, step);
            RefreshAllCharges();
            EvaluateOutcome();
        }

        private void ProcessSide(
            List<CombatantRuntimeState> actors,
            List<CombatantRuntimeState> opponents,
            float deltaSeconds)
        {
            foreach (CombatantRuntimeState actor in actors)
            {
                if (!actor.IsAlive || Outcome != JourneyBattleOutcome.Running)
                    continue;

                foreach (CombatItemRuntimeState action in actor.ItemActions)
                {
                    if (!actor.IsAlive || Outcome != JourneyBattleOutcome.Running)
                        break;

                    float cooldown = action.EffectiveCooldown;
                    if (cooldown <= 0f)
                        continue;

                    action.Elapsed += deltaSeconds;
                    while (action.Elapsed >= cooldown &&
                           actor.IsAlive &&
                           Outcome == JourneyBattleOutcome.Running)
                    {
                        action.Elapsed -= cooldown;
                        action.LastUseTime = ElapsedSeconds;
                        ExecuteAction(action, opponents);
                        cooldown = action.EffectiveCooldown;
                        if (cooldown <= 0f)
                            break;
                    }
                }

                if (actor.IsAlive &&
                    Outcome == JourneyBattleOutcome.Running)
                {
                    ProcessSpellbook(actor, opponents, deltaSeconds);
                }
            }
        }

        private void ProcessSpellbook(
            CombatantRuntimeState actor,
            List<CombatantRuntimeState> opponents,
            float deltaSeconds)
        {
            if (actor?.Spellbook == null)
                return;

            foreach (CombatSkillSlotRuntimeState action
                     in actor.Spellbook.ActiveSlots)
            {
                if (!actor.IsAlive ||
                    Outcome != JourneyBattleOutcome.Running)
                {
                    break;
                }
                if (action?.Skill == null)
                    continue;

                action.Elapsed += deltaSeconds;
                while (action.Skill != null &&
                       action.Elapsed >= action.Skill.Seconds &&
                       actor.IsAlive &&
                       Outcome == JourneyBattleOutcome.Running)
                {
                    SkillDefinition usedSkill = action.Skill;
                    if (!ExecuteSkillAction(action, opponents))
                    {
                        action.Elapsed = usedSkill.Seconds;
                        break;
                    }

                    action.Elapsed -= usedSkill.Seconds;
                    action.LastCastTime = ElapsedSeconds;
                    actor.Spellbook.DiscardAndDraw(action);
                    EvaluateOutcome();
                }
            }
        }

        private bool ExecuteSkillAction(
            CombatSkillSlotRuntimeState action,
            List<CombatantRuntimeState> opponents)
        {
            SkillDefinition skill = action?.Skill;
            if (skill == null ||
                !action.Owner.Character.CanSpendResources(
                    skill.ManaCost,
                    skill.StaminaCost))
            {
                return false;
            }

            List<CombatantRuntimeState> damageTargets = null;
            if (skill.EffectKind == SkillEffectKind.Damage)
            {
                damageTargets = SelectSkillTargets(action, opponents);
                if (damageTargets.Count == 0)
                    return false;
            }

            if (!action.Owner.Character.TrySpendResources(
                    skill.ManaCost,
                    skill.StaminaCost))
            {
                return false;
            }

            switch (skill.EffectKind)
            {
                case SkillEffectKind.Damage:
                    foreach (CombatantRuntimeState target in damageTargets)
                        ResolveSkillDamage(action, target);
                    break;
                case SkillEffectKind.Guard:
                {
                    int gained = action.Owner.GainGuard(skill.Power);
                    RaiseSkill(
                        JourneyCombatEventKind.Guard,
                        action.Owner,
                        action.Owner,
                        action,
                        gained,
                        $"{action.Owner.Character.Definition.Name} uses " +
                        $"{skill.Name} and gains {gained} guard.");
                    break;
                }
                case SkillEffectKind.HealHealth:
                {
                    int restored =
                        action.Owner.Character.HealCurrentHealth(skill.Power);
                    RaiseSkill(
                        JourneyCombatEventKind.Heal,
                        action.Owner,
                        action.Owner,
                        action,
                        restored,
                        $"{action.Owner.Character.Definition.Name} uses " +
                        $"{skill.Name} and restores {restored} HP.");
                    break;
                }
                case SkillEffectKind.RestoreStamina:
                {
                    int restored =
                        action.Owner.Character.RestoreCurrentStamina(skill.Power);
                    RaiseSkill(
                        JourneyCombatEventKind.Restore,
                        action.Owner,
                        action.Owner,
                        action,
                        restored,
                        $"{action.Owner.Character.Definition.Name} uses " +
                        $"{skill.Name} and restores {restored} stamina.");
                    break;
                }
                case SkillEffectKind.RestoreMana:
                {
                    int restored =
                        action.Owner.Character.RestoreCurrentMana(skill.Power);
                    RaiseSkill(
                        JourneyCombatEventKind.Restore,
                        action.Owner,
                        action.Owner,
                        action,
                        restored,
                        $"{action.Owner.Character.Definition.Name} uses " +
                        $"{skill.Name} and restores {restored} mana.");
                    break;
                }
            }

            return true;
        }

        private static List<CombatantRuntimeState> SelectSkillTargets(
            CombatSkillSlotRuntimeState action,
            IReadOnlyList<CombatantRuntimeState> opponents)
        {
            if (action?.Skill == null)
                return new List<CombatantRuntimeState>();

            if (action.Skill.TargetMode == SkillTargetMode.AllEnemies)
            {
                List<CombatantRuntimeState> all =
                    new List<CombatantRuntimeState>();
                if (opponents != null)
                {
                    foreach (CombatantRuntimeState target in opponents)
                    {
                        if (target?.IsAlive == true)
                            all.Add(target);
                    }
                }
                return all;
            }

            return CombatTargetSelector.SelectTargetsAtSlot(
                action.OriginFormationSlot,
                opponents,
                new ItemTargetingRule());
        }

        private void ExecuteAction(
            CombatItemRuntimeState action,
            List<CombatantRuntimeState> opponents)
        {
            ItemUsableComponent usable = action.Usable;
            if (usable == null || usable.Damage <= 0)
                return;

            List<CombatantRuntimeState> targets =
                CombatTargetSelector.SelectTargets(action, opponents);
            if (targets.Count == 0)
            {
                EvaluateOutcome();
                return;
            }

            foreach (CombatantRuntimeState target in targets)
                ResolveDamage(action, target, usable);

            EvaluateOutcome();
        }

        private void ResolveDamage(
            CombatItemRuntimeState action,
            CombatantRuntimeState target,
            ItemUsableComponent usable)
        {
            if (target == null || !target.IsAlive)
                return;

            CharacterDerivedStats ownerStats = action.Owner.Character.GetDerivedStats();
            int outgoingDamage = usable.Damage + ownerStats.FlatDamageBonus;
            int activeBonusPercent = AdvanceWeaponHitCounters(
                action.Owner,
                action.Item.Definition.HasTag(ItemTagId.Weapon));
            if (activeBonusPercent > 0)
            {
                outgoingDamage += Mathf.CeilToInt(
                    outgoingDamage * activeBonusPercent / 100f);
            }

            CharacterDerivedStats targetStats = target.Character.GetDerivedStats();
            int damage = Mathf.Max(
                0,
                outgoingDamage - targetStats.DamageReduction);

            int absorbed = AbsorbWithGuard(target, damage);
            int healthDamage = damage - absorbed;
            int dealt = target.Character.TakeDamage(healthDamage);

            int armorBlocked = Mathf.Max(0, outgoingDamage - damage);
            string defenseText = armorBlocked > 0
                ? $" ({armorBlocked} reduced by armor)"
                : string.Empty;
            if (absorbed > 0)
            {
                defenseText +=
                    $" ({absorbed} blocked by guard for {absorbed} stamina)";
            }
            string activeText = activeBonusPercent > 0
                ? $" [FOURTH HIT +{activeBonusPercent}%]"
                : string.Empty;
            Raise(
                JourneyCombatEventKind.Attack,
                action.Owner,
                target,
                action,
                dealt,
                $"{action.Owner.Character.Definition.Name}'s {action.Item.Definition.Name} hits " +
                $"{target.Character.Definition.Name} for {dealt}{defenseText}{activeText}.");

            if (!target.IsAlive)
            {
                Raise(
                    JourneyCombatEventKind.Fallen,
                    action.Owner,
                    target,
                    action,
                    0,
                    $"{target.Character.Definition.Name} has fallen.");

                if (!target.IsPlayer)
                    ReflowLivingEnemies();
            }
        }

        private void ResolveSkillDamage(
            CombatSkillSlotRuntimeState action,
            CombatantRuntimeState target)
        {
            if (action?.Skill == null || target == null || !target.IsAlive)
                return;

            CharacterDerivedStats ownerStats =
                action.Owner.Character.GetDerivedStats();
            int outgoingDamage =
                action.Skill.Power + ownerStats.FlatDamageBonus;
            CharacterDerivedStats targetStats =
                target.Character.GetDerivedStats();
            int damage = Mathf.Max(
                0,
                outgoingDamage - targetStats.DamageReduction);
            int absorbed = AbsorbWithGuard(target, damage);
            int dealt = target.Character.TakeDamage(damage - absorbed);

            int armorBlocked = Mathf.Max(0, outgoingDamage - damage);
            string defenseText = armorBlocked > 0
                ? $" ({armorBlocked} reduced by armor)"
                : string.Empty;
            if (absorbed > 0)
            {
                defenseText +=
                    $" ({absorbed} blocked by guard for {absorbed} stamina)";
            }

            RaiseSkill(
                JourneyCombatEventKind.Attack,
                action.Owner,
                target,
                action,
                dealt,
                $"{action.Owner.Character.Definition.Name} uses " +
                $"{action.Skill.Name} on {target.Character.Definition.Name} " +
                $"for {dealt}{defenseText}.");

            if (!target.IsAlive)
            {
                RaiseSkill(
                    JourneyCombatEventKind.Fallen,
                    action.Owner,
                    target,
                    action,
                    0,
                    $"{target.Character.Definition.Name} has fallen.");

                if (!target.IsPlayer)
                    ReflowLivingEnemies();
            }
        }

        private static int AbsorbWithGuard(
            CombatantRuntimeState target,
            int incomingDamage)
        {
            if (target == null || incomingDamage <= 0)
                return 0;

            int absorbed = Mathf.Min(
                incomingDamage,
                Mathf.Min(
                    Mathf.Max(0, target.Guard),
                    target.Character.CurrentStamina));
            int staminaSpent =
                target.Character.SpendCurrentStamina(absorbed);
            target.Guard = Mathf.Max(0, target.Guard - staminaSpent);
            return staminaSpent;
        }

        private int AdvanceWeaponHitCounters(
            CombatantRuntimeState attacker,
            bool isWeaponHit)
        {
            if (!isWeaponHit)
                return 0;

            int bonusPercent = 0;
            foreach (CombatItemRuntimeState counter in attacker.ItemActions)
            {
                if (!counter.IsHitCounter)
                    continue;

                counter.CounterValue++;
                if (counter.CounterValue >= counter.Active.WeaponHitsRequired)
                {
                    counter.CounterValue = 0;
                    counter.LastUseTime = ElapsedSeconds;
                    bonusPercent += counter.Active.BonusDamagePercent;
                }
            }

            return bonusPercent;
        }

        private void RefreshAllCharges()
        {
            RefreshCharges(Players);
            RefreshCharges(Enemies);
        }

        private static void RefreshCharges(List<CombatantRuntimeState> combatants)
        {
            foreach (CombatantRuntimeState combatant in combatants)
            {
                foreach (CombatItemRuntimeState action in combatant.ItemActions)
                {
                    if (action.IsPassive)
                    {
                        action.Charge01 = 1f;
                    }
                    else if (action.IsHitCounter)
                    {
                        action.Charge01 = Mathf.Clamp01(
                            action.CounterValue /
                            Mathf.Max(1f, action.Active.WeaponHitsRequired));
                    }
                    else
                    {
                        action.Charge01 = Mathf.Clamp01(
                            action.Elapsed / Mathf.Max(0.01f, action.EffectiveCooldown));
                    }
                }

                if (combatant.Spellbook == null)
                    continue;
                foreach (CombatSkillSlotRuntimeState skillSlot
                         in combatant.Spellbook.ActiveSlots)
                {
                    skillSlot.Charge01 =
                        skillSlot.Skill == null
                            ? 0f
                            : Mathf.Clamp01(
                                skillSlot.Elapsed /
                                Mathf.Max(
                                    0.01f,
                                    skillSlot.Skill.Seconds));
                }
            }
        }

        private void EvaluateOutcome()
        {
            // Battles intentionally have no time limit. They resolve only when
            // one formation no longer has a living combatant.
            if (!HasLiving(Players))
                Outcome = JourneyBattleOutcome.Defeat;
            else if (!HasLiving(Enemies))
                Outcome = JourneyBattleOutcome.Victory;
        }

        private void ReflowLivingEnemies()
        {
            int formationStart = 0;
            foreach (CombatantRuntimeState enemy in Enemies)
            {
                if (!enemy.IsAlive)
                    continue;

                enemy.FormationStart = formationStart;
                formationStart +=
                    Mathf.Max(
                        1,
                        enemy.Character.Definition.FormationSize);
            }
        }

        private void Raise(
            JourneyCombatEventKind kind,
            CombatantRuntimeState actor,
            CombatantRuntimeState target,
            CombatItemRuntimeState action,
            int amount,
            string message)
        {
            EventRaised?.Invoke(
                new JourneyCombatEvent(
                    ElapsedSeconds,
                    kind,
                    actor,
                    target,
                    action,
                    null,
                    amount,
                    message));
        }

        private void RaiseSkill(
            JourneyCombatEventKind kind,
            CombatantRuntimeState actor,
            CombatantRuntimeState target,
            CombatSkillSlotRuntimeState action,
            int amount,
            string message)
        {
            EventRaised?.Invoke(
                new JourneyCombatEvent(
                    ElapsedSeconds,
                    kind,
                    actor,
                    target,
                    null,
                    action,
                    amount,
                    message));
        }

        private static CombatantRuntimeState FirstLiving(
            List<CombatantRuntimeState> combatants)
        {
            foreach (CombatantRuntimeState combatant in combatants)
            {
                if (combatant.IsAlive)
                    return combatant;
            }

            return null;
        }

        private static bool HasLiving(List<CombatantRuntimeState> combatants)
        {
            return FirstLiving(combatants) != null;
        }

        private static void AddCombatants(
            IReadOnlyList<CharacterState> source,
            bool isPlayer,
            List<CombatantRuntimeState> destination)
        {
            if (source == null)
                return;

            int formationStart = 0;
            for (int index = 0; index < source.Count; index++)
            {
                CharacterState character = source[index];
                if (character != null)
                {
                    destination.Add(
                        new CombatantRuntimeState(
                            character,
                            isPlayer,
                            formationStart));
                    formationStart +=
                        Mathf.Max(1, character.Definition.FormationSize);
                }
            }
        }
    }
}
