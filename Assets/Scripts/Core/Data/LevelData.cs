using System;
using System.Collections.Generic;

namespace SquirrelStash.Core.Data
{
    [Serializable]
    public sealed class LevelData
    {
        public int levelId;
        public string season;
        public string levelType;
        public string storyKey;
        // Bos degilse egitim leveli: odul ve hamle siniri yoktur.
        public string tutorial;
        public string hintKey;
        public int moveLimit;
        // 0-1: yeni dusen parcanin bedava eslesme yapmasina izin verme olasiligi.
        public float refillLuck;
        public ExtraMovesConfig extraMovesConfig;
        public EvolutionConfig evolutionRules;
        public List<GoalData> goals;
        public List<BoardItemData> boardItems;
        public TreeReward treeReward;
    }

    [Serializable]
    public sealed class ExtraMovesConfig
    {
        public int amount;
        public bool adEnabled;
        public string iapSku;
        public int coinCost;
    }

    [Serializable]
    public sealed class GoalData
    {
        public string type;
        public string itemId;
        public int count;
    }

    [Serializable]
    public sealed class BoardItemData
    {
        public string itemId;
        public int count;
        public int hp;
    }

    [Serializable]
    public sealed class TreeReward
    {
        public string growthType;
        public int amount;
    }
}
