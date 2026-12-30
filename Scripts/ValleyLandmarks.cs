using Godot;

namespace Mosswater
{
    internal sealed class ValleyLandmarks
    {
        private const float TunnelLength = 41f;
        private const int RingSides = 14;
        private const int RingCount = 15;
        private readonly RandomNumberGenerator _random = new() { Seed = 5314u };

        public void Build(Node3D world, ValleyTerrain terrain, Material stone, Mesh boulder)
        {
            var water = new ShaderMaterial
            {
                Shader = GD.Load<Shader>("res://Shaders/Creek.gdshader")
            };
            water.SetShaderParameter("impact", Waterfall.Impact);
            AddCreek(world, terrain, water, -ValleyTerrain.HalfSize, ValleyTerrain.FallsZ);
            AddCreek(world, terrain, water, ValleyTerrain.FallsZ + 0.1f, ValleyTerrain.EstuaryZ);
            AddSea(world, terrain, water);
            Waterfall.Build(world, boulder);
            Settlements.Build(world, stone);
            AddCreekGravel(world, terrain, boulder);
            AddBridge(world, terrain);
            AddCave(world, stone, boulder);
        }

        private static void AddSea(Node3D world, ValleyTerrain terrain, Material water)
        {
            // 入海口与河面在同一高度相接，近岸网格沿用地表采样，远海只需少量顶点。
            const int columns = 1282;
            const int rows = 81;
            var surface = new SurfaceTool();
            surface.Begin(Mesh.PrimitiveType.Triangles);
            for (int row = 0; row <= rows; row++)
            {
                float z = row == rows ? 5100f : ValleyTerrain.EstuaryZ + row * ValleyTerrain.Step;
                for (int col = 0; col <= columns; col++)
                {
                    float x = (col - 1) * ValleyTerrain.Step - ValleyTerrain.HalfSize;
                    if (col == 0 || col == columns)
                    {
                        x = Mathf.Sign(x) * 5100f;
                    }
                    float depth = ValleyTerrain.SeaLevel - terrain.Height(x, z);
                    float ocean = Mathf.SmoothStep(ValleyTerrain.EstuaryZ, 1840f, z);
                    surface.SetUV(new Vector2(.5f, depth));
                    surface.SetUV2(new Vector2(ocean, ocean));
                    surface.SetNormal(Vector3.Up);
                    surface.AddVertex(new Vector3(x, ValleyTerrain.SeaLevel, z));
                    if (row > 0 && col > 0)
                    {
                        int b = row * (columns + 1) + col - 1;
                        int a = b - columns - 1;
                        surface.AddIndex(a);
                        surface.AddIndex(a + 1);
                        surface.AddIndex(b);
                        surface.AddIndex(a + 1);
                        surface.AddIndex(b + 1);
                        surface.AddIndex(b);
                    }
                }
            }
            surface.SetMaterial(water);
            world.AddChild(new MeshInstance3D
            {
                Name = "SouthernSea",
                Mesh = surface.Commit(),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            });
            surface.Dispose();
        }

        private static void AddCreek(
            Node3D world, ValleyTerrain terrain, Material water, float from, float to)
        {
            int sections = Mathf.CeilToInt((to - from) / 1.6f);
            const int bands = 32;
            var surface = new SurfaceTool();
            surface.Begin(Mesh.PrimitiveType.Triangles);
            for (int section = 0; section <= sections; section++)
            {
                float z = Mathf.Lerp(from, to, section / (float)sections);
                float center = ValleyTerrain.CreekX(z);
                float width = ValleyTerrain.CreekWidth(z) + 2.55f;
                for (int band = 0; band <= bands; band++)
                {
                    float side = band / (float)bands;
                    float x = center - Mathf.Cos(side * Mathf.Pi) * width;
                    float depth = ValleyTerrain.WaterY(z) - terrain.Height(x, z);
                    surface.SetUV(new Vector2(side, depth));
                    surface.SetUV2(new Vector2(ValleyTerrain.Sand(z), 0f));
                    surface.SetNormal(new Vector3(0f, 1f, 0.014f).Normalized());
                    surface.AddVertex(new Vector3(x, ValleyTerrain.WaterY(z), z));
                }
            }

            for (int row = 0; row < sections; row++)
            {
                for (int band = 0; band < bands; band++)
                {
                    int a = row * (bands + 1) + band;
                    int b = a + bands + 1;
                    surface.AddIndex(a);
                    surface.AddIndex(a + 1);
                    surface.AddIndex(b);
                    surface.AddIndex(a + 1);
                    surface.AddIndex(b + 1);
                    surface.AddIndex(b);
                }
            }

            surface.SetMaterial(water);
            world.AddChild(new MeshInstance3D
            {
                Name = "MosswaterCreek",
                Mesh = surface.Commit(),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            });
        }

