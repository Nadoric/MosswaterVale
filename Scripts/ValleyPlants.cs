using System.Collections.Generic;
using Godot;

namespace Mosswater
{
    internal sealed class ValleyPlants
    {
        private const float RegionSize = 100f;
        internal const uint CanopyLayer = 1u << 1;
        internal static readonly Vector3 Perch = new(2.68f, 2.46f, 0.38f);
        public List<Vector3> Perches { get; } = new();
        private readonly Dictionary<Vector2I, List<Vector4>> _trunks = new();
        private readonly Dictionary<Vector2I, StaticBody3D> _active = new();
        private Vector2I _current = new(int.MinValue, int.MinValue);
        private readonly RandomNumberGenerator _random = new() { Seed = 122445u };
        private readonly FastNoiseLite _groves = new() { Seed = 83, Frequency = 0.016f };
        private readonly StandardMaterial3D _flora = new()
        {
            VertexColorUseAsAlbedo = true,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            Roughness = 0.98f
        };

        public void Build(Node3D parent, ValleyTerrain terrain, Material rockMaterial)
        {
            var trees = new TreeMeshes();
            Mesh pine = trees.MakeConifer(false);
            Mesh spruce = trees.MakeConifer(true);
            Mesh birch = trees.MakeBirch();
            Mesh oak = trees.MakeBroadleaf(false, false);
            Mesh maple = trees.MakeBroadleaf(false, true);
            Mesh willow = trees.MakeBroadleaf(true, false);
            Mesh farPine = trees.MakeDistant(true, false);
            Mesh farLeaves = trees.MakeDistant(false, false);
            Mesh farMaple = trees.MakeDistant(false, true);
            Mesh rock = MakeRock(rockMaterial);
            Mesh grass = MakeGrass();
            Mesh flowers = MakeFlowers(new Color("f2ddac"));
            Mesh lupines = MakeFlowers(new Color("a59ace"));

            const int radius = (int)(ValleyTerrain.HalfSize / RegionSize);
            for (int tileZ = -radius; tileZ < radius; tileZ++)
            {
                for (int tileX = -radius; tileX < radius; tileX++)
                {
                    var pines = new List<Transform3D>();
                    var spruces = new List<Transform3D>();
                    var birches = new List<Transform3D>();
                    var oaks = new List<Transform3D>();
                    var maples = new List<Transform3D>();
                    var willows = new List<Transform3D>();
                    var rocks = new List<Transform3D>();
                    var grasses = new List<Transform3D>();
                    var blossoms = new List<Transform3D>();
                    var purple = new List<Transform3D>();

                    for (int attempt = 0; attempt < 140; attempt++)
                    {
                        float x = (tileX + _random.Randf()) * RegionSize;
                        float z = (tileZ + _random.Randf()) * RegionSize;
                        float creek = Mathf.Abs(x - ValleyTerrain.CreekX(z));
                        float trail = ValleyTerrain.TrailDistance(x, z);
                        float height = terrain.Height(x, z);
                        float slope = terrain.Normal(x, z).Y;
                        float spawnDistance = ValleyTerrain.Spawn.DistanceTo(new Vector2(x, z));
                        bool nearCave = Mathf.Abs(x - ValleyTerrain.CaveX) < 14f
                            && z > ValleyTerrain.CaveMouthZ - 46f && z < ValleyTerrain.CaveMouthZ + 7f;
                        float bank = creek - ValleyTerrain.CreekWidth(z);
                        if (height > 352f || (z > 1650f && height < ValleyTerrain.SeaLevel + 3.9f)
                            || (z < -1600f && Mathf.Abs(x + 37f) < 26f)
                            || nearCave || ValleyWildlife.InMeadow(x, z) || Settlements.Reserved(x, z)
                            || bank <= 2.8f + 20f * ValleyTerrain.Sand(z)
                            || (Mathf.Abs(z - ValleyTerrain.FallsZ) < 12f && creek < 35f))
                        {
                            continue;
                        }

                        float grove = _groves.GetNoise2D(x, z);
                        float density = (0.22f + Mathf.Max(grove, 0f) * 0.62f)
                            * Mathf.SmoothStep(5f, 31f, bank);
                        if (bank < 11f && slope > 0.86f && trail > 4f && spawnDistance > 12f
                            && _random.Randf() < 0.28f)
                        {
                            float size = _random.RandfRange(0.75f, 1.13f);
                            willows.Add(Placement(x, height - 0.14f, z, size, size));
                        }
                        else if (slope > 0.62f && trail > 4.5f && spawnDistance > 11f
                            && _random.Randf() < density)
                        {
                            float size = _random.RandfRange(0.68f, 1.72f);
                            float species = _random.Randf();
                            bool upland = height > 86f || z < -950f;
                            var groveSpecies = species switch
                            {
                                < 0.30f => pines,
                                < 0.50f => spruces,
                                < 0.65f => birches,
                                _ when upland => spruces,
                                _ when grove > 0.26f || species < 0.77f => maples,
                                _ => oaks
                            };
                            groveSpecies.Add(Placement(x, height - 0.32f, z, size, size));
                        }

                        if (spawnDistance > 5f && trail > 2.9f && _random.Randf() < 0.10f)
                        {
                            float size = _random.RandfRange(0.3f, slope < 0.76f ? 4.8f : 2.1f);
                            rocks.Add(Placement(x, height + size * 0.14f, z, size, size * 0.64f));
                        }

                        if (slope > 0.85f && trail > 2.1f && _random.Randf() < 0.45f)
                        {
                            float size = _random.RandfRange(0.8f, 1.5f);
                            grasses.Add(Placement(x, height - 0.1f, z, size, size));
                        }
                    }

                    int attempts = Mathf.Abs(tileX + 0.5f) < 2.5f ? 470 : 0;
                    for (int attempt = 0; attempt < attempts; attempt++)
                    {
                        float z = (tileZ + _random.Randf()) * RegionSize;
                        float center = ValleyTerrain.CreekX(z);
                        float side = _random.Randf() > 0.5f ? 1f : -1f;
                        float x = center + side * (ValleyTerrain.CreekWidth(z)
                            + _random.RandfRange(1.1f, 36f));
                        if (Mathf.Abs(z) > 1730f || x < tileX * RegionSize || x >= (tileX + 1) * RegionSize
                            || ValleyTerrain.TrailDistance(x, z) < 1.75f
                            || Settlements.Reserved(x, z)
                            || Mathf.Abs(x - center) < ValleyTerrain.CreekWidth(z)
                                + 19f * ValleyTerrain.Sand(z)
                            || (Mathf.Abs(x - ValleyTerrain.CaveX) < 12f
                                && z < ValleyTerrain.CaveMouthZ - 1f))
                        {
                            continue;
                        }

                        float height = terrain.Height(x, z);
                        float scale = _random.RandfRange(0.74f, 1.48f);
                        float cluster = _groves.GetNoise2D(x * 7f, z * 7f);
                        if (cluster > -0.19f)
                        {
                            grasses.Add(Placement(x, height - 0.06f, z, scale * 1.23f, scale));
                        }

                        if (cluster > 0.08f && _random.Randf() < 0.25f)
                        {
                            var flowerPatch = _random.Randf() < 0.71f ? blossoms : purple;
                            flowerPatch.Add(Placement(x, height - 0.04f, z, scale, scale));
                        }
                        else if (_random.Randf() < 0.11f)
                        {
                            float size = _random.RandfRange(0.38f, 1.6f);
                            rocks.Add(Placement(x, height + size * 0.07f, z, size, size * 0.62f));
                        }
                    }

                    var trunks = new List<Vector4>();
                    var bounds = new Aabb();
                    void Register(List<Transform3D> group, float radius)
                    {
                        foreach (Transform3D tree in group)
                        {
                            Vector3 p = tree.Origin;
                            bounds = trunks.Count == 0 ? new Aabb(p, Vector3.Zero) : bounds.Expand(p);
                            trunks.Add(new Vector4(p.X, p.Y, p.Z, tree.Basis.X.Length() * radius));
                        }
                    }

                    Register(pines, 0.30f);
                    Register(spruces, 0.30f);
                    Register(birches, 0.22f);
                    Register(oaks, 0.45f);
                    Register(maples, 0.45f);
                    Register(willows, 0.45f);
                    if (Mathf.Abs(tileX) <= 2)
                    {
                        foreach (var group in new[] { willows, oaks, maples })
                        {
                            if (group.Count > 0)
                            {
                                Transform3D tree = group[0];
                                Perches.Add(tree * (Perch + Vector3.Up * 0.04f));
                            }
                        }
                    }
                    _trunks[new Vector2I(tileX, tileZ)] = trunks;

                    // 同一区域使用相同的包围盒中心，让近景和远景同时切换。
                    bounds = bounds.Grow(15f).Expand(bounds.End + Vector3.Up * 34f);
                    const float transition = 295f;
                    AddBatch(parent, pine, pines, transition, true, bounds);
                    AddBatch(parent, spruce, spruces, transition, true, bounds);
                    AddBatch(parent, birch, birches, transition, true, bounds);
                    AddBatch(parent, oak, oaks, transition, true, bounds);
                    AddBatch(parent, maple, maples, transition, true, bounds);
                    AddBatch(parent, willow, willows, transition, true, bounds);

                    // 近景实例已经复制到显存，远景按轮廓合批以减少绘制调用。
                    pines.AddRange(spruces);
                    birches.AddRange(oaks);
                    birches.AddRange(willows);
                    AddBatch(parent, farPine, pines, 1100f, false, bounds, transition);
                    AddBatch(parent, farLeaves, birches, 1100f, false, bounds, transition);
                    AddBatch(parent, farMaple, maples, 1100f, false, bounds, transition);
                    AddBatch(parent, rock, rocks, 640f, false);
                    AddBatch(parent, grass, grasses, 147f, false);
                    AddBatch(parent, flowers, blossoms, 125f, false);
                    AddBatch(parent, lupines, purple, 125f, false);
                }
            }

            AddBridgeMeadows(parent, terrain, grass, flowers, lupines);
            AddStrand(parent, terrain, rock);
            AddGardens(parent, terrain, grass, flowers, lupines);
        }

