using System.Collections.Generic;
using SquirrelStash.Core.Data;
using SquirrelStash.Core.Services;
using UnityEngine;

namespace SquirrelStash.Gameplay
{
    // Grid durumu: yerlestirme, yer degistirme, dusme (Fall) ve doldurma (Refill).
    public sealed partial class BoardSpawner
    {
        public const float Spacing = 1.1f;
        public const int Columns = 7;
        public const int Rows = 8;
        private const float Height = 0.5f;

        private readonly PoolService _pool;
        private readonly BoardItem[,] _cells = new BoardItem[Columns, Rows];
        private readonly List<BoardItem> _items = new List<BoardItem>();
        private readonly Dictionary<string, GameObject> _templates = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, int> _stages = new Dictionary<string, int>();
        private readonly List<string> _bag = new List<string>();
        private System.Random _random;
        private float _refillLuck;

        public IReadOnlyList<BoardItem> Items => _items;

        public BoardSpawner(PoolService pool) => _pool = pool;

        public static Vector3 World(Vector2Int cell) =>
            new Vector3((cell.x - (Columns - 1) * 0.5f) * Spacing, Height, (cell.y - (Rows - 1) * 0.5f) * Spacing);

        public static Vector2Int CellAt(Vector3 world) => new Vector2Int(
            Mathf.RoundToInt(world.x / Spacing + (Columns - 1) * 0.5f),
            Mathf.RoundToInt(world.z / Spacing + (Rows - 1) * 0.5f));

        public static bool Inside(Vector2Int cell) => cell.x >= 0 && cell.x < Columns && cell.y >= 0 && cell.y < Rows;

        public BoardItem Get(Vector2Int cell) => Inside(cell) ? _cells[cell.x, cell.y] : null;

        public void Spawn(LevelData level)
        {
            _random = new System.Random(level.levelId);
            _refillLuck = level.refillLuck;
            var rocks = new List<BoardItemData>();
            var drops = new List<string>();
            var locks = new List<(string, int)>();
            var mud = new List<int>();
            foreach (var entry in level.boardItems)
                for (var i = 0; i < entry.count; i++)
                {
                    if (ItemDatabase.IsMatchable(entry.itemId)) _bag.Add(entry.itemId);
                    else if (entry.itemId == "Mud") mud.Add(entry.hp);
                    else if (ItemDatabase.IsOverlay(entry.itemId)) locks.Add((entry.itemId, entry.hp));
                    else if (ItemDatabase.IsBlocker(entry.itemId)) rocks.Add(entry);
                    else drops.Add(entry.itemId);
                }

            // Kayalar 3. siraya yayilir; hikaye objeleri kayalarin ustunden baslar.
            for (var i = 0; i < rocks.Count; i++)
            {
                var x = Mathf.RoundToInt((i + 1) * (Columns - 1) / (float)(rocks.Count + 1));
                Add(rocks[i].itemId, new Vector2Int(x, 2), rocks[i].hp);
            }
            for (var i = 0; i < drops.Count; i++)
            {
                var x = rocks.Count > 0
                    ? Mathf.RoundToInt((i % rocks.Count + 1) * (Columns - 1) / (float)(rocks.Count + 1))
                    : 1 + i * 2;
                Add(drops[i], new Vector2Int(x, Rows - 2), 0);
            }

            for (var y = 0; y < Rows; y++)
                for (var x = 0; x < Columns; x++)
                {
                    var cell = new Vector2Int(x, y);
                    if (_cells[x, y] != null) continue;
                    var item = Add(RandomId(), cell, 0);
                    for (var attempt = 0; attempt < 20 && MatchResolver.MakesRun(this, cell); attempt++)
                    {
                        Remove(item);
                        item = Add(RandomId(), cell, 0);
                    }
                }
            PlaceObstacles(locks, mud);
            if (!MatchResolver.HasPossibleMove(this)) Shuffle();
        }

        // Egitim icin tahtayi verilen desenle yeniden dizer.
        public void Plant(System.Func<Vector2Int, string> pattern)
        {
            for (var i = _items.Count - 1; i >= 0; i--) Remove(_items[i]);
            for (var y = 0; y < Rows; y++)
                for (var x = 0; x < Columns; x++)
                {
                    var cell = new Vector2Int(x, y);
                    var id = pattern(cell);
                    Add(id, cell, ItemDatabase.IsBlocker(id) ? 1 : 0).GetComponent<ItemAnimator>().Squash();
                }
        }

