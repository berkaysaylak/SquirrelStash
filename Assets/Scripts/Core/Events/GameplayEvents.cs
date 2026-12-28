using System.Collections.Generic;
using UnityEngine;

namespace SquirrelStash.Core.Events
{
    public readonly struct ItemsPickedEvent
    {
        public readonly string ItemId;
        public readonly IReadOnlyList<Vector3> Positions;
        public ItemsPickedEvent(string itemId, IReadOnlyList<Vector3> positions)
        {
            ItemId = itemId;
            Positions = positions;
        }
    }

    public readonly struct MatchResolvedEvent
    {
        public readonly string ItemId;
        public readonly int Count;
        public readonly IReadOnlyList<Vector3> Positions;
        public MatchResolvedEvent(string itemId, int count, IReadOnlyList<Vector3> positions)
        {
            Positions = positions;
            ItemId = itemId;
            Count = count;
        }
    }

    public readonly struct BlockerBrokenEvent
    {
        public readonly string ItemId;
        public BlockerBrokenEvent(string itemId) => ItemId = itemId;
    }

    public readonly struct StoryDroppedEvent
    {
        public readonly string ItemId;
        public StoryDroppedEvent(string itemId) => ItemId = itemId;
    }

    public readonly struct ItemEvolvedEvent
    {
        public readonly string ItemId;
        public readonly int Stage;
        public readonly Vector3 Origin;
        public readonly IReadOnlyList<Vector3> Positions;
        public ItemEvolvedEvent(string itemId, int stage, Vector3 origin, IReadOnlyList<Vector3> positions)
        {
            ItemId = itemId;
            Stage = stage;
            Origin = origin;
            Positions = positions;
        }
    }

    public readonly struct ExplosionEvent
    {
        public readonly Vector3 Origin;
        public readonly float Radius;
        public readonly bool IsVine;
        public ExplosionEvent(Vector3 origin, float radius, bool isVine)
        {
            Origin = origin;
            Radius = radius;
            IsVine = isVine;
        }
    }

    public readonly struct BossDamagedEvent
    {
        public readonly string BossId;
        public readonly int Amount;
        public BossDamagedEvent(string bossId, int amount)
        {
            BossId = bossId;
            Amount = amount;
        }
    }

    public readonly struct TurnEndedEvent
    {
        public readonly bool CostsMove;
        public TurnEndedEvent(bool costsMove) => CostsMove = costsMove;
    }

    public readonly struct ItemsClearedEvent
    {
        public readonly string ItemId;
        public readonly int Count;
        public ItemsClearedEvent(string itemId, int count)
        {
            ItemId = itemId;
            Count = count;
        }
    }
    public readonly struct LevelWonEvent { }
    public readonly struct ExtraMovesGrantedEvent
    {
        public readonly int Amount;
        public ExtraMovesGrantedEvent(int amount) => Amount = amount;
    }
}
