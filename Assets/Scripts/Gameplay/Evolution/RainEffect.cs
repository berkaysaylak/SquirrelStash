using System.Collections;
using UnityEngine;

namespace SquirrelStash.Gameplay
{
    // Kisa omurlu yagmur efekti; damlalar dusunce kendini yok eder.
    public sealed class RainEffect : MonoBehaviour
    {
        private const int DropCount = 40;
        private const float Duration = 0.8f;

        public static int Active { get; private set; }
        private void OnEnable() => Active++;
        private void OnDisable() => Active--;

        public static void Play(Transform parent, float halfWidth)
        {
            var rain = new GameObject("Rain").AddComponent<RainEffect>();
            rain.transform.SetParent(parent);
            rain.StartCoroutine(rain.Fall(halfWidth));
        }

        private IEnumerator Fall(float halfWidth)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", new Color(0.35f, 0.65f, 1f));
            for (var i = 0; i < DropCount; i++)
            {
                var drop = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(drop.GetComponent<Collider>());
                drop.GetComponent<Renderer>().SetPropertyBlock(block);
                drop.transform.SetParent(transform);
                drop.transform.position = new Vector3(Random.Range(-halfWidth, halfWidth), Random.Range(2f, 6f), Random.Range(-halfWidth, halfWidth));
                drop.transform.localScale = new Vector3(0.05f, 0.35f, 0.05f);
            }

            for (var time = 0f; time < Duration; time += Time.deltaTime)
            {
                transform.position += Vector3.down * (7f * Time.deltaTime);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
