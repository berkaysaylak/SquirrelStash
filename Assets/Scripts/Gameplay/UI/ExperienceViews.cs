using UnityEngine;

namespace SquirrelStash.Gameplay
{
    // Ilk acilis hikayesi, egitim yonlendirmesi ve satin almayi hissettiren magaza.
    public sealed partial class GameHud
    {
        private int _storyPage;
        private float _pageStart;

        private string _bought;
        private float _boughtAt = -10f, _deniedAt = -10f;
        private Vector2 _boughtFrom;

        private void DrawPrologue()
        {
            var height = Ui.Height;
            var night = _storyPage == 1;
            Ui.Panel(new Rect(-200, 0, 800, height), night ? new Color(0.2f, 0.24f, 0.4f) : _storyPage == 3 ? new Color(0.98f, 0.72f, 0.4f) : new Color(0.55f, 0.77f, 0.4f), 0);

            var time = Time.unscaledTime;
            // Yagan yapraklar ya da yagmur.
            for (var i = 0; i < 18; i++)
            {
                var x = (i * 83 % 400) + Mathf.Sin(time + i) * 14f;
                var y = (i * 137 + time * (night ? 300f : 45f)) % height;
                if (night) Ui.Panel(new Rect(x, y, 3, 16), new Color(0.6f, 0.75f, 1f, 0.6f), 1);
                else Ui.Icon(new Rect(x, y, 26, 26), _icons.Get("Flower"), 0.7f);
            }

            var bob = Mathf.Sin(time * (night ? 9f : 2.5f)) * (night ? 3f : 8f);
            var top = height * 0.5f - 270f;
            if (_storyPage == 0)
            {
                Ui.Icon(new Rect(15, top + 20, 200, 200), _icons.Get("Tree", 1));
                Ui.Icon(new Rect(200, top + 120 + bob, 160, 160), _icons.Get("Squirrel"));
            }
            else if (night) Ui.Icon(new Rect(150 + bob, top + 150, 100, 100), _icons.Get("Squirrel"));
            else if (_storyPage == 2)
            {
                Ui.Icon(new Rect(150, top + 160, 130, 130), _icons.Get("Leaf"));
                Ui.Icon(new Rect(60, top + 90 + bob, 150, 150), _icons.Get("Squirrel"));
            }
            else
            {
                Ui.Icon(new Rect(40, top, 320, 320), _icons.Get("Tree", 3), 0.55f);
                Ui.Icon(new Rect(110, top + 110 + bob, 180, 180), _icons.Get("Squirrel"));
            }

            Ui.Card(new Rect(24, top + 320, 352, 160), Ui.Paper, 26);
            var full = T("prologue_" + _storyPage);
            var shown = Mathf.Clamp((int)((time - _pageStart) * 40f), 0, full.Length);
            Ui.Label(new Rect(40, top + 328, 320, 144), full.Substring(0, shown), 17, Ui.Ink);

            var last = _storyPage == 3;
            if (Ui.Button(new Rect(90, top + 495, 220, 56), T(last ? "help" : "next"), last ? Ui.Green : Ui.Orange, last ? 22 : 20))
            {
                // Ilk dokunus yaziyi tamamlar, sonraki sayfayi acar.
                if (shown < full.Length) _pageStart = -100f;
                else if (!last)
                {
                    _storyPage++;
                    _pageStart = time;
                }
                else
                {
                    _game.Economy.MarkPrologueSeen();
                    _game.OpenLevel(1);
                }
            }
        }

        private void DrawTutorialGuide()
        {
            var tutorial = _game.Tutorial;
            var box = new Rect(20, 114, 360, 62);
            Ui.Card(box, Ui.Paper, 20);
            Ui.Label(new Rect(box.x + 10, box.y + 2, box.width - 20, box.height - 4), T(tutorial.TextKey), 14, Ui.Ink);
            if (!tutorial.Ready) return;

            var from = _game.ToVirtual(tutorial.From);
            var to = _game.ToVirtual(tutorial.To);
            var pulse = 1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.12f;
            Ring(from, 27f * pulse);
            if (tutorial.From != tutorial.To) Ring(to, 27f * pulse);
            if (tutorial.Action == TutorialAction.Booster)
                Ring(new Vector2(61, Ui.Height - 51), 46f * pulse);

            // Parmak isareti: takas yonunu gosterir ya da dokunur.
            var t = Mathf.PingPong(Time.unscaledTime * 0.9f, 1f);
            var finger = tutorial.From != tutorial.To ? Vector2.Lerp(from, to, t) : from + Vector2.up * (t * 14f);
            Ui.Card(new Rect(finger.x - 6, finger.y + 6, 30, 30), new Color(1f, 0.85f, 0.7f), 15);
            Ui.Card(new Rect(finger.x + 8, finger.y + 24, 26, 40), new Color(1f, 0.85f, 0.7f), 12);
        }

