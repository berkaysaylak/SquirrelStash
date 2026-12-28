using UnityEngine;

namespace SquirrelStash.Gameplay
{
    // Level ici arayuz ve ortak pencereler. Menu, magaza ve ayarlar MenuView.cs icinde.
    [RequireComponent(typeof(GameBootstrap))]
    public sealed partial class GameHud : MonoBehaviour
    {
        private const float BannerTime = 1.7f;

        private GameBootstrap _game;
        private IconStudio _icons;

        private bool Shop { get; set; }
        private bool Wheel { get; set; }
        private bool TreeWindow { get; set; }

        private void Awake()
        {
            _game = GetComponent<GameBootstrap>();
            _icons = gameObject.AddComponent<IconStudio>();
        }

        private string T(string key, params object[] args) => _game.Loc.Get(key, args);

        private void LateUpdate()
        {
            if (_game.State == GameState.Loading) return;
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Back();
            Ui.Begin();
            Draw();
            Ui.End();
        }

        // Android geri tusu: acik pencereyi kapatir, level icinde ayarlari acar, menude cikar.
        private void Back()
        {
            if (Shop || Wheel || TreeWindow || Quests) Shop = Wheel = TreeWindow = Quests = false;
            else if (_game.Paused)
            {
                _game.Settings.Persist();
                _game.Paused = false;
            }
            else if (_game.State == GameState.Menu) Application.Quit();
            else if (_game.State == GameState.Playing) _game.Paused = true;
        }

        private void Draw()
        {
            if (_game.State == GameState.Menu && !_game.Economy.Data.prologueSeen)
            {
                DrawPrologue();
                return;
            }
            var ending = _game.State != GameState.Menu && _game.State != GameState.Playing;
            var loginDue = _game.State == GameState.Menu && _game.Economy.CanClaimLogin;
            var scene = _game.State == GameState.Menu && !loginDue ? SceneDue : -1;
            var modal = _chestPrize != null || scene >= 0 || loginDue || Quests || _game.Paused || _game.StoryOpen || Shop || Wheel || TreeWindow || (ending && _game.ResultReady);

            Ui.Interactive = !modal && !ending;
            if (_game.State == GameState.Menu) DrawMenu();
            else
            {
                _game.TopPixels = 118f * Ui.S + Ui.Top;
                _game.BottomPixels = 104f * Ui.S + Screen.safeArea.y;
                DrawTop();
                DrawBoosters();
                DrawBuddy();
                if (!modal && _game.Tutorial != null && !ending) DrawTutorialGuide();
                if (!modal) DrawBanners();
            }

            DrawOverlays();
            if (!modal) return;
            Ui.Interactive = true;
            Ui.Blocker(new Rect(-200, -200, 800, Ui.Height + 400), new Color(0.1f, 0.05f, 0.02f, 0.6f));
            if (loginDue) DrawLogin();
            else if (_chestPrize != null) DrawChest();
            else if (scene >= 0) DrawSeasonScene(scene);
            else if (Quests) DrawQuests();
            else if (Shop) DrawShop();
            else if (Wheel) DrawWheel();
            else if (TreeWindow) DrawTreeWindow();
            else if (_game.Paused) DrawSettings();
            else if (_game.StoryOpen) DrawStory();
            else if (_game.State == GameState.Won) DrawWin();
            else DrawOutOfMoves();
        }

        private void DrawTop()
        {
            Ui.Card(new Rect(8, 8, 384, 102), Ui.Paper, 22);
            Ui.Card(new Rect(16, 18, 80, 82), Ui.Orange, 20);
            Ui.Label(new Rect(16, 22, 80, 50), _game.Tutorial != null ? "∞" : _game.Moves.Remaining.ToString(), 36, Color.white, true);
            Ui.Label(new Rect(16, 70, 80, 22), T("moves"), 12, Color.white, true);

            var goals = _game.Goals.Goals;
            var width = 176f / goals.Count;
            if (_game.Tutorial != null)
                Ui.Label(new Rect(102, 42, 190, 44), T("training", _game.Tutorial.Number, _game.Tutorial.Count), 18, Ui.Orange, true);
            for (var i = 0; _game.Tutorial == null && i < goals.Count; i++)
            {
                var x = 102 + i * width + (width - 54) * 0.5f;
                var shake = goals[i].itemId == "Crow" && Time.time - _game.Crow.HitTime < 0.4f ? Mathf.Sin(Time.time * 60f) * 5f : 0f;
                Ui.Icon(new Rect(x + shake, 30, 54, 54), _icons.Get(goals[i].itemId));
                var left = goals[i].count - _game.Goals.Progress(i);
                Ui.Label(new Rect(x - 8, 76, 70, 26), left > 0 ? left.ToString() : "✓", 18, left > 0 ? Ui.Ink : Ui.Green);
            }
            Ui.Label(new Rect(102, 13, 190, 20), T("level", _game.Level.levelId) + "  •  " + _game.Score.Points, 15, Ui.Ink);

            if (Ui.Button(new Rect(350, 14, 36, 28), "≡", Ui.Wood, 16)) _game.Paused = true;
        }

        private void DrawBoosters()
        {
            var y = Ui.Height - 96;
            Ui.Card(new Rect(8, y, 384, 90), Ui.Wood, 24);
            var boosters = EconomyService.Boosters;
            for (var i = 0; i < boosters.Length; i++)
            {
                var id = boosters[i].Id;
                var slot = new Rect(20 + i * 93, y + 9, 82, 72);
                Ui.Card(slot, _game.Turns.Selected == id ? Ui.Green : Ui.Paper, 18);
                Ui.Icon(new Rect(slot.x + 9, slot.y + 2, 64, 64), _icons.Get(id));
                var count = _game.Economy.Count(id);
                var badge = new Rect(slot.x + 52, slot.y + 46, 32, 28);
                Ui.Card(badge, count > 0 ? Ui.Orange : Ui.Green, 14);
                Ui.Label(badge, count > 0 ? count.ToString() : "+", 15, Color.white, true);
                if (!Ui.Click(slot)) continue;
                if (count > 0 || _game.Tutorial != null) _game.Turns.SelectBooster(id);
                else Shop = true;
            }
        }

