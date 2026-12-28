using System.Collections.Generic;
using SquirrelStash.Core.Data;

namespace SquirrelStash.Gameplay
{
    // Level icinde turlerin evrim asamasi. Asama tur bazli oldugu icin eslesme itemId ile tutarli kalir.
    public sealed class EvolutionState
    {
        private readonly Dictionary<string, int> _stages = new Dictionary<string, int>();

        public int Stage(string itemId) => _stages.TryGetValue(itemId, out var stage) ? stage : 0;

        public bool TryEvolve(string itemId)
        {
            var stage = Stage(itemId);
            if (stage >= EvolutionConfig.MaxStage) return false;
            _stages[itemId] = stage + 1;
            return true;
        }
    }
}