        private void AddCreekGravel(Node3D world, ValleyTerrain terrain, Mesh rock)
        {
            const int stretches = 64;
            const int pebblesPerStretch = 161;
            float stretchLength = 2f * ValleyTerrain.HalfSize / stretches;
            var pebbleRandom = new RandomNumberGenerator { Seed = 817928u };
            var pebbles = new Node3D { Name = "CreekBedStones" };
            world.AddChild(pebbles);

            for (int i = 0; i < stretches; i++)
            {
                var multimesh = new MultiMesh
                {
                    TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                    Mesh = rock,
                    InstanceCount = pebblesPerStretch
                };

                for (int j = 0; j < pebblesPerStretch; j++)
                {
                    float z = (i + pebbleRandom.Randf()) * stretchLength - ValleyTerrain.HalfSize;
                    float width = ValleyTerrain.CreekWidth(z);
                    float spread = pebbleRandom.RandfRange(-0.95f, 0.95f);
                    float x = ValleyTerrain.CreekX(z) + spread * width;
                    float size = Mathf.Lerp(0.09f, 0.75f, Mathf.Pow(pebbleRandom.Randf(), 4f));
                    float y = terrain.Height(x, z) + 0.012f;
                    var basis = new Basis(Vector3.Up, pebbleRandom.Randf() * Mathf.Tau);
                    basis = basis.Scaled(new Vector3(size, size * 0.41f, size * 0.83f));
                    multimesh.SetInstanceTransform(j, new Transform3D(basis, new Vector3(x, y, z)));
                }

                pebbles.AddChild(new MultiMeshInstance3D
                {
                    Multimesh = multimesh,
                    VisibilityRangeEnd = 95f,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
                });
            }
        }

        private void AddBridge(Node3D world, ValleyTerrain terrain)
        {
            float z = ValleyTerrain.BridgeZ;
            float x = ValleyTerrain.CreekX(z);
            float y = Mathf.Max(terrain.Height(x - 12f, z), terrain.Height(x + 12f, z));
            var bridge = new Node3D { Name = "AlderFootbridge", Position = new Vector3(x, y - 0.06f, z) };
            world.AddChild(bridge);

            var builder = new MeshBuilder();
            for (int i = 0; i < 56; i++)
            {
                float plankX = (i - 27.5f) * 0.43f;
                Color tint = new Color("84634a").Lightened(_random.RandfRange(-0.12f, 0.20f));
                AddBox(builder, new Vector3(plankX, 0f, 0f), new Vector3(0.42f, 0.15f, 3.7f), tint);
            }

            foreach (float side in new[] { -1.70f, 1.70f })
            {
                Color bark = new("6a4d36");
                AddBox(builder, new Vector3(0f, -0.23f, side), new Vector3(24f, 0.35f, 0.23f), bark);
                AddBox(builder, new Vector3(0f, 1.03f, side), new Vector3(23.4f, 0.13f, 0.14f), bark);
                for (int post = -3; post <= 3; post++)
                {
                    AddBox(builder, new Vector3(post * 3.85f, 0.52f, side),
                        new Vector3(0.18f, 1.26f, 0.18f), bark);
                }

                foreach (float along in new[] { -8.5f, 0f, 8.5f })
                {
                    float bottom = terrain.Height(x + along, z + side) - bridge.Position.Y - 0.35f;
                    float length = -bottom - 0.12f;
                    if (length > 0.2f)
                    {
                        AddBox(builder, new Vector3(along, bottom + length * 0.5f, side * 0.8f),
                            new Vector3(0.35f, length, 0.33f), bark.Darkened(0.17f));
                    }
                }
            }

            var wood = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/Timber.gdshader") };
            bridge.AddChild(new MeshInstance3D { Mesh = builder.Finish(wood) });
            AddSolidBox(bridge, new Vector3(0f, -0.08f, 0f), new Vector3(24.2f, 0.30f, 3.7f));
            AddSolidBox(bridge, new Vector3(0f, 0.58f, -1.70f), new Vector3(23.4f, 1.06f, 0.14f));
            AddSolidBox(bridge, new Vector3(0f, 0.58f, 1.70f), new Vector3(23.4f, 1.06f, 0.14f));
        }

