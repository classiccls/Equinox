# Equinox planning prototype

Open `Assets/Equinox/Scenes/PlanningPrototype.unity`, then enter Play Mode.
You can also use `Equinox > Play Planning Prototype` from Unity's top menu.

## Current interactions

- The lodge contains Party Management, Shop, Smith, and Journey screens.
- Party Management uses a 10-space formation. Heroes are added, removed, and
  reordered by dragging their portrait cards.
- Player characters stay on the left during management and combat. Enemies use
  Narvia's mirrored character layouts on the right during combat.
- The backpack remains available from the lower-right resource strip.
- Week 1 and 100 gold are the starting resources. Completed journeys advance the
  week, and victories award gold.
- Equipped items can be moved between compatible character slots and the shared
  backpack. Items in the backpack can be sold for half their listed value.
- Equipment is locked during combat, while the backpack remains inspectable.
- Character HP, MP, SP, and statistics update immediately after every equipment
  move. Increasing maximum HP does not heal current HP.
- Combat is automatic and has no time cap. Current hero HP, MP, and SP persist
  after the journey.

## Item system

- Items occupy one, two, or three adjacent horizontal cells.
- Every item is presented on a continuous footprint-sized base with a border.
  All current items use the Common gray treatment. The rarity palette is already
  prepared for Rare blue, Epic purple, and Legendary gold backgrounds.
- The backpack is a contiguous 6-by-4 grid. Multi-cell items cannot wrap to the
  next row or overlap another item.
- Multi-slot equipment follows the same rule. Longinus's six trinket slots are
  treated as two separate rows of three, so an item can never expand across both
  rows when dropped on an edge slot.
- A move or swap is atomic: it succeeds only if the complete footprint of both
  items fits, otherwise the inventory is restored unchanged.
- Helmet slots accept the `Helmet` tag.
- Armor slots accept the `Armor` tag.
- Hand slots accept any item except `Helmet` or `Armor`.
- Trinket slots accept the `Trinket` tag.
- Tooltips display an item's footprint, tags, usable effect, active effect,
  passive effect, and value.

The current item catalog is:

- Wooden Sword: 1 cell; deals 6 damage every 6 seconds.
- Short Sword: 1 cell; deals 10 damage every 8 seconds.
- Two-Handed Axe: 2 cells; deals 15 damage every 7 seconds.
- Sharpening Stone: 2 cells; every fourth weapon hit deals 50% more damage.
- Heavy Gloves: 1 cell; adds 2 damage to every hit.
- Light Armor: 1 cell; reduces incoming damage by 3, to a minimum of 1.
- Light Helmet: 1 cell; increases maximum HP by 10.
- Strength Gem: 1 cell; increases strength by 3.

Timed usable items show their cooldown fill during combat. Sharpening Stone shows
both a `0/4` through `3/4` counter and matching fill progress. Enemies currently
equip only weapons from this same catalog.

## Prototype scope

The visible spellbook and black card slots remain part of Narvia's copied
character layout, but deck and card behavior is intentionally deferred.

`Equinox > Capture Planning Prototype Preview` runs inventory drag checks before
saving a screenshot. The editor validation also checks multi-cell footprints,
tag restrictions, passive stat changes, enemy loadouts, usable cooldowns, and the
Sharpening Stone's fourth-hit bonus.
