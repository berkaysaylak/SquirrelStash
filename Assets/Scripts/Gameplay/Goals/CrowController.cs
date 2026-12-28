using System.Collections.Generic;
using SquirrelStash.Core.Events;
using UnityEngine;

namespace SquirrelStash.Gameplay
{
    // Her 10 levelde agaca dadanan karga: eslesme ve bombayla kovulur, ara ara parca baglar.
    public sealed class CrowController
    {
        public const string Id = "Crow";
        private const int AttackEvery = 3;

        private readonly EventAggregator _events;
        private readonly BoardSpawner _board;
        private int _moves;

        public int Health { get; }
        public int Damage { get; private set; }
        public float HitTime { get; private set; } = -10f;
        public float AttackTime { get; private set; } = -10f;

        public CrowController(EventAggregator events, BoardSpawner board, int health)
        {
            _events = events;
            _board = board;
            Health = health;
            events.Subscribe<MatchResolvedEvent>(e => Hit(e.Count >= 4 ? 3 : 1));
            events.Subscribe<PineconeActivatedEvent>(_ => Hit(4));
            events.Subscribe<TurnEndedEvent>(e => { if (e.CostsMove) Attack(); });
        }

        private void Hit(int amount)
        {
            if (Damage >= Health) return;
            amount = Mathf.Min(amount, Health - Damage);
            Damage += amount;
            HitTime = Time.time;
            _events.Publish(new BossDamagedEvent(Id, amount));
        }

        private void Attack()
        {
            if (Damage >= Health || ++_moves % AttackEvery != 0) return;
            var targets = new List<BoardItem>();
            foreach (var item in _board.Items)
                if (Core.Data.ItemDatabase.IsMatchable(item.ItemId) && item.LockHp == 0) targets.Add(item);
            if (targets.Count == 0) return;
            _board.Lock(targets[Random.Range(0, targets.Count)], "Bound", 2);
            AttackTime = Time.time;
        }
    }
}