        private void AddCave(Node3D world, Material material, Mesh boulder)
        {
            var cave = new Node3D
            {
                Name = "SlateHollow",
                Position = new Vector3(ValleyTerrain.CaveX, ValleyTerrain.CaveFloor, ValleyTerrain.CaveMouthZ)
            };
            world.AddChild(cave);
            var inner = new Vector3[RingCount, RingSides + 1];
            var outer = new Vector3[RingCount, RingSides + 1];
            for (int ring = 0; ring < RingCount; ring++)
            {
                float depth = ring * TunnelLength / (RingCount - 1);
                float tight = Mathf.Exp(-Mathf.Pow((depth - 6f) / 5f, 2f));
                float width = 4.45f - 1.15f * tight + Mathf.Sin(depth * 0.24f) * 0.42f;
                float height = 4.2f - 0.75f * tight + Mathf.Cos(depth * 0.20f) * 0.46f;
                float center = Mathf.Sin(depth * 0.13f) * 2.1f;
                for (int side = 0; side <= RingSides; side++)
                {
                    float angle = side * Mathf.Pi / RingSides;
                    float jagged = _random.RandfRange(-0.19f, 0.19f);
                    float spreadX = (width + jagged) * Mathf.Cos(angle);
                    float spreadY = (height + jagged) * Mathf.Sin(angle);
                    inner[ring, side] = new Vector3(center + spreadX, spreadY - 0.76f, -depth);
                    float shoulder = Mathf.Sin(angle);
                    outer[ring, side] = new Vector3(center + spreadX * 1.57f,
                        spreadY + 0.1f + shoulder * (4.3f + 1.4f * Mathf.Sin(depth * 0.17f)),
                        -depth + 0.30f * Mathf.Cos(angle * 3f));
                    if (side == 0 || side == RingSides)
                    {
                        outer[ring, side].Y = -0.85f;
                    }
                }
            }

            var shell = new MeshBuilder();
            for (int ring = 0; ring < RingCount - 1; ring++)
            {
                for (int side = 0; side < RingSides; side++)
                {
                    float angle = (side + 0.5f) * Mathf.Pi / RingSides;
                    var outwards = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                    Color innerTint = new Color("817c70").Darkened(_random.RandfRange(0f, 0.13f));
                    Color outerTint = new Color("c1bdac").Darkened(_random.RandfRange(0f, 0.21f));
                    shell.Quad(inner[ring, side], inner[ring, side + 1], inner[ring + 1, side + 1],
                        inner[ring + 1, side], innerTint, -outwards);
                    shell.Quad(outer[ring, side], outer[ring, side + 1], outer[ring + 1, side + 1],
                        outer[ring + 1, side], outerTint, outwards);
                }
            }

            int last = RingCount - 1;
            var end = new Vector3(Mathf.Sin(TunnelLength * 0.13f) * 2.1f, -0.79f, -TunnelLength);
            for (int side = 0; side < RingSides; side++)
            {
                shell.Quad(outer[0, side], outer[0, side + 1], inner[0, side + 1], inner[0, side],
                    new Color("c3b9a8").Darkened(_random.RandfRange(0f, 0.18f)), Vector3.Back);
                shell.Face(end, outer[last, side], outer[last, side + 1],
                    new Color("747166"), Vector3.Back);
            }

            var shellInstance = new MeshInstance3D
            {
                Name = "WalkableCaveShell",
                Mesh = shell.Finish(material)
            };
            cave.AddChild(shellInstance);
            shellInstance.CreateTrimeshCollision();

            for (int i = 0; i < 15; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float x = side * _random.RandfRange(5.0f, 9.1f);
                float z = _random.RandfRange(-36f, 2.6f);
                var instance = new MeshInstance3D
                {
                    Mesh = boulder,
                    Position = new Vector3(x, _random.RandfRange(0.2f, 1.5f), z),
                    Scale = new Vector3(_random.RandfRange(1.4f, 4.2f),
                        _random.RandfRange(1.5f, 4.7f), _random.RandfRange(1.3f, 3.8f)),
                    Rotation = new Vector3(0.1f, _random.Randf() * Mathf.Tau, 0.08f)
                };
                cave.AddChild(instance);
                instance.CreateConvexCollision();
            }

            for (int i = 0; i < 3; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                float depth = 8f + i * 12f;
                AddLantern(cave, new Vector3(side * 1.8f + Mathf.Sin(depth * 0.13f) * 2.1f,
                    1.44f, -depth));
            }

            AddCaveFormations(cave, material);
            AddCaveDebris(cave, boulder);
        }

