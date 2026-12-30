using Godot;
using static Mosswater.ValleyLandmarks;
using static Mosswater.ValleyTerrain;

namespace Mosswater
{
    internal static class Settlements
    {
        private readonly record struct Cottage(Vector2 Site, float Angle, string Siding, string Roof);

        public static readonly Vector2 Village = new(-77f, -56f);
        public static readonly Vector2 North = new(-24f, NorthZ);
        public static readonly Vector2 South = new(-187f, SouthZ);
        public static readonly Vector2 Pier = new(CreekX(BeachZ) - CreekWidth(BeachZ), BeachZ);

        private static readonly Cottage[] Cottages =
        [
            new(Village, 0.20f, "bf8859", "8e4331"),
            new(new Vector2(-98f, -74f), 0.77f, "a35f42", "46525a"),
            new(new Vector2(-78f, -92f), 0.12f, "e1bd89", "566860"),
            new(North, 0.42f, "a95f3e", "4b535c"),
            new(South, 0.56f, "d4ac70", "884733")
        ];

        private static readonly Color Frame = new("57392a");

        public static float LevelGround(float x, float z, float ground)
        {
            foreach (Cottage home in Cottages)
            {
                float dz = z - home.Site.Y;
                if (Mathf.Abs(dz) > 21f)
                {
                    continue;
                }

                float dx = x - home.Site.X;
                float blend = 1f - Mathf.SmoothStep(100f, 441f, dx * dx + dz * dz);
                ground = Mathf.Lerp(ground, WaterY(home.Site.Y) + 2.8f, blend);
            }
            return ground;
        }

