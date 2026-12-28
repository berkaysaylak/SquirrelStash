using System;
using System.Collections.Generic;
using UnityEngine;

namespace SquirrelStash.Gameplay
{
    // Tum modeller kodla uretilir; harici asset gerekmez.
    public static partial class ItemArt
    {
        private static readonly Dictionary<Color, Material> Materials = new Dictionary<Color, Material>();
        private static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
        private static Mesh _sphere, _cube, _cylinder;
        private static Material _base;

        private static readonly Color Bark = new Color(0.45f, 0.27f, 0.13f);
        private static readonly Color Green = new Color(0.27f, 0.68f, 0.22f);
        private static readonly Color DarkGreen = new Color(0.13f, 0.47f, 0.22f);
        private static readonly Color Cream = new Color(0.97f, 0.91f, 0.76f);
        private static readonly Color Red = new Color(0.9f, 0.2f, 0.18f);
        private static readonly Color Gold = new Color(1f, 0.74f, 0.12f);
        private static readonly Color Stone = new Color(0.55f, 0.56f, 0.62f);

        public static Color ColorOf(string id)
        {
            switch (id)
            {
                case "Acorn": return new Color(0.66f, 0.38f, 0.17f);
                case "Mushroom": return Red;
                case "Leaf": return Green;
                case "WaterDrop": return new Color(0.2f, 0.6f, 1f);
                case "SunShard": return Gold;
                case "HardRock": return Stone;
                default: return new Color(0.7f, 0.5f, 0.25f);
            }
        }

        public static Transform Build(Transform parent, string id, int stage)
        {
            var root = NewVisual(parent);
            switch (id)
            {
                case "Acorn": Acorn(root, stage); break;
                case "Hammer": Hammer(root); break;
                case "ArrowRow": Arrow(root, -90f); break;
                case "ArrowColumn": Arrow(root, 0f); break;
                case "Wind": Wind(root); break;
                case "Coin": Coin(root); break;
                case "Pine": Pine(root); break;
                case "Bush": Bush(root); break;
                case "Flower": Flower(root); break;
                case "Tree": TreeStageView.Build(root, stage % 4, stage / 4); break;
                case "Stump": Stump(root, stage == 0 ? 3 : stage); break;
                case "Ice":
                case "Bound": BuildLock(root, id, 2); break;
                case "Mud": BuildMud(root, 2); break;
                case "Crow": Crow(root); break;
                case "Chest": Chest(root, false); break;
                case "ChestOpen": Chest(root, true); break;
                case "Squirrel": Scenery.Squirrel(root, new Vector3(-0.1f, 0f, -0.12f), 0.62f); break;
                case "Mushroom": Mushroom(root, stage); break;
                case "Leaf": LeafModel(root, stage); break;
                case "HardRock": Rock(root); break;
                case "WaterDrop": Drop(root); break;
                case "SunShard": Part(root, Star(), Gold, new Vector3(0f, 0f, 0f), new Vector3(0.9f, 0.9f, 0.9f)); break;
                default: Seed(root); break;
            }
            return root;
        }

        public static void BuildBomb(Transform parent, Color tint, int tier)
        {
            var root = NewVisual(parent);
            var scale = 1f + 0.12f * tier;
            root.localScale = Vector3.one * scale;
            root.localRotation = Quaternion.Euler(45f, 0f, 0f);
            var brown = Color.Lerp(Bark, tint, 0.45f);
            for (var ring = 0; ring < 4; ring++)
            {
                var radius = 0.32f - ring * 0.07f;
                var count = 8 - ring;
                for (var i = 0; i < count; i++)
                {
                    var angle = (i + ring * 0.5f) * 360f / count;
                    var offset = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0f, radius);
                    Part(root, Sphere, ring % 2 == 0 ? brown : Color.Lerp(brown, Cream, 0.25f),
                        offset + Vector3.up * (ring * 0.17f - 0.3f), new Vector3(0.24f, 0.12f, 0.3f), new Vector3(-25f, angle, 0f));
                }
            }
            Part(root, Sphere, Gold, new Vector3(0f, 0.38f, 0f), Vector3.one * (0.14f + 0.04f * tier));
        }

