using System;
using SquirrelStash.Core.Data;
using SquirrelStash.Core.Events;
using UnityEngine;

namespace SquirrelStash.Gameplay
{
    // Sesler kodla sentezlenir; harici ses dosyasi gerekmez.
    public sealed class AudioController : MonoBehaviour
    {
        private const int Rate = 22050;

        private AudioSource _sfx, _bgm;
        private AudioClip _pick, _match, _boom, _win, _wood, _boing, _chime;

        private void Awake()
        {
            _sfx = gameObject.AddComponent<AudioSource>();
            _bgm = gameObject.AddComponent<AudioSource>();
            _pick = Tone("pick", 0.09f, t => Mathf.Sin(6.283f * (520f + 2500f * t) * t) * (1f - t / 0.09f));
            _match = Notes("match", 0.09f, 660f, 880f, 1100f);
            _win = Notes("win", 0.16f, 523f, 659f, 784f, 1047f);
            var noise = new System.Random(3);
            _boom = Tone("boom", 0.4f, t => ((float)noise.NextDouble() - 0.5f + Mathf.Sin(6.283f * 70f * t)) * Mathf.Exp(-9f * t));

            _wood = Tone("wood", 0.12f, t => (Mathf.Sin(6.283f * 300f * t) + 0.5f * Mathf.Sin(6.283f * 810f * t)) * Mathf.Exp(-38f * t) * 0.7f);
            _boing = Tone("boing", 0.2f, t => Mathf.Sin(6.283f * (240f * t + 900f * t * t)) * Mathf.Exp(-14f * t) * 0.8f);
            _chime = Tone("chime", 0.3f, t => (Mathf.Sin(6.283f * 988f * t) + 0.6f * Mathf.Sin(6.283f * 1480f * t)) * Mathf.Exp(-12f * t) * 0.45f);

            // Yavas, yumusak girisli notalar ve alt oktav.
            var melody = new[] { 262f, 330f, 392f, 330f, 349f, 440f, 392f, 330f, 294f, 349f, 440f, 392f, 330f, 294f, 262f, 262f };
            _bgm.clip = Tone("bgm", melody.Length * 0.75f, t =>
            {
                var index = Mathf.Min((int)(t / 0.75f), melody.Length - 1);
                var local = t - index * 0.75f;
                var envelope = Mathf.Min(1f, local * 8f) * Mathf.Pow(Mathf.Max(0f, 1f - local / 0.75f), 1.5f);
                return (Mathf.Sin(6.283f * melody[index] * local) * 0.45f + Mathf.Sin(3.1415f * melody[index & ~3] * local) * 0.3f) * envelope;
            });
            _bgm.loop = true;
            _bgm.Play();
        }

        public void Bind(EventAggregator events)
        {
            events.Subscribe<ItemsPickedEvent>(e => _sfx.PlayOneShot(e.ItemId == "Acorn" ? _wood : e.ItemId == "Mushroom" ? _boing : _chime));
            events.Subscribe<MatchResolvedEvent>(_ => _sfx.PlayOneShot(_match));
            events.Subscribe<ExplosionEvent>(_ => _sfx.PlayOneShot(_boom));
            events.Subscribe<LevelWonEvent>(_ => _sfx.PlayOneShot(_win));
        }

        public void PlayPurchase()
        {
            _sfx.PlayOneShot(_match);
            _sfx.PlayOneShot(_pick);
        }

        public void Apply(SettingsData settings)
        {
            _sfx.volume = settings.masterVolume * settings.sfxVolume;
            _bgm.volume = settings.masterVolume * settings.bgmVolume * 0.35f;
        }

        private static AudioClip Notes(string name, float length, params float[] frequencies) =>
            Tone(name, length * frequencies.Length, t =>
            {
                var index = Mathf.Min((int)(t / length), frequencies.Length - 1);
                var local = t - index * length;
                var envelope = Mathf.Min(1f, local * 60f) * Mathf.Max(0f, 1f - local / length);
                return Mathf.Sin(6.283f * frequencies[index] * local) * envelope * 0.6f;
            });

        private static AudioClip Tone(string name, float seconds, Func<float, float> wave)
        {
            var samples = new float[(int)(seconds * Rate)];
            for (var i = 0; i < samples.Length; i++) samples[i] = Mathf.Clamp(wave(i / (float)Rate), -1f, 1f);
            var clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
