using System;
using System.Collections.Generic;
using SquirrelStash.Core.Events;
using UnityEngine;

namespace SquirrelStash.Gameplay
{
    [Serializable]
    public sealed class LocalizationFile
    {
        public List<LocalizationEntry> entries;
    }

    [Serializable]
    public sealed class LocalizationEntry
    {
        public string key;
        public string value;
    }

    public sealed class LocalizationService
    {
        private readonly Dictionary<string, Dictionary<string, string>> _tables = new Dictionary<string, Dictionary<string, string>>();

        public string Language { get; private set; }

        public LocalizationService(EventAggregator events, string language)
        {
            Language = string.IsNullOrEmpty(language) ? "tr" : language;
            events.Subscribe<LanguageChangedEvent>(e => Language = e.Language);
        }

        public void AddTable(string language, string json)
        {
            var table = new Dictionary<string, string>();
            foreach (var entry in JsonUtility.FromJson<LocalizationFile>(json).entries)
                table[entry.key] = entry.value;
            _tables[language] = table;
        }

        public string Get(string key, params object[] args)
        {
            if (!_tables.TryGetValue(Language, out var table) || !table.TryGetValue(key, out var value)) return key;
            return args.Length == 0 ? value : string.Format(value, args);
        }
    }
}
