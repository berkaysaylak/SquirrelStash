using System;
using System.Collections.Generic;

namespace SquirrelStash.Core.Data
{
    [Serializable]
    public sealed class SaveData
    {
        public int version = 1;
        public int highestCompletedLevel;
        public int treeGrowth;
        public int goldAcorns;
        public bool starterGranted;
        public bool prologueSeen;
        public string loginDay = "";
        public int loginStreak;
        public int chestsOpened;
        public int scenesSeen;
        public string questDay = "";
        public int[] questProgress = new int[3];
        public bool[] questClaimed = new bool[3];
        public string lastSpinDay = "";
        public List<LevelResult> levelResults = new List<LevelResult>();
        public List<InventoryEntry> inventory = new List<InventoryEntry>();
        public List<string> grantedTransactionIds = new List<string>();
        public SettingsData settings = new SettingsData();
    }

    [Serializable]
    public sealed class InventoryEntry
    {
        public string id;
        public int count;
    }

    [Serializable]
    public sealed class LevelResult
    {
        public int levelId;
        public int stars;
        public int score;
    }

    [Serializable]
    public sealed class SettingsData
    {
        public float masterVolume = 1f;
        public float sfxVolume = 1f;
        public float bgmVolume = 0.7f;
        // Bos ise cihaz dili kullanilir.
        public string language = "";
    }
}
