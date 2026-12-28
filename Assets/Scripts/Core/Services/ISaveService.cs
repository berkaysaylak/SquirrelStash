using SquirrelStash.Core.Data;

namespace SquirrelStash.Core.Services
{
    public interface ISaveService
    {
        SaveData Load();
        void Save(SaveData data);
        void Reset();
    }
}
