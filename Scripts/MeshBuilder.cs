using Godot;

namespace Mosswater
{
    internal sealed class MeshBuilder
    {
        private readonly SurfaceTool _surface = new();

        public MeshBuilder()
        {
            _surface.Begin(Mesh.PrimitiveType.Triangles);
        }

        public void Face(Vector3 a, Vector3 b, Vector3 c, Color color, Vector3 outward)
        {
            Vector3 normal = (c - a).Cross(b - a);
            if (normal.LengthSquared() < 0.000000001f)
            {
                return;
            }

            if (normal.Dot(outward) < 0f)
            {
                (b, c) = (c, b);
                normal = -normal;
            }

            normal = normal.Normalized();
            Add(a, normal, color);
            Add(b, normal, color);
            Add(c, normal, color);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, Vector3 outward)
        {
            Face(a, b, c, color, outward);
            Face(a, c, d, color, outward);
        }

        public void FoliageCard(Vector3 root, Vector3 tip, Vector3 side, Color color)
        {
            var normal = (tip - root).Cross(side).Normalized();
            normal = normal.Dot(Vector3.Up) < 0f ? -normal : normal;
            normal = (normal + Vector3.Up * 0.8f).Normalized();
            Add(root - side, normal, color, new Vector2(0f, 1f));
            Add(tip - side, normal, color, new Vector2(0f, 0f));
            Add(tip + side, normal, color, new Vector2(1f, 0f));
            Add(root - side, normal, color, new Vector2(0f, 1f));
            Add(tip + side, normal, color, new Vector2(1f, 0f));
            Add(root + side, normal, color, new Vector2(1f, 1f));
        }

        public void Tube(Vector3 start, Vector3 end, float width, float tip, Color color)
        {
            Vector3 up = (end - start).Normalized();
            Vector3 right = up.Cross(Vector3.Back).Normalized();
            Vector3 forward = right.Cross(up);

            for (int side = 0; side < 6; side++)
            {
                float a = side * Mathf.Tau / 6f;
                float b = (side + 1) * Mathf.Tau / 6f;
                Vector3 directionA = right * Mathf.Cos(a) + forward * Mathf.Sin(a);
                Vector3 directionB = right * Mathf.Cos(b) + forward * Mathf.Sin(b);
                Quad(start + directionA * width, start + directionB * width,
                    end + directionB * tip, end + directionA * tip, color, directionA + directionB);
            }
        }

        public Mesh Finish(Material material)
        {
            _surface.SetMaterial(material);
            return _surface.Commit();
        }

        private void Add(Vector3 point, Vector3 normal, Color color, Vector2 uv = default)
        {
            _surface.SetNormal(normal);
            _surface.SetColor(color);
            _surface.SetUV(uv);
            _surface.AddVertex(point);
        }
    }
}
