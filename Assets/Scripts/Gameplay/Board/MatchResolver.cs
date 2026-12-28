using System.Collections.Generic;
using SquirrelStash.Core.Data;
using UnityEngine;

namespace SquirrelStash.Gameplay
{
    public sealed class MatchGroup
    {
        public string ItemId;
        public readonly List<Vector2Int> Cells = new List<Vector2Int>();
    }

    public static class MatchResolver
    {
        private const int MinRun = 3;
        private static readonly Vector2Int[] Axes = { Vector2Int.right, Vector2Int.up };

        // Uzunluk siniri yok: kesintisiz zincirin tamami alinir; kesisen zincirler birlesir (L/T).
        public static List<MatchGroup> Find(BoardSpawner board)
        {
            var groups = new List<MatchGroup>();
            foreach (var axis in Axes)
                for (var x = 0; x < BoardSpawner.Columns; x++)
                    for (var y = 0; y < BoardSpawner.Rows; y++)
                    {
                        var start = new Vector2Int(x, y);
                        var id = Id(board, start);
                        if (id == null || Id(board, start - axis) == id) continue;

                        var run = new List<Vector2Int>();
                        for (var cell = start; Id(board, cell) == id; cell += axis) run.Add(cell);
                        if (run.Count >= MinRun) Merge(groups, id, run);
                    }
            return groups;
        }

        public static bool MakesRun(BoardSpawner board, Vector2Int cell)
        {
            var id = Id(board, cell);
            if (id == null) return false;
            foreach (var axis in Axes)
            {
                var length = 1;
                for (var next = cell + axis; Id(board, next) == id; next += axis) length++;
                for (var next = cell - axis; Id(board, next) == id; next -= axis) length++;
                if (length >= MinRun) return true;
            }
            return false;
        }

        public static bool HasPossibleMove(BoardSpawner board)
        {
            foreach (var item in board.Items)
                if (item.ItemId == BoardEvolutionController.PineconeId) return true;
            return TryFindMove(board, out _, out _);
        }

        public static bool TryFindMove(BoardSpawner board, out Vector2Int a, out Vector2Int b)
        {
            for (var x = 0; x < BoardSpawner.Columns; x++)
                for (var y = 0; y < BoardSpawner.Rows; y++)
                    foreach (var axis in Axes)
                    {
                        a = new Vector2Int(x, y);
                        b = a + axis;
                        if (Id(board, a) == null || Id(board, b) == null) continue;
                        if (board.Get(a).LockHp > 0 || board.Get(b).LockHp > 0) continue;
                        board.Swap(a, b);
                        var found = MakesRun(board, a) || MakesRun(board, b);
                        board.Swap(a, b);
                        if (found) return true;
                    }
            a = b = default;
            return false;
        }

        private static string Id(BoardSpawner board, Vector2Int cell)
        {
            var item = board.Get(cell);
            return item != null && ItemDatabase.IsMatchable(item.ItemId) ? item.ItemId : null;
        }

        private static void Merge(List<MatchGroup> groups, string id, List<Vector2Int> run)
        {
            var target = new MatchGroup { ItemId = id };
            target.Cells.AddRange(run);
            for (var i = groups.Count - 1; i >= 0; i--)
            {
                if (groups[i].ItemId != id || !groups[i].Cells.Exists(run.Contains)) continue;
                foreach (var cell in groups[i].Cells)
                    if (!target.Cells.Contains(cell)) target.Cells.Add(cell);
                groups.RemoveAt(i);
            }
            groups.Add(target);
        }
    }
}
