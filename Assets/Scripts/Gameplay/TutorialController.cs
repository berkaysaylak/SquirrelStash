using System.Collections.Generic;
using SquirrelStash.Core.Events;
using UnityEngine;

namespace SquirrelStash.Gameplay
{
    public enum TutorialAction { Swap, Tap, Booster }

    // Her adim tahtayi ders icin dizer, yalnizca gosterilen hamleye izin verir.
    public sealed class TutorialController : MonoBehaviour
    {
        private static readonly string[] Types = { "Mushroom", "Leaf", "Acorn" };

        private sealed class Step
        {
            public string Key;
            public TutorialAction Action;
            public System.Action<Step> Setup;
        }

        private readonly List<Step> _steps = new List<Step>();
        private GameBootstrap _game;
        private EventAggregator _events;
        private int _index;
        private bool _ready, _acted, _done;
        private float _quiet;

        public Vector2Int From { get; private set; }
        public Vector2Int To { get; private set; }
        public bool Ready => _ready && !_acted && !_done;
        public TutorialAction Action => _steps[_index].Action;
        public string TextKey => _steps[Mathf.Min(_index, _steps.Count - 1)].Key;
        public int Number => Mathf.Min(_index + 1, _steps.Count);
        public int Count => _steps.Count;

        public void Init(GameBootstrap game, EventAggregator events, string lesson)
        {
            _game = game;
            _events = events;
            switch (lesson)
            {
                case "swap":
                    Swap("tut_swap", s => Line(s, "Acorn", 2, 3));
                    Swap("tut_swap2", s => Line(s, "Mushroom", 2, 3));
                    break;
                case "evolve":
                    Swap("tut_four", s => Line(s, "Leaf", 1, 4));
                    Tap("tut_bomb");
                    break;
                case "tier":
                    Swap("tut_five", s => { Grow("Leaf"); Line(s, "Leaf", 1, 5); });
                    Tap("tut_bigbomb");
                    Swap("tut_vine", Corner);
                    Tap("tut_vinetap");
                    break;
                default:
                    Swap("tut_rock", s => Line(s, "Acorn", 2, 3, new Vector2Int(3, 2), "HardRock"));
                    Swap("tut_drop", Drop);
                    _steps.Add(new Step { Key = "tut_hammer", Action = TutorialAction.Booster, Setup = s =>
                    {
                        _game.Board.Plant(cell => cell == new Vector2Int(3, 3) ? "HardRock" : Base(cell));
                        From = To = new Vector2Int(3, 3);
                    } });
                    break;
            }
        }

        // Yalnizca dersin istedigi hamle kabul edilir.
        public bool Accept(Vector2Int a, Vector2Int b, TutorialAction action)
        {
            if (!Ready || action != Action) return false;
            var match = (a == From && b == To) || (a == To && b == From);
            if (match) _acted = true;
            return match;
        }

        private void Update()
        {
            if (_done || _game.StoryOpen || _game.Paused) return;
            if (_ready && !_acted) return;

            // Onceki adimin animasyonlari bitmeden yeni ders baslamaz.
            _quiet = _game.Animating ? 0f : _quiet + Time.deltaTime;
            if (_quiet < 0.5f) return;
            _quiet = 0f;

            if (_acted)
            {
                _acted = _ready = false;
                if (++_index < _steps.Count) return;
                _done = true;
                _events.Publish(new LevelWonEvent());
                _events.Publish(new TurnEndedEvent(false));
                return;
            }
            var step = _steps[_index];
            step.Setup(step);
            _ready = true;
        }

        private void Swap(string key, System.Action<Step> setup) =>
            _steps.Add(new Step { Key = key, Action = TutorialAction.Swap, Setup = setup });

        private void Tap(string key) => _steps.Add(new Step { Key = key, Action = TutorialAction.Tap, Setup = s =>
        {
            foreach (var item in _game.Board.Items)
                if (item.ItemId == BoardEvolutionController.PineconeId) From = To = item.Cell;
        } });

        private void Grow(string id)
        {
            if (_game.Evolution.State.Stage(id) == 0) _game.Evolution.State.TryEvolve(id);
            _game.Board.ApplyStage(id, _game.Evolution.State.Stage(id), Vector3.zero);
        }

        // Ucu yan yana ayni olmayan zemin deseni.
        private static string Base(Vector2Int cell) => Types[(cell.x + 2 * cell.y) % 3];

        // y=3 satirinda 'length' uzunlugunda eslesme hazirlar; eksik parca hemen ustte bekler.
        private void Line(Step step, string id, int start, int length, Vector2Int? extraCell = null, string extra = null)
        {
            var cells = new List<Vector2Int>();
            for (var x = start; x < start + length; x++) cells.Add(new Vector2Int(x, 3));
            var gap = new Vector2Int(length >= 4 ? 3 : start + length - 1, 3);
            Arrange(id, cells, gap, gap + Vector2Int.up, extraCell, extra);
        }

        // L sekli: kose parcasi soldan gelir.
        private void Corner(Step step)
        {
            var cells = new List<Vector2Int> { new Vector2Int(3, 3), new Vector2Int(4, 3), new Vector2Int(5, 3), new Vector2Int(3, 4), new Vector2Int(3, 5) };
            Arrange("Acorn", cells, new Vector2Int(3, 3), new Vector2Int(2, 3), null, null);
        }

        private void Drop(Step step)
        {
            var cells = new List<Vector2Int> { new Vector2Int(2, 0), new Vector2Int(3, 0), new Vector2Int(4, 0) };
            Arrange("Mushroom", cells, new Vector2Int(2, 0), new Vector2Int(2, 1), new Vector2Int(3, 1), "SeedCapsule");
        }

        private void Arrange(string id, List<Vector2Int> line, Vector2Int gap, Vector2Int source, Vector2Int? extraCell, string extra)
        {
            var other = id == "Mushroom" ? "Acorn" : "Mushroom";
            _game.Board.Plant(cell =>
            {
                if (extraCell == cell) return extra;
                if (cell == gap) return other;
                if (cell == source || line.Contains(cell)) return id;

                var value = Base(cell);
                var near = (cell - source).sqrMagnitude == 1 || line.Exists(c => (cell - c).sqrMagnitude == 1);
                // Desene komsu ayni tur, eslesmeyi istemeden uzatmasin.
                if (near && value == id) value = id == "Leaf" || other == "Leaf" ? "Acorn" : "Leaf";
                return value;
            });
            From = source;
            To = gap;
        }
    }
}
