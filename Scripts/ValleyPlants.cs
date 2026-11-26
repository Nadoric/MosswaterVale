using System.Collections.Generic;
using Godot;

namespace Mosswater
{
    internal sealed class ValleyPlants
    {
        private const float RegionSize = 100f;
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
            Mesh rock = MakeRock(rockMaterial);
            Mesh grass = MakeGrass();
            Mesh flowers = MakeFlowers(new Color("f2ddac"));
            Mesh lupines = MakeFlowers(new Color("a59ace"));

            for (int tileZ = -10; tileZ < 10; tileZ++)
            {
                for (int tileX = -10; tileX < 10; tileX++)
                {
                    var pines = new List<Transform3D>();
                    var spruces = new List<Transform3D>();
                    var birches = new List<Transform3D>();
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
                        if (nearCave || creek <= ValleyTerrain.CreekWidth(z) + 1.4f)
                        {
                            continue;
                        }

                        float grove = _groves.GetNoise2D(x, z);
                        float density = (0.22f + Mathf.Max(grove, 0f) * 0.62f)
                            * Mathf.SmoothStep(13f, 37f, creek);
                        if (slope > 0.62f && trail > 4.5f && spawnDistance > 11f
                            && _random.Randf() < density)
                        {
                            float size = _random.RandfRange(0.68f, 1.72f);
                            float species = _random.Randf();
                            var groveSpecies = species < 0.58f ? pines : species < 0.85f ? spruces : birches;
                            groveSpecies.Add(Placement(x, height - 0.32f, z, size, size));
                        }

                        if (trail > 2.9f && _random.Randf() < 0.10f)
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

                    for (int attempt = 0; attempt < 470; attempt++)
                    {
                        float z = (tileZ + _random.Randf()) * RegionSize;
                        float center = ValleyTerrain.CreekX(z);
                        float side = _random.Randf() > 0.5f ? 1f : -1f;
                        float x = center + side * (ValleyTerrain.CreekWidth(z)
                            + _random.RandfRange(1.1f, 36f));
                        if (x < tileX * RegionSize || x >= (tileX + 1) * RegionSize
                            || ValleyTerrain.TrailDistance(x, z) < 1.75f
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

                    AddBatch(parent, pine, pines, 1050f, true);
                    AddBatch(parent, spruce, spruces, 1050f, true);
                    AddBatch(parent, birch, birches, 900f, true);
                    AddBatch(parent, rock, rocks, 640f, false);
                    AddBatch(parent, grass, grasses, 147f, false);
                    AddBatch(parent, flowers, blossoms, 125f, false);
                    AddBatch(parent, lupines, purple, 125f, false);
                }
            }

            AddBridgeMeadows(parent, terrain, grass, flowers, lupines);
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
            Node3D parent, Mesh mesh, List<Transform3D> transforms, float distance, bool shadow)
        {
            if (transforms.Count == 0)
            {
                return;
            }

            var multimesh = new MultiMesh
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
