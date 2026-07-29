#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Equinox.Planning.Editor
{
    /// <summary>
    /// Read-only catalog and asset browser for programmers and artists.
    /// Runtime content is currently code-authored, so this window provides one
    /// discoverable place to inspect the resolved definitions and source art.
    /// </summary>
    public sealed class EquinoxProjectOverviewWindow : EditorWindow
    {
        private const string ReadmePath = "Assets/Equinox/README.md";
        private const string ArtistGuidePath =
            "Assets/Equinox/Documentation/ARTIST_GUIDE.md";
        private const string ProgrammerGuidePath =
            "Assets/Equinox/Documentation/PROGRAMMER_GUIDE.md";

        private Vector2 _scroll;
        private List<CharacterState> _heroes;
        private List<CharacterState> _enemies;
        private List<ItemInstance> _items;
        private readonly Dictionary<string, bool> _foldouts =
            new Dictionary<string, bool>();

        [MenuItem("Equinox/Project Overview", priority = 0)]
        public static void ShowWindow()
        {
            EquinoxProjectOverviewWindow window =
                GetWindow<EquinoxProjectOverviewWindow>();
            window.titleContent = new GUIContent("Equinox Overview");
            window.minSize = new Vector2(620f, 520f);
            window.Show();
        }

        private void OnEnable()
        {
            ReloadCatalog();
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField(
                "EQUINOX PROJECT OVERVIEW",
                EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Read-only view of the runtime catalog and the source assets " +
                "that feed the planning prototype.",
                MessageType.Info);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Open Prototype"))
                    PlanningPrototypeEditorMenu.OpenPlanningPrototype();
                if (GUILayout.Button("Play Prototype"))
                    PlanningPrototypeEditorMenu.PlayPlanningPrototype();
                if (GUILayout.Button("Reload Catalog"))
                    ReloadCatalog();
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                DrawAssetButton("README", ReadmePath);
                DrawAssetButton("Artist Guide", ArtistGuidePath);
                DrawAssetButton("Programmer Guide", ProgrammerGuidePath);
            }

            EditorGUILayout.Space(8f);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            DrawPrefabSection();
            DrawCharacterSection("HEROES", _heroes);
            DrawCharacterSection("FIRST JOURNEY ENEMIES", _enemies);
            DrawItemSection();
            EditorGUILayout.EndScrollView();
        }

        private void ReloadCatalog()
        {
            _heroes = PlanningCatalog.CreateCharacters();
            _enemies = PlanningCatalog.CreateFirstJourneyEnemies();
            _items = PlanningCatalog.CreateItems();
            Repaint();
        }

        private void DrawPrefabSection()
        {
            bool open = Foldout("prefabs", "CHARACTER PREFABS");
            if (!open)
                return;

            using (new EditorGUI.IndentLevelScope())
            {
                for (int size = 2; size <= 4; size++)
                {
                    DrawResourceObject(
                        $"Hero size {size}",
                        PlanningResourcePaths.CharacterPrefab(false, size),
                        typeof(GameObject));
                    DrawResourceObject(
                        $"Enemy size {size}",
                        PlanningResourcePaths.CharacterPrefab(true, size),
                        typeof(GameObject));
                }

                DrawResourceObject(
                    "Backpack slot",
                    PlanningResourcePaths.BackpackSlotPrefab,
                    typeof(GameObject));
            }
        }

        private void DrawCharacterSection(
            string heading,
            IReadOnlyList<CharacterState> characters)
        {
            bool open = Foldout(heading, heading);
            if (!open || characters == null)
                return;

            foreach (CharacterState character in characters)
                DrawCharacter(character);
        }

        private void DrawCharacter(CharacterState character)
        {
            if (character?.Definition == null)
                return;

            CharacterDefinition definition = character.Definition;
            string key = $"character:{definition.Id}";
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                bool open = Foldout(
                    key,
                    $"{definition.Name}  •  {definition.Role}  •  " +
                    $"size {definition.FormationSize}");
                if (!open)
                    return;

                using (new EditorGUILayout.HorizontalScope())
                {
                    DrawReadOnlyObject(
                        LoadSprite(definition.PortraitResource),
                        84f,
                        84f);
                    using (new EditorGUILayout.VerticalScope())
                    {
                        CharacterDerivedStats stats =
                            character.GetDerivedStats();
                        EditorGUILayout.LabelField(
                            $"HP {stats.MaxHealth}   MP {stats.MaxMana}   " +
                            $"SP {stats.MaxStamina}");
                        EditorGUILayout.LabelField(
                            $"STR {stats.Strength}   AGI {stats.Agility}   " +
                            $"INT {stats.Intelligence}");
                        EditorGUILayout.LabelField(
                            "Portrait resource",
                            definition.PortraitResource);
                        EditorGUILayout.LabelField(
                            "Equipment slots",
                            "2 hands, " +
                            $"{definition.TrinketSlots} trinkets");
                    }
                }

                EditorGUILayout.LabelField(
                    $"Starting skills ({character.Spellbook.Count})",
                    EditorStyles.boldLabel);
                HashSet<string> shownSkills = new HashSet<string>();
                foreach (SkillDefinition skill in character.Spellbook)
                {
                    if (skill != null && shownSkills.Add(skill.Id))
                        DrawSkill(skill);
                }
            }
        }

        private static void DrawSkill(SkillDefinition skill)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                DrawReadOnlyObject(
                    LoadSprite(skill.IconResource),
                    48f,
                    48f);
                using (new EditorGUILayout.VerticalScope())
                {
                    EditorGUILayout.LabelField(
                        $"{skill.Name}  •  {skill.Rarity}  •  " +
                        $"{skill.Seconds:0.#} seconds",
                        EditorStyles.boldLabel);
                    EditorGUILayout.LabelField(
                        skill.Effect,
                        EditorStyles.wordWrappedLabel);
                    EditorGUILayout.LabelField(
                        $"Cost: {skill.ManaCost} MP / " +
                        $"{skill.StaminaCost} SP");
                }
            }
        }

        private void DrawItemSection()
        {
            bool open = Foldout("items", "ITEM CATALOG");
            if (!open || _items == null)
                return;

            foreach (ItemInstance instance in _items)
            {
                ItemDefinition item = instance?.Definition;
                if (item == null)
                    continue;

                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                using (new EditorGUILayout.HorizontalScope())
                {
                    DrawReadOnlyObject(
                        LoadSprite(item.IconResource),
                        64f,
                        64f);
                    using (new EditorGUILayout.VerticalScope())
                    {
                        EditorGUILayout.LabelField(
                            $"{item.Name}  •  {item.Rarity}  •  " +
                            $"{item.SlotWidth} horizontal " +
                            (item.SlotWidth == 1 ? "slot" : "slots"),
                            EditorStyles.boldLabel);
                        EditorGUILayout.LabelField(
                            "Tags",
                            string.Join(", ", item.Tags));
                        EditorGUILayout.LabelField(
                            "Resource",
                            item.IconResource);
                        if (item.Usable != null)
                        {
                            EditorGUILayout.LabelField(
                                "Usable",
                                item.Usable.Description);
                        }
                        if (item.Active != null)
                        {
                            EditorGUILayout.LabelField(
                                "Active",
                                item.Active.Description);
                        }
                        if (item.Passive != null)
                        {
                            EditorGUILayout.LabelField(
                                "Passive",
                                item.Passive.Description);
                        }
                    }
                }
            }
        }

        private bool Foldout(string key, string label)
        {
            _foldouts.TryGetValue(key, out bool open);
            open = EditorGUILayout.Foldout(
                open,
                label,
                true,
                EditorStyles.foldoutHeader);
            _foldouts[key] = open;
            return open;
        }

        private static void DrawResourceObject(
            string label,
            string resourcePath,
            System.Type type)
        {
            Object asset = Resources.Load(resourcePath, type);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PrefixLabel(label);
                using (new EditorGUI.DisabledScope(true))
                {
                    EditorGUILayout.ObjectField(
                        asset,
                        type,
                        false);
                }
            }
            EditorGUILayout.LabelField(
                GUIContent.none,
                new GUIContent(resourcePath),
                EditorStyles.miniLabel);
        }

        private static void DrawReadOnlyObject(
            Object asset,
            float width,
            float height)
        {
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.ObjectField(
                    asset,
                    typeof(Object),
                    false,
                    GUILayout.Width(width),
                    GUILayout.Height(height));
            }
        }

        private static Sprite LoadSprite(string resourcePath)
        {
            Sprite sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite != null)
                return sprite;

            Sprite[] sprites = Resources.LoadAll<Sprite>(resourcePath);
            return sprites != null && sprites.Length > 0
                ? sprites[0]
                : null;
        }

        private static void DrawAssetButton(string label, string assetPath)
        {
            if (!GUILayout.Button(label))
                return;

            Object asset = AssetDatabase.LoadMainAssetAtPath(assetPath);
            if (asset != null)
                AssetDatabase.OpenAsset(asset);
            else
                Debug.LogWarning($"[Equinox] Missing documentation: {assetPath}");
        }
    }
}
#endif
