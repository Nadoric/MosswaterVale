using Godot;

namespace Mosswater
{
    internal sealed class TreeMeshes
    {
        private readonly RandomNumberGenerator _random = new() { Seed = 191735u };
        private readonly ShaderMaterial _bark = new()
        {
            Shader = GD.Load<Shader>("res://Shaders/Canopy.gdshader")
        };
        private readonly ShaderMaterial _needles = Foliage("SpruceBough", 0.85f);
        private readonly ShaderMaterial _birch = Foliage("BirchBranch", 1.0f);

        public Mesh MakeConifer(bool spruce)
        {
            var timber = new MeshBuilder();
            var leaves = new MeshBuilder();
            Color bark = new("695745");
            float height = spruce ? 16.9f : 13.3f;
            float baseWidth = spruce ? 3.55f : 3.25f;
            Vector3 lean = new(spruce ? 0.19f : 0.84f, 0f, 0.27f);
            Vector3 shoulder = Vector3.Up * height * 0.64f + lean * 0.37f;
            Vector3 top = Vector3.Up * height + lean;
            timber.Tube(Vector3.Down * 0.5f, shoulder, 0.32f, 0.14f, bark);
            timber.Tube(shoulder, top, 0.15f, 0.032f, bark);

            int branches = spruce ? 86 : 69;
            for (int i = 0; i < branches; i++)
            {
                float f = i / (float)branches;
                float branchY = Mathf.Lerp(spruce ? 2.6f : 4.5f, height - 0.38f, f)
                    + _random.RandfRange(-0.23f, 0.23f);
                float angle = i * 2.39996f + _random.RandfRange(-0.41f, 0.41f);
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float silhouette = Mathf.Pow(1f - f, spruce ? 0.86f : 0.66f);
                float radius = (0.25f + silhouette * baseWidth) * _random.RandfRange(0.65f, 1.27f);
                Vector3 root = Vector3.Up * branchY + lean * f;
                Vector3 elbow = root + direction * radius * 0.53f - Vector3.Up * radius * 0.17f;
                Vector3 tip = root + direction * radius + Vector3.Up * radius * 0.15f;
                if (radius > 0.85f)
                {
                    timber.Tube(root, elbow, 0.027f + radius * 0.017f, 0.022f, bark);
                }

                Color tint = new Color(0.83f + f * 0.12f, 0.88f + f * 0.11f, 0.79f + f * 0.09f);
                tint *= _random.RandfRange(0.83f, 1.13f);
                Fan(leaves, root.Lerp(elbow, 0.33f), tip, radius * 0.46f, 0.43f, tint);
                Fan(leaves, elbow, tip + Vector3.Up * radius * 0.35f,
                    radius * 0.36f, -0.62f, tint);
                if (radius > 1f)
                {
                    Vector3 side = direction.Cross(Vector3.Up);
                    Vector3 lateral = tip - direction * radius * 0.3f + side * radius * 0.44f;
                    Fan(leaves, elbow, lateral + Vector3.Up * radius * 0.32f,
                        radius * 0.31f, 0.88f, tint);
                }
            }

            return Combine(timber.Finish(_bark), leaves.Finish(_needles));
        }

        public Mesh MakeBirch()
        {
            var timber = new MeshBuilder();
            var leaves = new MeshBuilder();
            Color bark = new("cecab6");
            Vector3 fork = new(0.27f, 5.5f, -0.22f);
            Vector3 top = new(0.95f, 11.2f, 0.1f);
            timber.Tube(Vector3.Down * 0.38f, fork, 0.25f, 0.13f, bark);
            timber.Tube(fork, top, 0.14f, 0.033f, bark);
            for (int i = 0; i < 20; i++)
            {
                float f = i / 19f;
                float angle = i * 2.39996f;
                var radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float reach = (1.18f + 1.7f * Mathf.Sin(Mathf.Pi * f))
                    * _random.RandfRange(0.75f, 1.26f);
                Vector3 root = new(f * 0.9f, 4f + f * 6.2f, 0f);
                Vector3 joint = root + radial * reach * 0.57f + Vector3.Up * 0.52f;
                Vector3 tip = root + radial * reach + Vector3.Up * 1.25f;
                timber.Tube(root, joint, 0.065f, 0.035f, bark.Darkened(0.06f));
                timber.Tube(joint, tip, 0.037f, 0.012f, bark.Darkened(0.15f));
                for (int twig = 0; twig < 5; twig++)
                {
                    float turn = angle + (twig - 2f) * 0.81f;
                    var direction = new Vector3(Mathf.Cos(turn), _random.RandfRange(0.15f, 0.52f),
                        Mathf.Sin(turn));
                    Vector3 start = joint.Lerp(tip, 0.18f + twig * 0.16f);
                    Vector3 end = start + direction * _random.RandfRange(0.85f, 1.67f);
                    Color color = new Color(0.90f, 0.96f, 0.83f)
                        * _random.RandfRange(0.76f, 1.11f);
                    Fan(leaves, start, end, _random.RandfRange(0.52f, 0.87f),
                        _random.RandfRange(-1.15f, 1.15f), color);
                }
            }

            return Combine(timber.Finish(_bark), leaves.Finish(_birch));
        }

        private static void Fan(MeshBuilder leaves, Vector3 root, Vector3 tip, float width,
            float roll, Color color)
        {
            Vector3 growth = (tip - root).Normalized();
            Vector3 side = growth.Cross(Vector3.Up).Normalized().Rotated(growth, roll) * width;
            leaves.FoliageCard(root - growth * 0.15f, tip, side, color);
        }

        private static Mesh Combine(Mesh branches, Mesh leaves)
        {
            var combined = new ArrayMesh();
            combined.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, branches.SurfaceGetArrays(0));
            combined.SurfaceSetMaterial(0, branches.SurfaceGetMaterial(0));
            combined.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, leaves.SurfaceGetArrays(0));
            combined.SurfaceSetMaterial(1, leaves.SurfaceGetMaterial(0));
            return combined;
        }

        private static ShaderMaterial Foliage(string name, float brightness)
        {
            var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/Foliage.gdshader") };
            material.SetShaderParameter("foliage_texture", GD.Load<Texture2D>($"res://Assets/{name}.png"));
            material.SetShaderParameter("brightness", brightness);
            return material;
        }
    }
}
