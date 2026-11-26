using Godot;

namespace Mosswater
{
    internal partial class ValleyMap : Control
    {
        private const int Resolution = 640;
        private const float WorldSize = ValleyTerrain.HalfSize * 2f;
        private const float LocalSpan = 420f;
        private static readonly Rect2 MapBounds = new(10f, 35f, 212f, 212f);
        private static readonly Color Frame = new("101b1bee");
        private static readonly Color Ink = new("deebdc");
        private static readonly Color Gold = new("f1c17c");
        private static readonly Vector2 Cave = new(ValleyTerrain.CaveX, ValleyTerrain.CaveMouthZ);
        private static readonly Vector2 Bridge = new(
            ValleyTerrain.CreekX(ValleyTerrain.BridgeZ), ValleyTerrain.BridgeZ);

        private Texture2D _map = null!;
        private Vector2 _player;
        private float _heading;
        private bool _overview;

        public void Initialize(ValleyTerrain terrain)
        {
            _map = BuildMap(terrain);
            MouseFilter = MouseFilterEnum.Ignore;
            TextureFilter = TextureFilterEnum.Linear;
            QueueRedraw();
        }

        public void UpdatePlayer(Vector3 position, float heading)
        {
            var groundPosition = new Vector2(position.X, position.Z);
            if (_player.DistanceSquaredTo(groundPosition) < 0.09f
                && Mathf.Abs(_heading - heading) < 0.5f)
            {
                return;
            }

            _player = groundPosition;
            _heading = heading;
            QueueRedraw();
        }

        public void ToggleOverview()
        {
            _overview = !_overview;
            QueueRedraw();
        }

        public override void _Draw()
        {
            if (_map == null)
            {
                return;
            }

            float span = _overview ? WorldSize : LocalSpan;
            float limit = ValleyTerrain.HalfSize - span * 0.5f;
            var center = new Vector2(
                Mathf.Clamp(_player.X, -limit, limit),
                Mathf.Clamp(_player.Y, -limit, limit));
            Vector2 corner = center - Vector2.One * span * 0.5f;
            float pixelsPerMeter = Resolution / WorldSize;
            var source = new Rect2(
                (corner + Vector2.One * ValleyTerrain.HalfSize) * pixelsPerMeter,
                Vector2.One * (span * pixelsPerMeter));

            DrawRect(new Rect2(0f, 0f, 232f, 270f), Frame);
            DrawRect(new Rect2(0.5f, 0.5f, 231f, 269f), new Color("728479"), false, 1f);
            DrawString(ThemeDB.FallbackFont, new Vector2(10f, 23f),
                _overview ? "VALLEY OVERVIEW" : "VALLEY MAP", fontSize: 13, modulate: Ink);
            DrawString(ThemeDB.FallbackFont, new Vector2(203f, 23f), "N", fontSize: 12, modulate: Gold);
            DrawLine(new Vector2(216f, 24f), new Vector2(216f, 11f), Gold, 1.3f, true);
            DrawLine(new Vector2(216f, 11f), new Vector2(219f, 15f), Gold, 1.3f, true);

            DrawTextureRectRegion(_map, MapBounds, source);
            DrawRect(MapBounds, new Color("788c76"), false, 1f);
            DrawLandmark(Bridge, "Bridge", new Color("ede7c4"), corner, span);
            DrawLandmark(Cave, "Cave", Gold, corner, span);
            DrawPlayer(Project(_player, corner, span));

            string mode = _overview ? "M   Nearby" : "M   Overview";
            DrawString(ThemeDB.FallbackFont, new Vector2(10f, 263f),
                mode, fontSize: 11, modulate: Ink);
            DrawScale(span);
        }

        private void DrawLandmark(Vector2 location, string label, Color tint, Vector2 corner, float span)
        {
            Vector2 at = Project(location, corner, span);
            if (!MapBounds.Grow(-5f).HasPoint(at))
            {
                return;
            }

            DrawCircle(at, 4.7f, Frame, antialiased: true);
            DrawCircle(at, 2.7f, tint, antialiased: true);
            var font = ThemeDB.FallbackFont;
            float width = font.GetStringSize(label, fontSize: 10).X;
            float labelX = at.X + 6f;
            if (labelX + width > MapBounds.End.X - 3f)
            {
                labelX = at.X - 6f - width;
            }

            var baseline = new Vector2(labelX, Mathf.Clamp(at.Y + 3f, 48f, 243f));
            DrawStringOutline(font, baseline, label, fontSize: 10, size: 3, modulate: Frame);
            DrawString(font, baseline, label, fontSize: 10, modulate: tint);
        }

