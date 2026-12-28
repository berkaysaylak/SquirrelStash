namespace SquirrelStash.Core.Events
{
    public readonly struct MovesChangedEvent
    {
        public readonly int Remaining;
        public MovesChangedEvent(int remaining) => Remaining = remaining;
    }

    public readonly struct OutOfMovesEvent { }

    public readonly struct PineconeActivatedEvent
    {
        public readonly string ItemId;
        public readonly int Stage;
        public readonly int MatchCount;

        public PineconeActivatedEvent(string itemId, int stage, int matchCount)
        {
            ItemId = itemId;
            Stage = stage;
            MatchCount = matchCount;
        }
    }

    public readonly struct LanguageChangedEvent
    {
        public readonly string Language;
        public LanguageChangedEvent(string language) => Language = language;
    }
}
