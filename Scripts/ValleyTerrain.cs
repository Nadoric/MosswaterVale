using Godot;

namespace Mosswater
{
    internal sealed class ValleyTerrain
    {
        public const float HalfSize = 2000f;
        public const float FallsZ = -250f;
        public const float Drop = 22f;
        public const float BeachZ = 375f;
        public const float SouthZ = 1425f;
        public const float NorthZ = -1480f;
        public const float CaveX = 113f;
        public const float CaveMouthZ = -98f;
        public const float CaveFloor = 10f;
        public const float BridgeZ = -4f;
        public const float EstuaryZ = 1750f;
        public static readonly float SeaLevel = WaterY(EstuaryZ);
        public static readonly Vector2 Spawn = new(-17f, 12f);
        public static readonly Vector2 ElephantPlain = new(-135f, 1080f);

        private const int TileCount = 40;
        private const int Segments = 32;
        private const float TileSize = 2f * HalfSize / TileCount;
        public const float Step = TileSize / Segments;
        private const int Cells = TileCount * Segments;
        private readonly float[] _heights = new float[(Cells + 1) * (Cells + 1)];
        private readonly FastNoiseLite _land = new() { Seed = 143, Frequency = 0.009f };
        private readonly FastNoiseLite _detail = new() { Seed = 803, Frequency = 0.05f };
        private readonly FastNoiseLite _ridge = new()
        {
            Seed = 691,
            Frequency = .0021f,
            NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth
        };

        public static float CreekX(float z)
        {
            return Mathf.Sin(z * 0.008f) * 48f + Mathf.Sin(z * 0.022f) * 12f;
        }

        public static float WaterY(float z)
        {
            z = Mathf.Min(z, EstuaryZ);
            float run = z - Mathf.Clamp(z - 175f, 0f, 400f)
                - Mathf.Clamp(z - SouthZ + 180f, 0f, 360f);
            return 4f - run * 0.014f + (z <= FallsZ ? Drop : 0f);
        }

        public static float CreekWidth(float z)
        {
            float pool = 11f * Mathf.SmoothStep(FallsZ, FallsZ + 12f, z)
                * (1f - Mathf.SmoothStep(FallsZ + 20f, FallsZ + 53f, z));
            return 5.7f + Mathf.Sin(z * 0.043f) * 1.1f + Mathf.Cos(z * 0.014f) * 0.8f
                + pool + 103f * Lake(z, BeachZ, 200f) + 86f * Lake(z, SouthZ, 180f)
                + 32f * Mathf.SmoothStep(1630f, 1820f, z);
        }

        public static float Coast(float x)
        {
            return 1830f + 41f * Mathf.Sin(x * .011f) + 16f * Mathf.Sin(x * .027f)
                + 85f * Mathf.SmoothStep(1150f, 2130f, Mathf.Abs(x));
        }

        private static float Lake(float z, float center, float radius)
        {
            float t = (z - center) / radius;
            float edge = Mathf.Max(0f, 1f - t * t);
            return edge * edge;
        }

        public static float Sand(float z)
        {
            return Mathf.SmoothStep(0.03f, 0.36f,
                Lake(z, BeachZ, 200f) + Lake(z, SouthZ, 180f));
        }

        public static float WestTrail(float z)
        {
            float detour = 46f * (1f - Mathf.SmoothStep(52f, 126f, Mathf.Abs(z - FallsZ)));
            return CreekX(z) - CreekWidth(z) - 11f - Sand(z) * 19f - detour
                + Mathf.Sin(z * 0.031f) * 3f;
        }

        public static float TrailDistance(float x, float z)
        {
            if (x < CreekX(z))
            {
                float westTrail = WestTrail(z);
                float bridgeApproach = Mathf.Max(
                    Mathf.Abs(z - BridgeZ), Mathf.Max(westTrail - x, 0f));
                float distance = Mathf.Min(Mathf.Abs(x - westTrail), bridgeApproach);
                if (x > westTrail && Mathf.Abs(z - FallsZ - 31f) < 6f)
                {
                    distance = Mathf.Min(distance, Mathf.Abs(z - FallsZ - 31f));
                }

                if (x < -35f || z < -1000f || z > 1000f)
                {
                    distance = Mathf.Min(distance, Settlements.PathDistance(x, z));
                }
                return distance;
            }

            float eastTrailZ = BridgeZ - Mathf.SmoothStep(0f, CaveX - 3f, x) * 84f
                + Mathf.Sin(x * 0.09f) * 2.1f;
            float caveApproach = Mathf.Max(Mathf.Abs(x - CaveX),
                Mathf.Max(CaveMouthZ - z, z - eastTrailZ));
            float eastTrail = Mathf.Max(Mathf.Abs(z - eastTrailZ), x - CaveX);
            return Mathf.Min(eastTrail, caveApproach);
        }

