using SquirrelStash.Core.Events;

namespace SquirrelStash.Gameplay
{
    // GoalTracker'dan sonra abone olmali.
    public sealed class MoveCounterController
    {
        private readonly EventAggregator _events;
        private bool _won;

        public int Remaining { get; private set; }

        public MoveCounterController(EventAggregator events, int moveLimit)
        {
            _events = events;
            Remaining = moveLimit;
            events.Subscribe<LevelWonEvent>(_ => _won = true);
            events.Subscribe<TurnEndedEvent>(e => { if (e.CostsMove) Consume(); });
            events.Subscribe<ExtraMovesGrantedEvent>(e => Change(e.Amount));
        }

        private void Consume()
        {
            Change(-1);
            if (Remaining == 0 && !_won) _events.Publish(new OutOfMovesEvent());
        }

        private void Change(int delta)
        {
            Remaining += delta;
            _events.Publish(new MovesChangedEvent(Remaining));
        }
    }
}
