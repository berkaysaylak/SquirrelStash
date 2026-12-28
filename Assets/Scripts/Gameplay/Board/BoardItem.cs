using UnityEngine;

namespace SquirrelStash.Gameplay
{
    public sealed class BoardItem : MonoBehaviour
    {
        public string ItemId { get; private set; }
        public UnityEngine.Vector2Int Cell { get; set; }
        public int Hp { get; private set; }
        public string LockType { get; set; }
        public int LockHp { get; set; }

        public void Setup(string itemId, int hp)
        {
            ItemId = itemId;
            Hp = hp;
        }

        public bool Damage() => --Hp <= 0;
    }
}
