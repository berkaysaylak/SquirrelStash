using UnityEngine;

namespace SquirrelStash.Gameplay
{
    // Giris odulu, gorevler, sandik ve level icindeki canli Findik.
    public sealed partial class GameHud
    {
        private bool Quests { get; set; }

        private Booster _chestPrize;
        private string _say;
        private float _saidAt = -10f;
        private bool _wasWorried;

        private static Rect QuestButton => new Rect(304, 172, 88, 48);
        private static Rect ChestButton => new Rect(8, 172, 88, 48);

        private void DrawRewardButtons()
        {
            var economy = _game.Economy;
            if (Ui.Button(QuestButton, T("quests"), Ui.Orange, 14)) Quests = true;
            var claimable = false;
            for (var i = 0; i < EconomyService.QuestTargets.Length; i++)
                claimable |= !economy.QuestClaimed(i) && economy.QuestProgress(i) >= EconomyService.QuestTargets[i];
            if (claimable) Badge(new Vector2(390, 176));

            var ready = economy.ChestsReady > 0;
            var label = ready ? T("chest_open") : "★ " + economy.TotalStars % EconomyService.StarsPerChest + "/" + EconomyService.StarsPerChest;
            if (Ui.Button(ChestButton, label, ready ? Ui.Green : Ui.Wood, 14) && ready)
                StartChest();
            if (ready) Badge(new Vector2(94, 176));
        }

        private static void Badge(Vector2 at)
        {
            Ui.Card(new Rect(at.x - 13, at.y - 13, 26, 26), Ui.Green, 13);
            Ui.Label(new Rect(at.x - 13, at.y - 13, 26, 26), "!", 16, Color.white, true);
        }

        private void DrawLogin()
        {
            var day = _game.Economy.NextStreakDay;
            DrawWindow(360, T("login_title"), out var top);
            for (var d = 1; d <= 7; d++)
            {
                var x = d <= 4 ? 52 + (d - 1) * 76 : 90 + (d - 5) * 76;
                var card = new Rect(x, top + (d <= 4 ? 46 : 130), 68, 76);
                Ui.Card(card, d == day ? Ui.Orange : d < day ? Ui.Green : Ui.Paper, 16);
                Ui.Label(new Rect(card.x, card.y + 4, 68, 18), T("day", d), 11, Ui.Ink);
                Ui.Icon(new Rect(card.x + 16, card.y + 22, 36, 36), _icons.Get(d == 7 ? "Hammer" : "Coin"));
                Ui.Label(new Rect(card.x, card.y + 54, 68, 18), EconomyService.LoginCoins(d).ToString(), 12, Ui.Ink);
            }
            if (Ui.Button(new Rect(90, top + 250, 220, 56), T("claim"), Ui.Green, 24))
            {
                _game.Economy.ClaimLogin();
                _game.Audio.PlayPurchase();
            }
        }

        private void DrawQuests()
        {
            DrawWindow(390, T("quests"), out var top);
            var economy = _game.Economy;
            for (var i = 0; i < EconomyService.QuestTargets.Length; i++)
            {
                var row = new Rect(46, top + 48 + i * 90, 308, 80);
                var target = EconomyService.QuestTargets[i];
                var progress = Mathf.Min(economy.QuestProgress(i), target);
                Ui.Card(row, Ui.Paper, 18);
                Ui.Label(new Rect(row.x + 8, row.y + 6, 196, 40), T("quest_" + i, target), 13, Ui.Ink);
                Ui.Panel(new Rect(row.x + 14, row.y + 52, 180, 14), Ui.Gray, 7);
                if (progress > 0) Ui.Panel(new Rect(row.x + 14, row.y + 52, Mathf.Max(14, 180f * progress / target), 14), Ui.Green, 7);
                var button = new Rect(row.x + 212, row.y + 18, 86, 44);
                if (economy.QuestClaimed(i)) Ui.Label(button, "✓", 30, Ui.Green, true);
                else if (progress < target) Ui.Label(button, progress + "/" + target, 15, Ui.Ink);
                else if (Ui.Button(button, "+" + EconomyService.QuestReward, Ui.Green)) economy.ClaimQuest(i);
            }
            if (Ui.Button(new Rect(110, top + 328, 180, 42), T("close"), Ui.Wood)) Quests = false;
        }

        // Findik eslesmelere sevinir, hamle azalinca endiselenir.
        private void DrawBuddy()
        {
            var worried = _game.Tutorial == null && _game.Moves.Remaining <= 5 && _game.State == GameState.Playing;
            var evolved = Time.time - _game.EvolutionTime < 1.7f;
            var combo = _game.Turns.Chain > 1 && _game.Turns.IsBusy;
            var happy = combo || evolved || _game.State == GameState.Won;

            if (worried && !_wasWorried) Say(T("buddy_worried"));
            else if (happy && Time.time - _saidAt > 3f) Say(T(_game.State == GameState.Won ? "buddy_win" : "buddy_happy"));
            _wasWorried = worried;

            var time = Time.unscaledTime;
            var hop = happy ? Mathf.Abs(Mathf.Sin(time * 9f)) * -12f : Mathf.Sin(time * 2f) * 2f;
            var shake = worried ? Mathf.Sin(time * 22f) * 2f : 0f;
            Ui.Icon(new Rect(284 + shake, 30 + hop, 72, 72), _icons.Get("Squirrel"));
            if (worried) Ui.Icon(new Rect(340, 34 + Mathf.PingPong(time * 12f, 8f), 22, 22), _icons.Get("WaterDrop"));

            if (_game.Tutorial != null || Time.time - _saidAt > 1.8f) return;
            var bubble = new Rect(236, 112, 156, 34);
            Ui.Card(bubble, Color.white, 16);
            Ui.Label(bubble, _say, 12, Ui.Ink);
        }

        private void Say(string text)
        {
            _say = text;
            _saidAt = Time.time;
        }
    }
}
