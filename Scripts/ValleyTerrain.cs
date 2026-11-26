using Godot;

namespace Mosswater
{
    internal sealed class ValleyTerrain
    {
        public const float HalfSize = 1000f;
        public const float CaveX = 113f;
        public const float CaveMouthZ = -98f;
        public const float CaveFloor = 10f;
        public const float BridgeZ = -4f;
        public static readonly Vector2 Spawn = new(-17f, 12f);

        private const int TileCount = 16;
        private const int Segments = 40;
        private const float TileSize = 2f * HalfSize / TileCount;
        private readonly FastNoiseLite _land = new() { Seed = 143, Frequency = 0.009f };
        private readonly FastNoiseLite _detail = new() { Seed = 803, Frequency = 0.05f };

        public static float CreekX(float z)
        {
            return Mathf.Sin(z * 0.008f) * 48f + Mathf.Sin(z * 0.022f) * 12f;
        }

        public static float WaterY(float z)
        {
            return 4f - z * 0.014f;
        }

        public static float CreekWidth(float z)
        {
            return 5.7f + Mathf.Sin(z * 0.043f) * 1.1f + Mathf.Cos(z * 0.014f) * 0.8f;
        }

        public static float TrailDistance(float x, float z)
        {
            if (x < CreekX(z))
            {
                float westTrail = CreekX(z) - 17f + Mathf.Sin(z * 0.031f) * 4f;
                float bridgeApproach = Mathf.Max(
                    Mathf.Abs(z - BridgeZ), Mathf.Max(westTrail - x, 0f));
                return Mathf.Min(Mathf.Abs(x - westTrail), bridgeApproach);
            }

            float eastTrailZ = BridgeZ - Mathf.SmoothStep(0f, CaveX - 3f, x) * 84f
                + Mathf.Sin(x * 0.09f) * 2.1f;
            float caveApproach = Mathf.Max(Mathf.Abs(x - CaveX),
                Mathf.Max(CaveMouthZ - z, z - eastTrailZ));
            return Mathf.Min(Mathf.Abs(z - eastTrailZ), caveApproach);
        }

        public float Height(float x, float z)
        {
            float center = CreekX(z);
            float distance = Mathf.Abs(x - center);
            float water = WaterY(z);
            float valley = Mathf.SmoothStep(36f, 510f, distance);
            float ordinary = water + 2.7f + 1.5f * _detail.GetNoise2D(x, z)
                + valley * (24f + _land.GetNoise2D(x, z) * 57f);
            ordinary += Hill(x, z, -560f, -475f, 248f, 310f, 232f) * valley;
            ordinary += Hill(x, z, 618f, -535f, 263f, 242f, 271f) * valley;
            ordinary += Hill(x, z, -558f, 408f, 298f, 300f, 162f) * valley;
            ordinary += Hill(x, z, 462f, 512f, 261f, 325f, 181f) * valley;
            ordinary += Hill(x, z, 100f, -795f, 270f, 231f, 144f) * valley;
            ordinary += 8f * Mathf.SmoothStep(15f, 100f, distance)
                * _land.GetNoise2D(x, z);

            float bank = distance - CreekWidth(z);
            float bed = water - 1.43f + 1.2f * Mathf.SmoothStep(-4f, 0.8f, bank);
            float ground = Mathf.Lerp(bed, ordinary, Mathf.SmoothStep(0.3f, 8f, bank));

            float caveSide = Mathf.Abs(x - CaveX);
            float caveDepth = Mathf.Abs(z - (CaveMouthZ - 20f));
            float caveBlend = 1f - Mathf.Max(
                Mathf.SmoothStep(8f, 23f, caveSide), Mathf.SmoothStep(32f, 49f, caveDepth));
            return Mathf.Lerp(ground, CaveFloor - 0.20f, caveBlend);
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
            for (int z = 0; z < TileCount; z++)
            {
                for (int x = 0; x < TileCount; x++)
                {
                    BuildTile(parent, x, z, material);
                }
            }
        }

        private void BuildTile(Node3D parent, int tileX, int tileZ, Material material)
        {
            int stride = Segments + 1;
            var vertices = new Vector3[stride * stride];
            var normals = new Vector3[vertices.Length];
            var colors = new Color[vertices.Length];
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

                    vertices[index] = new Vector3(offsetX, Height(worldX, worldZ), offsetZ);
                    normals[index] = Normal(worldX, worldZ);
                    float wet = 1f - Mathf.SmoothStep(
                        CreekWidth(worldZ) - 0.4f, CreekWidth(worldZ) + 2.8f,
                        Mathf.Abs(worldX - CreekX(worldZ)));
                    float trail = 1f - Mathf.SmoothStep(0.4f, 3.8f,
                        TrailDistance(worldX, worldZ));
                    float cave = (1f - Mathf.SmoothStep(4f, 8f, Mathf.Abs(worldX - CaveX)))
                        * (1f - Mathf.SmoothStep(CaveMouthZ - 4f, CaveMouthZ + 2f, worldZ))
                        * Mathf.SmoothStep(CaveMouthZ - 46f, CaveMouthZ - 39f, worldZ);
                    colors[index] = new Color(wet, trail, cave);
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

            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = vertices;
            arrays[(int)Mesh.ArrayType.Normal] = normals;
            arrays[(int)Mesh.ArrayType.Color] = colors;
            arrays[(int)Mesh.ArrayType.Index] = triangles;

            var mesh = new ArrayMesh();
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
            instance.CreateTrimeshCollision();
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