        public void UpdateTreeCollisions(Node3D world, Vector3 position)
        {
            var cell = new Vector2I(Mathf.FloorToInt(position.X / RegionSize),
                Mathf.FloorToInt(position.Z / RegionSize));
            if (cell == _current)
            {
                return;
            }

            _current = cell;
            foreach (Vector2I key in new List<Vector2I>(_active.Keys))
            {
                if (Mathf.Abs(key.X - cell.X) > 1 || Mathf.Abs(key.Y - cell.Y) > 1)
                {
                    _active[key].QueueFree();
                    _active.Remove(key);
                }
            }

            for (int z = cell.Y - 1; z <= cell.Y + 1; z++)
            {
                for (int x = cell.X - 1; x <= cell.X + 1; x++)
                {
                    var key = new Vector2I(x, z);
                    if (_active.ContainsKey(key) || !_trunks.TryGetValue(key, out var trunks))
                    {
                        continue;
                    }

                    var body = new StaticBody3D();
                    // 树冠只挡跟随镜头，人物仍能从树下通过。
                    var canopy = new StaticBody3D
                    {
                        CollisionLayer = CanopyLayer,
                        CollisionMask = 0
                    };
                    body.AddChild(canopy);
                    foreach (Vector4 trunk in trunks)
                    {
                        body.AddChild(new CollisionShape3D
                        {
                            Position = new Vector3(trunk.X, trunk.Y + 1.6f, trunk.Z),
                            Shape = new CylinderShape3D { Radius = trunk.W, Height = 4.4f }
                        });
                        canopy.AddChild(new CollisionShape3D
                        {
                            Position = new Vector3(trunk.X, trunk.Y + 4.6f, trunk.Z),
                            Shape = new CylinderShape3D
                            {
                                Radius = Mathf.Clamp(trunk.W * 4.5f, 1.1f, 2.1f),
                                Height = 5.5f
                            }
                        });
                    }
                    world.AddChild(body);
                    _active.Add(key, body);
                }
            }
        }