        public static bool InsideBuilding(Vector2 point)
        {
            foreach (Cottage home in Cottages)
            {
                Vector2 local = (point - home.Site).Rotated(home.Angle);
                if (Mathf.Abs(local.X) < 5.4f && local.Y > -4.8f && local.Y < 6.4f)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool Reserved(float x, float z)
        {
            var point = new Vector2(x, z);
            foreach (Cottage home in Cottages)
            {
                if (point.DistanceSquaredTo(home.Site) < 132f)
                {
                    return true;
                }
            }
            return false;
        }

        public static float PathDistance(float x, float z)
        {
            float nearest = float.MaxValue;
            var point = new Vector2(x, z);
            foreach (Cottage home in Cottages)
            {
                if (Mathf.Abs(z - home.Site.Y) > 16f)
                {
                    continue;
                }

                Vector2 front = Vector2.Down.Rotated(-home.Angle);
                Vector2 start = home.Site + front * 3f;
                Vector2 bend = home.Site + front * 12f;
                Vector2 end = new(WestTrail(bend.Y), bend.Y);
                nearest = Mathf.Min(nearest, point.DistanceTo(
                    Geometry2D.GetClosestPointToSegment(point, start, bend)));
                nearest = Mathf.Min(nearest, point.DistanceTo(
                    Geometry2D.GetClosestPointToSegment(point, bend, end)));
            }
            return nearest;
        }

        public static void Build(Node3D parent, Material stone)
        {
            var wood = new ShaderMaterial
            {
                Shader = GD.Load<Shader>("res://Shaders/Timber.gdshader")
            };

            foreach (Cottage cottage in Cottages)
            {
                var house = new Node3D
                {
                    Name = "Cottage",
                    Position = new Vector3(cottage.Site.X, WaterY(cottage.Site.Y) + 2.8f, cottage.Site.Y),
                    Rotation = Vector3.Up * cottage.Angle
                };
                parent.AddChild(house);
                var boards = new MeshBuilder();
                var masonry = new MeshBuilder();
                BuildWalls(house, boards, new Color(cottage.Siding));
                BuildRoof(boards, masonry, new Color(cottage.Roof));
                Furnish(house, boards, masonry);
                AddPorch(house, boards);
                house.AddChild(new MeshInstance3D { Mesh = boards.Finish(wood) });
                house.AddChild(new MeshInstance3D { Mesh = masonry.Finish(stone) });
            }

            BuildPier(parent, wood);
        }

        private static void BuildWalls(Node3D house, MeshBuilder wood, Color siding)
        {
            AddBox(wood, new Vector3(0f, 0f, 0.9f), new Vector3(8.6f, 0.17f, 9f), Frame);
            AddSolidBox(house, new Vector3(0f, 0f, 0.9f), new Vector3(8.6f, 0.17f, 9f));
            AddSolidBox(house, new Vector3(0f, 1.6f, -3.5f), new Vector3(8f, 3.2f, 0.22f));
            for (int i = 0; i < 14; i++)
            {
                float y = 0.12f + i * 0.23f;
                Color plank = siding.Darkened(0.055f + 0.05f * Mathf.Cos(i * 7f));
                AddBox(wood, new Vector3(0f, y, -3.5f), new Vector3(8f, 0.232f, 0.25f), plank);
                for (int side = -1; side <= 1; side += 2)
                {
                    AddBox(wood, new Vector3(side * 4f, y, 0f),
                        new Vector3(0.26f + i % 2 * 0.015f, 0.231f, 7.05f), plank);
                    AddBox(wood, new Vector3(side * 2.4f, y, 3.5f),
                        new Vector3(3.2f, 0.232f, 0.25f + i % 2 * 0.018f), plank);
                }
            }

            AddBox(wood, new Vector3(0f, 2.84f, 3.5f), new Vector3(1.7f, 0.78f, 0.26f), Frame);
            for (int side = -1; side <= 1; side += 2)
            {
                AddSolidBox(house, new Vector3(side * 4f, 1.6f, 0f), new Vector3(0.26f, 3.2f, 7f));
                AddSolidBox(house, new Vector3(side * 2.4f, 1.6f, 3.5f), new Vector3(3.2f, 3.2f, 0.26f));
                foreach (float z in new[] { -3.5f, 3.5f, 5.1f })
                {
                    AddBox(wood, new Vector3(side * 4f, 1.58f, z), new Vector3(0.36f, 3.32f, 0.36f), Frame);
                }
                AddSolidBox(house, new Vector3(side * 4f, 1.5f, 5.1f), new Vector3(0.36f, 3f, 0.36f));
                AddBox(wood, new Vector3(side * 0.82f, 1.28f, 3.54f),
                    new Vector3(0.16f, 2.5f, 0.34f), Frame);
                Window(wood, side * 2.42f, 1.68f, 3.65f);
            }

            AddBox(wood, new Vector3(0f, 3.19f, 0.8f), new Vector3(8.5f, 0.18f, 9.1f), Frame);
            AddSolidBox(house, new Vector3(0f, 3.19f, 0.8f), new Vector3(8.5f, 0.18f, 9.1f));
        }

        private static void Window(MeshBuilder wood, float x, float y, float z)
        {
            var at = new Vector3(x, y, z);
            AddBox(wood, at, new Vector3(1.45f, 1.37f, 0.14f), Frame);
            AddBox(wood, at + Vector3.Back * 0.11f, new Vector3(1.34f, 0.07f, 0.06f), Frame);
            AddBox(wood, at + Vector3.Back * 0.11f, new Vector3(0.065f, 1.22f, 0.06f), Frame);
            AddBox(wood, at + Vector3.Down * 0.7f, new Vector3(1.67f, 0.105f, 0.46f), Frame);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 shutter = at + Vector3.Right * (side * 0.98f);
                AddBox(wood, shutter, new Vector3(0.44f, 1.35f, 0.09f), new Color("4e7267"));
                for (int row = -1; row <= 1; row += 2)
                {
                    AddBox(wood, shutter + new Vector3(0f, row * 0.44f, 0.06f),
                        new Vector3(0.45f, 0.08f, 0.06f), Frame);
                }
            }
        }

        private static void BuildRoof(MeshBuilder wood, MeshBuilder stone, Color roof)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float z = side == 1 ? 5.1f : -3.5f;
                wood.Face(new Vector3(-4.1f, 3.2f, z), new Vector3(4.1f, 3.2f, z),
                    new Vector3(0f, 6.07f, z), new Color("cda779"), Vector3.Back * side);
                for (int beam = -3; beam <= 3; beam++)
                {
                    float height = 2.85f - Mathf.Abs(beam) * 0.7f;
                    AddBox(wood, new Vector3(beam, 3.2f + height * 0.5f, z),
                        new Vector3(0.14f, height, 0.17f), Frame);
                }

                float tilt = -side * Mathf.Atan(0.7f);
                AddBox(wood, new Vector3(side * 2.35f, 4.425f, 0.8f),
                    new Vector3(5.8f, 0.19f, 10.1f), Frame, tilt);
                for (int row = 0; row < 18; row++)
                {
                    float run = (row + 0.5f) * 0.26f;
                    Vector3 at = new(side * run, 6.26f - run * 0.7f, 0.8f);
                    AddBox(wood, at, new Vector3(0.37f, 0.12f, 10.12f),
                        roof.Darkened(0.065f + 0.06f * Mathf.Sin(row * 15f)), tilt - side * 0.14f);
                }
                AddBox(wood, new Vector3(side * 2.35f, 4.47f, 5.87f),
                    new Vector3(5.86f, 0.27f, 0.16f), Frame, tilt);
            }