        public BoardItem Add(string id, Vector2Int cell, int hp = 0)
        {
            var item = _pool.Get(Template(id), World(cell), Quaternion.identity).GetComponent<BoardItem>();
            item.Setup(id, hp);
            item.LockHp = 0;
            ItemArt.BuildLock(item.transform, null, 0);
            item.Cell = cell;
            if (id != BoardEvolutionController.PineconeId)
                ItemArt.Build(item.transform, id, id == "Stump" ? hp : _stages.TryGetValue(id, out var stage) ? stage : 0);
            _cells[cell.x, cell.y] = item;
            _items.Add(item);
            return item;
        }

        public void Remove(BoardItem item)
        {
            _cells[item.Cell.x, item.Cell.y] = null;
            _items.Remove(item);
            _pool.Release(item.gameObject);
        }

        public void Swap(Vector2Int a, Vector2Int b)
        {
            var first = _cells[a.x, a.y];
            var second = _cells[b.x, b.y];
            _cells[a.x, a.y] = second;
            _cells[b.x, b.y] = first;
            first.Cell = b;
            second.Cell = a;
        }

        // Bos hucrelere ustteki parcalar iner; kayalar yerinde kalir, parcalar yanlarindan gecer.
        public void Fall()
        {
            for (var x = 0; x < Columns; x++)
                for (var y = 0; y < Rows; y++)
                {
                    if (_cells[x, y] != null) continue;
                    var rockBetween = false;
                    for (var above = y + 1; above < Rows; above++)
                    {
                        var item = _cells[x, above];
                        if (item == null) continue;
                        if (ItemDatabase.IsBlocker(item.ItemId) || item.LockHp > 0) { rockBetween = true; continue; }
                        // Hikaye objesi altindaki kaya kirilmadan inemez.
                        if (rockBetween && ItemDatabase.IsStoryDrop(item.ItemId)) continue;
                        _cells[x, above] = null;
                        _cells[x, y] = item;
                        item.Cell = new Vector2Int(x, y);
                        break;
                    }
                }
        }

        // Kalan bosluklar icin yukaridan yeni parcalar dusurur.
        public void Refill()
        {
            for (var x = 0; x < Columns; x++)
            {
                var spawned = 0;
                for (var y = 0; y < Rows; y++)
                {
                    if (_cells[x, y] != null) continue;
                    var cell = new Vector2Int(x, y);
                    var item = Add(RandomId(), cell);
                    if (_random.NextDouble() >= _refillLuck)
                        for (var attempt = 0; attempt < 12 && MatchResolver.MakesRun(this, cell); attempt++)
                        {
                            Remove(item);
                            item = Add(RandomId(), cell);
                        }
                    item.transform.position = World(new Vector2Int(x, Rows + spawned++));
                }
            }
        }

        public void Shuffle()
        {
            var cells = new List<Vector2Int>();
            foreach (var item in _items)
                if (ItemDatabase.IsMatchable(item.ItemId) && item.LockHp == 0) cells.Add(item.Cell);

            for (var attempt = 0; attempt < 50; attempt++)
            {
                for (var i = cells.Count - 1; i > 0; i--)
                {
                    var other = cells[_random.Next(i + 1)];
                    if (other != cells[i]) Swap(cells[i], other);
                }
                if (MatchResolver.Find(this).Count == 0 && MatchResolver.HasPossibleMove(this)) return;
            }
        }

        // Donusum, patlama noktasindan disari dogru dalga halinde yayilir.
        public List<Vector3> ApplyStage(string id, int stage, Vector3 origin)
        {
            _stages[id] = stage;
            var changed = new List<Vector3>();
            foreach (var item in _items)
            {
                if (item.ItemId != id) continue;
                var target = item.transform;
                var at = World(item.Cell);
                changed.Add(at);
                item.GetComponent<ItemAnimator>().Morph(Vector3.Distance(origin, at) * 0.06f, () => ItemArt.Build(target, id, stage));
            }
            return changed;
        }

        public void StyleBomb(BoardItem bomb, string sourceId, int tier, bool isVine)
        {
            var color = ItemArt.ColorOf(sourceId);
            bomb.GetComponent<ItemAnimator>().Pulse = true;
            if (isVine) ItemArt.BuildVine(bomb.transform, color);
            else ItemArt.BuildBomb(bomb.transform, color, tier);
        }

        private string RandomId() => _bag[_random.Next(_bag.Count)];

        private GameObject Template(string id)
        {
            if (_templates.TryGetValue(id, out var template)) return template;
            template = new GameObject(id);
            template.AddComponent<BoardItem>();
            template.AddComponent<ItemAnimator>();
            template.SetActive(false);
            _templates.Add(id, template);
            return template;
        }
    }
}
