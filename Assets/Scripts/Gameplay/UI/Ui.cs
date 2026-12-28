using UnityEngine;

namespace SquirrelStash.Gameplay
{
    public struct DragState
    {
        public bool Held, Tapped;
        // Alana goreli sanal nokta ve bu karedeki kayma.
        public Vector2 Point, Delta;
    }

    // 400 birimlik sanal tasarimi uGUI uzerine cizen kisayollar.
    public static class Ui
    {
        public static float S { get; private set; }
        public static float Height { get; private set; }
        // Centik ve ust cubuk payi (piksel).
        public static float Top { get; private set; }
        public static float Offset => _offset;
        public static bool Interactive = true;

        private static UiCanvas _canvas;
        private static float _offset;
        private static Transform _parent;
        private static Vector2 _origin;
        private static readonly System.Collections.Generic.Stack<(Transform, Vector2)> Groups = new System.Collections.Generic.Stack<(Transform, Vector2)>();

        public static readonly Color Ink = new Color(0.33f, 0.17f, 0.07f);
        public static readonly Color Wood = new Color(0.55f, 0.32f, 0.15f);
        public static readonly Color Paper = new Color(1f, 0.95f, 0.82f);
        public static readonly Color Orange = new Color(1f, 0.56f, 0.12f);
        public static readonly Color Green = new Color(0.36f, 0.74f, 0.24f);
        public static readonly Color Gray = new Color(0.66f, 0.62f, 0.55f);

        public static void Begin()
        {
            if (_canvas == null) _canvas = UiCanvas.Create();
            var safe = Screen.safeArea;
            S = Mathf.Min(safe.width / 400f, safe.height / 760f);
            _offset = safe.x + (safe.width - 400f * S) * 0.5f;
            Top = Screen.height - safe.yMax;
            Height = safe.height / S;
            Interactive = true;
            _canvas.Begin(S, _offset, Top);
            Groups.Clear();
            _parent = _canvas.Root;
            _origin = Vector2.zero;
        }

        public static void End() => _canvas.End();

        private static UiNode Place(UiKind kind, Rect rect)
        {
            var node = _canvas.Take(kind, _parent);
            var position = new Vector2(rect.x - _origin.x, _origin.y - rect.y);
            var size = new Vector2(Mathf.Max(0f, rect.width), Mathf.Max(0f, rect.height));
            if (node.Rect.anchoredPosition != position) node.Rect.anchoredPosition = position;
            if (node.Rect.sizeDelta != size) node.Rect.sizeDelta = size;
            return node;
        }

        public static void Panel(Rect rect, Color color, float radius = 14f) => Shape(rect, color, radius, _canvas.Disc, false);

        // Altindaki her seye dokunusu engelleyen perde.
        public static void Blocker(Rect rect, Color color) => Shape(rect, color, 0f, _canvas.Disc, true);

        public static void Ring(Vector2 center, float radius, Color color) =>
            Shape(new Rect(center.x - radius, center.y - radius, radius * 2, radius * 2), color, -1f, _canvas.RingSprite, false);

        private static void Shape(Rect rect, Color color, float radius, Sprite sprite, bool blocks)
        {
            var image = Place(UiKind.Panel, rect).Image;
            var sliced = radius > 0f;
            var wanted = radius == 0f ? null : sprite;
            if (image.sprite != wanted) image.sprite = wanted;
            image.type = sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            if (sliced) image.pixelsPerUnitMultiplier = 63f / Mathf.Min(radius, Mathf.Max(1f, Mathf.Min(rect.width, rect.height) * 0.5f));
            if (image.color != color) image.color = color;
            image.raycastTarget = blocks;
        }

