using UnityEngine;

namespace SquirrelStash.Gameplay
{
    // Kaydirilabilir serbest harita: level noktalari, patika ve mevsim dekoru.
    public sealed partial class GameHud
    {
        private const float MapWidth = 700f;
        private const float NodeGap = 105f;

        private Vector2 _pan;
                private bool _panReady;

        private float MapHeight => 260f + _game.Levels.Count * NodeGap;

        private Vector2 Node(int index) => new Vector2(
            MapWidth * 0.5f + Mathf.Sin(index * 0.85f) * 220f + Mathf.Sin(index * 2.3f) * 45f,
            MapHeight - 140f - index * NodeGap);

        private static Color Ground(string season)
        {
            switch (season)
            {
                case "Spring": return new Color(0.56f, 0.8f, 0.38f);
                case "Summer": return new Color(0.74f, 0.8f, 0.33f);
                case "Autumn": return new Color(0.9f, 0.66f, 0.33f);
                default: return new Color(0.82f, 0.9f, 0.96f);
            }
        }

        private void DrawMenu()
        {
            var data = _game.Economy.Data;
            var next = Mathf.Clamp(data.highestCompletedLevel + 1, 1, _game.Levels.Count);
            var view = new Rect(0, 166, 400, Ui.Height - 262);

            if (!_panReady)
            {
                var focus = Node(next - 1);
                _pan = new Vector2(focus.x - view.width * 0.5f, focus.y - view.height * 0.6f);
                _panReady = true;
            }
            var clicked = Pan(view);
            _pan.x = Mathf.Clamp(_pan.x, 0f, MapWidth - view.width);
            _pan.y = Mathf.Clamp(_pan.y, 0f, Mathf.Max(0f, MapHeight - view.height));

            DrawMap(view, next);
            if (clicked > 0 && clicked <= data.highestCompletedLevel + 1) _game.OpenLevel(clicked);
            DrawMenuFrame(next);
            DrawRewardButtons();
        }

        // Surukleme haritayi kaydirir; kisa dokunus level secer.
        private int Pan(Rect view)
        {
            var drag = Ui.Drag(view);
            _pan -= drag.Delta;
            if (!drag.Tapped) return 0;
            var point = drag.Point + _pan;
            for (var i = 0; i < _game.Levels.Count; i++)
                if (Vector2.Distance(point, Node(i)) < 40f) return i + 1;
            return 0;
        }

        private void DrawMap(Rect view, int next)
        {
            var levels = _game.Levels;
            Ui.BeginClip(view);
            Ui.Panel(new Rect(0, 0, view.width, view.height), Ground(levels[0].season), 0);

            for (var i = 0; i < levels.Count; i++)
            {
                var y = Node(i).y - _pan.y - NodeGap * 0.5f;
                var tall = i == levels.Count - 1 ? y + NodeGap : NodeGap + 1f;
                Ui.Panel(new Rect(0, i == levels.Count - 1 ? y + NodeGap - tall : y, view.width, tall), Ground(levels[i].season), 0);
            }

            // Sabit tohumlu dekor: agaclar, calilar, cicekler.
            var random = new System.Random(11);
            var decor = new[] { "Pine", "Pine", "Bush", "Flower", "Flower", "Mushroom" };
            for (var i = 0; i < levels.Count * 4; i++)
            {
                var at = new Vector2((float)random.NextDouble() * MapWidth, (float)random.NextDouble() * MapHeight) - _pan;
                var size = 34f + (float)random.NextDouble() * 46f;
                var kind = decor[random.Next(decor.Length)];
                var nearPath = false;
                for (var n = 0; n < levels.Count && !nearPath; n++) nearPath = Vector2.Distance(at + _pan, Node(n)) < 75f;
                if (nearPath || at.x < -size || at.x > view.width || at.y < -size || at.y > view.height) continue;
                Ui.Icon(new Rect(at.x - size * 0.5f, at.y - size * 0.5f, size, size), _icons.Get(kind));
            }

            for (var i = 0; i < levels.Count - 1; i++)
                for (var s = 1; s < 7; s++)
                {
                    var at = Vector2.Lerp(Node(i), Node(i + 1), s / 7f) - _pan;
                    Ui.Panel(new Rect(at.x - 6, at.y - 4, 12, 9), new Color(0.98f, 0.9f, 0.68f), 4);
                }

            var highest = _game.Economy.Data.highestCompletedLevel;
            for (var i = 0; i < levels.Count; i++)
            {
                var at = Node(i) - _pan;
                if (at.y < -80 || at.y > view.height + 80) continue;
                var id = i + 1;
                var open = id <= highest + 1;
                var pulse = id == next ? 1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.08f : 1f;
                var size = 62f * pulse;
                var node = new Rect(at.x - size * 0.5f, at.y - size * 0.5f, size, size);
                Ui.Card(node, !open ? Ui.Gray : id == next ? Ui.Orange : Ui.Green, size * 0.5f);
                Ui.Label(node, string.IsNullOrEmpty(levels[i].tutorial) ? id.ToString() : "?", 23, Color.white, true);
                if (id == next) Ui.Icon(new Rect(at.x - 32, at.y - 92, 64, 64), _icons.Get("Squirrel"));
                if (id <= highest && string.IsNullOrEmpty(levels[i].tutorial))
                    for (var s = 0; s < 3; s++)
                        Ui.Icon(new Rect(at.x - 36 + s * 24, at.y + 22, 25, 25), _icons.Get("SunShard"), s < _game.Economy.Stars(id) ? 1f : 0.25f);
            }
            Ui.EndGroup();
        }

