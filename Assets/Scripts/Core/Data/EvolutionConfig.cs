using System;

namespace SquirrelStash.Core.Data
{
    [Serializable]
    public sealed class EvolutionConfig
    {
        public const int MaxStage = 2;

        public bool enabled;
        public bool persistWithinLevel;
        public bool spawnPineconeTrigger;
    }
}
