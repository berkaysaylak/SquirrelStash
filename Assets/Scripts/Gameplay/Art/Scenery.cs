using UnityEngine;

namespace SquirrelStash.Gameplay
{
    // Bahar acikligi: zemin, kutuk cit, calilar, cimenler ve sincap.
    public static class Scenery
    {
        public static void Build(Transform parent, int columns, int rows)
        {
            var root = new GameObject("Scenery").transform;
            root.SetParent(parent);

            var width = columns * BoardSpawner.Spacing + 0.3f;
            var depth = rows * BoardSpawner.Spacing + 0.3f;
            var wood = new Color(0.55f, 0.34f, 0.17f);
            var soil = new Color(0.93f, 0.85f, 0.66f);
            var grass = new Color(0.55f, 0.74f, 0.38f);

            // Zemin collider'li; parcalar bunun ustune oturur.
            var floor = ItemArt.Part(root, ItemArt.Cube, grass, new Vector3(0f, -0.5f, 0f), new Vector3(60f, 0.8f, 60f));
            var box = floor.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.0625f, 0f);
            ItemArt.Part(root, ItemArt.Cube, soil, new Vector3(0f, -0.08f, 0f), new Vector3(width, 0.08f, depth));

            for (var x = 0; x < columns; x++)
                for (var y = 0; y < rows; y++)
                    ItemArt.Part(root, ItemArt.Cube, (x + y) % 2 == 0 ? new Color(0.99f, 0.93f, 0.78f) : new Color(0.9f, 0.8f, 0.58f),
                        new Vector3((x - (columns - 1) * 0.5f) * BoardSpawner.Spacing, -0.04f, (y - (rows - 1) * 0.5f) * BoardSpawner.Spacing),
                        new Vector3(1.06f, 0.06f, 1.06f));

            foreach (var side in new[] { -1f, 1f })
            {
                ItemArt.Part(root, ItemArt.Cylinder, wood, new Vector3(side * (width * 0.5f + 0.1f), 0.05f, 0f),
                    new Vector3(0.28f, depth * 0.5f, 0.28f), new Vector3(90f, 0f, 0f));
                ItemArt.Part(root, ItemArt.Cylinder, wood, new Vector3(0f, 0.05f, side * (depth * 0.5f + 0.1f)),
                    new Vector3(0.28f, width * 0.5f, 0.28f), new Vector3(0f, 0f, 90f));
            }

            var random = new System.Random(7);
            for (var i = 0; i < 90; i++)
            {
                var at = new Vector3(Range(random, -width, width), -0.05f, Range(random, -depth, depth));
                if (Mathf.Abs(at.x) < width * 0.5f + 0.5f && Mathf.Abs(at.z) < depth * 0.5f + 0.5f) continue;

                if (i % 7 == 0)
                    ItemArt.Part(root, ItemArt.Sphere, new Color(0.3f, 0.58f, 0.28f), at, new Vector3(1f, 0.7f, 0.9f));
                else if (i % 5 == 0)
                    ItemArt.Part(root, ItemArt.Sphere, i % 2 == 0 ? Color.white : new Color(1f, 0.7f, 0.75f), at + Vector3.up * 0.1f, Vector3.one * 0.18f);
                else
                    ItemArt.Part(root, ItemArt.Cube, new Color(0.42f, 0.65f, 0.28f), at, new Vector3(0.08f, 0.35f, 0.08f), new Vector3(0f, i * 40f, 18f));
            }

            Squirrel(root, new Vector3(width * 0.5f - 0.7f, 0.35f, depth * 0.5f + 0.85f));
        }

        public static void Squirrel(Transform root, Vector3 at, float size = 1f)
        {
            var fur = new Color(0.82f, 0.42f, 0.14f);
            var belly = new Color(0.98f, 0.87f, 0.66f);
            var black = new Color(0.08f, 0.06f, 0.05f);
            var holder = new GameObject("Squirrel").transform;
            holder.SetParent(root, false);
            holder.localPosition = at;
            holder.localScale = Vector3.one * size;
            holder.localRotation = Quaternion.Euler(60f, 0f, 0f);

            ItemArt.Part(holder, ItemArt.Sphere, fur, Vector3.zero, new Vector3(0.7f, 0.8f, 0.6f));
            ItemArt.Part(holder, ItemArt.Sphere, belly, new Vector3(0f, -0.05f, -0.23f), new Vector3(0.42f, 0.55f, 0.25f));
            ItemArt.Part(holder, ItemArt.Sphere, fur, new Vector3(0f, 0.55f, -0.08f), new Vector3(0.62f, 0.55f, 0.55f));
            foreach (var side in new[] { -1f, 1f })
            {
                ItemArt.Part(holder, ItemArt.Sphere, fur, new Vector3(side * 0.22f, 0.86f, 0f), new Vector3(0.15f, 0.3f, 0.12f), new Vector3(0f, 0f, -side * 15f));
                ItemArt.Part(holder, ItemArt.Sphere, black, new Vector3(side * 0.13f, 0.62f, -0.33f), Vector3.one * 0.09f);
                ItemArt.Part(holder, ItemArt.Sphere, belly, new Vector3(side * 0.1f, 0.47f, -0.31f), new Vector3(0.2f, 0.15f, 0.14f));
            }
            ItemArt.Part(holder, ItemArt.Sphere, black, new Vector3(0f, 0.52f, -0.39f), Vector3.one * 0.07f);
            for (var i = 0; i < 6; i++)
            {
                var t = i / 5f;
                ItemArt.Part(holder, ItemArt.Sphere, Color.Lerp(fur, belly, t * 0.5f),
                    new Vector3(0.45f + Mathf.Sin(t * 2.5f) * 0.25f, -0.2f + t * 1.05f, 0.1f), Vector3.one * (0.32f + Mathf.Sin(t * 3f) * 0.2f));
            }
        }

        private static float Range(System.Random random, float min, float max) => min + (float)random.NextDouble() * (max - min);
    }
}
