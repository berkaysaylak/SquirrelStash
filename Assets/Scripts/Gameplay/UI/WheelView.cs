using UnityEngine;

namespace SquirrelStash.Gameplay
{
    // Gunde bir kez cevrilen hediye carki.
    public sealed partial class GameHud
    {
        private const float SpinSeconds = 4f;

        private Texture2D _disc, _pointer;
        private float _angle, _spinStart = -1f, _targetAngle;
        private Reward _prize;

        private void DrawWheel()
        {
            if (_disc == null) CreateWheelTextures();
            DrawWindow(500, T("wheel_title"), out var top);
            var center = new Vector2(200, top + 210);
            const float radius = 145f;

            var spinning = _spinStart >= 0f;
            if (spinning)
            {
                var t = Mathf.Clamp01((Time.unscaledTime - _spinStart) / SpinSeconds);
                _angle = _targetAngle * (1f - Mathf.Pow(1f - t, 3f));
                if (t >= 1f) spinning = false;
            }

            Ui.BeginRotation(center, _angle);
            Ui.Icon(new Rect(center.x - radius, center.y - radius, radius * 2, radius * 2), _disc);
            var rewards = EconomyService.Wheel;
            for (var i = 0; i < rewards.Length; i++)
            {
                Ui.BeginRotation(center, i * 45f);
                Ui.Icon(new Rect(center.x - 28, center.y - radius + 14, 56, 56), _icons.Get(rewards[i].Id));
                Ui.Label(new Rect(center.x - 30, center.y - radius + 66, 60, 22), "x" + rewards[i].Amount, 15, Color.white, true);
                Ui.EndGroup();
            }
            Ui.EndGroup();

            Ui.Card(new Rect(center.x - 34, center.y - 34, 68, 68), Ui.Orange, 34);
            Ui.Icon(new Rect(center.x - 30, center.y - 30, 60, 60), _icons.Get("Squirrel"));
            Ui.Icon(new Rect(center.x - 24, center.y - radius - 16, 48, 48), _pointer);

            if (spinning) return;

            if (_prize != null)
            {
                Ui.Label(new Rect(50, top + 368, 300, 30), T("you_won"), 20, Ui.Orange, true);
                Ui.Icon(new Rect(150, top + 392, 46, 46), _icons.Get(_prize.Id));
                Ui.Label(new Rect(196, top + 398, 70, 32), "+" + _prize.Amount, 22, Ui.Ink);
            }
            else if (_game.Economy.CanSpin)
            {
                if (Ui.Button(new Rect(100, top + 376, 200, 52), T("spin"), Ui.Green, 24)) Spin();
            }
            else Ui.Label(new Rect(50, top + 376, 300, 52), T("spin_tomorrow"), 16, Ui.Ink);

            if (Ui.Button(new Rect(110, top + 442, 180, 42), T("close"), Ui.Wood))
            {
                Wheel = false;
                _prize = null;
                _spinStart = -1f;
            }
        }

        private void Spin()
        {
            var index = Random.Range(0, EconomyService.Wheel.Length);
            if (!_game.Economy.TrySpin(index)) return;
            _prize = EconomyService.Wheel[index];
            _targetAngle = 360f * 5f + (360f - index * 45f) % 360f;
            _spinStart = Time.unscaledTime;
        }

        private void CreateWheelTextures()
        {
            _disc = Paint(512, (x, y) =>
            {
                var distance = Mathf.Sqrt(x * x + y * y);
                var angle = (Mathf.Atan2(x, y) * Mathf.Rad2Deg + 382.5f) % 360f;
                var color = (int)(angle / 45f) % 2 == 0 ? new Color(1f, 0.72f, 0.2f) : new Color(0.3f, 0.7f, 0.85f);
                if (angle % 45f < 0.7f || angle % 45f > 44.3f) color = Color.white;
                if (distance > 0.9f) color = Ui.Wood;
                for (var i = 0; i < 16; i++)
                {
                    var a = i * Mathf.PI / 8f;
                    if (Vector2.Distance(new Vector2(x, y), new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 0.95f) < 0.025f) color = Ui.Paper;
                }
                color.a = Mathf.Clamp01((1f - distance) * 200f);
                return color;
            });
            _pointer = Paint(128, (x, y) =>
            {
                // Asagi bakan ucgen.
                var edge = (y + 0.9f) * 0.45f - Mathf.Abs(x);
                var color = edge < 0.1f || y > 0.62f ? Ui.Ink : new Color(0.95f, 0.22f, 0.18f);
                color.a = y < 0.75f ? Mathf.Clamp01(edge * 40f) : 0f;
                return color;
            });
        }

        // x ve y -1..1 araliginda, y yukari.
        private static Texture2D Paint(int size, System.Func<float, float, Color> pixel)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
            var colors = new Color[size * size];
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                    colors[y * size + x] = pixel((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
            texture.SetPixels(colors);
            texture.Apply();
            return texture;
        }
    }
}