        private void AddGardens(Node3D parent, ValleyTerrain terrain, Mesh grass, Mesh white, Mesh purple)
        {
            var gold = MakeFlowers(new Color("f8ad44"));
            foreach (Valley.Stop stop in Valley.Stops)
            {
                var blades = new List<Transform3D>();
                var daisies = new List<Transform3D>();
                var purpleFlowers = new List<Transform3D>();
                var goldenFlowers = new List<Transform3D>();
                for (int i = 0; i < 2200; i++)
                {
                    float x = stop.Target.X + _random.RandfRange(-32f, 32f);
                    float z = stop.Target.Y + _random.RandfRange(-28f, 32f);
                    float bank = Mathf.Abs(x - ValleyTerrain.CreekX(z)) - ValleyTerrain.CreekWidth(z);
                    if (Mathf.Abs(z) > 1690f || bank < 2f + 15f * ValleyTerrain.Sand(z)
                        || ValleyTerrain.TrailDistance(x, z) < 2.1f
                        || Settlements.InsideBuilding(new Vector2(x, z))
                        || terrain.Normal(x, z).Y < 0.82f
                        || (Mathf.Abs(x - ValleyTerrain.CaveX) < 10f && z < ValleyTerrain.CaveMouthZ + 1f))
                    {
                        continue;
                    }

                    float patch = _groves.GetNoise2D(x * 6f, z * 6f);
                    float y = terrain.Height(x, z);
                    float scale = _random.RandfRange(0.54f, 1.15f);
                    if (patch > -0.26f)
                    {
                        blades.Add(Placement(x, y - 0.055f, z, scale, scale));
                    }
                    if (patch > 0.16f && _random.Randf() < 0.56f)
                    {
                        float mix = _groves.GetNoise2D(x * 14f, z * 14f);
                        var blooms = mix > 0.14f ? goldenFlowers : mix < -0.16f ? purpleFlowers : daisies;
                        blooms.Add(Placement(x, y - 0.035f, z, scale, scale));
                    }
                }

                AddBatch(parent, grass, blades, 110f, false);
                AddBatch(parent, white, daisies, 110f, false);
                AddBatch(parent, purple, purpleFlowers, 110f, false);
                AddBatch(parent, gold, goldenFlowers, 110f, false);
            }
        }

