using System;
using System.Collections.Generic;
using SquirrelStash.Core.Data;
using SquirrelStash.Core.Events;

namespace SquirrelStash.Gameplay
{
    public sealed class GoalTracker
    {
        private readonly EventAggregator _events;
        private bool _won;

        public IReadOnlyList<GoalData> Goals { get; }
        private readonly int[] _progress;

        public GoalTracker(EventAggregator events, IReadOnlyList<GoalData> goals)
        {
            _events = events;
            Goals = goals;
            _progress = new int[goals.Count];
            events.Subscribe<MatchResolvedEvent>(e => Add("Match", e.ItemId, e.Count));
            events.Subscribe<ItemsClearedEvent>(e => Add("Match", e.ItemId, e.Count));
            events.Subscribe<BlockerBrokenEvent>(e => Add("BlockerBreak", e.ItemId, 1));
            events.Subscribe<StoryDroppedEvent>(e => Add("DropToGround", e.ItemId, 1));
            events.Subscribe<BossDamagedEvent>(e => Add("Boss", e.BossId, e.Amount));
            events.Subscribe<TurnEndedEvent>(_ => CheckWin());
        }

        public int Progress(int index) => _progress[index];

        private void Add(string type, string itemId, int amount)
        {
            for (var i = 0; i < Goals.Count; i++)
                if (Goals[i].type == type && Goals[i].itemId == itemId)
                    _progress[i] = Math.Min(Goals[i].count, _progress[i] + amount);
        }

        private void CheckWin()
        {
            if (_won) return;
            for (var i = 0; i < Goals.Count; i++)
                if (_progress[i] < Goals[i].count) return;
            _won = true;
            _events.Publish(new LevelWonEvent());
        }
    }
}
