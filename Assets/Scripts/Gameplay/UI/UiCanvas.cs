using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SquirrelStash.Gameplay
{
    public enum UiKind { Panel, Image, Text, Click, Drag, Clip, Pivot }

    public sealed class UiNode : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IPointerClickHandler
    {
        public RectTransform Rect;
        public Image Image;
        public RawImage Raw;
        public Text Text;
        public Outline Outline;
        public UiCanvas Owner;
        public Vector2 Key;

        public bool Held { get; private set; }
        public Vector2 Screen { get; private set; }
        public Vector2 Delta;
        public bool Tapped;
        private float _travel;

        public void OnPointerDown(PointerEventData e)
        {
            Held = true;
            Screen = e.position;
            _travel = 0f;
        }

        public void OnDrag(PointerEventData e)
        {
            Screen = e.position;
            Delta += e.delta;
            _travel += e.delta.magnitude;
        }

        public void OnPointerUp(PointerEventData e)
        {
            Held = false;
            Screen = e.position;
            Tapped = _travel < UnityEngine.Screen.height * 0.015f;
        }

        public void OnPointerClick(PointerEventData e) => Owner.Clicks.Add(Key);
    }

    // Her karede cizim sirasina gore havuzdaki uGUI ogelerini gunceller.
    public sealed class UiCanvas : MonoBehaviour
    {
        private sealed class Layer
        {
            public readonly List<UiNode> Nodes = new List<UiNode>();
            public int Used;
        }

        public readonly List<Vector2> Clicks = new List<Vector2>();
        private readonly Dictionary<(Transform, UiKind), Layer> _pools = new Dictionary<(Transform, UiKind), Layer>();
        private readonly Dictionary<Transform, int> _order = new Dictionary<Transform, int>();
        private CanvasScaler _scaler;
        private Font _font;

        public RectTransform Root { get; private set; }
        public Sprite Disc { get; private set; }
        public Sprite RingSprite { get; private set; }

        public static UiCanvas Create()
        {
            var go = new GameObject("UiCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.AddComponent<UiCanvas>();
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas._scaler = go.GetComponent<CanvasScaler>();
            canvas._font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            canvas.Disc = Circle(0f);
            canvas.RingSprite = Circle(0.86f);
            canvas.Root = New("Root", go.transform);

            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule))
                    .GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            return canvas;
        }

        public void Begin(float scale, float offsetPixels, float topPixels)
        {
            _scaler.scaleFactor = scale;
            Root.anchoredPosition = new Vector2(offsetPixels / scale, -topPixels / scale);
            _order.Clear();
            foreach (var layer in _pools.Values) layer.Used = 0;
        }

        public void End()
        {
            Clicks.Clear();
            foreach (var layer in _pools.Values)
                for (var i = 0; i < layer.Nodes.Count; i++)
                {
                    var active = i < layer.Used;
                    if (layer.Nodes[i].gameObject.activeSelf != active) layer.Nodes[i].gameObject.SetActive(active);
                }
        }

        public UiNode Take(UiKind kind, Transform parent)
        {
            if (!_pools.TryGetValue((parent, kind), out var layer)) _pools[(parent, kind)] = layer = new Layer();
            if (layer.Used == layer.Nodes.Count) layer.Nodes.Add(Make(kind, parent));
            var node = layer.Nodes[layer.Used++];
            if (!node.gameObject.activeSelf) node.gameObject.SetActive(true);

            _order.TryGetValue(parent, out var index);
            _order[parent] = index + 1;
            if (node.Rect.GetSiblingIndex() != index) node.Rect.SetSiblingIndex(index);
            return node;
        }

        private UiNode Make(UiKind kind, Transform parent)
        {
            var rect = New(kind.ToString(), parent);
            var node = rect.gameObject.AddComponent<UiNode>();
            node.Rect = rect;
            node.Owner = this;
            switch (kind)
            {
                case UiKind.Panel:
                    node.Image = rect.gameObject.AddComponent<Image>();
                    break;
                case UiKind.Image:
                    node.Raw = rect.gameObject.AddComponent<RawImage>();
                    node.Raw.raycastTarget = false;
                    break;
                case UiKind.Text:
                    node.Text = rect.gameObject.AddComponent<Text>();
                    node.Text.font = _font;
                    node.Text.fontStyle = FontStyle.Bold;
                    node.Text.alignment = TextAnchor.MiddleCenter;
                    node.Text.verticalOverflow = VerticalWrapMode.Overflow;
                    node.Text.raycastTarget = false;
                    node.Outline = rect.gameObject.AddComponent<Outline>();
                    node.Outline.effectDistance = new Vector2(1.5f, -1.8f);
                    break;
                case UiKind.Click:
                case UiKind.Drag:
                    // Gorunmez dokunma alani.
                    node.Image = rect.gameObject.AddComponent<Image>();
                    node.Image.color = Color.clear;
                    break;
                case UiKind.Clip:
                    rect.gameObject.AddComponent<RectMask2D>();
                    break;
            }
            return node;
        }

        private static RectTransform New(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = Vector2.zero;
            return rect;
        }

        // Dilimlenebilir, kenari yumusak daire ya da halka.
        private static Sprite Circle(float inner)
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size, size) * 0.5f);
                    var alpha = Mathf.Clamp01(size * 0.5f - distance);
                    if (inner > 0f) alpha *= Mathf.Clamp01(distance - size * 0.5f * inner);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            texture.SetPixels32(pixels);
            texture.Apply();
            var border = inner > 0f ? Vector4.zero : Vector4.one * (size / 2 - 1);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }
    }
}