        public static void BuildVine(Transform parent, Color tint)
        {
            var root = NewVisual(parent);
            Part(root, Sphere, tint, new Vector3(0f, -0.05f, 0f), Vector3.one * 0.38f);
            for (var i = 0; i < 16; i++)
            {
                var angle = i * 22.5f;
                var offset = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0f, 0.34f);
                Part(root, Sphere, DarkGreen, offset + Vector3.up * (Mathf.Sin(i * 1.6f) * 0.07f - 0.1f), Vector3.one * 0.15f);
            }
            for (var i = 0; i < 4; i++)
                Part(root, LeafMesh(), Green, Quaternion.Euler(0f, i * 90f, 0f) * new Vector3(0f, 0f, 0.45f),
                    Vector3.one * 0.42f, new Vector3(0f, i * 90f, 0f));
        }

        public static GameObject Part(Transform parent, Mesh mesh, Color color, Vector3 position, Vector3 scale, Vector3 euler = default)
        {
            var part = new GameObject("Part");
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.transform.localEulerAngles = euler;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = Paint(color);
            return part;
        }

        public static Mesh Sphere => _sphere != null ? _sphere : _sphere = Primitive(PrimitiveType.Sphere);
        public static Mesh Cube => _cube != null ? _cube : _cube = Primitive(PrimitiveType.Cube);
        public static Mesh Cylinder => _cylinder != null ? _cylinder : _cylinder = Primitive(PrimitiveType.Cylinder);

        private static Transform NewVisual(Transform parent)
        {
            var old = parent.Find("Visual");
            if (old != null)
            {
                old.name = "Old";
                old.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(old.gameObject);
            }
            var root = new GameObject("Visual").transform;
            root.SetParent(parent, false);
            return root;
        }

        private static void Acorn(Transform root, int stage)
        {
            root.localRotation = Quaternion.Euler(55f, 0f, -20f);
            var body = stage >= 2 ? Gold : ColorOf("Acorn");
            Part(root, Lathe("acorn", new[] { V(0f, -0.45f), V(0.19f, -0.36f), V(0.31f, -0.14f), V(0.32f, 0.1f), V(0f, 0.12f) }), body, Vector3.zero, Vector3.one);
            Part(root, Lathe("cup", new[] { V(0f, 0.04f), V(0.38f, 0.05f), V(0.36f, 0.2f), V(0.22f, 0.32f), V(0f, 0.36f) }), Bark, Vector3.zero, Vector3.one);
            Part(root, Cylinder, Bark, new Vector3(0f, 0.4f, 0f), new Vector3(0.08f, 0.08f, 0.08f), new Vector3(0f, 0f, -20f));
            Face(root, new Vector3(0f, -0.11f, -0.31f), 1f);
            for (var i = 0; i < stage; i++)
                Part(root, LeafMesh(), Green, new Vector3(i == 0 ? 0.24f : -0.24f, 0.34f, -0.05f), Vector3.one * 0.45f, new Vector3(-50f, i == 0 ? 60f : -60f, 0f));
        }

        private static void Mushroom(Transform root, int stage)
        {
            root.localRotation = Quaternion.Euler(40f, 0f, 0f);
            OneMushroom(root, new Vector3(0f, 0f, 0f), 1f - 0.12f * stage);
            Face(root, new Vector3(0f, -0.17f, -0.17f), 0.85f);
            if (stage >= 1) OneMushroom(root, new Vector3(0.28f, -0.14f, -0.22f), 0.6f);
            if (stage >= 2) OneMushroom(root, new Vector3(-0.3f, -0.12f, -0.18f), 0.68f);
        }

        private static void OneMushroom(Transform root, Vector3 at, float size)
        {
            var holder = new GameObject("Mushroom").transform;
            holder.SetParent(root, false);
            holder.localPosition = at;
            holder.localScale = Vector3.one * size;
            Part(holder, Lathe("stem", new[] { V(0f, -0.42f), V(0.2f, -0.38f), V(0.14f, -0.1f), V(0.13f, 0.08f), V(0f, 0.1f) }), Cream, Vector3.zero, Vector3.one);
            Part(holder, Lathe("cap", new[] { V(0f, 0f), V(0.44f, 0.01f), V(0.41f, 0.17f), V(0.27f, 0.32f), V(0f, 0.39f) }), Red, Vector3.zero, Vector3.one);
            foreach (var dot in new[] { new Vector3(0f, 0.37f, 0f), new Vector3(0.24f, 0.29f, 0.06f), new Vector3(-0.2f, 0.29f, -0.14f), new Vector3(-0.08f, 0.28f, 0.24f), new Vector3(0.08f, 0.26f, -0.27f) })
                Part(holder, Sphere, Color.white, dot, new Vector3(0.1f, 0.06f, 0.1f));
        }

        private static void LeafModel(Transform root, int stage)
        {
            if (stage == 0)
            {
                SproutingSeed(root);
                return;
            }
            root.localRotation = Quaternion.Euler(50f, 0f, 0f);
            Part(root, Cylinder, Bark, new Vector3(0f, -0.25f, 0f), new Vector3(0.13f, 0.2f, 0.13f));
            if (stage == 1)
            {
                for (var i = 0; i < 3; i++)
                    Part(root, LeafMesh(), Green, Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0f, 0.08f, 0.2f), Vector3.one * 0.6f, new Vector3(-20f, i * 120f, 0f));
                return;
            }
            var cone = Lathe("pine", new[] { V(0f, 0f), V(0.45f, 0f), V(0f, 0.45f) });
            for (var i = 0; i < 3; i++)
                Part(root, cone, Color.Lerp(DarkGreen, Green, i * 0.4f), new Vector3(0f, -0.14f + i * 0.2f, 0f), Vector3.one * (1f - i * 0.22f));
            Face(root, new Vector3(0f, -0.04f, -0.4f), 0.9f);
        }

        private static void Rock(Transform root)
        {
            var rock = Lathe("rock", new[] { V(0f, -0.4f), V(0.38f, -0.34f), V(0.47f, -0.05f), V(0.3f, 0.26f), V(0f, 0.32f) }, 7);
            Part(root, rock, Stone, Vector3.zero, Vector3.one);
            Face(root, new Vector3(0f, -0.02f, -0.46f), 0.95f, true);
            Part(root, rock, Color.Lerp(Stone, Color.white, 0.25f), new Vector3(0.22f, -0.12f, -0.24f), Vector3.one * 0.45f, new Vector3(0f, 25f, 12f));
        }

        private static void Drop(Transform root)
        {
            root.localRotation = Quaternion.Euler(70f, 0f, 0f);
            Part(root, Lathe("drop", new[] { V(0f, -0.38f), V(0.24f, -0.3f), V(0.32f, -0.1f), V(0.2f, 0.18f), V(0f, 0.45f) }), ColorOf("WaterDrop"), Vector3.zero, Vector3.one);
            Part(root, Sphere, Color.white, new Vector3(-0.13f, -0.08f, -0.27f), Vector3.one * 0.1f);
        }

        // Catlak altin tohum, kivrik govde ve buyuk yaprak.
        private static void SproutingSeed(Transform root)
        {
            root.localRotation = Quaternion.Euler(65f, 0f, 0f);
            var shell = new Color(0.93f, 0.58f, 0.12f);
            var crack = new Color(0.6f, 0.3f, 0.06f);
            var stem = new Color(0.55f, 0.86f, 0.35f);
            Part(root, Sphere, shell, new Vector3(0f, -0.16f, 0f), new Vector3(0.74f, 0.6f, 0.56f), new Vector3(0f, 0f, 28f));
            Part(root, Cube, crack, new Vector3(-0.1f, 0f, -0.27f), new Vector3(0.03f, 0.2f, 0.03f), new Vector3(0f, 0f, -30f));
            Part(root, Cube, crack, new Vector3(-0.03f, -0.1f, -0.28f), new Vector3(0.17f, 0.025f, 0.03f), new Vector3(0f, 0f, -12f));

            Face(root, new Vector3(0.07f, -0.2f, -0.29f), 1f);

            var from = new Vector3(0.2f, 0.02f, -0.05f);
            var bend = new Vector3(0.3f, 0.62f, -0.08f);
            var to = new Vector3(-0.08f, 0.38f, -0.18f);
            for (var i = 0; i <= 14; i++)
            {
                var t = i / 14f;
                var at = Vector3.Lerp(Vector3.Lerp(from, bend, t), Vector3.Lerp(bend, to, t), t);
                Part(root, Sphere, stem, at, Vector3.one * Mathf.Lerp(0.14f, 0.09f, t));
            }
            Part(root, LeafMesh(), Green, new Vector3(-0.2f, 0.18f, -0.26f), new Vector3(0.75f, 0.75f, 0.7f), new Vector3(-90f, 0f, -32f));
            Part(root, Cube, stem, new Vector3(-0.2f, 0.18f, -0.33f), new Vector3(0.022f, 0.54f, 0.02f), new Vector3(0f, 0f, -32f));
        }

        // Hikaye tohumu: altin halkali kapsul.
        private static void Seed(Transform root)
        {
            root.localRotation = Quaternion.Euler(65f, 0f, 0f);
            Part(root, Sphere, ColorOf("SeedCapsule"), Vector3.zero, new Vector3(0.52f, 0.68f, 0.5f));
            for (var i = 0; i < 12; i++)
                Part(root, Sphere, Gold, Quaternion.Euler(0f, 0f, i * 30f) * new Vector3(0f, 0.43f, 0f), Vector3.one * 0.1f);
        }

        private static void Face(Transform parent, Vector3 at, float size, bool grumpy = false)
        {
            var black = new Color(0.1f, 0.06f, 0.05f);
            foreach (var side in new[] { -1f, 1f })
            {
                var eye = at + new Vector3(side * 0.11f * size, 0f, 0f);
                Part(parent, Sphere, Color.white, eye, new Vector3(0.15f, 0.18f, 0.08f) * size);
                Part(parent, Sphere, black, eye + new Vector3(-side * 0.012f, -0.01f, -0.045f) * size, new Vector3(0.085f, 0.11f, 0.05f) * size);
                if (grumpy)
                    Part(parent, Cube, black, eye + new Vector3(0f, 0.11f, -0.04f) * size, new Vector3(0.16f, 0.035f, 0.04f) * size, new Vector3(0f, 0f, side * 22f));
            }
            Part(parent, Sphere, black, at + new Vector3(0f, -0.12f * size, -0.01f), new Vector3(0.1f, 0.045f, 0.05f) * size);
        }

        // Palamut cekici.
        private static void Hammer(Transform root)
        {
            root.localRotation = Quaternion.Euler(70f, 0f, -35f);
            Part(root, Cylinder, new Color(0.8f, 0.55f, 0.3f), new Vector3(0f, -0.14f, 0f), new Vector3(0.14f, 0.3f, 0.14f));
            Part(root, Cylinder, ColorOf("Acorn"), new Vector3(0f, 0.22f, 0f), new Vector3(0.36f, 0.3f, 0.36f), new Vector3(0f, 0f, 90f));
            foreach (var side in new[] { -1f, 1f })
                Part(root, Sphere, Gold, new Vector3(side * 0.3f, 0.22f, 0f), new Vector3(0.14f, 0.4f, 0.4f));
        }

        // Sarmasik oku: yaprak uclu, saga veya yukari.
        private static void Arrow(Transform root, float turn)
        {
            root.localRotation = Quaternion.Euler(75f, 0f, 0f) * Quaternion.Euler(0f, 0f, turn);
            Part(root, Cylinder, DarkGreen, Vector3.zero, new Vector3(0.12f, 0.3f, 0.12f));
            foreach (var side in new[] { -1f, 1f })
            {
                Part(root, Sphere, Gold, new Vector3(side * 0.11f, 0.27f, 0f), new Vector3(0.15f, 0.36f, 0.14f), new Vector3(0f, 0f, side * 38f));
                Part(root, Sphere, Green, new Vector3(side * 0.12f, -0.3f, 0f), new Vector3(0.14f, 0.28f, 0.1f), new Vector3(0f, 0f, -side * 40f));
            }
            Part(root, Sphere, Gold, new Vector3(0f, 0.37f, 0f), Vector3.one * 0.16f);
        }

        // Yaprak ruzgari.
        private static void Wind(Transform root)
        {
            for (var i = 0; i < 16; i++)
            {
                var t = i / 15f;
                var at = Quaternion.Euler(0f, t * 540f, 0f) * new Vector3(0f, 0f, 0.08f + t * 0.34f);
                Part(root, Sphere, Color.Lerp(Color.white, new Color(0.45f, 0.8f, 1f), t), at, Vector3.one * (0.09f + t * 0.07f));
            }
            Part(root, LeafMesh(), Green, new Vector3(0.28f, 0.1f, 0.26f), Vector3.one * 0.4f, new Vector3(0f, 40f, 0f));
            Part(root, LeafMesh(), new Color(1f, 0.6f, 0.15f), new Vector3(-0.3f, 0.1f, -0.22f), Vector3.one * 0.36f, new Vector3(0f, -60f, 0f));
        }

        private static void Coin(Transform root)
        {
            root.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            Part(root, Cylinder, Gold, Vector3.zero, new Vector3(0.9f, 0.07f, 0.9f));
            Part(root, Cylinder, new Color(1f, 0.86f, 0.3f), new Vector3(0f, 0.08f, 0f), new Vector3(0.66f, 0.02f, 0.66f));
            Part(root, Sphere, new Color(0.85f, 0.55f, 0.08f), new Vector3(0f, 0.12f, -0.06f), new Vector3(0.28f, 0.08f, 0.36f));
            Part(root, Sphere, new Color(0.62f, 0.38f, 0.05f), new Vector3(0f, 0.13f, 0.13f), new Vector3(0.36f, 0.08f, 0.16f));
        }

        // Harita dekorlari (ustten hafif egik gorunur).
        private static void Pine(Transform root)
        {
            root.localRotation = Quaternion.Euler(60f, 0f, 0f);
            Part(root, Cylinder, Bark, new Vector3(0f, -0.34f, 0f), new Vector3(0.16f, 0.14f, 0.16f));
            var cone = Lathe("pine", new[] { V(0f, 0f), V(0.45f, 0f), V(0f, 0.45f) });
            for (var i = 0; i < 3; i++)
                Part(root, cone, Color.Lerp(DarkGreen, Green, i * 0.4f), new Vector3(0f, -0.26f + i * 0.22f, 0f), Vector3.one * (1f - i * 0.22f));
        }

        private static void Bush(Transform root)
        {
            Part(root, Sphere, DarkGreen, new Vector3(-0.22f, 0f, -0.04f), Vector3.one * 0.48f);
            Part(root, Sphere, Green, new Vector3(0.06f, 0.1f, 0.06f), Vector3.one * 0.6f);
            Part(root, Sphere, DarkGreen, new Vector3(0.3f, -0.02f, -0.1f), Vector3.one * 0.4f);
            Part(root, Sphere, Red, new Vector3(0.12f, 0.4f, -0.1f), Vector3.one * 0.1f);
        }

        private static void Flower(Transform root)
        {
            for (var i = 0; i < 6; i++)
                Part(root, Sphere, Color.white, Quaternion.Euler(0f, i * 60f, 0f) * new Vector3(0f, 0f, 0.24f), new Vector3(0.24f, 0.1f, 0.32f), new Vector3(0f, i * 60f, 0f));
            Part(root, Sphere, Gold, new Vector3(0f, 0.08f, 0f), Vector3.one * 0.26f);
        }

        private static Vector2 V(float radius, float height) => new Vector2(radius, height);

        // Profili Y ekseni etrafinda dondurur; duz golgeli low-poly mesh uretir.
        private static Mesh Lathe(string key, Vector2[] profile, int sides = 32)
        {
            if (Meshes.TryGetValue(key, out var cached) && cached != null) return cached;
            if (key != "pine") profile = Smooth(profile);
            var vertices = new List<Vector3>();
            for (var p = 0; p < profile.Length - 1; p++)
                for (var s = 0; s < sides; s++)
                {
                    var a = Ring(profile[p], s, sides);
                    var b = Ring(profile[p], s + 1, sides);
                    var c = Ring(profile[p + 1], s, sides);
                    var d = Ring(profile[p + 1], s + 1, sides);
                    vertices.AddRange(new[] { a, c, b, b, c, d });
                }
            return Meshes[key] = Finish(vertices);
        }

        // Catmull-Rom ile profil ara noktalari.
        private static Vector2[] Smooth(Vector2[] points)
        {
            var result = new List<Vector2>();
            for (var i = 0; i < points.Length - 1; i++)
            {
                var p0 = points[Mathf.Max(i - 1, 0)];
                var p1 = points[i];
                var p2 = points[i + 1];
                var p3 = points[Mathf.Min(i + 2, points.Length - 1)];
                for (var s = 0; s < 4; s++)
                {
                    var t = s / 4f;
                    var v = 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (3f * p1 - p0 - 3f * p2 + p3) * t * t * t);
                    v.x = Mathf.Max(0f, v.x);
                    result.Add(v);
                }
            }
            result.Add(points[points.Length - 1]);
            return result.ToArray();
        }

        private static Vector3 Ring(Vector2 point, int side, int sides)
        {
            var angle = (side % sides) * Mathf.PI * 2f / sides;
            return new Vector3(Mathf.Cos(angle) * point.x, point.y, Mathf.Sin(angle) * point.x);
        }

        private static Mesh LeafMesh() => Flat("leaf", 16, t =>
        {
            var z = Mathf.Cos(t) * 0.48f;
            var x = Mathf.Sin(t) * 0.3f * (1f - 0.35f * Mathf.Abs(Mathf.Cos(t)));
            return new Vector2(x, z);
        });

        private static Mesh Star() => Flat("star", 10, t =>
        {
            var radius = Mathf.RoundToInt(t / (Mathf.PI * 0.2f)) % 2 == 0 ? 0.5f : 0.23f;
            return new Vector2(Mathf.Sin(t) * radius, Mathf.Cos(t) * radius);
        });

        // Ust ve alt yuzu olan ince sekil.
        private static Mesh Flat(string key, int points, Func<float, Vector2> outline)
        {
            if (Meshes.TryGetValue(key, out var cached) && cached != null) return cached;
            var vertices = new List<Vector3>();
            var top = new Vector3(0f, 0.08f, 0f);
            var bottom = new Vector3(0f, -0.05f, 0f);
            for (var i = 0; i < points; i++)
            {
                var a = outline(i * Mathf.PI * 2f / points);
                var b = outline((i + 1) * Mathf.PI * 2f / points);
                var va = new Vector3(a.x, 0f, a.y);
                var vb = new Vector3(b.x, 0f, b.y);
                vertices.AddRange(new[] { top, va, vb, bottom, vb, va });
            }
            return Meshes[key] = Finish(vertices);
        }

        private static Mesh Finish(List<Vector3> vertices)
        {
            var triangles = new int[vertices.Count];
            for (var i = 0; i < triangles.Length; i++) triangles[i] = i;
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            // Ayni noktadaki normaller ortalanir: kontur bosluk vermez.
            var normals = mesh.normals;
            var sums = new Dictionary<Vector3, Vector3>();
            for (var i = 0; i < normals.Length; i++)
            {
                sums.TryGetValue(vertices[i], out var sum);
                sums[vertices[i]] = sum + normals[i];
            }
            if (vertices[0].y != 0.08f)
                for (var i = 0; i < normals.Length; i++) normals[i] = sums[vertices[i]].normalized;
            mesh.normals = normals;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Material Paint(Color color)
        {
            if (Materials.TryGetValue(color, out var material) && material != null) return material;
            if (_base == null && Resources.Load<Shader>("Toon") is Shader toon) _base = new Material(toon);
            if (_base == null)
            {
                var probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _base = probe.GetComponent<Renderer>().sharedMaterial;
                probe.SetActive(false);
                UnityEngine.Object.Destroy(probe);
            }
            material = new Material(_base);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.25f);
            return Materials[color] = material;
        }

        private static Mesh Primitive(PrimitiveType type)
        {
            var probe = GameObject.CreatePrimitive(type);
            var mesh = probe.GetComponent<MeshFilter>().sharedMesh;
            probe.SetActive(false);
            UnityEngine.Object.Destroy(probe);
            return mesh;
        }
    }
}
