using UnityEngine;

namespace SquirrelStash.Gameplay
{
    // Toplam buyume puanindan perde hesabi.
    public static class TreeMetaController
    {
        private static readonly int[] Thresholds = { 0, 200, 480, 750 };

        public static int Threshold(int act) => Thresholds[act];

        public static int NextThreshold(int growth) => Thresholds[System.Math.Min(Act(growth) + 1, Thresholds.Length - 1)];

        public static int Act(int growth)
        {
            var act = 0;
            for (var i = 1; i < Thresholds.Length; i++)
                if (growth >= Thresholds[i]) act = i;
            return act;
        }
    }

    // 0: filiz (bahar), 1: genc agac (yaz), 2: oyuk ve zula (sonbahar), 3: kis siginagi.
    public static class TreeStageView
    {
        private static readonly Color Bark = new Color(0.55f, 0.33f, 0.16f);
        private static readonly Color Green = new Color(0.36f, 0.75f, 0.24f);
        private static readonly Color Snow = new Color(0.95f, 0.98f, 1f);
        private static readonly Color Acorn = new Color(0.72f, 0.43f, 0.18f);
        private static readonly Color Dark = new Color(0.22f, 0.11f, 0.04f);

        public static void Build(Transform root, int act, int decorations = 0)
        {
            Decorate(root, decorations);
            var ground = act == 3 ? Snow : act == 2 ? new Color(0.8f, 0.62f, 0.25f) : new Color(0.45f, 0.7f, 0.28f);
            Ball(root, new Color(0.5f, 0.32f, 0.18f), 0f, -0.52f, 0f, 1.25f, 0.22f, 0.8f);
            Ball(root, ground, 0f, -0.45f, 0f, 1.3f, 0.13f, 0.82f);

            if (act == 0) Sprout(root);
            else Grown(root, act);
        }

        // Salincak, fener, kus yuvasi, cicek.
        private static void Decorate(Transform root, int owned)
        {
            var red = new Color(0.9f, 0.3f, 0.2f);
            if ((owned & 1) != 0)
            {
                Ball(root, Dark, -0.56f, 0.04f, -0.2f, 0.02f, 0.5f, 0.02f);
                Ball(root, Dark, -0.38f, 0.04f, -0.2f, 0.02f, 0.5f, 0.02f);
                Ball(root, red, -0.47f, -0.22f, -0.22f, 0.25f, 0.07f, 0.12f);
            }
            if ((owned & 2) != 0)
            {
                Ball(root, Dark, 0.42f, 0.2f, -0.3f, 0.015f, 0.18f, 0.015f);
                Ball(root, new Color(1f, 0.82f, 0.25f), 0.42f, 0.07f, -0.3f, 0.14f, 0.17f, 0.12f);
                Ball(root, red, 0.42f, 0.16f, -0.3f, 0.15f, 0.05f, 0.14f);
            }
            if ((owned & 4) != 0)
            {
                Ball(root, new Color(0.85f, 0.65f, 0.4f), 0.2f, 0.42f, -0.34f, 0.2f, 0.2f, 0.12f);
                Ball(root, red, 0.2f, 0.54f, -0.34f, 0.27f, 0.09f, 0.16f);
                Ball(root, Dark, 0.2f, 0.42f, -0.41f, 0.07f, 0.07f, 0.03f);
            }
            if ((owned & 8) != 0)
                for (var i = 0; i < 9; i++)
                    Ball(root, i % 2 == 0 ? new Color(1f, 0.55f, 0.7f) : new Color(1f, 0.85f, 0.2f), -0.56f + i * 0.14f, -0.4f, -0.4f, 0.09f, 0.09f, 0.06f);
        }

        private static void Sprout(Transform root)
        {
            var stem = new Color(0.45f, 0.8f, 0.3f);
            Ball(root, new Color(0.45f, 0.28f, 0.14f), 0f, -0.36f, -0.05f, 0.5f, 0.16f, 0.4f);
            for (var i = 0; i < 8; i++)
                Ball(root, stem, Mathf.Sin(i * 0.5f) * 0.04f, -0.32f + i * 0.07f, -0.1f, 0.1f, 0.12f, 0.1f);
            Ball(root, Green, -0.24f, 0.26f, -0.1f, 0.48f, 0.24f, 0.16f, -28f);
            Ball(root, Green, 0.25f, 0.3f, -0.1f, 0.5f, 0.26f, 0.16f, 30f);
            Ball(root, new Color(0.93f, 0.62f, 0.14f), 0.22f, -0.34f, -0.22f, 0.22f, 0.18f, 0.18f, 30f);
            Ball(root, new Color(0.35f, 0.7f, 1f), -0.42f, 0.5f, -0.1f, 0.1f, 0.16f, 0.1f);
            Ball(root, new Color(1f, 0.8f, 0.2f), 0.42f, 0.56f, 0f, 0.26f, 0.26f, 0.12f);
        }

