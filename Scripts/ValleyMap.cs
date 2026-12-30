using Godot;
using System.Collections.Generic;

namespace Mosswater
{
    internal partial class ValleyMap : Control
    {
        private const int Resolution = 1024;
        private const float WorldSize = ValleyTerrain.HalfSize * 2f;
        private const float LocalSpan = 420f;
        private float Side { get; set; } = 212f;
        private Rect2 MapBounds => new(10f, 35f, Side, Side);
        private readonly List<Rect2> _occupied = new();
        private ValleyWildlife _wildlife = null!;
        private int _selected = -1;
        private static readonly Color Mint = new("c5edab");
        private static readonly Color Aqua = new("91e5f4");
        private static readonly Color Frame = new("101b1bee");
        private static readonly Color Ink = new("deebdc");
        private static readonly Color Gold = new("f1c17c");
        private static readonly Vector2 Bridge = new(
            ValleyTerrain.CreekX(ValleyTerrain.BridgeZ), ValleyTerrain.BridgeZ);

        private Texture2D _map = null!;
        private Vector2 _player;
        private float _heading;
        private bool _overview;
        private ValleyTerrain _terrain = null!;
        private Texture2D? _detail;
        private Rect2 _region;
        private float _delay;
        private Image? _sampling;
        private IEnumerator<int>? _rows;

        private static Color StopColor(int i)
        {
            return i is 1 or 2 or 7 ? Aqua : i == 6 ? Ink : Gold;
        }