        private void AddStrand(Node3D parent, ValleyTerrain terrain, Mesh stone)
        {
            var timber = new ShaderMaterial
            {
                Shader = GD.Load<Shader>("res://Shaders/Timber.gdshader")
            };
            foreach (float lake in new[] { ValleyTerrain.BeachZ, ValleyTerrain.SouthZ })
            {
                var pebbles = new List<Transform3D>();
                var logs = new MeshBuilder();
                for (int i = 0; i < 1500; i++)
                {
                    float z = lake + _random.RandfRange(-124f, 124f);
                    float side = i % 2 == 0 ? -1f : 1f;
                    float bank = _random.RandfRange(1.2f, 16f);
                    float x = ValleyTerrain.CreekX(z) + side * (ValleyTerrain.CreekWidth(z) + bank);
                    if (Mathf.Abs(z - lake) < 4f || _groves.GetNoise2D(x * 5f, z * 5f) < 0f)
                    {
                        continue;
                    }
                    float height = terrain.Height(x, z);
                    float size = _random.RandfRange(0.055f, 0.31f);
                    pebbles.Add(Placement(x, height, z, size, size * 0.51f));
                    if (i % 27 == 0)
                    {
                        Vector3 root = new(x, height + 0.09f, z);
                        Vector3 end = new(x + 0.72f, terrain.Height(x + 0.72f, z + 3f), z + 3f);
                        logs.Tube(root, end, 0.17f, 0.086f, new Color("aa8d70"));
                        logs.Tube(root.Lerp(end, 0.62f), end + new Vector3(-1f, 0.36f, -0.4f),
                            0.065f, 0.02f, new Color("937255"));
                    }
                }
                AddBatch(parent, stone, pebbles, 300f, false);
                parent.AddChild(new MeshInstance3D { Mesh = logs.Finish(timber), VisibilityRangeEnd = 400f });
            }
        }

