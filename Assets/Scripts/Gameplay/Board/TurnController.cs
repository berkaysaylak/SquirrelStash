using System.Collections;
using System.Collections.Generic;
using SquirrelStash.Core.Data;
using SquirrelStash.Core.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace SquirrelStash.Gameplay
{
    // Girdi, takas, patlama ve zincirleme (cascade) akisi. IsBusy iken girdi kilitlidir.
    public sealed class TurnController : MonoBehaviour
    {
        private const float MoveSpeed = 11f;
        private const int MaxCascades = 30;

        private GameBootstrap _game;
        private EventAggregator _events;
        private StoryDropController _drops;
        private Camera _camera;
        private Vector2Int _pressed;
        private Vector3 _pressPoint;
        private bool _holding;

        public bool IsBusy { get; private set; }
        public int Chain { get; private set; }
        public string Selected { get; private set; }

        private bool _evolved;

        public void Init(GameBootstrap game, EventAggregator events, StoryDropController drops, Camera camera)
        {
            _game = game;
            _events = events;
            _drops = drops;
            _camera = camera;
            events.Subscribe<ItemEvolvedEvent>(_ => _evolved = true);
        }

        private bool CanAct => !IsBusy && !_game.Paused && !_game.StoryOpen && _game.State == GameState.Playing;

        private void Update()
        {
            var pointer = Pointer.current;
            if (pointer == null) return;

            var screenY = pointer.position.ReadValue().y;
            var onBoard = screenY > _game.BottomPixels && screenY < Screen.height - _game.TopPixels;
            // Arayuz ogesinin ustunden baslayan dokunus tahtaya gecmez.
            var overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (pointer.press.wasPressedThisFrame && onBoard && !overUi && CanAct && TryPoint(pointer, out var point))
            {
                if (Selected != null)
                {
                    TryBooster(Selected, BoardSpawner.CellAt(point));
                    return;
                }

                _pressPoint = point;
                _pressed = BoardSpawner.CellAt(point);
                _holding = BoardSpawner.Inside(_pressed);
            }
            if (!_holding || !TryPoint(pointer, out var current)) return;

            var drag = current - _pressPoint;
            if (drag.magnitude > BoardSpawner.Spacing * 0.4f)
            {
                _holding = false;
                var direction = Mathf.Abs(drag.x) > Mathf.Abs(drag.z)
                    ? new Vector2Int((int)Mathf.Sign(drag.x), 0)
                    : new Vector2Int(0, (int)Mathf.Sign(drag.z));
                TrySwap(_pressed, _pressed + direction);
            }
            else if (pointer.press.wasReleasedThisFrame)
            {
                _holding = false;
                TryTap(_pressed);
            }
        }

        private bool TryPoint(Pointer pointer, out Vector3 point)
        {
            var ray = _camera.ScreenPointToRay(pointer.position.ReadValue());
            var plane = new Plane(Vector3.up, BoardSpawner.World(Vector2Int.zero));
            var hit = plane.Raycast(ray, out var distance);
            point = ray.GetPoint(distance);
            return hit;
        }

        // Ruzgar hemen uygulanir; digerleri once secilip sonra hucreye dokunulur.
        public void SelectBooster(string id)
        {
            if (!CanAct || (_game.Tutorial != null && id != "Hammer")) return;
            if (id == "Wind") TryBooster(id, Vector2Int.zero);
            else Selected = Selected == id ? null : id;
        }

        public bool TryBooster(string id, Vector2Int cell)
        {
            if (!CanAct || !BoardSpawner.Inside(cell)) return false;
            // Egitimde boost envanterden dusmez.
            var allowed = _game.Tutorial != null ? _game.Tutorial.Accept(cell, cell, TutorialAction.Booster) : _game.Economy.TryUse(id);
            if (!allowed) return false;
            Selected = null;
            StartCoroutine(Boost(id, cell));
            return true;
        }

        // Boost hamle harcamaz.
        private IEnumerator Boost(string id, Vector2Int cell)
        {
            IsBusy = true;
            var board = _game.Board;
            if (id == "Wind") board.Shuffle();
            else
            {
                var cells = new List<Vector2Int>();
                if (id == "Hammer") cells.Add(cell);
                for (var x = 0; id == "ArrowRow" && x < BoardSpawner.Columns; x++) cells.Add(new Vector2Int(x, cell.y));
                for (var y = 0; id == "ArrowColumn" && y < BoardSpawner.Rows; y++) cells.Add(new Vector2Int(cell.x, y));
                _game.Evolution.Blast(cells);
            }
            yield return Animate();
            yield return new WaitForSeconds(0.25f);
            yield return Resolve(cell, cell);
            _events.Publish(new TurnEndedEvent(false));
            if (!MatchResolver.HasPossibleMove(board)) board.Shuffle();
            yield return Settle();
        }

        public bool TryTap(Vector2Int cell)
        {
            var item = _game.Board.Get(cell);
            if (!CanAct || item == null || item.ItemId != BoardEvolutionController.PineconeId) return false;
            if (_game.Tutorial != null && !_game.Tutorial.Accept(cell, cell, TutorialAction.Tap)) return false;
            StartCoroutine(Detonate(item));
            return true;
        }

        public bool TrySwap(Vector2Int a, Vector2Int b)
        {
            if (!CanAct || (a - b).sqrMagnitude != 1) return false;
            var first = _game.Board.Get(a);
            var second = _game.Board.Get(b);
            if (!Swappable(first) || !Swappable(second)) return false;
            if (_game.Tutorial != null && !_game.Tutorial.Accept(a, b, TutorialAction.Swap)) return false;
            StartCoroutine(Swap(a, b, first, second));
            return true;
        }

        private static bool Swappable(BoardItem item) => item != null && !ItemDatabase.IsBlocker(item.ItemId) && item.LockHp == 0;

        private IEnumerator Swap(Vector2Int a, Vector2Int b, BoardItem first, BoardItem second)
        {
            IsBusy = true;
            var board = _game.Board;
            board.Swap(a, b);
            yield return Animate();

            var bomb = first.ItemId == BoardEvolutionController.PineconeId ? first
                : second.ItemId == BoardEvolutionController.PineconeId ? second : null;
            if (first.ItemId == BoardEvolutionController.PineconeId && second.ItemId == BoardEvolutionController.PineconeId)
            {
                yield return _game.Effects.Merge(first.transform, second.transform);
                _game.Flash();
                _game.Evolution.Combine(first, second);
                yield return new WaitForSeconds(0.5f);
                yield return Resolve(a, b);
                EndTurn();
                yield break;
            }
            if (bomb != null)
            {
                yield return Detonate(bomb);
                yield break;
            }

            if (MatchResolver.Find(board).Count == 0)
            {
                // Gecersiz takas geri alinir, hamle harcanmaz.
                var drop = _drops.CollectGrounded();
                if (!drop)
                {
                    board.Swap(a, b);
                    yield return Animate();
                    IsBusy = false;
                    yield break;
                }
            }

            yield return Resolve(b, a);
            EndTurn();
        }

        private IEnumerator Detonate(BoardItem bomb)
        {
            IsBusy = true;
            _game.Evolution.Activate(bomb);
            yield return new WaitForSeconds(0.3f);
            yield return Resolve(bomb.Cell, bomb.Cell);
            EndTurn();
        }

        private IEnumerator Resolve(Vector2Int pivot, Vector2Int other)
        {
            var board = _game.Board;
            for (var step = 0; step < MaxCascades; step++)
            {
                Chain = step + 1;
                _evolved = false;
                foreach (var group in MatchResolver.Find(board))
                    Clear(group, pivot, other);
                // Evrim olduysa donusum izlensin diye akis bekler.
                yield return new WaitForSeconds(_evolved ? 1.3f : 0.18f);

                // Fall + Refill; alta inen hikaye objeleri toplandikca tekrarlanir.
                do
                {
                    board.Fall();
                    board.Refill();
                    yield return Animate();
                }
                while (_drops.CollectGrounded());

                if (MatchResolver.Find(board).Count == 0) yield break;
            }
        }

        // Ilk pozisyon bombanin birakilacagi hucredir.
        private void Clear(MatchGroup group, Vector2Int pivot, Vector2Int other)
        {
            var board = _game.Board;
            var anchor = group.Cells.Contains(pivot) ? pivot
                : group.Cells.Contains(other) ? other : group.Cells[group.Cells.Count / 2];
            // Bomba, kilitli olmayan (bosalacak) bir hucreye birakilir.
            if (board.Get(anchor).LockHp > 0)
                foreach (var cell in group.Cells)
                    if (board.Get(cell).LockHp == 0) { anchor = cell; break; }
            var positions = new List<Vector3> { BoardSpawner.World(anchor) };
            foreach (var cell in group.Cells)
            {
                if (cell != anchor) positions.Add(BoardSpawner.World(cell));
                var item = board.Get(cell);
                _game.Blockers.CleanCell(cell);
                if (item != null && !_game.Blockers.Absorb(item)) board.Remove(item);
            }
            _events.Publish(new ItemsPickedEvent(group.ItemId, positions));
            _events.Publish(new MatchResolvedEvent(group.ItemId, positions.Count, positions));
        }

        private void EndTurn()
        {
            _events.Publish(new TurnEndedEvent(_game.Tutorial == null));
            if (_game.State == GameState.Won && _game.Tutorial == null && _game.Moves.Remaining > 0)
            {
                StartCoroutine(Finale());
                return;
            }
            if (!MatchResolver.HasPossibleMove(_game.Board)) _game.Board.Shuffle();
            StartCoroutine(Settle());
        }

        // Kalan hamleler bombaya donusup sirayla patlar.
        private IEnumerator Finale()
        {
            var board = _game.Board;
            var bombs = Mathf.Min(_game.Moves.Remaining, 6);
            for (var i = 0; i < bombs; i++)
            {
                var candidates = new List<BoardItem>();
                foreach (var item in board.Items)
                    if (ItemDatabase.IsMatchable(item.ItemId)) candidates.Add(item);
                if (candidates.Count == 0) break;
                var target = candidates[Random.Range(0, candidates.Count)];
                var cell = target.Cell;
                var id = target.ItemId;
                board.Remove(target);
                var bomb = board.Add(BoardEvolutionController.PineconeId, cell);
                if (!bomb.TryGetComponent<PineconeTrigger>(out var trigger))
                    trigger = bomb.gameObject.AddComponent<PineconeTrigger>();
                trigger.Arm(id, 0, 4, false);
                board.StyleBomb(bomb, id, 0, false);
                bomb.GetComponent<ItemAnimator>().Squash();
                yield return new WaitForSeconds(0.18f);
            }

            yield return new WaitForSeconds(0.3f);
            for (var guard = 0; guard < 20; guard++)
            {
                BoardItem next = null;
                foreach (var item in board.Items)
                    if (item.ItemId == BoardEvolutionController.PineconeId) { next = item; break; }
                if (next == null) break;
                _game.Evolution.Activate(next);
                yield return new WaitForSeconds(0.35f);
            }
            yield return Resolve(Vector2Int.zero, Vector2Int.zero);
            yield return Settle();
        }

        private IEnumerator Settle()
        {
            yield return Animate();
            IsBusy = false;
        }

        private IEnumerator Animate()
        {
            var moving = true;
            var speed = 3f;
            while (moving)
            {
                moving = false;
                speed = Mathf.Min(MoveSpeed, speed + 30f * Time.deltaTime);
                foreach (var item in _game.Board.Items)
                {
                    var target = BoardSpawner.World(item.Cell);
                    if (item.transform.position == target) continue;
                    item.transform.position = Vector3.MoveTowards(item.transform.position, target, speed * Time.deltaTime);
                    if (item.transform.position == target) item.GetComponent<ItemAnimator>().Squash();
                    moving = true;
                }
                if (moving) yield return null;
            }
        }
    }
}
