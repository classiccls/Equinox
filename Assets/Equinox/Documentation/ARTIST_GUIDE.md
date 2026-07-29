# Equinox artist guide

## Finding current content

Open `Equinox > Project Overview` in Unity. It shows every current hero, first
journey enemy, item, and unique starting skill with its resolved source image.
The view is read-only: selecting an object field pings the real asset without
risking runtime data.

Current art has one home per purpose:

| Art | Folder |
| --- | --- |
| Character portraits | `Resources/Art/Portraits` |
| Item illustrations | `Resources/Art/Items/Catalog` |
| Skill illustrations | `Resources/Art/Skills` |
| Backpack, tome, and generic UI art | `Resources/Art/UI` |
| Status/passive art | `Resources/Art/Passives` |
| Reusable character layouts and slot prefabs | `Resources/CharacterUI` |

`Resources/CharacterUI/TMP` contains the local font and shader files required by
the shared prefabs. Do not remove the include file or move this group without
updating and testing the font materials.

## Adding or replacing item and skill art

1. Use a transparent PNG with the subject centered and readable at small size.
2. Do not paint a rarity frame or gray item base into the illustration. The UI
   creates the footprint-sized background, border, cooldown, and rarity color.
3. Put item files in `Resources/Art/Items/Catalog` and skill files in
   `Resources/Art/Skills`.
4. Keep filenames stable once code references them. A programmer must add or
   update the corresponding `PlanningCatalog` definition.
5. Return to Unity and inspect the content in `Equinox > Project Overview`.
6. Play the prototype and check the art in a one-, two-, or three-slot context,
   as appropriate.

The catalog art importer applies Sprite (Single), alpha transparency, no
mipmaps, Clamp wrapping, and Bilinear filtering in both folders. Item icons are
kept uncompressed with a maximum size of 512 so their bold edges remain clean
in small UI slots. Skill illustrations retain compressed texture data and a
maximum size of 2048.

For multi-slot items, compose the illustration for the entire horizontal
footprint. Leave a modest transparent margin so the runtime border and fill
remain legible. The same illustration is used in the backpack, equipment,
shop, tooltip, cooldown indicator, and projectile animation.

Author one-slot item icons at 256 by 256 pixels and two-slot item icons at 512
by 256 pixels. Favor one strong silhouette, dark ink outlines, and broad
cel-shaded value groups over micro-texture that disappears at the final
approximately 90-pixel slot size.

## Portrait workflow

- Portrait images should be authored for their final hero/enemy frame instead
  of relying on runtime stretching.
- Keep the face and important silhouette clear of the nameplate, status icons,
  and resource bars.
- Check both the lodge and combat views. Hero status icons grow from the
  portrait's bottom-right; enemy status icons grow from the bottom-left.
- Check the grayscale/fatigue state and floating damage numbers over the
  portrait.
- A portrait file does not create a character. A programmer must connect it to
  a `CharacterDefinition`.

## Editing character prefabs

The six formation prefabs are in:

- `Resources/CharacterUI/Prefabs/CharacterVariants/CharactersHero`
- `Resources/CharacterUI/Prefabs/CharacterVariants/CharactersEnemy`

Each side has size-two, size-three, and size-four variants. Hero and enemy
layouts are intentionally mirrored.

Several child names are runtime binding points. In particular, preserve
`AvatarImage`, `NameText`, `LevelText`, `StatsText`, `BarHP`, `BarMP`, `BarSP`,
`ItemsCards`, and `CardsDeckImage`. Keep the visible dark skill slots as direct
visual children of `ItemsCards`; a size-two character needs one, size three
needs two, and size four needs three.

Equipment slots also carry serialized slot components. Do not replace those
components or reorder their enum values casually. If hierarchy changes are
necessary, coordinate the matching binding code and run the validation command
before committing.

## Final visual check

- Open the Project Overview and confirm every source art field resolves.
- Inspect every character size on both sides of combat.
- Inspect one-, two-, and three-cell items without clipping.
- Open the backpack and spellbook during combat; their contents must remain
  above cooldown/status fills and below tooltips.
- Run `Equinox > Capture Planning Prototype Preview`.