        private static void Grown(Transform root, int act)
        {
            // Konik govde, kokler ve dallar.
            for (var i = 0; i < 9; i++)
            {
                var width = Mathf.Lerp(0.36f, 0.2f, i / 8f) + (i == 0 ? 0.08f : 0f);
                Ball(root, Bark, 0f, -0.38f + i * 0.075f, 0f, width, 0.17f, width);
            }
            foreach (var side in new[] { -1f, 1f })
            {
                Ball(root, Bark, side * 0.2f, -0.39f, -0.05f, 0.3f, 0.1f, 0.16f, -side * 15f);
                Ball(root, Bark, side * 0.18f, 0.2f, 0f, 0.36f, 0.09f, 0.09f, side * 35f);
            }

            var crown = act == 2 ? new Color(0.96f, 0.55f, 0.12f) : act == 3 ? new Color(0.24f, 0.5f, 0.38f) : Green;
            var size = act == 1 ? 0.9f : 1f;
            var clusters = new[]
            {
                new Vector4(0f, 0.52f, 0.05f, 0.56f), new Vector4(-0.32f, 0.36f, 0f, 0.46f), new Vector4(0.33f, 0.37f, 0f, 0.47f),
                new Vector4(-0.17f, 0.62f, -0.05f, 0.4f), new Vector4(0.19f, 0.63f, -0.03f, 0.39f), new Vector4(0f, 0.34f, 0.14f, 0.5f)
            };
            for (var i = 0; i < clusters.Length; i++)
            {
                var c = clusters[i];
                var shade = Color.Lerp(crown, i % 2 == 0 ? Color.white : Color.black, 0.09f);
                Ball(root, shade, c.x * size, c.y, c.z, c.w * size, c.w * size * 0.88f, c.w * size * 0.8f);
                if (act == 3) Ball(root, Snow, c.x, c.y + c.w * 0.3f, c.z - 0.06f, c.w * 0.8f, c.w * 0.34f, c.w * 0.7f);
            }

            if (act == 1)
            {
                for (var i = 0; i < 7; i++)
                    Ball(root, i % 2 == 0 ? Color.white : new Color(1f, 0.65f, 0.75f), Mathf.Sin(i * 2.4f) * 0.36f, 0.45f + Mathf.Cos(i * 1.7f) * 0.17f, -0.26f, 0.08f, 0.08f, 0.05f);
                return;
            }

            // Oyuk, icinde isik veya zula.
            Ball(root, new Color(0.75f, 0.5f, 0.26f), 0f, -0.1f, -0.12f, 0.24f, 0.3f, 0.08f);
            Ball(root, act == 3 ? new Color(1f, 0.82f, 0.3f) : Dark, 0f, -0.11f, -0.15f, 0.17f, 0.23f, 0.07f);
            if (act == 3)
            {
                Ball(root, Bark, 0f, -0.11f, -0.19f, 0.02f, 0.22f, 0.02f);
                Ball(root, Bark, 0f, -0.11f, -0.19f, 0.16f, 0.02f, 0.02f);
                for (var i = 0; i < 16; i++)
                    Ball(root, Snow, Mathf.Sin(i * 2.1f) * 0.62f, -0.2f + (i % 8) * 0.13f, -0.3f, 0.035f, 0.035f, 0.035f);
            }
            for (var i = 0; i < 6; i++)
            {
                var x = 0.27f + (i % 3) * 0.11f + (i / 3) * 0.055f;
                var y = -0.36f + (i / 3) * 0.1f;
                Ball(root, Acorn, x, y, -0.2f, 0.11f, 0.13f, 0.11f);
                Ball(root, Dark, x, y + 0.05f, -0.2f, 0.13f, 0.06f, 0.13f);
            }
            Scenery.Squirrel(root, new Vector3(-0.42f, -0.24f, -0.2f), 0.32f);
        }

        private static void Ball(Transform root, Color color, float x, float y, float z, float w, float h, float d, float roll = 0f) =>
            ItemArt.Part(root, ItemArt.Sphere, color, new Vector3(x, y, z), new Vector3(w, h, d), new Vector3(0f, 0f, roll));
    }
}
