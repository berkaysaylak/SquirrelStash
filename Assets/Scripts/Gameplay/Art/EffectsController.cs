using System.Collections;
using System.Collections.Generic;
using SquirrelStash.Core.Events;
using UnityEngine;

namespace SquirrelStash.Gameplay
{
    // Yalnizca gorsel geri bildirim; oyun kurallarina dokunmaz.
    public sealed class EffectsController : MonoBehaviour
    {
        private Camera _camera;
        private EvolutionState _evolution;
        private float _halfExtent;
        private int _running;

        public bool Busy => _running > 0;

        private void Run(IEnumerator routine) => StartCoroutine(Track(routine));

        private IEnumerator Track(IEnumerator routine)
        {
            _running++;
            yield return routine;
            _running--;
        }

        public void Init(EventAggregator events, Camera camera, EvolutionState evolution, float halfExtent)
        {
            _camera = camera;
            _evolution = evolution;
            _halfExtent = halfExtent;
            events.Subscribe<ItemsPickedEvent>(OnPicked);
            events.Subscribe<ExplosionEvent>(OnExplosion);
            events.Subscribe<ItemEvolvedEvent>(OnEvolved);
        }

        private void OnPicked(ItemsPickedEvent message)
        {
            var target = _camera.ViewportToWorldPoint(new Vector3(0.5f, 0.9f, 9f));
            var stage = _evolution.Stage(message.ItemId);
            for (var i = 0; i < message.Positions.Count; i++)
            {
                var ghost = new GameObject("Ghost").transform;
                ghost.SetParent(transform);
                ghost.position = message.Positions[i];
                ItemArt.Build(ghost, message.ItemId, stage);
                Run(Fly(ghost, target, i * 0.05f));
                Burst(message.Positions[i], ItemArt.ColorOf(message.ItemId), 6);
            }
        }

        private void OnEvolved(ItemEvolvedEvent message)
        {
            Run(Ring(message.Origin, 3f));
            Run(Ring(message.Origin, 5f));
            foreach (var position in message.Positions)
                Run(Sparkle(position, 0.2f + Vector3.Distance(message.Origin, position) * 0.06f));
        }

        // Yukselen yildizlar.
        private IEnumerator Sparkle(Vector3 at, float delay)
        {
            yield return new WaitForSeconds(delay);
            Burst(at, new Color(1f, 0.92f, 0.35f), 8);
            var star = ItemArt.Build(new GameObject("Spark").transform, "SunShard", 0).parent;
            star.SetParent(transform);
            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
            {
                star.position = at + new Vector3(0f, 1f + t, t * 0.9f);
                star.localScale = Vector3.one * (Mathf.Sin(t * Mathf.PI) * 0.75f);
                star.localRotation = Quaternion.Euler(0f, t * 360f, 0f);
                yield return null;
            }
            Destroy(star.gameObject);
        }

        // Iki bomba sarmal cizerek birlesir, ardindan ust uste sok dalgalari.
        public IEnumerator Merge(Transform first, Transform second)
        {
            var a = first.position;
            var b = second.position;
            var middle = (a + b) * 0.5f;
            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
            {
                var turn = Quaternion.Euler(0f, t * t * 900f, 0f);
                var lift = Vector3.up * (Mathf.Sin(t * Mathf.PI * 0.5f) * 1.5f);
                var spread = 1f - t + Mathf.Sin(t * Mathf.PI) * 0.6f;
                first.position = middle + turn * (a - middle) * spread + lift;
                second.position = middle + turn * (b - middle) * spread + lift;
                first.localScale = second.localScale = Vector3.one * (1f + t);
                Burst(first.position, new Color(1f, 0.4f, 0.8f), 1);
                Burst(second.position, new Color(0.35f, 0.85f, 1f), 1);
                yield return null;
            }
            foreach (var radius in new[] { 2f, 3.5f, 5f }) Run(Ring(middle, radius));
            Burst(middle, Color.white, 30);
            Burst(middle, new Color(1f, 0.4f, 0.8f), 20);
            Burst(middle, new Color(0.35f, 0.85f, 1f), 20);
        }

        private void OnExplosion(ExplosionEvent message)
        {
            Burst(message.Origin, Color.white, 16);
            if (message.IsVine)
            {
                Run(Sweep(message.Origin, Vector3.right));
                Run(Sweep(message.Origin, Vector3.left));
                Run(Sweep(message.Origin, Vector3.forward));
                Run(Sweep(message.Origin, Vector3.back));
                return;
            }
            Burst(message.Origin, new Color(1f, 0.55f, 0.1f), 30);
            Run(Ring(message.Origin, message.Radius));
        }

        private IEnumerator Fly(Transform ghost, Vector3 target, float delay)
        {
            var start = ghost.position;
            yield return new WaitForSeconds(delay);
            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.3f)
            {
                ghost.position = Vector3.Lerp(start, target, t * t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 1.5f;
                ghost.localScale = Vector3.one * Mathf.Lerp(1.15f, 0.6f, t);
                yield return null;
            }
            Destroy(ghost.gameObject);
        }

        private IEnumerator Ring(Vector3 origin, float radius)
        {
            var parts = new List<Transform>();
            for (var i = 0; i < 24; i++)
                parts.Add(ItemArt.Part(transform, ItemArt.Sphere, new Color(1f, 0.85f, 0.3f), origin, Vector3.one * 0.25f).transform);
            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
            {
                for (var i = 0; i < parts.Count; i++)
                {
                    parts[i].position = origin + Quaternion.Euler(0f, i * 15f, 0f) * Vector3.forward * (radius * t);
                    parts[i].localScale = Vector3.one * (0.3f * (1f - t));
                }
                yield return null;
            }
            foreach (var part in parts) Destroy(part.gameObject);
        }

        private IEnumerator Sweep(Vector3 origin, Vector3 direction)
        {
            var parts = new List<GameObject>();
            for (var distance = 0f; distance < _halfExtent * 2f; distance += 0.35f)
            {
                var wave = Vector3.Cross(Vector3.up, direction) * (Mathf.Sin(distance * 5f) * 0.18f);
                var at = origin + direction * distance + wave;
                if (Mathf.Abs(at.x) > _halfExtent || Mathf.Abs(at.z) > _halfExtent) break;
                parts.Add(ItemArt.Part(transform, ItemArt.Sphere, new Color(0.14f, 0.5f, 0.2f), at, Vector3.one * 0.28f));
                if (parts.Count % 3 == 0) Burst(at, new Color(0.35f, 0.75f, 0.25f), 3);
                yield return new WaitForSeconds(0.015f);
            }
            yield return new WaitForSeconds(0.25f);
            foreach (var part in parts) Destroy(part);
        }

        private void Burst(Vector3 origin, Color color, int count)
        {
            for (var i = 0; i < count; i++)
            {
                var spark = ItemArt.Part(transform, ItemArt.Sphere, color, origin, Vector3.one * 0.13f, Random.insideUnitSphere * 180f);
                var velocity = new Vector3(Random.Range(-3f, 3f), Random.Range(2f, 5f), Random.Range(-3f, 3f));
                Run(Spark(spark.transform, velocity));
            }
        }

        private IEnumerator Spark(Transform spark, Vector3 velocity)
        {
            var size = spark.localScale;
            for (var t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                velocity += Vector3.down * (14f * Time.deltaTime);
                spark.position += velocity * Time.deltaTime;
                spark.localScale = size * (1f - t * 2f);
                yield return null;
            }
            Destroy(spark.gameObject);
        }
    }
}
