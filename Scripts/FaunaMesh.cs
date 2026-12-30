using Godot;
using System.Collections.Generic;
using System.IO;

namespace Mosswater
{
    internal enum Species
    {
        Cow, Sheep, Horse, Lion, Tiger, Bear, Giraffe, Sika, Leopard, Fox, Rabbit,
        Fish, Shrimp, Crab, Bird, Scallop, Whelk,
        Sloth, Koala, Monkey, Panda, RedPanda, Elephant, Crocodile, Mole, Dog, Cat
    }

    // 模型面向 +X。UV 记录活动部位和关节权重，UV2 记录调色板索引和毛皮标记。
    internal sealed class FaunaMesh
    {
        private readonly SurfaceTool _surface = new();
        private int _vertices;
        private readonly Dictionary<Color, int> _palette = new();
        public int Part { get; set; }
        public float Pivot { get; set; } = 1f;
        public static readonly Color Dark = new("211b19");
        public static readonly Color Ivory = new("f8ebd1");

        public FaunaMesh()
        {
            _surface.Begin(Mesh.PrimitiveType.Triangles);
        }

        private void Vertex(Vector3 point, Vector3 normal, Color color)
        {
            float weight = Part switch
            {
                >= 1 and <= 4 => Mathf.Clamp(1f - point.Y / Pivot, 0f, 1f),
                5 => Mathf.Clamp((-point.X - Pivot) * 3.2f, 0f, 1f),
                _ => 1f
            };
            _surface.SetUV(new Vector2(Part, weight));
            if (!_palette.TryGetValue(color, out int index))
            {
                index = _palette.Count;
                _palette.Add(color, index);
            }
            _surface.SetUV2(new Vector2(index, color.A));
            _surface.SetNormal(normal);
            _surface.AddVertex(point);
            _vertices++;
        }

        public void Face(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            Vector3 normal = (c - a).Cross(b - a).Normalized();
            Vertex(a, normal, color);
            Vertex(b, normal, color);
            Vertex(c, normal, color);
            _surface.AddIndex(_vertices - 3);
            _surface.AddIndex(_vertices - 2);
            _surface.AddIndex(_vertices - 1);
        }

        private void Join(int start, int count)
        {
            for (int i = 0; i < count; i++)
            {
                int a = start + i;
                int b = start + (i + 1) % count;
                _surface.AddIndex(a);
                _surface.AddIndex(a + count);
                _surface.AddIndex(b);
                _surface.AddIndex(b);
                _surface.AddIndex(a + count);
                _surface.AddIndex(b + count);
            }
        }

        public void Oval(Vector3 at, Vector3 radius, Color color, float angle = 0f, int sides = 12)
        {
            int rings = sides / 2;
            var turn = new Basis(Vector3.Back, angle);
            for (int j = 0; j <= rings; j++)
            {
                float latitude = Mathf.Pi * (j / (float)rings - 0.5f);
                int start = _vertices;
                for (int i = 0; i < sides; i++)
                {
                    float t = Mathf.Tau * i / sides;
                    Vector3 unit = new(Mathf.Cos(latitude) * Mathf.Cos(t),
                        Mathf.Sin(latitude), -Mathf.Cos(latitude) * Mathf.Sin(t));
                    Vertex(at + turn * (unit * radius), turn * (unit / radius).Normalized(), color);
                }

                if (j > 0)
                {
                    Join(start - sides, sides);
                }
            }
        }

        public void Limb(Vector3 a, Vector3 b, float startWidth, float endWidth, Color color,
            float depth = 1f, int sides = 10)
        {
            Vector3 axis = (b - a).Normalized();
            Vector3 across = axis.Cross(Mathf.Abs(axis.Z) > 0.97f ? Vector3.Up : Vector3.Back).Normalized();
            Vector3 side = axis.Cross(across);
            int start = _vertices;
            for (int end = 0; end < 2; end++)
            {
                for (int i = 0; i < sides; i++)
                {
                    float t = i * Mathf.Tau / sides;
                    Vector3 lateral = across * Mathf.Cos(t);
                    Vector3 vertical = side * Mathf.Sin(t);
                    Vector3 offset = lateral + vertical * depth;
                    Vector3 normal = lateral + vertical / depth
                        + axis * ((startWidth - endWidth) / a.DistanceTo(b));
                    Vector3 point = end == 0 ? a + offset * startWidth : b + offset * endWidth;
                    Vertex(point, normal.Normalized(), color);
                }
            }
            Join(start, sides);
        }

        public void Eye(Vector3 center, float size)
        {
            Oval(center, Vector3.One * size, Dark, sides: 16);
            Vector3 axis = new Vector3(.58f, .02f, Mathf.Sign(center.Z) * .82f);
            Oval(center + axis * size * .41f, Vector3.One * size * .72f, new Color("875525"));
            Oval(center + axis * size * .73f, Vector3.One * size * .46f, new Color("09090a"));
            Vector3 glint = new(0.52f, 0.48f, Mathf.Sign(center.Z) * 0.6f);
            Oval(center + glint * size * 1.2f, Vector3.One * size * 0.155f, Colors.White, sides: 8);
        }

