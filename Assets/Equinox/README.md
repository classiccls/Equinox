# Equinox planning prototype

## Quick start

Open `Scenes/PlanningPrototype.unity` with Unity `6000.4.1f1`, then enter Play
Mode. The Unity `Equinox` menu provides the normal entry points:

- `Project Overview` opens a read-only catalog and asset browser.
- `Open Planning Prototype` opens the playable scene.
- `Play Planning Prototype` opens the scene and enters Play Mode.
- `Capture Planning Prototype Preview` runs the validation harness and captures
  a preview after the checks pass.

Prototype data is created when Play Mode starts. It is not saved to project
assets yet, so stopping Play Mode resets the current party, inventory, gold,
week, and character resources.

## Current playable scope

- The lodge contains Party Management, Shop, Smith, and Journey screens.
- The party occupies at most ten formation rows. Characters use two, three, or
  four rows and can be reordered by drag and drop.
- The shared backpack is a contiguous 6-by-4 grid. Items can span one, two, or
  three horizontal cells and retain that footprint when equipped, moved,
  bought, sold, or returned from a reserve character.
- Equipment moves are atomic and respect helmet, armor, hand, and trinket tag
  rules. Derived stats and status icons update immediately.
- Every character owns a spellbook containing skills. Starting spellbooks use
  ten common skills and one uncommon skill. Active skills cycle through draw
  and discard piles during automatic combat.
- The first journey is an automatic battle with formation-row targeting,
  item/skill timers, guard, damage animation, enemy fall/reflow animation,
  pause, battle history, and a result summary.
- Hero HP, MP, and SP persist after a journey. A battle has no artificial time
  limit and ends only when one side has no living combatants.

## Project map

| Location | Responsibility |
| --- | --- |
| `Scenes` | Playable scene entry points. |
| `Resources/Art` | Equinox portraits, item art, skill art, UI art, and status art loaded at runtime. |
| `Resources/CharacterUI` | Shared hero/enemy layouts, item-slot prefabs, bars, fonts, and layout art. |
| `Scripts/Planning/PlanningData.cs` | Domain definitions, runtime character/inventory state, and the code-authored content catalog. |
| `Scripts/Planning/JourneyCombat.cs` | Automatic-combat state, targeting, skill cycling, damage, guard, and combat events. |
| `Scripts/Planning/PlanningPrototypeController.cs` | Scene/UI orchestration. Feature regions make this runtime-built prototype view easy to navigate. |
| `Scripts/Planning/PlanningItemSlotView.cs` | Item inspection, drag/drop, footprint presentation, and slot input. |
| `Scripts/Planning/PlanningSkillView.cs` | Read-only combat skill inspection. |
| `Scripts/Planning/PlanningResourcePaths.cs` | Canonical `Resources.Load` paths for shared prefabs and assets. |
| `Scripts/PrefabContracts` | Small components serialized by the shared prefabs. |
| `Scripts/Editor` | Project Overview, menu commands, automatic art import settings, and validation. |

Runtime and editor code compile in separate `Equinox.Runtime` and
`Equinox.Editor` assemblies. This keeps editor-only APIs out of builds and makes
dependency errors easier to locate.

## Terminology

- A **spellbook** is the character-owned collection and its draw/discard state.
- A **skill** is an individual entry used from a spellbook. The parchment card
  is only its visual presentation.
- An **item footprint** is the number of adjacent horizontal cells occupied by
  an item.
- A **formation size** is the number of the ten combat rows occupied by a
  character.

## Working agreements

- Keep `.meta` files with their assets. Unity GUIDs are the reference system.
- Put new current item art in `Resources/Art/Items/Catalog` and skill art in
  `Resources/Art/Skills`.
- Add or change content definitions in `PlanningCatalog`; placing a PNG in a
  folder alone does not create gameplay content.
- Keep `Resources.Load` paths centralized in `PlanningResourcePaths` when they
  describe shared prefabs or cross-feature assets.
- Treat names inside the character prefab hierarchy as binding contracts.
  Consult the programmer and artist guides before restructuring a prefab.
- Run `Equinox > Capture Planning Prototype Preview` after inventory, combat,
  skill, or prefab changes.

See `Documentation/ARTIST_GUIDE.md` and
`Documentation/PROGRAMMER_GUIDE.md` for the detailed workflows.