            AddBox(wood, new Vector3(0f, 6.29f, 0.8f), new Vector3(0.37f, 0.22f, 10.36f), Frame);
            Window(wood, 0f, 4.37f, 5.22f);
            AddBox(stone, new Vector3(2.6f, 3.42f, -2.9f), new Vector3(0.88f, 6.7f, 0.82f),
                new Color("968576"));
            AddBox(stone, new Vector3(2.6f, 6.73f, -2.9f), new Vector3(1.08f, 0.25f, 1.04f),
                new Color("766355"));
        }

        private static void Furnish(Node3D house, MeshBuilder wood, MeshBuilder stone)
        {
            AddLantern(house, new Vector3(0f, 2.68f, 0.1f));
            AddLantern(house, new Vector3(-1.13f, 2.14f, 3.82f));
            AddBox(stone, new Vector3(2.6f, 0.84f, -2.73f), new Vector3(2.1f, 1.65f, 1.21f),
                new Color("9e9387"));
            AddSolidBox(house, new Vector3(2.6f, 1.58f, -2.73f), new Vector3(2.1f, 3.2f, 1.21f));
            AddBox(wood, new Vector3(2.6f, 0.69f, -2.1f), new Vector3(1.3f, 1.2f, 0.09f),
                new Color("302522"));
            AddBox(wood, new Vector3(-2.14f, 0.92f, -1.1f), new Vector3(2.6f, 0.15f, 1.17f), Frame);
            AddSolidBox(house, new Vector3(-2.14f, 0.51f, -1.1f), new Vector3(2.6f, 0.95f, 1.17f));
            for (int side = -1; side <= 1; side += 2)
            {
                foreach (float z in new[] { -1.52f, -0.68f })
                {
                    AddBox(wood, new Vector3(-2.14f + side, 0.44f, z),
                        new Vector3(0.15f, 0.91f, 0.15f), Frame);
                }

                for (int i = 0; i < 4; i++)
                {
                    AddBox(wood, new Vector3(side * 6.6f, 0.47f, -3f + i * 2.9f),
                        new Vector3(0.18f, 1.48f, 0.18f), Frame);
                }
                foreach (float y in new[] { 0.41f, 0.95f })
                {
                    AddBox(wood, new Vector3(side * 6.6f, y, 1.35f),
                        new Vector3(0.13f, 0.14f, 8.86f), Frame);
                }
                AddSolidBox(house, new Vector3(side * 6.6f, 0.53f, 1.35f),
                    new Vector3(0.18f, 1.16f, 8.86f));
            }
        }