        private void AddCaveDebris(Node3D cave, Mesh boulder)
        {
            var stones = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                Mesh = boulder,
                InstanceCount = 80
            };
            for (int i = 0; i < stones.InstanceCount; i++)
            {
                float depth = _random.RandfRange(2.5f, 39f);
                float side = i % 2 == 0 ? -1f : 1f;
                float spread = Mathf.Sin(depth * 0.13f) * 2.1f;
                float x = spread + side * _random.RandfRange(1.6f, 3.2f);
                float size = Mathf.Lerp(0.075f, 0.55f, Mathf.Pow(_random.Randf(), 2.2f));
                var basis = new Basis(Vector3.Up, _random.Randf() * Mathf.Tau);
                basis = basis.Scaled(new Vector3(size, size * 0.49f, size * 0.77f));
                stones.SetInstanceTransform(i,
                    new Transform3D(basis, new Vector3(x, -0.16f, -depth)));
            }
            cave.AddChild(new MultiMeshInstance3D
            {
                Name = "CaveDebris",
                Multimesh = stones,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            });
        }

        private void AddCaveFormations(Node3D cave, Material material)
        {
            var formations = new MeshBuilder();
            for (int i = 0; i < 34; i++)
            {
                float depth = _random.RandfRange(4f, 38f);
                float center = Mathf.Sin(depth * 0.13f) * 2.1f;
                float x = _random.RandfRange(-2.5f, 2.5f);
                float tight = Mathf.Exp(-Mathf.Pow((depth - 6f) / 5f, 2f));
                float roof = 3.65f - 0.75f * tight + Mathf.Cos(depth * 0.20f) * 0.46f;
                float length = _random.RandfRange(0.21f, 0.83f);
                var basePoint = new Vector3(center + x, roof - x * x * 0.12f, -depth);
                formations.Tube(basePoint, basePoint + Vector3.Down * length,
                    length * 0.27f, 0.015f, new Color("948d7e"));
            }

            cave.AddChild(new MeshInstance3D
            {
                Name = "Stalactites",
                Mesh = formations.Finish(material)
            });
        }

        internal static void AddLantern(Node3D parent, Vector3 at)
        {
            Color amber = new("f6ad5f");
            var material = new StandardMaterial3D
            {
                AlbedoColor = amber,
                EmissionEnabled = true,
                Emission = amber,
                EmissionEnergyMultiplier = 1.2f
            };
            parent.AddChild(new MeshInstance3D
            {
                Position = at,
                Mesh = new BoxMesh { Size = new Vector3(0.17f, 0.24f, 0.17f), Material = material }
            });
            parent.AddChild(new OmniLight3D
            {
                Position = at,
                LightColor = amber,
                LightEnergy = 1.4f,
                OmniRange = 11.5f
            });
        }

        internal static void AddSolidBox(Node3D parent, Vector3 center, Vector3 size)
        {
            var solid = new StaticBody3D { Position = center };
            solid.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
            parent.AddChild(solid);
        }

        internal static void AddBox(
            MeshBuilder mesh, Vector3 center, Vector3 size, Color color, float tilt = 0f)
        {
            var rotation = new Basis(Vector3.Back, tilt);
            Vector3 x = rotation.X * size.X * 0.5f;
            Vector3 y = rotation.Y * size.Y * 0.5f;
            Vector3 z = rotation.Z * size.Z * 0.5f;
            Vector3 a = center - x - y - z;
            Vector3 b = center + x - y - z;
            Vector3 c = center + x - y + z;
            Vector3 d = center - x - y + z;
            Vector3 e = center - x + y - z;
            Vector3 f = center + x + y - z;
            Vector3 g = center + x + y + z;
            Vector3 h = center - x + y + z;

            mesh.Quad(a, b, f, e, color.Darkened(0.10f), Vector3.Forward);
            mesh.Quad(c, d, h, g, color.Darkened(0.10f), Vector3.Back);
            mesh.Quad(d, a, e, h, color.Darkened(0.14f), Vector3.Left);
            mesh.Quad(b, c, g, f, color.Darkened(0.14f), Vector3.Right);
            mesh.Quad(e, f, g, h, color, Vector3.Up);
            mesh.Quad(a, b, c, d, color.Darkened(0.24f), Vector3.Down);
        }
    }
}