        // 与地形三角面共用采样值，让树根、房屋和传送落点贴合实际坡面。
        public float Height(float x, float z)
        {
            float u = Mathf.Clamp((x + HalfSize) / Step, 0f, Cells);
            float v = Mathf.Clamp((z + HalfSize) / Step, 0f, Cells);
            int col = Mathf.Min((int)u, Cells - 1);
            int row = Mathf.Min((int)v, Cells - 1);
            int a = row * (Cells + 1) + col;
            int b = a + Cells + 1;
            u -= col;
            v -= row;
            if (u + v <= 1f)
            {
                return _heights[a] + u * (_heights[a + 1] - _heights[a])
                    + v * (_heights[b] - _heights[a]);
            }

            return _heights[b + 1] + (1f - u) * (_heights[b] - _heights[b + 1])
                + (1f - v) * (_heights[a + 1] - _heights[b + 1]);
        }

        private float Sample(float x, float z, float center, float water, float width, float sand)
        {
            float distance = Mathf.Abs(x - center);
            float bank = distance - width;
            float valley = Mathf.SmoothStep(30f, 510f, bank);
            float land = _land.GetNoise2D(x, z);
            float detail = _detail.GetNoise2D(x, z);
            float ordinary = water + 2.7f + 1.5f * detail + valley * (33f + land * 36f);
            ordinary += Hill(x, z, -560f, -475f, 248f, 310f, 232f) * valley;
            ordinary += Hill(x, z, 618f, -535f, 263f, 242f, 271f) * valley;
            ordinary += Hill(x, z, -558f, 408f, 298f, 300f, 162f) * valley;
            ordinary += Hill(x, z, 462f, 512f, 261f, 325f, 181f) * valley;
            ordinary += Hill(x, z, 100f, -795f, 270f, 231f, 144f) * valley;
            ordinary += 8f * Mathf.SmoothStep(15f, 100f, distance) * land;
            float outer = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            if (outer > 750f)
            {
                float ridge = 0.5f + 0.5f * Mathf.Sin(x * 0.006f + Mathf.Cos(z * 0.005f) * 3f);
                ordinary += valley * Mathf.SmoothStep(750f, 1700f, outer)
                    * (60f + 187f * ridge + 19f * land);
            }

            float bed = water - 1.43f + 1.2f * Mathf.SmoothStep(-4f, 0.8f, bank);
            float ground = Mathf.Lerp(bed, ordinary, Mathf.SmoothStep(0.3f, 8f, bank));
            if (sand > 0f)
            {
                float shore = water - 0.16f + 0.087f * bank + 0.26f * detail;
                float blend = Mathf.SmoothStep(-12f, -1f, bank)
                    * (1f - Mathf.SmoothStep(21f, 40f, bank));
                ground = Mathf.Lerp(ground, shore, sand * blend);
            }

            // 瀑布中央保留陡坎，两岸逐渐过渡成可步行的绕行坡。
            if (Mathf.Abs(z - FallsZ) < 51f)
            {
                float rise = 1f - Mathf.SmoothStep(FallsZ - 50f, FallsZ + 50f, z);
                ground += (Drop * rise - (z <= FallsZ ? Drop : 0f))
                    * Mathf.SmoothStep(18f, 56f, distance);
            }

            ground = Settlements.LevelGround(x, z, ground);
            if (Mathf.Abs(z - BridgeZ) < 9f)
            {
                // 在桥面两端留出平缓的引道，避免角色被桥板碰撞体的端面挡住。
                float along = Mathf.Abs(x - CreekX(BridgeZ));
                float ramp = Mathf.SmoothStep(6f, 9f, along)
                    * (1f - Mathf.SmoothStep(15f, 23f, along))
                    * (1f - Mathf.SmoothStep(4f, 9f, Mathf.Abs(z - BridgeZ)));
                ground = Mathf.Lerp(ground, WaterY(BridgeZ) + 2.55f, ramp);
            }

            float caveSide = Mathf.Abs(x - CaveX);
            float caveDepth = Mathf.Abs(z - (CaveMouthZ - 20f));
            float caveBlend = 1f - Mathf.Max(
                Mathf.SmoothStep(8f, 23f, caveSide), Mathf.SmoothStep(32f, 49f, caveDepth));
            ground = Mathf.Lerp(ground, CaveFloor - 0.20f, caveBlend);

            // 三面山脊与外围远景共用同一个高度函数，北端溪流从雪线下方发源。
            float rim = Mathf.Max(Mathf.Abs(x), -z);
            if (rim > 1580f)
            {
                float peaks = 99f * Mathf.Sin(x * .008f + z * .006f)
                    + 54f * Mathf.Cos(x * .015f - z * .009f);
                float ridgeNoise = _ridge.GetNoise2D(x, z);
                float mountain = 474f + peaks + 218f * ridgeNoise + 39f * land + 4f * detail;
                float saddle = 1f - Mathf.SmoothStep(32f, 361f, Mathf.Abs(x + 10f));
                mountain *= 1f - .53f * saddle;
                float boundary = rim + 54f * Mathf.Sin((x + z) * .014f) + 25f * ridgeNoise;
                ground = Mathf.Lerp(ground, mountain, Mathf.SmoothStep(1680f, 2250f, boundary));
            }

            if (z > 1605f)
            {
                float coast = Coast(x);
                float shore = SeaLevel + Mathf.Max(-1.28f, (coast - z) * .084f)
                    + detail * .28f + land * .62f;
                float blend = Mathf.SmoothStep(1605f, coast - 16f, z);
                float estuary = Mathf.Max(Mathf.SmoothStep(-4f, 12f, bank),
                    Mathf.SmoothStep(coast, coast + 22f, z));
                ground = Mathf.Lerp(ground, shore, blend * estuary);
            }
            return ground;
        }