        private void DrawPlayer(Vector2 at)
        {
            var clipped = new Vector2(
                Mathf.Clamp(at.X, MapBounds.Position.X + 8f, MapBounds.End.X - 8f),
                Mathf.Clamp(at.Y, MapBounds.Position.Y + 8f, MapBounds.End.Y - 8f));
            float heading = Mathf.DegToRad(_heading);
            var forward = new Vector2(Mathf.Sin(heading), -Mathf.Cos(heading));
            var right = new Vector2(-forward.Y, forward.X);
            Vector2 nose = clipped + forward * 8.5f;
            Vector2 back = clipped - forward * 5f;
            Vector2 a = back + right * 5.3f;
            Vector2 b = back - right * 5.3f;
            DrawColoredPolygon([nose, a, b], new Color("f4ffff"));
            DrawPolyline([nose, a, b, nose], new Color("0d2223"), 1.4f, true);
        }

        private void DrawScale(float span)
        {
            int distance = _overview ? 400 : 80;
            float width = distance * MapBounds.Size.X / span;
            var end = new Vector2(222f, 255f);
            Vector2 start = end - Vector2.Right * width;
            DrawLine(start, end, Ink, 1f, true);
            DrawLine(start, start + Vector2.Up * 3f, Ink, 1f, true);
            DrawLine(end, end + Vector2.Up * 3f, Ink, 1f, true);
            DrawString(ThemeDB.FallbackFont, start + new Vector2(-0.5f, 11f),
                $"{distance} m", fontSize: 9, modulate: Ink);
        }

        private static Vector2 Project(Vector2 point, Vector2 corner, float span)
        {
            return MapBounds.Position + (point - corner) * (MapBounds.Size.X / span);
        }

        private static ImageTexture BuildMap(ValleyTerrain terrain)
        {
            var image = Image.CreateEmpty(Resolution, Resolution, false, Image.Format.Rgba8);
            var heights = new float[Resolution * Resolution];
            float step = WorldSize / Resolution;
            for (int y = 0; y < Resolution; y++)
            {
                float z = (y + 0.5f) * step - ValleyTerrain.HalfSize;
                for (int x = 0; x < Resolution; x++)
                {
                    float worldX = (x + 0.5f) * step - ValleyTerrain.HalfSize;
                    heights[y * Resolution + x] = terrain.Height(worldX, z);
                }
            }

            Color meadow = new("627453");
            Color ridge = new("b3ae92");
            Color water = new("639a9c");
            Color path = new("b7ac7b");
            for (int y = 0; y < Resolution; y++)
            {
                float z = (y + 0.5f) * step - ValleyTerrain.HalfSize;
                float streamX = ValleyTerrain.CreekX(z);
                float bank = ValleyTerrain.CreekWidth(z);
                int previous = Mathf.Max(y - 1, 0);
                for (int x = 0; x < Resolution; x++)
                {
                    float worldX = (x + 0.5f) * step - ValleyTerrain.HalfSize;
                    float h = heights[y * Resolution + x];
                    float nw = heights[previous * Resolution + Mathf.Max(x - 1, 0)];
                    float lighting = 0.95f + Mathf.Clamp((h - nw) * 0.054f, -0.24f, 0.24f);
                    Color ground = meadow.Lerp(ridge, Mathf.SmoothStep(19f, 235f, h)) * lighting;
                    float contour = Mathf.PosMod(h, 16f);
                    float line = Mathf.Min(contour, 16f - contour);
                    ground = ground.Darkened(0.14f * (1f - Mathf.SmoothStep(0.3f, 1.2f, line)));
                    float trail = 1f - Mathf.SmoothStep(0.95f, 4.2f,
                        ValleyTerrain.TrailDistance(worldX, z));
                    ground = ground.Lerp(path, 0.67f * trail);
                    float creek = 1f - Mathf.SmoothStep(bank - step * 0.32f, bank + step,
                        Mathf.Abs(worldX - streamX));
                    Color pixel = ground.Lerp(water, creek);
                    pixel.A = 1f;
                    image.SetPixel(x, y, pixel);
                }
            }

            return ImageTexture.CreateFromImage(image);
        }
    }
}
