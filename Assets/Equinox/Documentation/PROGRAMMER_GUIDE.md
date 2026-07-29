# Equinox programmer guide

## Architecture at a glance

The prototype deliberately separates content/state from presentation:

1. `PlanningCatalog` creates code-authored character, item, and skill
   definitions plus the initial runtime state.
2. `CharacterState` owns persistent per-run resources, equipment, and its
   spellbook.
3. `JourneyBattleState` runs the automatic combat model and raises presentation
   events. It does not depend on scene objects.
4. `PlanningPrototypeController` builds and coordinates the runtime UI. Its
   feature regions mirror the lodge, shop, journey/combat, HUD, character
   presentation, inventory model, and shared UI helpers.
5. Small input views forward pointer and drag/drop events to the controller.
6. `PrefabContracts` contains components already serialized into the shared
   prefab family.

`Equinox.Runtime` contains build-safe code. `Equinox.Editor` contains the
catalog browser, menu commands, asset importer, and validation harness. Editor
code may depend on runtime code, never the reverse.

## Data and content

Definitions and initial content are currently authored in
`Scripts/Planning/PlanningData.cs`. The key types are:

- `ItemDefinition` with tags, footprint, usable, active, and passive
  components.
- `SkillDefinition` with timing, cost, effect kind, target mode, power, rarity,
  and icon resource.
- `CharacterDefinition` with base resources/statistics, formation size,
  passives, starting spellbook, and skill reward pool.
- `ItemInstance` and `CharacterState` for mutable run state.

The canonical term for spellbook contents is **skill**. A parchment card is a
presentation, not a second domain type.

The current catalog is code-authored, not a set of ScriptableObjects. Use
`Equinox > Project Overview` to inspect its resolved output. If the catalog
becomes large or non-programmers need to author statistics directly, migrating
definitions to validated ScriptableObjects is the intended next architectural
step; do not maintain two competing catalogs meanwhile.

## Inventory invariants

- The backpack is a 6-by-4 contiguous grid.
- Item footprints are one to three horizontal cells and never wrap rows.
- Equipment cells are grouped by visual row. A multi-cell item may cross
  adjacent compatible slot kinds, such as Hand 2 plus Trinket 1.
- Head requires `Helmet`; armor requires `Armor`; trinket requires `Trinket`;
  hands accept everything except helmet and armor.
- Each move is planned before mutation. A failed move or swap restores the
  complete inventory snapshot.
- Only the anchor cell owns the visible/draggable multi-cell item. Occupied
  continuation cells resolve to the same `ItemInstance`.
- Removing a hero from the active party first stores every equipped item in the
  backpack and fails with a warning if the complete set does not fit.

Keep placement rules in the inventory placement region of
`PlanningPrototypeController`; do not duplicate them in view components.

## Combat and targeting

`JourneyBattleState` owns timers, item use, skill use, resources, guard,
targeting, fall state, and battle outcome. The controller only presents that
state and reacts to `JourneyCombatEvent`.

Formation targeting uses ten logical vertical rows. An action begins from the
row of its equipment/skill slot and selects the closest living opposing
formation row. Equal distances prefer upward unless a targeting rule says
otherwise. This model intentionally supports alternate distance, tie-break, and
target-count rules for future ranged and area actions.

Spellbooks maintain active slots, a draw pile, and a discard pile. Active slot
count is `formation size - 1`, clamped to one through three. Once a skill
resolves it is discarded and immediately replaced; an empty draw pile is
refilled from a shuffled discard pile. During combat, the book badge reports
the current draw-pile count. The inspection overlay labels draw-pile skills as
`IN SPELLBOOK`, active-slot skills as `CASTING`, and discard-pile skills as
`PLAYED`.

Guard absorbs incoming damage up to its value while spending the same amount of
stamina. Remaining damage reaches HP. Damage reduction is a separate flat
modifier and may reduce a damaging hit all the way to zero.

Battles have no hard time cap. Outcome changes only when a side has no living
combatants.

## Resource and prefab contracts

Shared `Resources.Load` strings belong in `PlanningResourcePaths`. Item,
portrait, and skill paths stored in definitions remain searchable alongside the
content they describe.

Unity asset identity is the `.meta` GUID. Always move an asset together with its
`.meta` file and review the move as a rename in Git.

The shared prefabs depend on both serialized components and hierarchy names.
Important binding names include:

- `AvatarImage`, `NameText`, `LevelText`, `StatsText`
- `BarHP`, `BarMP`, `BarSP`
- `ItemsCards`, `CardsDeckImage`

The dark active-skill slots are discovered under `ItemsCards`. Size-two,
size-three, and size-four prefabs must expose at least one, two, and three
respectively on both hero and enemy variants.

`Scripts/PrefabContracts` uses its existing `Game.Gameplay.*` namespaces
because those full type names are serialized by the prefabs. The neutral folder
name describes their current role; changing namespaces/classes requires a
deliberate Unity serialization migration.

The numeric order of `Game.Gameplay.Items.ItemTag` is also serialized. Append or
migrate values; do not reorder existing values.

## Adding content

For a new item:

1. Add transparent art to `Resources/Art/Items/Catalog`.
2. Add one `ItemDefinition` in `PlanningCatalog.CreateItemDefinitions`.
3. Give it a unique stable ID, resource path, gold value, footprint, tags, and
   components.
4. Add it to starting/shop/enemy equipment only through catalog state setup.
5. Extend validation when it adds a new rule.

For a new skill:

1. Add parchment illustration art to `Resources/Art/Skills`.
2. Define a `SkillDefinition` with explicit effect kind, target mode, power,
   resource cost, timing, and rarity.
3. Add it to a character's starting spellbook or skill reward pool.
4. Extend the combat switch and validation before introducing a new effect
   kind.

For a new character, use a unique ID, one of the supported formation sizes,
eleven starting skills in the current 5+5+1 pattern, and a compatible prefab
variant.

## Validation and review

After changes:

1. Wait for `Equinox.Runtime` and `Equinox.Editor` to compile without errors.
2. Open `Equinox > Project Overview`; verify all referenced objects and art.
3. Run `Equinox > Capture Planning Prototype Preview`.
4. Play through party changes, backpack moves, the shop, and the first journey
   when the affected code crosses those systems.
5. Check `git status` and ensure asset moves retained their `.meta` files.

The validation harness checks catalog content, item footprints and tag rules,
atomic transfers, passive modifiers, targeting, enemy equipment, cooldowns,
guard, spellbook cycling, prefab skill slots, sorting layers, combat fall/reflow
behavior, and representative presentation bindings.