        private void DrawBanners()
        {
            var selected = _game.Turns.Selected;
            var hint = _game.Tutorial != null ? null : selected != null ? T("use_" + selected)
                : string.IsNullOrEmpty(_game.Level.hintKey) ? null : T(_game.Level.hintKey);
            if (hint != null)
            {
                var box = new Rect(24, Ui.Height - 140, 352, 40);
                Ui.Card(box, Ui.Paper);
                Ui.Label(new Rect(box.x + 8, box.y, box.width - 16, box.height), hint, 13, Ui.Ink);
            }

            var age = Time.time - _game.EvolutionTime;
            if (age < BannerTime)
            {
                // Yaylanarak buyuyen kutlama kutusu: eski hal -> yeni hal.
                var grow = 1f + Mathf.Sin(Mathf.Clamp01(age * 3f) * Mathf.PI) * 0.15f;
                var box = new Rect(200 - 140 * grow, 190 - 62 * grow, 280 * grow, 124 * grow);
                Ui.Card(box, Ui.Paper, 26);
                Ui.Label(new Rect(60, 134, 280, 30), T("evolved_" + _game.EvolvedStage), 20, Ui.Orange, true);
                Ui.Icon(new Rect(92, 166, 74, 74), _icons.Get(_game.EvolvedId, _game.EvolvedStage - 1));
                Ui.Label(new Rect(170, 180, 60, 44), "»", 34, Ui.Ink);
                Ui.Icon(new Rect(228, 160, 86, 86), _icons.Get(_game.EvolvedId, _game.EvolvedStage));
            }
            else if (_game.Turns.Chain > 1 && _game.Turns.IsBusy)
                Ui.Label(new Rect(0, 140, 400, 60), T("chain", _game.Turns.Chain), 34, Ui.Orange, true);
        }

        private void DrawWindow(float height, string title, out float top)
        {
            top = (Ui.Height - height) * 0.5f;
            Ui.Card(new Rect(34, top, 332, height), Ui.Paper, 28);
            Ui.Card(new Rect(70, top - 22, 260, 54), Ui.Orange, 22);
            Ui.Label(new Rect(70, top - 22, 260, 52), title, 24, Color.white, true);
        }

        private void DrawStory()
        {
            DrawWindow(320, T("level", _game.Level.levelId), out var top);
            Ui.Icon(new Rect(140, top + 40, 120, 120), _icons.Get("Squirrel"));
            Ui.Label(new Rect(56, top + 160, 288, 90), T(_game.Level.storyKey), 16, Ui.Ink);
            if (Ui.Button(new Rect(100, top + 255, 200, 48), T("start"), Ui.Green, 22)) _game.StoryOpen = false;
        }

        private void DrawWin()
        {
            if (_game.Tutorial != null)
            {
                DrawTutorialWin();
                return;
            }
            DrawWindow(420, T("won"), out var top);
            for (var i = 0; i < 3; i++)
                Ui.Icon(new Rect(78 + i * 82, top + (i == 1 ? 38 : 52), 80, 80), _icons.Get("SunShard"), i < _game.EarnedStars ? 1f : 0.18f);
            Ui.Label(new Rect(50, top + 132, 300, 30), T("score") + "  " + _game.Score.Points, 20, Ui.Ink);
            Ui.Icon(new Rect(142, top + 164, 40, 40), _icons.Get("Coin"));
            Ui.Label(new Rect(182, top + 168, 80, 30), "+" + _game.EarnedCoins, 22, Ui.Orange, true);
            Ui.Icon(new Rect(150, top + 204, 100, 100), _icons.Get("Tree", TreeKey(TreeMetaController.Act(_game.Economy.Data.treeGrowth))));

            var next = _game.Level.levelId + 1;
            if (next <= _game.Levels.Count && Ui.Button(new Rect(90, top + 308, 220, 48), T("next"), Ui.Green, 22))
                _game.OpenLevel(next);
            if (Ui.Button(new Rect(110, top + 364, 180, 40), T("menu"), Ui.Wood)) _game.OpenMenu();
        }

        private void DrawTutorialWin()
        {
            DrawWindow(300, T("lesson_done"), out var top);
            Ui.Icon(new Rect(135, top + 44, 130, 130), _icons.Get("Squirrel"));
            Ui.Label(new Rect(50, top + 172, 300, 40), T("lesson_" + _game.Level.tutorial), 14, Ui.Ink);
            var next = _game.Level.levelId + 1;
            if (Ui.Button(new Rect(90, top + 222, 220, 52), T("next"), Ui.Green, 22)) _game.OpenLevel(next);
        }

        private void DrawOutOfMoves()
        {
            DrawWindow(250, T("out"), out var top);
            if (Ui.Button(new Rect(80, top + 55, 240, 50), T("extra", _game.Level.extraMovesConfig.amount), Ui.Green))
                _game.GrantExtraMoves();
            if (Ui.Button(new Rect(100, top + 118, 200, 44), T("retry"), Ui.Orange)) _game.OpenLevel(_game.Level.levelId);
            if (Ui.Button(new Rect(110, top + 176, 180, 40), T("menu"), Ui.Wood)) _game.OpenMenu();
        }
    }
}
