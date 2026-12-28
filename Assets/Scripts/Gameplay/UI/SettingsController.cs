using System;
using SquirrelStash.Core.Data;
using SquirrelStash.Core.Events;
using SquirrelStash.Core.Services;

namespace SquirrelStash.Gameplay
{
    public sealed class SettingsController
    {
        private readonly EventAggregator _events;
        private readonly ISaveService _save;
        private readonly AudioController _audio;

        public SettingsData Settings { get; private set; }

        public SettingsController(EventAggregator events, ISaveService save, AudioController audio)
        {
            _events = events;
            _save = save;
            _audio = audio;
            Settings = save.Load().settings;
            _audio.Apply(Settings);
        }

        public void SetVolumes(float master, float sfx, float bgm)
        {
            Settings.masterVolume = master;
            Settings.sfxVolume = sfx;
            Settings.bgmVolume = bgm;
            _audio.Apply(Settings);
        }

        public void SetLanguage(string language)
        {
            Settings.language = language;
            _events.Publish(new LanguageChangedEvent(language));
            Persist();
        }

        public void Persist()
        {
            var data = _save.Load();
            data.settings = Settings;
            _save.Save(data);
        }

        public void ResetProgress() => _save.Reset();
    }

    public interface IAdService
    {
        void ShowRewarded(Action<bool> completed);
    }

    // Gercek reklam SDK'si baglanana kadar odulu hemen verir.
    public sealed class StubAdService : IAdService
    {
        public void ShowRewarded(Action<bool> completed) => completed(true);
    }
}
