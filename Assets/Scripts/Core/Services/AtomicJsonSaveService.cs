using System;
using System.IO;
using SquirrelStash.Core.Data;
using UnityEngine;

namespace SquirrelStash.Core.Services
{
    public sealed class AtomicJsonSaveService : ISaveService
    {
        private readonly string _path;
        private readonly string _tempPath;
        private readonly string _backupPath;

        public AtomicJsonSaveService(string directory)
        {
            _path = Path.Combine(directory, "save.json");
            _tempPath = _path + ".tmp";
            _backupPath = _path + ".bak";
        }

        public SaveData Load()
        {
            if (TryRead(_path, out var data)) return data;
            if (TryRead(_backupPath, out data)) return data;
            return new SaveData();
        }

        public void Save(SaveData data)
        {
            File.WriteAllText(_tempPath, JsonUtility.ToJson(data));
            if (!TryRead(_tempPath, out _))
                throw new IOException("Save verification failed: " + _tempPath);

            // Ana dosya bozuksa saglam yedegin uzerine yazma.
            if (TryRead(_path, out _)) File.Replace(_tempPath, _path, _backupPath);
            else
            {
                File.Delete(_path);
                File.Move(_tempPath, _path);
            }
        }

        // Satin alinanlar ve ayarlar korunur, yalnizca ilerleme sifirlanir.
        public void Reset()
        {
            var data = Load();
            data.highestCompletedLevel = 0;
            data.treeGrowth = 0;
            data.levelResults.Clear();
            data.prologueSeen = false;
            data.scenesSeen = 0;
            Save(data);
        }

        private static bool TryRead(string path, out SaveData data)
        {
            data = null;
            if (!File.Exists(path)) return false;
            try
            {
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                return data != null && data.version > 0;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }
    }
}