        // Cizgi film kart: koyu kontur, dolgu ve ustte parlama.
        public static void Card(Rect rect, Color color, float radius = 16f)
        {
            Panel(new Rect(rect.x, rect.y + 3, rect.width, rect.height), new Color(0f, 0f, 0f, 0.2f), radius);
            Panel(rect, Color.Lerp(color, Ink, 0.65f), radius);
            var inner = new Rect(rect.x + 3, rect.y + 3, rect.width - 6, rect.height - 6);
            Panel(inner, color, radius - 3);
            Panel(new Rect(inner.x + 6, inner.y + 3, inner.width - 12, Mathf.Min(9f, inner.height * 0.2f)), new Color(1f, 1f, 1f, 0.28f), 4f);
        }

        public static void Label(Rect rect, string text, int size, Color color, bool outline = false)
        {
            var node = Place(UiKind.Text, rect);
            if (node.Text.text != text) node.Text.text = text;
            if (node.Text.fontSize != size) node.Text.fontSize = size;
            var fill = color;
            if (node.Text.color != fill) node.Text.color = fill;
            node.Outline.enabled = outline;
            if (outline) node.Outline.effectColor = Ink;
        }

        public static bool Button(Rect rect, string label, Color color, int size = 18)
        {
            Card(rect, color);
            if (!string.IsNullOrEmpty(label)) Label(rect, label, size, Color.white, true);
            return Click(rect);
        }

        public static bool Click(Rect rect)
        {
            if (!Interactive) return false;
            var node = Place(UiKind.Click, rect);
            node.Key = rect.center;
            for (var i = 0; i < _canvas.Clicks.Count; i++)
                if (Vector2.Distance(_canvas.Clicks[i], rect.center) < 6f)
                {
                    _canvas.Clicks.RemoveAt(i);
                    return true;
                }
            return false;
        }

        public static DragState Drag(Rect rect)
        {
            var state = new DragState();
            if (!Interactive) return state;
            var node = Place(UiKind.Drag, rect);
            state.Held = node.Held;
            state.Tapped = node.Tapped;
            state.Delta = node.Delta / S;
            state.Delta.y = -state.Delta.y;
            state.Point = new Vector2((node.Screen.x - _offset) / S - rect.x, (Screen.height - Top - node.Screen.y) / S - rect.y);
            node.Delta = Vector2.zero;
            node.Tapped = false;
            return state;
        }

        public static void Icon(Rect rect, Texture texture, float alpha = 1f)
        {
            var raw = Place(UiKind.Image, rect).Raw;
            if (raw.texture != texture) raw.texture = texture;
            var color = new Color(1f, 1f, 1f, alpha);
            if (raw.color != color) raw.color = color;
        }

        public static float Slider(Rect rect, float value)
        {
            var area = new Rect(rect.x - 10, rect.y - 6, rect.width + 20, rect.height + 12);
            var drag = Drag(area);
            if (drag.Held) value = Mathf.Clamp01((drag.Point.x - 10f) / rect.width);
            Panel(new Rect(rect.x, rect.y + 6, rect.width, 10), Gray, 5);
            Panel(new Rect(rect.x, rect.y + 6, rect.width * value, 10), Orange, 5);
            Card(new Rect(rect.x + rect.width * value - 11, rect.y, 22, 22), Orange, 11);
            return value;
        }

        // Kirpilan alan icinde koordinatlar alana goredir.
        public static void BeginClip(Rect view)
        {
            var node = Place(UiKind.Clip, view);
            Groups.Push((_parent, _origin));
            _parent = node.Rect;
            _origin = Vector2.zero;
        }

        // Icindeki ogeler pivot etrafinda (saat yonunde) doner; koordinatlar degismez.
        public static void BeginRotation(Vector2 pivot, float angle)
        {
            var node = Place(UiKind.Pivot, new Rect(pivot.x, pivot.y, 0f, 0f));
            node.Rect.localEulerAngles = new Vector3(0f, 0f, -angle);
            Groups.Push((_parent, _origin));
            _parent = node.Rect;
            _origin = pivot;
        }

        public static void EndGroup() => (_parent, _origin) = Groups.Pop();
    }
}
