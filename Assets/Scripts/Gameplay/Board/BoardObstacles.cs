using System.Collections.Generic;
using UnityEngine;

namespace SquirrelStash.Gameplay
{
    // Katmanli engeller: parcayi saran buz/sarmasik bagi ve hucre zeminindeki camur.
    public sealed partial class BoardSpawner
    {
        private readonly Dictionary<Vector2Int, (int hp, GameObject view)> _mud = new Dictionary<Vector2Int, (int, GameObject)>();

        public void Lock(BoardItem item, string type, int hp)
        {
            item.LockType = type;
            item.LockHp = hp;
            ItemArt.BuildLock(item.transform, type, hp);
        }

        // Bir katman soyar; son katman kirildiysa true.
        public bool PeelLock(BoardItem item)
        {
            item.LockHp--;
            ItemArt.BuildLock(item.transform, item.LockType, item.LockHp);
            item.GetComponent<ItemAnimator>().Squash();
            return item.LockHp == 0;
        }

        private void SetMud(Vector2Int cell, int hp)
        {
            if (_mud.TryGetValue(cell, out var old))
            {
                old.view.SetActive(false);
                Object.Destroy(old.view);
                _mud.Remove(cell);
            }
            if (hp <= 0) return;
            var view = new GameObject("Mud");
            view.transform.position = World(cell) + Vector3.down * 0.5f;
            ItemArt.BuildMud(view.transform, hp);
            _mud[cell] = (hp, view);
        }

        // Hucrede camur varsa bir katman temizler; tamamen temizlendiyse true.
        public bool CleanMud(Vector2Int cell)
        {
            if (!_mud.TryGetValue(cell, out var mud)) return false;
            SetMud(cell, mud.hp - 1);
            return mud.hp == 1;
        }

        private void PlaceObstacles(List<(string id, int hp)> locks, List<int> mud)
        {
            // Buz ve baglar orta siralardaki parcalara dagitilir.
            var targets = new List<BoardItem>();
            foreach (var item in _items)
                if (Core.Data.ItemDatabase.IsMatchable(item.ItemId) && item.Cell.y >= 1 && item.Cell.y <= Rows - 3) targets.Add(item);
            foreach (var entry in locks)
            {
                if (targets.Count == 0) break;
                var index = _random.Next(targets.Count);
                Lock(targets[index], entry.id, entry.hp);
                targets.RemoveAt(index);
            }

            // Camur alt siralara yayilir.
            var cells = new List<Vector2Int>();
            for (var y = 0; y < 3; y++)
                for (var x = 0; x < Columns; x++)
                {
                    var item = Get(new Vector2Int(x, y));
                    if (item == null || !Core.Data.ItemDatabase.IsBlocker(item.ItemId)) cells.Add(new Vector2Int(x, y));
                }
            foreach (var hp in mud)
            {
                if (cells.Count == 0) break;
                var index = _random.Next(cells.Count);
                SetMud(cells[index], hp);
                cells.RemoveAt(index);
            }
        }
    }
}
