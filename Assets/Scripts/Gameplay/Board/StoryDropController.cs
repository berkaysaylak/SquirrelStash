using System.Collections.Generic;
using SquirrelStash.Core.Data;
using SquirrelStash.Core.Events;

namespace SquirrelStash.Gameplay
{
    // Alt satira ulasan hikaye objesi topraga akar.
    public sealed class StoryDropController
    {
        private readonly EventAggregator _events;
        private readonly BoardSpawner _board;

        public StoryDropController(EventAggregator events, BoardSpawner board)
        {
            _events = events;
            _board = board;
        }

        public bool CollectGrounded()
        {
            var grounded = new List<BoardItem>();
            foreach (var item in _board.Items)
                if (ItemDatabase.IsStoryDrop(item.ItemId) && item.Cell.y == 0) grounded.Add(item);

            foreach (var item in grounded)
            {
                var id = item.ItemId;
                _board.Remove(item);
                _events.Publish(new StoryDroppedEvent(id));
            }
            return grounded.Count > 0;
        }
    }
}
