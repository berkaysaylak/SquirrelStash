using System.Collections.Generic;
using SquirrelStash.Core.Data;
using SquirrelStash.Core.Events;
using UnityEngine;

namespace SquirrelStash.Gameplay
{
    public sealed class BoardEvolutionController
    {
        public const string PineconeId = "Pinecone";
        private const int EvolveSize = 4;

        private readonly EventAggregator _events;
        private readonly BoardSpawner _board;
        private readonly BlockerController _blockers;
        private readonly EvolutionConfig _config;
        private readonly Transform _effectRoot;

        public EvolutionState State { get; } = new EvolutionState();

        public BoardEvolutionController(EventAggregator events, BoardSpawner board, BlockerController blockers,
            EvolutionConfig config, Transform effectRoot)
        {
            _events = events;
            _board = board;
            _blockers = blockers;
            _config = config;
            _effectRoot = effectRoot;
            events.Subscribe<MatchResolvedEvent>(OnMatch);
        }

        // Bombayi patlatir; alandaki diger bombalar zincirleme patlar.
        public void Activate(BoardItem first)
        {
            var queue = new Queue<BoardItem>();
            var queued = new HashSet<BoardItem> { first };
            var cleared = new Dictionary<string, int>();
            queue.Enqueue(first);
            Drain(queue, queued, cleared);
        }

        // Iki bomba birlesimi: sarmasik+sarmasik yildiz, sarmasik+kozalak uclu serit, kozalak+kozalak dev alan.
        public void Combine(BoardItem first, BoardItem second)
        {
            var a = first.GetComponent<PineconeTrigger>();
            var b = second.GetComponent<PineconeTrigger>();
            var origin = first.Cell;
            var vines = (a.IsVine ? 1 : 0) + (b.IsVine ? 1 : 0);
            var reach = 2 + (a.Tier + b.Tier + 1) / 2;
            foreach (var trigger in new[] { a, b })
                _events.Publish(new PineconeActivatedEvent(trigger.SourceItemId, trigger.Stage, trigger.MatchCount));
            _board.Remove(first);
            _board.Remove(second);
            _events.Publish(new ExplosionEvent(BoardSpawner.World(origin), reach * BoardSpawner.Spacing, false));
            if (vines > 0) _events.Publish(new ExplosionEvent(BoardSpawner.World(origin), 1f, true));

            var queue = new Queue<BoardItem>();
            var queued = new HashSet<BoardItem>();
            var cleared = new Dictionary<string, int>();
            var hit = new List<BoardItem>();
            foreach (var item in _board.Items)
            {
                var x = Mathf.Abs(item.Cell.x - origin.x);
                var y = Mathf.Abs(item.Cell.y - origin.y);
                var inside = vines == 2 ? x == 0 || y == 0 || x == y : vines == 1 ? x <= 1 || y <= 1 : x <= reach && y <= reach;
                if (inside) hit.Add(item);
            }
            foreach (var item in hit) Hit(item, queue, queued, cleared);
            Drain(queue, queued, cleared);
        }

        // Boost ile secilen hucreleri temizler.
        public void Blast(IReadOnlyList<Vector2Int> cells)
        {
            var queue = new Queue<BoardItem>();
            var queued = new HashSet<BoardItem>();
            var cleared = new Dictionary<string, int>();
            foreach (var cell in cells)
            {
                _events.Publish(new ExplosionEvent(BoardSpawner.World(cell), 0.8f, false));
                var item = _board.Get(cell);
                if (item != null) Hit(item, queue, queued, cleared);
            }
            Drain(queue, queued, cleared);
        }

        private void Drain(Queue<BoardItem> queue, HashSet<BoardItem> queued, Dictionary<string, int> cleared)
        {
            while (queue.Count > 0)
            {
                var bomb = queue.Dequeue();
                var trigger = bomb.GetComponent<PineconeTrigger>();
                var origin = bomb.Cell;
                var tier = trigger.Tier;
                var isVine = trigger.IsVine;
                _events.Publish(new PineconeActivatedEvent(trigger.SourceItemId, trigger.Stage, trigger.MatchCount));
                _board.Remove(bomb);
                _events.Publish(new ExplosionEvent(BoardSpawner.World(origin), (tier + 1.2f) * BoardSpawner.Spacing, isVine));

                var hit = new List<BoardItem>();
                foreach (var item in _board.Items)
                    if (InArea(item.Cell - origin, tier, isVine)) hit.Add(item);
                foreach (var item in hit) Hit(item, queue, queued, cleared);
            }

            foreach (var pair in cleared)
                _events.Publish(new ItemsClearedEvent(pair.Key, pair.Value));
        }

        private void Hit(BoardItem item, Queue<BoardItem> queue, HashSet<BoardItem> queued, Dictionary<string, int> cleared)
        {
            _blockers.CleanCell(item.Cell);
            if (item.ItemId == PineconeId)
            {
                if (queued.Add(item)) queue.Enqueue(item);
            }
            else if (ItemDatabase.IsBlocker(item.ItemId)) _blockers.Damage(item);
            else if (ItemDatabase.IsMatchable(item.ItemId) && !_blockers.Absorb(item))
            {
                cleared.TryGetValue(item.ItemId, out var count);
                cleared[item.ItemId] = count + 1;
                _board.Remove(item);
            }
        }

        private static bool InArea(Vector2Int delta, int tier, bool isVine)
        {
            if (isVine) return delta.x == 0 || delta.y == 0;
            var x = Mathf.Abs(delta.x);
            var y = Mathf.Abs(delta.y);
            if (tier == 1) return x + y <= 2;
            var reach = tier == 0 ? 1 : tier;
            return x <= reach && y <= reach;
        }

        // 4+ eslesme: tur evrimlesir ve bosalan hucreye bomba birakilir.
        private void OnMatch(MatchResolvedEvent message)
        {
            if (!_config.enabled || message.Count < EvolveSize) return;

            // Bombanin gucu eslesen parcalarin evrimden onceki asamasindan gelir.
            var stage = State.Stage(message.ItemId);
            if (State.TryEvolve(message.ItemId))
            {
                var changed = _board.ApplyStage(message.ItemId, State.Stage(message.ItemId), message.Positions[0]);
                _events.Publish(new ItemEvolvedEvent(message.ItemId, State.Stage(message.ItemId), message.Positions[0], changed));
                RainEffect.Play(_effectRoot, BoardSpawner.Columns * BoardSpawner.Spacing * 0.5f);
            }

            if (!_config.spawnPineconeTrigger || _board.Get(BoardSpawner.CellAt(message.Positions[0])) != null) return;
            var item = _board.Add(PineconeId, BoardSpawner.CellAt(message.Positions[0]));
            if (!item.TryGetComponent<PineconeTrigger>(out var trigger))
                trigger = item.gameObject.AddComponent<PineconeTrigger>();
            trigger.Arm(message.ItemId, stage, message.Count, !IsStraight(message.Positions));
            _board.StyleBomb(item, message.ItemId, trigger.Tier, trigger.IsVine);
        }

        // Duz zincir kozalak, L/T sekli sarmasik uretir.
        private static bool IsStraight(IReadOnlyList<Vector3> positions)
        {
            var row = true;
            var column = true;
            foreach (var position in positions)
            {
                row &= Mathf.Abs(position.z - positions[0].z) < 0.3f;
                column &= Mathf.Abs(position.x - positions[0].x) < 0.3f;
            }
            return row || column;
        }
    }
}
