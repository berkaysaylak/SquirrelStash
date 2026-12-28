using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SquirrelStash.Gameplay
{
    // Ikonlari kamera kullanmadan dogrudan seffaf dokuya cizer (URP kamera alfasina bagimli degil).
    public sealed class IconStudio : MonoBehaviour
    {
        private const int Size = 256;

        private readonly Dictionary<string, RenderTexture> _icons = new Dictionary<string, RenderTexture>();
        private readonly Queue<(RenderTexture target, string id, int stage)> _pending = new Queue<(RenderTexture, string, int)>();

        public Texture Get(string id, int stage = 0)
        {
            var key = id + stage;
            if (_icons.TryGetValue(key, out var texture) && texture.IsCreated()) return texture;

            var size = id == "Tree" || id == "Squirrel" ? Size * 2 : Size;
            texture = new RenderTexture(size, size, 24) { antiAliasing = 4 };
            texture.Create();
            var previous = RenderTexture.active;
            RenderTexture.active = texture;
            GL.Clear(true, true, Color.clear);
            RenderTexture.active = previous;

            _icons[key] = texture;
            _pending.Enqueue((texture, id, stage));
            return texture;
        }

        private void LateUpdate() => Flush();

        public void Flush()
        {
            while (_pending.Count > 0)
            {
                var (target, id, stage) = _pending.Dequeue();
                Draw(target, id, stage);
            }
        }

        private static void Draw(RenderTexture target, string id, int stage)
        {
            var studio = new GameObject("Icon " + id).transform;
            studio.position = new Vector3(500f, 0f, 0f);
            ItemArt.Build(studio, id, stage);

            var renderers = studio.GetComponentsInChildren<MeshRenderer>();
            var bounds = new Bounds(studio.position, Vector3.zero);
            for (var i = 0; i < renderers.Length; i++)
            {
                if (i == 0) bounds = renderers[i].bounds;
                else bounds.Encapsulate(renderers[i].bounds);
            }

            // Modele gore otomatik kadraj.
            var rotation = Quaternion.Euler(id == "Tree" ? 8f : 76f, 0f, 0f);
            var half = Mathf.Max(bounds.extents.x, id == "Tree" ? bounds.extents.y : bounds.extents.z) * 1.08f + 0.03f;
            var view = Matrix4x4.TRS(bounds.center - rotation * Vector3.forward * 6f, rotation, new Vector3(1f, 1f, -1f)).inverse;
            var projection = Matrix4x4.Ortho(-half, half, -half, half, 0.1f, 20f);

            using (var commands = new CommandBuffer())
            {
                commands.SetRenderTarget(target);
                commands.ClearRenderTarget(true, true, Color.clear);
                commands.SetViewProjectionMatrices(view, projection);
                commands.SetGlobalVector("_MainLightPosition", new Vector4(-0.4f, 0.75f, -0.5f, 0f).normalized);
                for (var pass = 0; pass < 2; pass++)
                    foreach (var renderer in renderers)
                        if (pass < renderer.sharedMaterial.passCount)
                            commands.DrawRenderer(renderer, renderer.sharedMaterial, 0, pass);

                var previous = RenderTexture.active;
                Graphics.ExecuteCommandBuffer(commands);
                RenderTexture.active = previous;
            }

            studio.gameObject.SetActive(false);
            Destroy(studio.gameObject);
        }

        private void OnDestroy()
        {
            foreach (var texture in _icons.Values) texture.Release();
        }
    }
}