        public Vector3 Normal(float x, float z)
        {
            const float step = 1.3f;
            return new Vector3(
                Height(x - step, z) - Height(x + step, z),
                2f * step,
                Height(x, z - step) - Height(x, z + step)).Normalized();
        }

        public void Build(Node3D parent, Material material)
        {
            for (int row = 0; row <= Cells; row++)
            {
                float z = row * Step - HalfSize;
                float center = CreekX(z);
                float water = WaterY(z);
                float width = CreekWidth(z);
                float sand = Sand(z);
                for (int col = 0; col <= Cells; col++)
                {
                    float x = col * Step - HalfSize;
                    _heights[row * (Cells + 1) + col] = Sample(x, z, center, water, width, sand);
                }
            }

            LevelPlain(ElephantPlain);
            for (int z = 0; z < TileCount; z++)
            {
                for (int x = 0; x < TileCount; x++)
                {
                    BuildTile(parent, x, z, material);
                }
            }
            BuildHorizon(parent, material);
        }

        private void LevelPlain(Vector2 center)
        {
            // 为长步幅动物保留平缓的活动区，外围与原坡面平滑衔接。
            float level = Height(center.X, center.Y);
            int col = Mathf.RoundToInt((center.X + HalfSize) / Step);
            int row = Mathf.RoundToInt((center.Y + HalfSize) / Step);
            for (int z = row - 12; z <= row + 12; z++)
            {
                for (int x = col - 12; x <= col + 12; x++)
                {
                    int index = z * (Cells + 1) + x;
                    Vector2 point = new(x * Step - HalfSize, z * Step - HalfSize);
                    float edge = Mathf.SmoothStep(17f, 34f, center.DistanceTo(point));
                    _heights[index] = Mathf.Lerp(level, _heights[index], edge);
                }
            }
        }

