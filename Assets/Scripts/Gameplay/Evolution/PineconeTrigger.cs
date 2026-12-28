using UnityEngine;

namespace SquirrelStash.Gameplay
{
    public sealed class PineconeTrigger : MonoBehaviour
    {
        public string SourceItemId { get; private set; }
        public int Stage { get; private set; }
        public int MatchCount { get; private set; }

        // 0-3: asama, 5+ eslesme bir kademe daha ekler.
        public int Tier => Mathf.Min(3, Stage + (MatchCount >= 5 ? 1 : 0));

        public bool IsVine { get; private set; }

        public void Arm(string sourceItemId, int stage, int matchCount, bool isVine)
        {
            IsVine = isVine;
            SourceItemId = sourceItemId;
            Stage = stage;
            MatchCount = matchCount;
        }
    }
}
