using System.Globalization;
using SquirrelStash.Core.Data;

namespace SquirrelStash.Gameplay
{
    // Ust uste giris odulu, yildiz sandigi ve gunluk gorevler.
    public sealed partial class EconomyService
    {
        public const int StarsPerChest = 15;
        public const int QuestReward = 60;
        public static readonly int[] QuestTargets = { 100, 5, 2 }; // parca, bomba, level

        private static string Day(System.DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        public int TotalStars
        {
            get
            {
                var total = 0;
                foreach (var result in Data.levelResults) total += result.stars;
                return total;
            }
        }

        public bool CanClaimLogin => string.CompareOrdinal(Day(System.DateTime.Now), Data.loginDay) > 0;

        // Bir gun bile atlanirsa seri basa doner; 7. gunden sonra yeni hafta baslar.
        public int NextStreakDay =>
            Data.loginDay == Day(System.DateTime.Now.AddDays(-1)) ? Data.loginStreak % 7 + 1 : 1;

        public static int LoginCoins(int day) => 20 + day * 10;

        public void ClaimLogin()
        {
            if (!CanClaimLogin) return;
            var day = NextStreakDay;
            Change(data =>
            {
                data.loginDay = Day(System.DateTime.Now);
                data.loginStreak = day;
                data.goldAcorns += LoginCoins(day);
                if (day == 7)
                    foreach (var booster in Boosters) Add(data, booster.Id, 1);
            });
        }

        public int ChestsReady => TotalStars / StarsPerChest - Data.chestsOpened;

        public Booster OpenChest()
        {
            if (ChestsReady <= 0) return null;
            var booster = Boosters[Data.chestsOpened % Boosters.Length];
            Change(data =>
            {
                data.chestsOpened++;
                data.goldAcorns += 100;
                Add(data, booster.Id, 1);
            });
            return booster;
        }

        public int QuestProgress(int index) => Data.questDay == Day(System.DateTime.Now) ? Data.questProgress[index] : 0;

        public bool QuestClaimed(int index) => Data.questDay == Day(System.DateTime.Now) && Data.questClaimed[index];

        public void AddQuestProgress(int pieces, int bombs, int wins)
        {
            if (pieces + bombs + wins == 0) return;
            Change(data =>
            {
                RollQuestDay(data);
                data.questProgress[0] += pieces;
                data.questProgress[1] += bombs;
                data.questProgress[2] += wins;
            });
        }

        public void ClaimQuest(int index)
        {
            if (QuestClaimed(index) || QuestProgress(index) < QuestTargets[index]) return;
            Change(data =>
            {
                data.questClaimed[index] = true;
                data.goldAcorns += QuestReward;
            });
        }

        public static readonly int[] DecorationPrices = { 200, 150, 180, 100 };

        public int DecorationMask
        {
            get
            {
                var mask = 0;
                for (var i = 0; i < DecorationPrices.Length; i++)
                    if (Count("Deco_" + i) > 0) mask |= 1 << i;
                return mask;
            }
        }

        public bool TryDecorate(int index)
        {
            if (Count("Deco_" + index) > 0 || Data.goldAcorns < DecorationPrices[index]) return false;
            Change(data =>
            {
                data.goldAcorns -= DecorationPrices[index];
                Add(data, "Deco_" + index, 1);
            });
            return true;
        }

        public void MarkScene() => Change(data => data.scenesSeen++);

        private static void RollQuestDay(SaveData data)
        {
            var today = Day(System.DateTime.Now);
            if (data.questDay == today) return;
            data.questDay = today;
            data.questProgress = new int[3];
            data.questClaimed = new bool[3];
        }
    }
}