        private void BuildTile(Node3D parent, int tileX, int tileZ, Material material)
        {
            int stride = Segments + 1;
            var vertices = new Vector3[stride * stride];
            var normals = new Vector3[vertices.Length];
            var colors = new Color[vertices.Length];
            var elevations = new float[vertices.Length];
            var triangles = new int[Segments * Segments * 6];
            float x0 = tileX * TileSize - HalfSize;
            float z0 = tileZ * TileSize - HalfSize;

            for (int z = 0; z <= Segments; z++)
            {
                for (int x = 0; x <= Segments; x++)
                {
                    int index = z * stride + x;
                    float offsetX = x * TileSize / Segments;
                    float offsetZ = z * TileSize / Segments;
                    float worldX = x0 + offsetX;
                    float worldZ = z0 + offsetZ;

                    float y = _heights[(tileZ * Segments + z) * (Cells + 1) + tileX * Segments + x];
                    vertices[index] = new Vector3(offsetX, y, offsetZ);
                    elevations[index] = y / Step;
                    normals[index] = Normal(worldX, worldZ);
                    float wet = 1f - Mathf.SmoothStep(
                        CreekWidth(worldZ) - 0.4f, CreekWidth(worldZ) + 2.8f,
                        Mathf.Abs(worldX - CreekX(worldZ)));
                    float trail = 1f - Mathf.SmoothStep(0.4f, 3.8f,
                        TrailDistance(worldX, worldZ));
                    float cave = (1f - Mathf.SmoothStep(4f, 8f, Mathf.Abs(worldX - CaveX)))
                        * (1f - Mathf.SmoothStep(CaveMouthZ - 4f, CaveMouthZ + 2f, worldZ))
                        * Mathf.SmoothStep(CaveMouthZ - 46f, CaveMouthZ - 39f, worldZ);
                    float bank = Mathf.Abs(worldX - CreekX(worldZ)) - CreekWidth(worldZ);
                    float sand = Sand(worldZ) * (1f - Mathf.SmoothStep(15f, 26f, bank));
                    if (worldZ > 1650f)
                    {
                        sand = Mathf.Max(sand, 1f - Mathf.SmoothStep(.9f, 4.6f, y - SeaLevel));
                        wet = Mathf.Max(wet, 1f - Mathf.SmoothStep(-.13f, .57f, y - SeaLevel));
                    }
                    trail *= 1f - Mathf.SmoothStep(1650f, 1780f, Mathf.Abs(worldZ));
                    colors[index] = new Color(wet, trail, cave, sand);
                }
            }

            int cursor = 0;
            for (int z = 0; z < Segments; z++)
            {
                for (int x = 0; x < Segments; x++)
                {
                    int corner = z * stride + x;
                    triangles[cursor++] = corner;
                    triangles[cursor++] = corner + 1;
                    triangles[cursor++] = corner + stride;
                    triangles[cursor++] = corner + 1;
                    triangles[cursor++] = corner + stride + 1;
                    triangles[cursor++] = corner + stride;
                }
            }

            using var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = vertices;
            arrays[(int)Mesh.ArrayType.Normal] = normals;
            arrays[(int)Mesh.ArrayType.Color] = colors;
            arrays[(int)Mesh.ArrayType.Index] = triangles;

            using var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            mesh.SurfaceSetMaterial(0, material);
            var instance = new MeshInstance3D
            {
                Name = $"Ground_{tileX}_{tileZ}",
                Position = new Vector3(x0, 0f, z0),
                Mesh = mesh,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            };
            parent.AddChild(instance);
            var body = new StaticBody3D
            {
                Position = new Vector3(TileSize * 0.5f, 0f, TileSize * 0.5f),
                Scale = Vector3.One * Step
            };
            using var shape = new HeightMapShape3D
            {
                MapWidth = stride,
                MapDepth = stride,
                MapData = elevations
            };
            body.AddChild(new CollisionShape3D { Shape = shape });
            instance.AddChild(body);
        }

        private float OuterHeight(float x, float z)
        {
            return Sample(x, z, CreekX(z), WaterY(z), CreekWidth(z), 0f);
        }

        private void BuildHorizon(Node3D parent, Material material)
        {
            // 内圈逐点复用地图边缘，向远处渐渐放宽采样间距。南侧由海面覆盖。
            const int rings = 72;
            const int stride = Cells + 1;
            for (int side = 0; side < 3; side++)
            {
                var surface = new SurfaceTool();
                surface.Begin(Mesh.PrimitiveType.Triangles);
                for (int row = 0; row <= rings; row++)
                {
                    float radius = HalfSize + row * (Step + .49f * row);
                    for (int i = 0; i <= Cells; i++)
                    {
                        float along = (i * Step - HalfSize) * (radius / HalfSize);
                        float x = side == 0 ? along : side == 1 ? -radius : radius;
                        float z = side == 0 ? -radius : along;
                        float y = row == 0 ? Height(x, z) : OuterHeight(x, z);
                        Vector3 normal = row == 0 ? Normal(x, z) : new Vector3(
                            OuterHeight(x - 4f, z) - OuterHeight(x + 4f, z),
                            8f, OuterHeight(x, z - 4f) - OuterHeight(x, z + 4f)).Normalized();
                        surface.SetColor(new Color(0f, 0f, 0f, z > 1700f && y < SeaLevel + 2f ? 1f : 0f));
                        surface.SetNormal(normal);
                        surface.AddVertex(new Vector3(x, y, z));
                        if (row == 0 || i == 0)
                        {
                            continue;
                        }
                        int a = (row - 1) * stride + i - 1;
                        int b = a + stride;
                        int right = side == 1 ? a + 1 : b;
                        int down = side == 1 ? b : a + 1;
                        surface.AddIndex(a);
                        surface.AddIndex(right);
                        surface.AddIndex(down);
                        surface.AddIndex(right);
                        surface.AddIndex(b + 1);
                        surface.AddIndex(down);
                    }
                }
                surface.SetMaterial(material);
                parent.AddChild(new MeshInstance3D
                {
                    Name = $"OuterRange{side}",
                    Mesh = surface.Commit(),
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
                });
                surface.Dispose();
            }
        }

        private static float Hill(
            float x, float z, float centerX, float centerZ, float radiusX, float radiusZ, float peak)
        {
            float dx = (x - centerX) / radiusX;
            float dz = (z - centerZ) / radiusZ;
            return peak * Mathf.Exp(-(dx * dx + dz * dz));
        }
    }
}