        private static void AddPorch(Node3D house, MeshBuilder wood)
        {
            var glass = new MeshBuilder();
            Vector3 pane = new(1.26f, 1.19f, 0.04f);
            AddBox(glass, new Vector3(0f, 4.37f, 5.30f), pane, Colors.White);
            for (int side = -1; side <= 1; side += 2)
            {
                AddBox(glass, new Vector3(side * 2.42f, 1.68f, 3.73f), pane, Colors.White);
                foreach (float y in new[] { 0.28f, 1.0f })
                {
                    AddBox(wood, new Vector3(side * 2.66f, y, 5.1f),
                        new Vector3(2.7f, 0.12f, 0.14f), Frame);
                }
                for (int i = 0; i < 10; i++)
                {
                    AddBox(wood, new Vector3(side * (1.32f + i * 0.28f), 0.61f, 5.1f),
                        new Vector3(0.088f, 0.81f, 0.088f), Frame);
                }
                AddSolidBox(house, new Vector3(side * 2.66f, 0.53f, 5.1f),
                    new Vector3(2.7f, 1.06f, 0.14f));
                AddBox(wood, new Vector3(side * 3.48f, 2.70f, 5.1f),
                    new Vector3(0.15f, 1.46f, 0.17f), Frame, side * 0.81f);
            }

            AddBox(wood, new Vector3(0f, 2.97f, 0.1f), new Vector3(0.04f, 0.36f, 0.04f), Frame);
            AddBox(wood, new Vector3(-1.13f, 2.32f, 3.73f), new Vector3(0.22f, 0.09f, 0.39f), Frame);
            house.AddChild(new MeshInstance3D
            {
                Mesh = glass.Finish(new StandardMaterial3D
                {
                    AlbedoColor = new Color("56767a"),
                    Roughness = 0.14f,
                    Metallic = 0.45f,
                    EmissionEnabled = true,
                    Emission = new Color("ffb764"),
                    EmissionEnergyMultiplier = 0.36f
                })
            });
        }

        private static void BuildPier(Node3D parent, Material timber)
        {
            var pier = new Node3D
            {
                Name = "SandbarPier",
                Position = new Vector3(Pier.X, WaterY(Pier.Y) + 0.64f, Pier.Y)
            };
            parent.AddChild(pier);
            var wood = new MeshBuilder();
            for (int i = -24; i <= 45; i++)
            {
                AddBox(wood, new Vector3(i * 0.43f, 0f, 0f), new Vector3(0.42f, 0.16f, 3.4f),
                    new Color("ad805b").Darkened(0.09f + 0.08f * Mathf.Sin(i * 3.36f)));
            }
            AddSolidBox(pier, new Vector3(4.51f, 0f, 0f), new Vector3(30.1f, 0.16f, 3.4f));
            for (int side = -1; side <= 1; side += 2)
            {
                AddBox(wood, new Vector3(4.51f, -0.2f, side * 1.33f),
                    new Vector3(30.1f, 0.27f, 0.24f), Frame);
                for (int post = -1; post <= 4; post++)
                {
                    Vector3 at = new(post * 4.6f, -1.1f, side * 1.55f);
                    AddBox(wood, at, new Vector3(0.27f, 3.6f, 0.27f), Frame);
                    AddSolidBox(pier, at, new Vector3(0.27f, 3.6f, 0.27f));
                }
            }
            pier.AddChild(new MeshInstance3D { Mesh = wood.Finish(timber) });
            AddRowboat(pier, timber);
        }

        private static void AddRowboat(Node3D pier, Material timber)
        {
            var boat = new MeshBuilder();
            Color hull = new("376462");
            Color rail = new("c6945c");
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 16; i++)
                {
                    float a = i / 8f - 1f;
                    float b = a + 0.125f;
                    Vector3 bow = new(a * 2.6f, 0.42f + a * a * 0.21f, side * (1f - a * a));
                    Vector3 stern = new(b * 2.6f, 0.42f + b * b * 0.21f, side * (1f - b * b));
                    Vector3 keelA = new(a * 2.21f, -0.26f, 0f);
                    Vector3 keelB = new(b * 2.21f, -0.26f, 0f);
                    boat.Quad(bow, stern, keelB, keelA, hull, Vector3.Back * side);
                    boat.Quad(bow, stern, keelB, keelA, Frame, Vector3.Forward * side);
                    boat.Tube(bow, stern, 0.052f, 0.052f, rail);
                }
                AddBox(boat, new Vector3(side * 0.94f, 0.31f, 0f),
                    new Vector3(0.41f, 0.09f, 1.48f), rail);
                boat.Tube(new Vector3(side * 1.36f, 0.42f, -0.41f),
                    new Vector3(-side * 1.58f, 0.43f, 0.38f), 0.033f, 0.041f, rail);
            }
            var skiff = new MeshInstance3D
            {
                Name = "Rowboat",
                Position = new Vector3(7f, -0.64f, 2.87f),
                Mesh = boat.Finish(timber)
            };
            pier.AddChild(skiff);
            skiff.CreateConvexCollision();
        }
    }
}