        public void Initialize(ValleyTerrain terrain, ValleyWildlife wildlife)
        {
            _wildlife = wildlife;
            _terrain = terrain;
            var world = new Rect2(-ValleyTerrain.HalfSize, -ValleyTerrain.HalfSize, WorldSize, WorldSize);
            using var image = Image.CreateEmpty(Resolution, Resolution, false, Image.Format.Rgba8);
            using var rows = DrawTerrain(terrain, world, image);
            while (rows.MoveNext())
            {
                // 小地图在第一帧就需要整张底图。
            }
            _map = ImageTexture.CreateFromImage(image);
            GetViewport().SizeChanged += Layout;
            Layout();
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

        private void CancelDetail()
        {
            _rows?.Dispose();
            _rows = null;
            _sampling?.Dispose();
            _sampling = null;
            _delay = 0f;
        }

        public override void _ExitTree()
        {
            GetViewport().SizeChanged -= Layout;
            CancelDetail();
            _detail?.Dispose();
            _map?.Dispose();
        }

        public override void _Process(double delta)
        {
            if (!_overview || _dragging || _span > 1800f)
            {
                return;
            }
            if (_delay > 0f)
            {
                _delay -= (float)delta;
                if (_delay <= 0f)
                {
                    var region = new Rect2(_center - Vector2.One * _span * .5f, Vector2.One * _span);
                    _sampling = Image.CreateEmpty(640, 640, false, Image.Format.Rgba8);
                    _rows = DrawTerrain(_terrain, region, _sampling);
                }
            }
            // 每帧只重绘几行地形，拖动或继续缩放时立刻丢弃过时的采样。
            if (_rows != null && !_rows.MoveNext())
            {
                _region = new Rect2(_center - Vector2.One * _span * .5f, Vector2.One * _span);
                _detail?.Dispose();
                _detail = ImageTexture.CreateFromImage(_sampling!);
                CancelDetail();
                QueueRedraw();
            }
        }

        public void SelectObservation(int page)
        {
            _selected = page;
            QueueRedraw();
        }

        public void ClearObservation()
        {
            _selected = -1;
            QueueRedraw();
        }

        public override void _Draw()
        {
            if (_map == null)
            {
                return;
            }

            float span = _overview ? _span : LocalSpan;
            float limit = ValleyTerrain.HalfSize - span * 0.5f;
            var center = new Vector2(
                Mathf.Clamp(_player.X, -limit, limit),
                Mathf.Clamp(_player.Y, -limit, limit));
            Vector2 corner = (_overview ? _center : center) - Vector2.One * span * 0.5f;
            float pixelsPerMeter = Resolution / WorldSize;
            var source = new Rect2(
                (corner + Vector2.One * ValleyTerrain.HalfSize) * pixelsPerMeter,
                Vector2.One * (span * pixelsPerMeter));

            _links.Clear();
            if (_overview)
            {
                DrawRect(new Rect2(-Position, GetViewportRect().Size), new Color("071516bd"));
            }
            var panel = new Rect2(Vector2.Zero, Size);
            DrawRect(panel, Frame);
            DrawRect(panel.Grow(-.5f), new Color("728479"), false, 1f);
            if (_overview)
            {
                DrawIndex();
            }
            else
            {
                string title = _selected >= 0
                    ? $"{_wildlife.Observation(_selected).Name}   {_selected + 1} / {_wildlife.SiteCount}"
                    : "NEARBY";
                Text(title, 10f, 23f, 13, _selected >= 0 ? Mint : Ink);
            }
            DrawString(ThemeDB.FallbackFont, new Vector2(Side - 10f, 23f), "N",
                fontSize: 12, modulate: Gold);
            DrawLine(new Vector2(Side + 4f, 24f), new Vector2(Side + 4f, 11f), Gold, 1.3f, true);
            DrawLine(new Vector2(Side + 4f, 11f), new Vector2(Side + 7f, 15f), Gold, 1.3f, true);
            if (_overview && _detail != null && _region.Position.IsEqualApprox(corner)
                && Mathf.IsEqualApprox(_region.Size.X, span))
            {
                DrawTextureRect(_detail, MapBounds, false);
            }
            else
            {
                DrawTextureRectRegion(_map, MapBounds, source);
            }
            DrawRect(MapBounds, new Color("788c76"), false, 1f);

            _occupied.Clear();
            Vector2 player = Project(_player, corner, span);
            _occupied.Add(new Rect2(player - Vector2.One * 11f, Vector2.One * 22f));
            for (int i = 0; i < Valley.Stops.Length; i++)
            {
                Valley.Stop stop = Valley.Stops[i];
                string name = i == 5 ? "Cave" : stop.Name;
                DrawPin(Project(stop.Target, corner, span), name, i + 1, StopColor(i));
            }
            if (span < 1000f)
            {
                DrawPin(Project(Bridge, corner, span), "Bridge", 0, Ink);
            }
            DrawWildlife(corner, span, player);
            if (MapBounds.HasPoint(player))
            {
                DrawPlayer(player);
            }
            if (!_overview)
            {
                Text("M   Full map", 10f, Side + 51f, 12, Ink);
            }
            if (_overview && _hover >= 0)
            {
                bool animal = _hover >= Valley.Stops.Length;
                Vector2 point = animal ? _wildlife.Observation(_hover - Valley.Stops.Length).Point
                    : Valley.Stops[_hover].Target;
                Vector2 at = Project(point, corner, span);
                if (MapBounds.HasPoint(at))
                {
                    DrawArc(at, 15f, 0f, Mathf.Tau, 40, Frame, 6f, true);
                    DrawArc(at, 15f, 0f, Mathf.Tau, 40, Colors.White, 2f, true);
                }
            }
            DrawScale(span);
        }

        private bool Available(Rect2 box)
        {
            if (!MapBounds.Grow(-2f).Encloses(box))
            {
                return false;
            }
            foreach (Rect2 occupied in _occupied)
            {
                if (occupied.Grow(2f).Intersects(box))
                {
                    return false;
                }
            }
            return true;
        }

        private void DrawPin(Vector2 at, string label, int number, Color tint, int page = -1)
        {
            if (!MapBounds.Grow(-2f).HasPoint(at))
            {
                return;
            }
            var font = ThemeDB.FallbackFont;
            int id = page >= 0 ? Valley.Stops.Length + page : number - 1;
            if (_overview && id >= 0)
            {
                _links.Add((new Rect2(at - Vector2.One * 6f, Vector2.One * 12f), id));
            }
            _occupied.Add(new Rect2(at - Vector2.One * 4f, Vector2.One * 8f));
            int fontSize = page >= 0 ? 13 : _overview ? 14 : 12;
            float width = font.GetStringSize(label, fontSize: fontSize).X + 29f;
            float height = _overview ? 24f : 19f;
            float preferred = at.X < MapBounds.GetCenter().X ? -1f : 1f;
            // 优先从景点向外侧排布，发生重叠时上下错开并保留引线。
            for (int attempt = 0; attempt < 2; attempt++)
            {
                float side = attempt == 0 ? preferred : -preferred;
                for (int row = 0; row < 9; row++)
                {
                    float y = at.Y - height * .5f + ((row + 1) / 2) *
                        (row % 2 == 0 ? height + 4f : -height - 4f);
                    float x = side > 0f ? at.X + 14f : at.X - 14f - width;
                    var box = new Rect2(x, y, width, height);
                    if (!Available(box))
                    {
                        continue;
                    }
                    _occupied.Add(box);
                    if (_overview && id >= 0)
                    {
                        _links.Add((box, id));
                    }
                    var anchor = new Vector2(side > 0 ? box.Position.X : box.End.X, y + height * .5f);
                    DrawLine(at, anchor, Frame, 3f, true);
                    DrawLine(at, anchor, tint, 1.1f, true);
                    DrawRect(box, id >= 0 && _hover == id ? Highlight : Frame);
                    var icon = new Vector2(x + 10f, y + height * .5f);
                    DrawCircle(icon, _overview ? 8f : 7f, tint, antialiased: true);
                    if (page >= 0)
                    {
                        DrawPaw(icon);
                    }
                    else if (number > 0)
                    {
                        Text(number.ToString(), icon.X - 3.5f, icon.Y + 4f, 11, Frame);
                    }
                    else
                    {
                        DrawLine(icon + Vector2.Left * 5f, icon + Vector2.Right * 5f, Frame, 2f);
                        foreach (float dx in new[] { -3f, 3f })
                        {
                            DrawLine(icon + new Vector2(dx, -3f), icon + new Vector2(dx, 4f), Frame, 1.5f);
                        }
                    }
                    Text(label, x + 21f, icon.Y + 4.5f, fontSize, page >= 0 ? Mint : Ink);
                    DrawCircle(at, 4f, Frame, antialiased: true);
                    DrawCircle(at, 2.5f, tint, antialiased: true);
                    return;
                }
            }
            DrawCircle(at, 2.7f, tint, antialiased: true);
        }

        private void DrawPaw(Vector2 at)
        {
            DrawCircle(at, 7.5f, Frame, antialiased: true);
            DrawArc(at, 7.3f, 0f, Mathf.Tau, 22, Mint, 1f, true);
            DrawCircle(at + Vector2.Down * 1.8f, 2.65f, Mint, antialiased: true);
            for (int i = -1; i <= 1; i++)
            {
                DrawCircle(at + new Vector2(i * 3.1f, -3.2f + Mathf.Abs(i)), 1.27f,
                    Mint, antialiased: true);
            }
        }

        private void DrawWildlife(Vector2 corner, float span, Vector2 player)
        {
            for (int i = 0; i < _wildlife.SiteCount; i++)
            {
                var site = _wildlife.Observation(i);
                Vector2 at = Project(site.Point, corner, span);
                if (i == _selected && MapBounds.Grow(-9f).HasPoint(at))
                {
                    Vector2 center = player.DistanceTo(at) < 13f ? player : at;
                    DrawArc(center, 12f, 0f, Mathf.Tau, 32, Mint, 2f, true);
                    if (!_overview)
                    {
                        continue;
                    }
                }
                if (_overview && span < 1050f)
                {
                    DrawPin(at, site.Name, 0, Mint, i);
                    continue;
                }
                var box = new Rect2(at - Vector2.One * 7f, Vector2.One * 14f);
                if (!Available(box))
                {
                    continue;
                }
                _occupied.Add(box);
                DrawPaw(at);
                if (_overview)
                {
                    _links.Add((box, Valley.Stops.Length + i));
                }
            }
        }

        private void DrawPlayer(Vector2 at)
        {
            var clipped = new Vector2(
                Mathf.Clamp(at.X, MapBounds.Position.X + 8f, MapBounds.End.X - 8f),
                Mathf.Clamp(at.Y, MapBounds.Position.Y + 8f, MapBounds.End.Y - 8f));
            float heading = Mathf.DegToRad(_heading);
            DrawCircle(clipped, 10f, new Color("133b42"), antialiased: true);
            DrawArc(clipped, 10f, 0f, Mathf.Tau, 32, Aqua, 1.45f, true);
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
            int distance = _overview ? 10 : 80;
            if (_overview)
            {
                foreach (int step in new[] { 20, 50, 100, 200, 500, 1000 })
                {
                    if (step * Side / span < 135f)
                    {
                        distance = step;
                    }
                }
            }
            float width = distance * MapBounds.Size.X / span;
            var end = new Vector2(Side + 10f, Side + 43f);
            Vector2 start = end - Vector2.Right * width;
            DrawLine(start, end, Ink, 1f, true);
            DrawLine(start, start + Vector2.Up * 3f, Ink, 1f, true);
            DrawLine(end, end + Vector2.Up * 3f, Ink, 1f, true);
            DrawString(ThemeDB.FallbackFont, start + new Vector2(-0.5f, 11f),
                $"{distance} m", fontSize: 10, modulate: Ink);
        }

        private Vector2 Project(Vector2 point, Vector2 corner, float span)
        {
            return MapBounds.Position + (point - corner) * (MapBounds.Size.X / span);
        }

        private static IEnumerator<int> DrawTerrain(ValleyTerrain terrain, Rect2 region, Image image)
        {
            int resolution = image.GetWidth();
            var heights = new float[resolution];
            float step = region.Size.X / resolution;

            Color meadow = new("587857");
            Color ridge = new("b9ab8d");
            Color water = new("56b5bd");
            Color path = new("edd391");
            Color beach = new("dfc693");
            Color peak = new("f0f3ef");
            Color ocean = new("246585");
            for (int y = 0; y < resolution; y++)
            {
                float z = region.Position.Y + (y + .5f) * step;
                float streamX = ValleyTerrain.CreekX(z);
                float bank = ValleyTerrain.CreekWidth(z);
                float sand = ValleyTerrain.Sand(z);
                float previous = heights[0];
                for (int x = 0; x < resolution; x++)
                {
                    float worldX = region.Position.X + (x + .5f) * step;
                    float h = terrain.Height(worldX, z);
                    float nw = y == 0 ? h : previous;
                    previous = heights[x];
                    heights[x] = h;
                    float lighting = 0.95f + Mathf.Clamp((h - nw) * 0.021f, -0.16f, 0.16f);
                    Color ground = meadow.Lerp(ridge, Mathf.SmoothStep(19f, 235f, h)) * lighting;
                    ground = ground.Lerp(peak * lighting, Mathf.SmoothStep(350f, 580f, h));
                    float contour = Mathf.PosMod(h, 16f);
                    float line = Mathf.Min(contour, 16f - contour);
                    ground = ground.Darkened(0.14f * (1f - Mathf.SmoothStep(0.3f, 1.2f, line)));
                    float trail = 1f - Mathf.SmoothStep(0.95f, 4.2f,
                        ValleyTerrain.TrailDistance(worldX, z));
                    trail *= 1f - Mathf.SmoothStep(1650f, 1780f, Mathf.Abs(z));
                    ground = ground.Lerp(path, 0.67f * trail);
                    float shore = Mathf.Abs(worldX - streamX) - bank;
                    ground = ground.Lerp(beach,
                        sand * (1f - Mathf.SmoothStep(14f, 25f, shore)));
                    float creek = 1f - Mathf.SmoothStep(bank - step * 0.32f, bank + step,
                        Mathf.Abs(worldX - streamX));
                    if (z < -1600f)
                    {
                        creek *= 1f - Mathf.SmoothStep(.1f, 1f, h - ValleyTerrain.WaterY(z));
                    }
                    Color pixel = ground.Lerp(water, creek);
                    if (z >= ValleyTerrain.EstuaryZ)
                    {
                        float bankHeight = h - ValleyTerrain.SeaLevel;
                        float depth = Mathf.SmoothStep(-.2f, 1.4f, -bankHeight);
                        pixel = bankHeight <= 0f ? water.Lerp(ocean, depth)
                            : beach.Lerp(ground, Mathf.SmoothStep(1f, 5f, bankHeight));
                    }
                    pixel.A = 1f;
                    image.SetPixel(x, y, pixel);
                }
                if (y % 40 == 39)
                {
                    yield return y;
                }
            }
        }
    }
}
