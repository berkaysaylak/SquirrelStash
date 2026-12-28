using UnityEngine;

namespace SquirrelStash.Gameplay
{
    // Sandik acilisi, mevsim sahneleri, agac susleri, karga saldirisi ve beyaz parlama.
    public sealed partial class GameHud
    {
        private static readonly int[] SeasonEnds = { 8, 15, 23, 30 };
        private float _chestAt;
        private bool _chestSound;

        private int TreeKey(int act) => act + 4 * _game.Economy.DecorationMask;

        private int SceneDue
        {
            get
            {
                var seen = _game.Economy.Data.scenesSeen;
                return seen < SeasonEnds.Length && _game.Economy.Data.highestCompletedLevel >= SeasonEnds[seen] ? seen : -1;
            }
        }

        private void StartChest()
        {
            _chestPrize = _game.Economy.OpenChest();
            _chestAt = Time.unscaledTime;
            _chestSound = false;
        }

        private void DrawChest()
        {
            var t = Time.unscaledTime - _chestAt;
            var center = new Vector2(200, Ui.Height * 0.5f);
            var opened = t > 1f;

            if (!opened)
            {
                // Giderek siddetlenen sallanma.
                var shake = Mathf.Sin(t * 42f) * t * 12f;
                var size = 190f + t * 40f;
                Ui.Icon(new Rect(center.x - size * 0.5f + shake, center.y - size * 0.5f, size, size), _icons.Get("Chest"));
                return;
            }

            if (!_chestSound)
            {
                _chestSound = true;
                _game.Audio.PlayPurchase();
            }
            var after = t - 1f;
            var length = 250f * Mathf.Min(1f, after * 2.5f);
            for (var i = 0; i < 12; i++)
            {
                Ui.BeginRotation(center, i * 30f + after * 35f);
                Ui.Panel(new Rect(center.x - 13, center.y - 20 - length, 26, length), new Color(1f, 0.9f, 0.4f, 0.28f), 13);
                Ui.EndGroup();
            }
            Ui.Icon(new Rect(center.x - 115, center.y - 90, 230, 230), _icons.Get("ChestOpen"));

            // Altin fiskiyesi.
            for (var i = 0; i < 22; i++)
            {
                var life = after - i * 0.03f;
                if (life < 0f || life > 1.3f) continue;
                var x = center.x + Mathf.Sin(i * 2.6f) * 190f * life;
                var y = center.y - 20f - (360f + i % 5 * 50f) * life + 520f * life * life;
                Ui.Icon(new Rect(x - 18, y - 18, 36, 36), _icons.Get("Coin"));
            }

            var rise = Mathf.Clamp01(after * 1.8f);
            var icon = 120f * (rise + Mathf.Sin(rise * Mathf.PI) * 0.3f);
            Ui.Icon(new Rect(center.x - icon * 0.5f, center.y - 90 - 110 * rise - icon * 0.5f, icon, icon), _icons.Get(_chestPrize.Id));
            Ui.Label(new Rect(50, center.y + 140, 300, 40), "+100  •  +1 " + T("name_" + _chestPrize.Id), 20, Color.white, true);
            if (after < 1f) Ui.Panel(new Rect(-200, 0, 800, Ui.Height), new Color(1f, 1f, 1f, Mathf.Max(0f, 1f - after * 3.5f)), 0);
            if (after > 0.9f && Ui.Button(new Rect(100, center.y + 195, 200, 54), T("claim"), Ui.Green, 24)) _chestPrize = null;
        }

        private void DrawSeasonScene(int index)
        {
            DrawWindow(430, T("scene_title_" + index), out var top);
            var bob = Mathf.Sin(Time.unscaledTime * 3f) * 5f;
            Ui.Icon(new Rect(90, top + 34, 220, 220), _icons.Get("Tree", TreeKey(index)));
            Ui.Icon(new Rect(52, top + 165 + bob, 90, 90), _icons.Get("Squirrel"));
            Ui.Label(new Rect(52, top + 262, 296, 90), T("scene_" + index), 15, Ui.Ink);
            if (Ui.Button(new Rect(100, top + 362, 200, 50), T("next"), Ui.Green, 22)) _game.Economy.MarkScene();
        }

        private void DrawDecorations(float y)
        {
            var economy = _game.Economy;
            for (var i = 0; i < EconomyService.DecorationPrices.Length; i++)
            {
                var card = new Rect(46 + i * 78, y, 74, 78);
                var owned = (economy.DecorationMask & (1 << i)) != 0;
                var price = EconomyService.DecorationPrices[i];
                Ui.Card(card, owned ? Ui.Green : Ui.Paper, 16);
                Ui.Label(new Rect(card.x + 3, card.y + 6, 68, 34), T("deco_" + i), 11, Ui.Ink);
                if (owned) Ui.Label(new Rect(card.x, card.y + 40, 74, 30), "✓", 22, Color.white, true);
                else if (Ui.Button(new Rect(card.x + 8, card.y + 42, 58, 30), price.ToString(), economy.Data.goldAcorns >= price ? Ui.Orange : Ui.Gray, 13)
                    && economy.TryDecorate(i)) _game.Audio.PlayPurchase();
            }
        }

        // Karga ekrani gecer ve bir parcayi baglar.
        private void DrawOverlays()
        {
            if (_game.State == GameState.Menu) return;
            if (_game.Crow != null)
            {
                var age = Time.time - _game.Crow.AttackTime;
                if (age < 1.2f)
                    Ui.Icon(new Rect(-100 + age * 500f, 180 + Mathf.Sin(age * 9f) * 40f, 100, 100), _icons.Get("Crow"));
            }
            var flash = Time.time - _game.FlashTime;
            if (flash < 0.35f) Ui.Panel(new Rect(-200, 0, 800, Ui.Height), new Color(1f, 0.97f, 0.8f, 0.8f * (1f - flash / 0.35f)), 0);
        }
    }
}
