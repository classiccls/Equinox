namespace Equinox.Planning
{
    /// <summary>
    /// Canonical Resources paths used by gameplay and editor tooling.
    /// Keeping them here makes asset moves explicit and searchable.
    /// </summary>
    public static class PlanningResourcePaths
    {
        public const string CharacterUiRoot = "CharacterUI";
        public const string HeroPrefabRoot =
            CharacterUiRoot +
            "/Prefabs/CharacterVariants/CharactersHero/CharacterHero";
        public const string EnemyPrefabRoot =
            CharacterUiRoot +
            "/Prefabs/CharacterVariants/CharactersEnemy/CharacterEnemy";
        public const string BackpackSlotPrefab =
            CharacterUiRoot +
            "/Prefabs/ItemSlots/ItemSlotBackpack Variant";
        public const string AvatarPrefab =
            CharacterUiRoot + "/Prefabs/UI/Avatar";
        public const string ZelaznyKielPortrait =
            "Art/Portraits/ZelaznyKiel";

        public static string CharacterPrefab(bool enemy, int formationSize)
        {
            string root = enemy ? EnemyPrefabRoot : HeroPrefabRoot;
            return $"{root}{formationSize} Variant";
        }
    }
}