        private void DrawMenuFrame(int next)
        {
            var economy = _game.Economy;
            var data = economy.Data;
            var stars = 0;
            foreach (var result in data.levelResults) stars += result.stars;

            Ui.Panel(new Rect(-200, 0, 800, 166), new Color(0.42f, 0.66f, 0.3f), 0);
            Ui.Card(new Rect(10, 10, 130, 44), Ui.Paper, 20);
            Ui.Icon(new Rect(14, 12, 40, 40), _icons.Get("Coin"));
            Ui.Label(new Rect(54, 10, 84, 44), data.goldAcorns.ToString(), 20, Ui.Ink);
            Ui.Card(new Rect(150, 10, 130, 44), Ui.Paper, 20);
            Ui.Icon(new Rect(154, 12, 40, 40), _icons.Get("SunShard"));
            Ui.Label(new Rect(194, 10, 84, 44), stars + "/" + StarTotal(), 18, Ui.Ink);
            if (Ui.Button(new Rect(334, 10, 56, 44), "≡", Ui.Wood, 24)) _game.Paused = true;

            var act = TreeMetaController.Act(data.treeGrowth);
            var card = new Rect(10, 62, 380, 98);
            Ui.Card(card, Ui.Paper, 24);
            Ui.Icon(new Rect(18, 62, 96, 96), _icons.Get("Tree", TreeKey(act)));
            Ui.Label(new Rect(116, 68, 264, 30), T("tree_" + act) + "  •  " + T("act", act + 1), 17, Ui.Orange, true);
            DrawGrowthBar(new Rect(130, 104, 236, 18), data.treeGrowth);
            if (Ui.Click(card)) TreeWindow = true;

            var bottom = Ui.Height - 90;
            Ui.Panel(new Rect(-200, Ui.Height - 96, 800, 100), new Color(0.42f, 0.66f, 0.3f), 0);
            if (Ui.Button(new Rect(8, bottom, 92, 70), T("shop"), Ui.Orange, 15)) Shop = true;
            if (Ui.Button(new Rect(108, bottom, 184, 70), T("play", next), Ui.Green, 21)) _game.OpenLevel(next);
            if (Ui.Button(new Rect(300, bottom, 92, 70), T("wheel"), Ui.Orange, 15)) Wheel = true;
            if (economy.CanSpin)
            {
                Ui.Card(new Rect(368, bottom - 10, 28, 28), Ui.Green, 14);
                Ui.Label(new Rect(368, bottom - 10, 28, 28), "!", 18, Color.white, true);
            }
        }

        private int StarTotal()
        {
            var total = 0;
            foreach (var level in _game.Levels)
                if (string.IsNullOrEmpty(level.tutorial)) total += 3;
            return total;
        }

        private void DrawGrowthBar(Rect bar, int growth)
        {
            var goal = TreeMetaController.NextThreshold(growth);
            var from = TreeMetaController.Threshold(TreeMetaController.Act(growth));
            var progress = goal > from ? Mathf.Clamp01((growth - from) / (float)(goal - from)) : 1f;
            Ui.Panel(bar, Ui.Gray, 9);
            if (progress > 0f) Ui.Panel(new Rect(bar.x, bar.y, Mathf.Max(bar.height, bar.width * progress), bar.height), Ui.Green, 9);
            Ui.Label(new Rect(bar.x, bar.y + 20, bar.width, 22), goal > from ? growth + " / " + goal : T("tree_done"), 13, Ui.Ink);
        }

        // Agacin dort gelisim asamasi.
        private void DrawTreeWindow()
        {
            DrawWindow(620, T("my_tree"), out var top);
            var growth = _game.Economy.Data.treeGrowth;
            var act = TreeMetaController.Act(growth);
            Ui.Icon(new Rect(80, top + 34, 240, 240), _icons.Get("Tree", TreeKey(act)));
            DrawGrowthBar(new Rect(80, top + 280, 240, 18), growth);
            for (var i = 0; i < 4; i++)
            {
                var slot = new Rect(46 + i * 78, top + 332, 74, 104);
                Ui.Card(slot, i == act ? Ui.Orange : Ui.Paper, 16);
                Ui.Icon(new Rect(slot.x + 3, slot.y + 4, 68, 68), _icons.Get("Tree", i), i <= act ? 1f : 0.35f);
                Ui.Label(new Rect(slot.x + 2, slot.y + 70, 70, 32), T("tree_" + i), 10, Ui.Ink);
            }
            DrawDecorations(top + 450);
            if (Ui.Button(new Rect(110, top + 552, 180, 44), T("close"), Ui.Wood)) TreeWindow = false;
        }
    }
}
