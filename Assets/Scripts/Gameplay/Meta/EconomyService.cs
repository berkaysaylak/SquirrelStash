using System.Collections.Generic;
using SquirrelStash.Core.Data;
using SquirrelStash.Core.Events;
using SquirrelStash.Core.Services;

namespace SquirrelStash.Gameplay
{
    public sealed class Booster
    {
        public readonly string Id;
        public readonly int Price;
        public Booster(string id, int price)
        {
            Id = id;
            Price = price;
        }
    }

    public sealed class Reward
    {
        public readonly string Id;
        public readonly int Amount;
        public Reward(string id, int amount)
        {
            Id = id;
            Amount = amount;
        }
    }

    // Altin palamut, boost envanteri ve level sonuclari. Her yazma atomik kayda gider.
    public sealed partial class EconomyService
    {
        public static readonly Booster[] Boosters =
        {
            new Booster("Hammer", 60), new Booster("ArrowRow", 80),
            new Booster("ArrowColumn", 80), new Booster("Wind", 50)
        };

        // Cark dilimleri, saat yonunde.
        public static readonly Reward[] Wheel =
        {
            new Reward("Coin", 20), new Reward("Hammer", 1), new Reward("Coin", 50), new Reward("ArrowRow", 1),
            new Reward("Coin", 30), new Reward("Wind", 1), new Reward("Coin", 100), new Reward("ArrowColumn", 1)
        };

        private const int CoinsPerStar = 20;
        private readonly ISaveService _save;

        public SaveData Data { get; private set; }

        public EconomyService(ISaveService save)
        {
            _save = save;
            Data = save.Load();
            if (Data.starterGranted) return;
            Change(data =>
            {
                data.starterGranted = true;
                data.goldAcorns += 100;
                foreach (var booster in Boosters) Add(data, booster.Id, 3);
            });
        }

        public int Count(string id)
        {
            var entry = Data.inventory.Find(e => e.id == id);
            return entry == null ? 0 : entry.count;
        }

        public int Stars(int levelId)
        {
            var result = Data.levelResults.Find(r => r.levelId == levelId);
            return result == null ? 0 : result.stars;
        }

        private static string Today => System.DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        // Gecmis bir gune alinan saat ikinci cevirme hakki vermez.
        public bool CanSpin => string.CompareOrdinal(Today, Data.lastSpinDay) > 0;

        public bool TrySpin(int index)
        {
            if (!CanSpin) return false;
            var reward = Wheel[index];
            Change(data =>
            {
                data.lastSpinDay = Today;
                if (reward.Id == "Coin") data.goldAcorns += reward.Amount;
                else Add(data, reward.Id, reward.Amount);
            });
            return true;
        }

        public void MarkPrologueSeen() => Change(data => data.prologueSeen = true);

        // Egitim yalnizca sonraki leveli acar.
        public void CompleteTutorial(int levelId) =>
            Change(data => data.highestCompletedLevel = System.Math.Max(data.highestCompletedLevel, levelId));

        public bool TryBuy(Booster booster)
        {
            if (Data.goldAcorns < booster.Price) return false;
            Change(data =>
            {
                data.goldAcorns -= booster.Price;
                Add(data, booster.Id, 1);
            });
            return true;
        }

        public bool TryUse(string id)
        {
            if (Count(id) <= 0) return false;
            Change(data => Add(data, id, -1));
            return true;
        }

        // Kazanilan altini dondurur; tekrar oynamada yalnizca yeni yildizlar odenir.
        public int CompleteLevel(int levelId, int stars, int score, int treeReward)
        {
            var coins = 0;
            Change(data =>
            {
                var result = data.levelResults.Find(r => r.levelId == levelId);
                if (result == null)
                {
                    result = new LevelResult { levelId = levelId };
                    data.levelResults.Add(result);
                    coins += CoinsPerStar;
                }
                if (stars > result.stars) coins += (stars - result.stars) * CoinsPerStar;
                result.stars = System.Math.Max(result.stars, stars);
                result.score = System.Math.Max(result.score, score);
                if (levelId > data.highestCompletedLevel)
                {
                    data.highestCompletedLevel = levelId;
                    data.treeGrowth += treeReward;
                }
                data.goldAcorns += coins;
            });
            return coins;
        }

        private void Change(System.Action<SaveData> change)
        {
            var data = _save.Load();
            change(data);
            _save.Save(data);
            Data = data;
        }

        private static void Add(SaveData data, string id, int amount)
        {
            var entry = data.inventory.Find(e => e.id == id);
            if (entry == null) data.inventory.Add(entry = new InventoryEntry { id = id });
            entry.count += amount;
        }
    }

    public sealed class ScoreController
    {
        public int Points { get; private set; }
        // Sonuc kaydedildikten sonra skor degismez.
        public bool Frozen { get; set; }

        public ScoreController(EventAggregator events)
        {
            events.Subscribe<MatchResolvedEvent>(e => Points += Frozen ? 0 : e.Count * 10 + System.Math.Max(0, e.Count - 3) * 20);
            events.Subscribe<ItemsClearedEvent>(e => Points += Frozen ? 0 : e.Count * 10);
            events.Subscribe<BlockerBrokenEvent>(_ => Points += Frozen ? 0 : 50);
        }

        public void AddMoveBonus(int movesLeft) => Points += movesLeft * 100;

        // Kalan hamle orani yildizi belirler.
        public static int Stars(int movesLeft, int moveLimit)
        {
            var ratio = movesLeft / (float)moveLimit;
            return ratio >= 0.35f ? 3 : ratio >= 0.15f ? 2 : 1;
        }
    }
}