        private void AddBridgeMeadows(Node3D parent, ValleyTerrain terrain, Mesh grass, Mesh white, Mesh purple)
        {
            var blades = new List<Transform3D>();
            var daisies = new List<Transform3D>();
            var woodlandFlowers = new List<Transform3D>();
            float span = ValleyTerrain.BridgeZ;
            for (int i = 0; i < 640; i++)
            {
                float z = span + _random.RandfRange(-47f, 52f);
                float side = i % 2 == 0 ? -1f : 1f;
                float x = ValleyTerrain.CreekX(z) + side * (
                    ValleyTerrain.CreekWidth(z) + _random.RandfRange(1.35f, 26f));
                if (ValleyTerrain.TrailDistance(x, z) < 1.85f || terrain.Normal(x, z).Y < 0.83f)
                {
                    continue;
                }

                float height = terrain.Height(x, z);
                float scale = _random.RandfRange(0.55f, 0.92f);
                blades.Add(Placement(x, height - 0.04f, z, scale, scale));
                if (_groves.GetNoise2D(x * 5f, z * 5f) > 0.15f && _random.Randf() < 0.62f)
                {
                    var blossoms = side > 0f ? woodlandFlowers : daisies;
                    blossoms.Add(Placement(x, height - 0.03f, z, 0.88f, 0.76f));
                }
            }

            AddBatch(parent, grass, blades, 152f, false);
            AddBatch(parent, white, daisies, 143f, false);
            AddBatch(parent, purple, woodlandFlowers, 143f, false);
        }

        public Mesh MakeRock(Material material)
        {
            var mesh = new MeshBuilder();
            var outline = new Vector3[9];
            var shoulder = new Vector3[9];
            for (int i = 0; i < outline.Length; i++)
            {
                float angle = i * Mathf.Tau / outline.Length;
                float width = 0.87f + Mathf.Sin(i * 2.95f) * 0.17f;
                outline[i] = new Vector3(Mathf.Cos(angle) * width, -0.31f, Mathf.Sin(angle) * width);
                shoulder[i] = outline[i] * 0.72f
                    + new Vector3(0.11f, 0.66f + Mathf.Sin(i * 3.71f) * 0.19f, -0.10f);
            }

            var peak = new Vector3(-0.13f, 0.79f, 0.12f);
            for (int i = 0; i < outline.Length; i++)
            {
                int j = (i + 1) % outline.Length;
                Color shade = new Color("c1bcaa").Darkened(_random.RandfRange(0f, 0.18f));
                mesh.Quad(outline[i], outline[j], shoulder[j], shoulder[i], shade, outline[i] + outline[j]);
                mesh.Face(shoulder[i], shoulder[j], peak, shade.Lightened(0.13f), Vector3.Up);
            }
            return mesh.Finish(material);
        }

