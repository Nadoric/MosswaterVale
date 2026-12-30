using Godot;
using static Mosswater.ValleyTerrain;

namespace Mosswater
{
    internal static class Waterfall
    {
        public static readonly Vector2 Impact = new(CreekX(FallsZ), FallsZ + 7.8f);

        public static void Build(Node3D world, Mesh rock)
        {
            var falls = new Node3D
            {
                Name = "SilverFalls",
                Position = new Vector3(Impact.X, WaterY(FallsZ), FallsZ)
            };
            world.AddChild(falls);

            var sheet = new SurfaceTool();
            sheet.Begin(Mesh.PrimitiveType.Triangles);
            const int strips = 72;
            const int rows = 40;
            for (int row = 0; row <= rows; row++)
            {
                float t = row / (float)rows;
                for (int col = 0; col <= strips; col++)
                {
                    float u = col / (float)strips;
                    float across = 2f * u - 1f;
                    float speed = 7.8f + 0.41f * Mathf.Sin(17f * u) + 0.09f * Mathf.Cos(53f * u);
                    float x = across * (CreekWidth(FallsZ) + 1.56f + 0.65f * t * t);
                    float y = 0.045f - (Drop + 0.64f) * t * t;
                    float z = t * speed - 0.08f;
                    sheet.SetUV(new Vector2(u, t));
                    sheet.SetNormal(new Vector3(0f, speed, 2f * Drop * t).Normalized());
                    sheet.AddVertex(new Vector3(x, y, z));

                    if (row < rows && col < strips)
                    {
                        int a = row * (strips + 1) + col;
                        int b = a + strips + 1;
                        sheet.AddIndex(a);
                        sheet.AddIndex(a + 1);
                        sheet.AddIndex(b);
                        sheet.AddIndex(a + 1);
                        sheet.AddIndex(b + 1);
                        sheet.AddIndex(b);
                    }
                }
            }
            sheet.SetMaterial(new ShaderMaterial
            {
                Shader = GD.Load<Shader>("res://Shaders/Cascade.gdshader")
            });
            falls.AddChild(new MeshInstance3D
            {
                Mesh = sheet.Commit(),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            });

            var random = new RandomNumberGenerator { Seed = 81739u };
            for (int i = -6; i <= 6; i++)
            {
                float distance = Mathf.Abs(i);
                float top = distance < 2f ? -1.9f : random.RandfRange(0.1f, 6.8f);
                for (int layer = 0; layer < 4; layer++)
                {
                    float y = top - layer * 6.8f + random.RandfRange(-1.3f, 0.5f);
                    float z = layer * 0.89f + Mathf.Min(4f, distance * 0.7f);
                    float size = random.RandfRange(3.8f, 6.6f);
                    float stagger = distance > 1f ? random.RandfRange(-1f, 2.1f) : -1f;
                    var block = new MeshInstance3D
                    {
                        Position = new Vector3(i * 4.9f + stagger, y - 5.5f, z - 2.2f + stagger),
                        Mesh = rock,
                        Scale = new Vector3(size, random.RandfRange(8.3f, 11.3f), size * 0.84f),
                        Rotation = new Vector3(random.RandfRange(-0.3f, 0.4f),
                            random.RandfRange(-2f, 2f), random.RandfRange(-0.41f, 0.41f))
                    };
                    falls.AddChild(block);
                    block.CreateConvexCollision();
                }
            }

            for (int i = 0; i < 87; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float x = side * random.RandfRange(7.6f, 24f);
                float scale = random.RandfRange(0.65f, 4.5f);
                float z = random.RandfRange(5f, 11f) + (Mathf.Abs(x) - 8f) * 0.53f;
                float y = -Drop - 0.45f + Mathf.Max(0f, Mathf.Abs(x) - 15f) * 0.27f;
                var baseRock = new MeshInstance3D
                {
                    Position = new Vector3(x, y, z),
                    Mesh = rock,
                    Scale = new Vector3(scale, scale * random.RandfRange(0.6f, 1.32f), scale),
                    Rotation = Vector3.Up * random.RandfRange(-3f, 3f)
                };
                falls.AddChild(baseRock);
                if (scale > 1.6f)
                {
                    baseRock.CreateConvexCollision();
                }
            }

            // 让水雾从落水线升起，离开潭边后停止绘制。
            var mist = new ShaderMaterial
            {
                Shader = GD.Load<Shader>("res://Shaders/Spray.gdshader")
            };
            falls.AddChild(new GpuParticles3D
            {
                Name = "Spray",
                Amount = 145,
                Lifetime = 1.7,
                Preprocess = 1.7,
                Position = new Vector3(0f, -Drop, Impact.Y - FallsZ),
                VisibilityAabb = new Aabb(-12f, -3f, -6f, 24f, 12f, 16f),
                VisibilityRangeEnd = 280f,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                DrawPass1 = new QuadMesh { Size = new Vector2(2.2f, 2.2f), Material = mist },
                ProcessMaterial = new ParticleProcessMaterial
                {
                    EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box,
                    EmissionBoxExtents = new Vector3(6.8f, 0.32f, 0.86f),
                    Direction = new Vector3(0f, 1f, 0.43f),
                    Spread = 43f,
                    InitialVelocityMin = 1.9f,
                    InitialVelocityMax = 5.6f,
                    Gravity = new Vector3(0f, -4.9f, 0.3f),
                    ScaleMin = 0.53f,
                    ScaleMax = 1.82f
                }
            });
        }
    }
}
