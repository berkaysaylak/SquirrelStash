using UnityEngine;

namespace SquirrelStash.Gameplay
{
    // Engel, sandik, karga ve sus modelleri.
    public static partial class ItemArt
    {
        private static readonly Color Ice = new Color(0.62f, 0.86f, 1f);
        private static readonly Color MudBrown = new Color(0.4f, 0.26f, 0.14f);
        private static readonly Color Ink = new Color(0.1f, 0.06f, 0.05f);

        public static void BuildLock(Transform parent, string type, int hp)
        {
            var old = parent.Find("Lock");
            if (old != null)
            {
                old.name = "Old";
                old.gameObject.SetActive(false);
                Object.Destroy(old.gameObject);
            }
            if (hp <= 0) return;
            var root = new GameObject("Lock").transform;
            root.SetParent(parent, false);
            root.localPosition = new Vector3(0f, 0.42f, 0f);

            if (type == "Ice")
            {
                foreach (var x in new[] { -1f, 1f })
                    foreach (var z in new[] { -1f, 1f })
                    {
                        Part(root, Sphere, Ice, new Vector3(x * 0.39f, 0f, z * 0.39f), new Vector3(0.28f, 0.16f, 0.28f));
                        if (hp < 2) continue;
                        Part(root, Cube, Ice, new Vector3(x * 0.46f, 0f, z * 0.16f), new Vector3(0.11f, 0.1f, 0.34f));
                        Part(root, Cube, Color.white, new Vector3(x * 0.16f, 0f, z * 0.46f), new Vector3(0.34f, 0.1f, 0.11f));
                    }
                return;
            }

            // Sarmasik bagi: her can bir capraz sap.
            for (var band = 0; band < hp; band++)
            {
                var turn = band == 0 ? 45f : -45f;
                Part(root, Cube, DarkGreen, Vector3.up * (band * 0.05f), new Vector3(1.16f, 0.08f, 0.11f), new Vector3(0f, turn, 0f));
                foreach (var side in new[] { -0.38f, 0.38f })
                    Part(root, LeafMesh(), Green, Quaternion.Euler(0f, turn, 0f) * new Vector3(side, 0.09f, 0f), Vector3.one * 0.3f, new Vector3(0f, turn + 70f, 0f));
            }
        }

        public static void BuildMud(Transform root, int hp)
        {
            var color = hp >= 2 ? MudBrown : new Color(0.62f, 0.45f, 0.26f);
            Part(root, Cube, color, Vector3.zero, new Vector3(1.04f, 0.1f, 1.04f));
            for (var i = 0; i < hp * 3; i++)
                Part(root, Sphere, Color.Lerp(color, Color.black, 0.2f), new Vector3(Mathf.Sin(i * 2.4f) * 0.4f, 0.06f, Mathf.Cos(i * 1.9f) * 0.4f), new Vector3(0.22f, 0.08f, 0.18f));
        }

        // Kutuk: kalan can kadar altin nokta.
        private static void Stump(Transform root, int hp)
        {
            root.localRotation = Quaternion.Euler(35f, 0f, 0f);
            var wood = new Color(0.55f, 0.34f, 0.17f);
            Part(root, Cylinder, wood, new Vector3(0f, -0.14f, 0f), new Vector3(0.78f, 0.24f, 0.78f));
            Part(root, Cylinder, new Color(0.93f, 0.76f, 0.48f), new Vector3(0f, 0.11f, 0f), new Vector3(0.66f, 0.02f, 0.66f));
            Part(root, Cylinder, wood, new Vector3(0f, 0.125f, 0f), new Vector3(0.36f, 0.015f, 0.36f));
            Part(root, Cylinder, new Color(0.93f, 0.76f, 0.48f), new Vector3(0f, 0.14f, 0f), new Vector3(0.2f, 0.012f, 0.2f));
            Face(root, new Vector3(0f, -0.1f, -0.42f), 0.85f, true);
            for (var i = 0; i < hp; i++)
                Part(root, Sphere, Gold, new Vector3((i - (hp - 1) * 0.5f) * 0.19f, 0.24f, 0.16f), Vector3.one * 0.15f);
        }

        private static void Chest(Transform root, bool open)
        {
            root.localRotation = Quaternion.Euler(55f, 0f, 0f);
            var wood = new Color(0.6f, 0.34f, 0.15f);
            Part(root, Cube, wood, new Vector3(0f, -0.18f, 0f), new Vector3(0.86f, 0.42f, 0.55f));
            var lid = open ? new Vector3(0f, 0.34f, 0.3f) : new Vector3(0f, 0.08f, 0f);
            var tilt = new Vector3(open ? 70f : 0f, 0f, 0f);
            Part(root, Cylinder, wood, lid, new Vector3(0.5f, 0.43f, 0.5f), new Vector3(tilt.x, 0f, 90f));
            foreach (var x in new[] { -0.3f, 0.3f })
                Part(root, Cube, Gold, new Vector3(x, -0.18f, -0.01f), new Vector3(0.09f, 0.44f, 0.58f));
            Part(root, Sphere, Gold, new Vector3(0f, -0.08f, -0.29f), new Vector3(0.18f, 0.2f, 0.08f));
            if (!open) return;
            for (var i = 0; i < 9; i++)
                Part(root, Sphere, Gold, new Vector3(-0.28f + (i % 5) * 0.14f, 0.05f + (i / 5) * 0.09f, -0.05f), Vector3.one * 0.17f);
        }

        private static void Crow(Transform root)
        {
            root.localRotation = Quaternion.Euler(70f, 0f, 0f);
            var feather = new Color(0.17f, 0.17f, 0.27f);
            var beak = new Color(1f, 0.66f, 0.1f);
            Part(root, Sphere, feather, new Vector3(0f, -0.1f, 0f), new Vector3(0.62f, 0.66f, 0.5f));
            Part(root, Sphere, feather, new Vector3(0f, 0.3f, -0.05f), Vector3.one * 0.5f);
            foreach (var side in new[] { -1f, 1f })
            {
                Part(root, Sphere, feather, new Vector3(side * 0.34f, -0.08f, 0f), new Vector3(0.22f, 0.56f, 0.18f), new Vector3(0f, 0f, side * 28f));
                Part(root, Cube, beak, new Vector3(side * 0.13f, -0.46f, -0.05f), new Vector3(0.1f, 0.1f, 0.14f));
            }
            Part(root, Sphere, feather, new Vector3(0.05f, 0.58f, -0.02f), new Vector3(0.1f, 0.24f, 0.1f), new Vector3(0f, 0f, -30f));
            Face(root, new Vector3(0f, 0.36f, -0.28f), 1.05f, true);
            Part(root, Sphere, beak, new Vector3(0f, 0.2f, -0.34f), new Vector3(0.2f, 0.14f, 0.26f));
        }
    }
}
