using System.Collections.Generic;
using SquirrelStash.Core.Data;
using SquirrelStash.Core.Events;
using UnityEngine;

namespace SquirrelStash.Gameplay
{
    public sealed class BlockerController
    {
        // Yalnizca dik komsular.
        private const float HitRadius = BoardSpawner.Spacing * 1.1f;

        private readonly EventAggregator _events;
        private readonly BoardSpawner _board;

        public BlockerController(EventAggregator events, BoardSpawner board)
        {
            _events = events;
            _board = board;
            events.Subscribe<ItemsPickedEvent>(OnMatched);
        }

        public void Damage(BoardItem rock)
        {
            if (!rock.Damage())
            {
                if (rock.ItemId == "Stump") ItemArt.Build(rock.transform, rock.ItemId, rock.Hp);
                rock.GetComponent<ItemAnimator>().Squash();
                return;
            }
            var id = rock.ItemId;
            _board.Remove(rock);
            _events.Publish(new BlockerBrokenEvent(id));
        }

        // Kilitli parca yok olmaz, bir katman kaybeder.
        public bool Absorb(BoardItem item)
        {
            if (item.LockHp == 0) return false;
            var type = item.LockType;
            if (_board.PeelLock(item)) _events.Publish(new BlockerBrokenEvent(type));
            return true;
        }

        public void CleanCell(UnityEngine.Vector2Int cell)
        {
            if (_board.CleanMud(cell)) _events.Publish(new BlockerBrokenEvent("Mud"));
        }

        private void OnMatched(ItemsPickedEvent message)
        {
            var hit = new List<BoardItem>();
            foreach (var item in _board.Items)
            {
                if (!ItemDatabase.IsBlocker(item.ItemId)) continue;
                var at = BoardSpawner.World(item.Cell);
                foreach (var position in message.Positions)
                    if (Vector3.Distance(at, position) <= HitRadius)
                    {
                        hit.Add(item);
                        break;
                    }
            }
            foreach (var rock in hit) Damage(rock);
        }
    }
}
