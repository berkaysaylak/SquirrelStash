namespace SquirrelStash.Core.Data
{
    public static class ItemDatabase
    {
        public static readonly string[] Matchables = { "Mushroom", "Leaf", "Acorn" };
        public static readonly string[] Blockers = { "HardRock", "Stump" };
        // Parcayi saran (Ice, Bound) ya da zemindeki (Mud) katmanli engeller.
        public static readonly string[] Overlays = { "Ice", "Bound", "Mud" };
        public static readonly string[] StoryDrops = { "SeedCapsule", "WaterDrop", "SunShard" };

        public static bool IsMatchable(string id) => System.Array.IndexOf(Matchables, id) >= 0;
        public static bool IsBlocker(string id) => System.Array.IndexOf(Blockers, id) >= 0;
        public static bool IsStoryDrop(string id) => System.Array.IndexOf(StoryDrops, id) >= 0;
        public static bool IsOverlay(string id) => System.Array.IndexOf(Overlays, id) >= 0;
        public static bool Exists(string id) => IsOverlay(id) || IsMatchable(id) || IsBlocker(id) || IsStoryDrop(id);
    }
}