        private Mesh MakeGrass()
        {
            var mesh = new MeshBuilder();
            for (int i = 0; i < 140; i++)
            {
                var root = new Vector3(_random.RandfRange(-1.3f, 1.3f), 0f,
                    _random.RandfRange(-1.3f, 1.3f));
                Vector3 lean = new(_random.RandfRange(-0.15f, 0.15f),
                    _random.RandfRange(0.12f, 0.38f), _random.RandfRange(-0.16f, 0.16f));
                float angle = _random.Randf() * Mathf.Tau;
                Vector3 width = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle))
                    * _random.RandfRange(0.008f, 0.019f);
                Vector3 bend = root + new Vector3(lean.X * 0.32f, lean.Y * 0.58f, lean.Z * 0.32f);
                Color tint = new Color("47572e").Lerp(new Color("8b8d4b"), _random.Randf() * 0.82f);
                mesh.Quad(root - width, root + width, bend + width * 0.65f,
                    bend - width * 0.65f, tint.Darkened(0.10f), Vector3.Up);
                mesh.Face(bend - width * 0.65f, bend + width * 0.65f,
                    root + lean, tint, Vector3.Up);
            }
            return mesh.Finish(_flora);
        }

        private Mesh MakeFlowers(Color petal)
        {
            var mesh = new MeshBuilder();
            for (int i = 0; i < 7; i++)
            {
                var foot = new Vector3(_random.RandfRange(-0.57f, 0.57f), 0f,
                    _random.RandfRange(-0.57f, 0.57f));
                Vector3 head = foot + new Vector3(0.07f, _random.RandfRange(0.29f, 0.63f), 0.02f);
                mesh.Tube(foot, head, 0.017f, 0.006f, new Color("4f6937"));
                Vector3 middle = foot.Lerp(head, 0.44f);
                mesh.Face(middle, middle + new Vector3(0.12f, 0.10f, 0.06f),
                    middle + new Vector3(0.21f, 0.12f, -0.06f), new Color("647b3c"), Vector3.Up);
                for (int lobe = 0; lobe < 6; lobe++)
                {
                    float a = lobe * Mathf.Tau / 6f;
                    Vector3 axis = new(Mathf.Cos(a), 0.27f, Mathf.Sin(a));
                    Vector3 side = axis.Cross(Vector3.Up) * 0.023f;
                    mesh.Quad(head, head + axis * 0.04f + side, head + axis * 0.069f,
                        head + axis * 0.04f - side, petal, Vector3.Up);
                }
                Crown(mesh, head, 0.019f, 0.019f, new Color("cea65a"), 6);
            }

            return mesh.Finish(_flora);
        }

        private void Crown(
            MeshBuilder mesh, Vector3 center, float width, float height, Color color, int sides)
        {
            Vector3 top = center + Vector3.Up * height * 0.65f;
            Vector3 bottom = center - Vector3.Up * height * 0.34f;
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.Tau / sides;
                float b = (i + 1) * Mathf.Tau / sides;
                Vector3 sideA = new Vector3(Mathf.Cos(a), Mathf.Sin(i * 3.4f) * 0.17f, Mathf.Sin(a)) * width;
                Vector3 sideB = new Vector3(Mathf.Cos(b), Mathf.Sin((i + 1) % sides * 3.4f) * 0.17f,
                    Mathf.Sin(b)) * width;
                Color tint = color.Darkened(_random.RandfRange(0f, 0.16f));
                mesh.Face(top, center + sideA, center + sideB, tint, sideA + sideB);
                mesh.Face(bottom, center + sideA, center + sideB, tint.Darkened(0.15f), sideA + sideB);
            }
        }

        private Transform3D Placement(float x, float y, float z, float scale, float height)
        {
            var basis = new Basis(Vector3.Up, _random.Randf() * Mathf.Tau);
            basis = basis.Scaled(new Vector3(scale, height, scale));
            return new Transform3D(basis, new Vector3(x, y, z));
        }

        private static void AddBatch(
            Node3D parent, Mesh mesh, List<Transform3D> transforms, float distance, bool shadow,
            Aabb bounds = default, float start = 0f)
        {
            if (transforms.Count == 0)
            {
                return;
            }

            using var multimesh = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                Mesh = mesh,
                InstanceCount = transforms.Count
            };
            for (int i = 0; i < transforms.Count; i++)
            {
                multimesh.SetInstanceTransform(i, transforms[i]);
            }

            var instance = new MultiMeshInstance3D
            {
                Multimesh = multimesh,
                CustomAabb = bounds,
                VisibilityRangeBegin = start,
                VisibilityRangeBeginMargin = start > 0f ? 15f : 0f,
                VisibilityRangeEnd = distance,
                VisibilityRangeEndMargin = 15f,
                CastShadow = shadow
                    ? GeometryInstance3D.ShadowCastingSetting.On
                    : GeometryInstance3D.ShadowCastingSetting.Off
            };
            parent.AddChild(instance);
        }
    }
}