        public void TroutBody(Color color)
        {
            const int sides = 24;
            const int rings = 36;
            for (int i = 0; i <= rings; i++)
            {
                float t = i / (float)rings;
                float x = Mathf.Lerp(-.19f, .193f, t);
                float width = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(2f * t - 1f, 2f)));
                width *= .26f + .77f * Mathf.SmoothStep(.04f, .62f, t);
                width += .18f * (1f - Mathf.SmoothStep(.0f, .28f, t));
                float radius = .064f * width;
                int start = _vertices;
                for (int j = 0; j < sides; j++)
                {
                    float a = j * Mathf.Tau / sides;
                    Vector3 p = new(x, radius * Mathf.Cos(a), .61f * radius * Mathf.Sin(a));
                    Vector3 n = new((t - .62f) * 1.32f, Mathf.Cos(a), Mathf.Sin(a) / .61f);
                    Vertex(p, n.Normalized(), color);
                }
                if (i > 0)
                {
                    Join(start - sides, sides);
                }
            }
        }

        public void Skin(BinaryReader data, Species kind, Color color, float length, float height,
            Vector3 shoulder, Vector3 head)
        {
            int count = data.ReadInt32();
            int indices = data.ReadInt32();
            Vector3 neck = head - shoulder;
            var coat = new List<(Vector3 Position, Vector3 Normal, Vector2 Leg, float Neck)>();
            var random = new RandomNumberGenerator { Seed = 28345u };
            for (int i = 0; i < count; i++)
            {
                Vector3 p = new(data.ReadSingle(), data.ReadSingle(), data.ReadSingle());
                Vector3 n = new(data.ReadSingle(), data.ReadSingle(), data.ReadSingle());
                float along = (p - shoulder).Dot(neck) / neck.LengthSquared();
                float headWeight = Mathf.SmoothStep(.04f, .63f, along);
                headWeight *= Mathf.SmoothStep(.71f, 1.01f, p.Y / height);
                float legWeight = 1f - Mathf.SmoothStep(height * .14f, height * .86f, p.Y);
                int leg = (p.X < 0f ? 3 : 1) + (p.Z > 0f ? 1 : 0);
                legWeight *= Mathf.SmoothStep(.18f, .45f, Mathf.Abs(p.X) / length);
                // 连续网格跨越多个关节，顶点分别记录腿和颈部权重。
                _surface.SetUV(new Vector2(leg, legWeight));
                _surface.SetUV2(new Vector2(0f, headWeight));
                _surface.SetNormal(n);
                _surface.AddVertex(p);
                _vertices++;
                if (kind is not (Species.Crocodile or Species.Elephant)
                    && p.Y > height * .46f && headWeight < .82f && random.Randf() < .45f)
                {
                    coat.Add((p, n, new Vector2(leg, legWeight), headWeight));
                }
            }
            _palette.Add(color, 0);
            for (int i = 0; i < indices; i++)
            {
                _surface.AddIndex(data.ReadInt32());
            }

            // 毛束和皮肤共用材质、法线及关节权重，运动时贴合体表。
            float growth = kind switch
            {
                Species.Sheep or Species.Bear or Species.Panda or Species.RedPanda
                    or Species.Koala or Species.Sloth => .052f,
                Species.Fox or Species.Rabbit => .046f,
                _ => .019f
            };
            foreach (var strand in coat)
            {
                Vector3 n = strand.Normal;
                Vector3 root = strand.Position - n * length * .002f;
                Vector3 flow = new Vector3(-.74f, -.63f, random.RandfRange(-.18f, .18f)).Slide(n);
                float size = growth * length * random.RandfRange(.5f, 1.25f);
                Vector3 tip = root + (flow + n * .55f) * size;
                Vector3 side = n.Cross(flow).Normalized() * size * .113f;
                _surface.SetUV(strand.Leg);
                _surface.SetUV2(new Vector2(0f, strand.Neck));
                _surface.SetNormal(n);
                _surface.AddVertex(root - side);
                _surface.AddVertex(root + side);
                _surface.AddVertex(tip);
                _surface.AddIndex(_vertices++);
                _surface.AddIndex(_vertices++);
                _surface.AddIndex(_vertices++);
            }
        }

        public Mesh Finish(Species kind, Vector3 joint = default, float stride = 0f,
            Vector3 head = default, Vector3 body = default)
        {
            var material = new ShaderMaterial
            {
                Shader = GD.Load<Shader>("res://Shaders/Fauna.gdshader")
            };
            material.SetShaderParameter("pattern", (int)kind);
            material.SetShaderParameter("joint", joint);
            material.SetShaderParameter("stride", stride);
            material.SetShaderParameter("head", head);
            material.SetShaderParameter("body", body);
            using var palette = Image.CreateEmpty(_palette.Count, 1, false, Image.Format.Rgba8);
            foreach (var entry in _palette)
            {
                palette.SetPixel(entry.Value, 0, new Color(entry.Key, 1f));
            }
            using var texture = ImageTexture.CreateFromImage(palette);
            material.SetShaderParameter("palette", texture);
            _surface.SetMaterial(material);
            Mesh model = _surface.Commit();
            _surface.Dispose();
            return model;
        }
    }
}
