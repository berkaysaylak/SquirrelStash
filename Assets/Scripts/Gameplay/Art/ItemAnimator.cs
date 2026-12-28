using System;
using UnityEngine;

namespace SquirrelStash.Gameplay
{
    // Cizgi film hareketleri: nefes alma, inis esnemesi, bomba nabzi ve evrim donusumu.
    public sealed class ItemAnimator : MonoBehaviour
    {
        private const float ShrinkTime = 0.18f;
        private const float GrowTime = 0.5f;

        private float _phase, _squash, _delay, _morph;
        private Action _swap;

        public bool Pulse { get; set; }
        public bool IsAnimating => _morph >= 0f || _squash >= 0f;

        private void OnEnable()
        {
            _phase = UnityEngine.Random.value * 6.28f;
            _squash = _morph = -1f;
            _swap = null;
            Pulse = false;
            transform.localScale = Vector3.one;
            transform.localRotation = Quaternion.identity;
        }

        public void Squash() => _squash = 0f;

        // Kuculur, modeli degistirir, donerek ve tasarak buyur.
        public void Morph(float delay, Action swap)
        {
            _delay = delay;
            _swap = swap;
            _morph = 0f;
        }

        private void Update()
        {
            _phase += Time.deltaTime * (Pulse ? 8f : 2.2f);
            var breathe = Mathf.Sin(_phase) * (Pulse ? 0.12f : 0.025f);
            var scale = new Vector3(1f + breathe, 1f, 1f + (Pulse ? breathe : -breathe));
            var spin = 0f;

            if (_squash >= 0f)
            {
                _squash += Time.deltaTime / 0.35f;
                var k = Mathf.Sin(_squash * Mathf.PI * 3f) * (1f - _squash) * 0.28f;
                scale = Vector3.Scale(scale, new Vector3(1f + k, 1f, 1f - k));
                if (_squash >= 1f) _squash = -1f;
            }

            if (_morph >= 0f)
            {
                if (_delay > 0f) _delay -= Time.deltaTime;
                else
                {
                    _morph += Time.deltaTime;
                    if (_morph < ShrinkTime) scale *= Mathf.Lerp(1f, 0.15f, _morph / ShrinkTime);
                    else
                    {
                        _swap?.Invoke();
                        _swap = null;
                        var t = Mathf.Clamp01((_morph - ShrinkTime) / GrowTime);
                        var back = 1f + 2.7f * Mathf.Pow(t - 1f, 3f) + 1.7f * Mathf.Pow(t - 1f, 2f);
                        scale *= Mathf.LerpUnclamped(0.15f, 1f, back * 1.05f - 0.05f * t);
                        spin = (1f - t) * (1f - t) * 360f;
                        if (t >= 1f) _morph = -1f;
                    }
                }
            }

            transform.localScale = scale;
            transform.localRotation = Quaternion.Euler(0f, spin, 0f);
        }
    }
}