        private static void Ring(Vector2 center, float radius) => Ui.Ring(center, radius, new Color(1f, 0.95f, 0.2f));

        private void DrawShop()
        {
            DrawWindow(580, T("shop"), out var top);
            var economy = _game.Economy;
            var age = Time.unscaledTime - _boughtAt;
            var shake = Time.unscaledTime - _deniedAt < 0.4f ? Mathf.Sin(Time.unscaledTime * 60f) * 6f : 0f;

            Ui.Card(new Rect(130 + shake, top + 38, 140, 40), shake != 0f ? new Color(1f, 0.6f, 0.55f) : Ui.Paper, 18);
            Ui.Icon(new Rect(136 + shake, top + 40, 36, 36), _icons.Get("Coin"));
            Ui.Label(new Rect(172 + shake, top + 40, 90, 34), economy.Data.goldAcorns.ToString(), 20, Ui.Ink);

            var boosters = EconomyService.Boosters;
            var flyTarget = Vector2.zero;
            for (var i = 0; i < boosters.Length; i++)
            {
                var booster = boosters[i];
                var row = new Rect(46, top + 86 + i * 82, 308, 76);
                Ui.Card(row, Ui.Paper, 18);
                Ui.Icon(new Rect(row.x + 4, row.y + 6, 64, 64), _icons.Get(booster.Id));
                Ui.Label(new Rect(row.x + 68, row.y + 6, 144, 26), T("name_" + booster.Id), 14, Ui.Ink);
                Ui.Label(new Rect(row.x + 68, row.y + 30, 144, 42), T("desc_" + booster.Id), 11, Ui.Wood);
                var button = new Rect(row.x + 214, row.y + 16, 84, 44);
                var affordable = economy.Data.goldAcorns >= booster.Price;
                if (Ui.Button(button, booster.Price.ToString(), affordable ? Ui.Green : Ui.Gray))
                {
                    if (economy.TryBuy(booster))
                    {
                        _bought = booster.Id;
                        _boughtAt = Time.unscaledTime;
                        _boughtFrom = new Vector2(row.x + 36, row.y + 38);
                        _game.Audio.PlayPurchase();
                    }
                    else _deniedAt = Time.unscaledTime;
                }
            }

            // Canta: sahip olunan adetler.
            Ui.Label(new Rect(50, top + 416, 300, 24), T(shake != 0f ? "no_coins" : "bag"), 15, Ui.Ink);
            for (var i = 0; i < boosters.Length; i++)
            {
                var id = boosters[i].Id;
                var landed = id == _bought && age > 0.55f && age < 0.95f;
                var grow = landed ? Mathf.Sin((age - 0.55f) / 0.4f * Mathf.PI) * 9f : 0f;
                var slot = new Rect(54 + i * 76 - grow, top + 442 - grow, 68 + grow * 2, 68 + grow * 2);
                Ui.Card(slot, landed ? Ui.Green : Ui.Wood, 16);
                Ui.Icon(new Rect(slot.x + 6, slot.y + 4, slot.width - 12, slot.height - 12), _icons.Get(id));
                // Ucan parca cantaya varana kadar adet eski gorunur.
                var count = economy.Count(id) - (id == _bought && age < 0.55f ? 1 : 0);
                Ui.Card(new Rect(slot.xMax - 26, slot.yMax - 24, 30, 26), Ui.Orange, 13);
                Ui.Label(new Rect(slot.xMax - 26, slot.yMax - 24, 30, 26), count.ToString(), 14, Color.white, true);
                if (id == _bought) flyTarget = new Vector2(54 + i * 76 + 34, top + 476);
            }

            if (_bought != null && age < 0.55f)
            {
                var t = age / 0.55f;
                var at = Vector2.Lerp(_boughtFrom, flyTarget, t * t) + Vector2.up * (-Mathf.Sin(t * Mathf.PI) * 70f);
                var size = 64f + Mathf.Sin(t * Mathf.PI) * 40f;
                Ui.Icon(new Rect(at.x - size * 0.5f, at.y - size * 0.5f, size, size), _icons.Get(_bought));
            }
            else if (_bought != null && age < 1.5f)
                Ui.Label(new Rect(flyTarget.x - 40, top + 420 - (age - 0.55f) * 30f, 80, 30), "+1", 26, Ui.Green, true);

            if (Ui.Button(new Rect(110, top + 524, 180, 42), T("close"), Ui.Wood))
            {
                Shop = false;
                _bought = null;
            }
        }
    }
}
