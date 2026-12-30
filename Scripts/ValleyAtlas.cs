using Godot;
using System.Collections.Generic;

namespace Mosswater
{
    internal partial class ValleyMap
    {
        private const float IndexWidth = 324f;
        private const float MinimumSpan = 100f;
        private readonly List<(Rect2 Box, int Id)> _links = new();
        private Vector2 _center;
        private Vector2 _press;
        private bool _dragging;
        private bool _moved;
        private float _span = WorldSize;
        private int _hover = -1;
        private Input.MouseModeEnum _previousMouse;
        private static readonly Color Quiet = new("a5bcb5");
        private static readonly Color Highlight = new("345149");

        public bool Expanded => _overview;

        private void Layout()
        {
            Vector2 screen = GetViewportRect().Size;
            Side = _overview ? Mathf.Floor(Mathf.Min(screen.Y - 92f, screen.X - 380f)) : 212f;
            Size = new Vector2(Side + 20f + (_overview ? IndexWidth : 0f), Side + 58f);
            Position = _overview
                ? ((screen - Size) * .5f).Round()
                : new Vector2(screen.X - Size.X - 20f, 21f);
            QueueRedraw();
        }

        public void ToggleOverview()
        {
            _overview = !_overview;
            _dragging = false;
            _hover = -1;
            _links.Clear();
            if (_overview)
            {
                _previousMouse = Input.MouseMode;
                Input.MouseMode = Input.MouseModeEnum.Visible;
                _center = Vector2.Zero;
                _span = WorldSize;
            }
            else
            {
                Input.MouseMode = _previousMouse;
                CancelDetail();
                _detail?.Dispose();
                _detail = null;
            }
            Layout();
        }

        private void MoveTo(Vector2 point)
        {
            float edge = (WorldSize - _span) * .5f;
            _center = point.Clamp(-Vector2.One * edge, Vector2.One * edge);
            CancelDetail();
            _delay = .075f;
            QueueRedraw();
        }

        private void Zoom(Vector2 cursor, float factor)
        {
            // 缩放期间保持鼠标下的地理位置不动，靠近边界时限制在可玩区域。
            float previous = _span;
            _span = Mathf.Clamp(previous * factor, MinimumSpan, WorldSize);
            MoveTo(_center + (cursor - MapBounds.GetCenter()) * ((previous - _span) / Side));
        }

        private int Hit(Vector2 at)
        {
            for (int i = _links.Count - 1; i >= 0; i--)
            {
                if (_links[i].Box.HasPoint(at))
                {
                    return _links[i].Id;
                }
            }
            return -1;
        }

        private void Command(int action)
        {
            switch (action)
            {
                case -2:
                    Zoom(MapBounds.GetCenter(), .75f);
                    break;
                case -3:
                    Zoom(MapBounds.GetCenter(), 1f / .75f);
                    break;
                case -4:
                    _span = WorldSize;
                    MoveTo(Vector2.Zero);
                    break;
                case -5:
                    _span = Mathf.Min(LocalSpan, _span);
                    MoveTo(_player);
                    break;
                case -6:
                    ToggleOverview();
                    break;
            }
        }

        public int HandleInput(InputEvent input)
        {
            if (input is InputEventKey { Pressed: true } key)
            {
                int command = key.PhysicalKeycode switch
                {
                    Key.Equal or Key.Plus or Key.KpAdd => -2,
                    Key.Minus or Key.KpSubtract => -3,
                    Key.Home => -4,
                    Key.Space => -5,
                    Key.Escape => -6,
                    _ => -1
                };
                Command(command);
            }
            if (input is InputEventMouseMotion motion)
            {
                Vector2 point = motion.Position - Position;
                if (_dragging && (_moved || point.DistanceTo(_press) > 4f))
                {
                    _moved = true;
                    MoveTo(_center - motion.Relative * (_span / Side));
                }
                _hover = _dragging ? -1 : Hit(point);
                QueueRedraw();
            }
            if (input is not InputEventMouseButton button)
            {
                return -1;
            }
            Vector2 local = button.Position - Position;
            if (button.Pressed && button.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
            {
                float amount = button.Factor > 0f ? button.Factor : 1f;
                float factor = Mathf.Pow(.78f, button.ButtonIndex == MouseButton.WheelUp ? amount : -amount);
                Zoom(MapBounds.HasPoint(local) ? local : MapBounds.GetCenter(), factor);
                _hover = -1;
            }
            if (button.ButtonIndex != MouseButton.Left)
            {
                return -1;
            }
            if (button.Pressed)
            {
                _press = local;
                _dragging = MapBounds.HasPoint(local);
                _moved = false;
                return -1;
            }
            _dragging = false;
            if (_moved || local.DistanceTo(_press) > 5f)
            {
                return -1;
            }
            int id = Hit(local);
            if (id < 0)
            {
                Command(id);
            }
            return id;
        }

        private void Text(string text, float x, float y, int size, Color color)
        {
            DrawString(ThemeDB.FallbackFont, new Vector2(x, y), text, fontSize: size, modulate: color);
        }

        private void Button(string label, float x, float width, int id)
        {
            var box = new Rect2(x, 5f, width, 24f);
            DrawRect(box, _hover == id ? Highlight : new Color("233733"));
            Text(label, x + 8f, 22f, 13, Ink);
            _links.Add((box, id));
        }

        private void DrawIndex()
        {
            float left = Side + 30f;
            DrawLine(new Vector2(left - 9f, 11f), new Vector2(left - 9f, Side + 47f), Highlight);
            Text("MOSSWATER  /  16 km²", 12f, 23f, 14, Ink);
            Text($"{WorldSize / _span:0.#}×", Side - 294f, 23f, 13, Gold);
            Button("−", Side - 244f, 28f, -3);
            Button("+", Side - 212f, 28f, -2);
            Button("Full map", Side - 180f, 73f, -4);
            Button("Locate", Side - 103f, 63f, -5);
            Text("TRAVEL", left + 6f, 23f, 14, Gold);
            Button("Close   M", left + 211f, 84f, -6);
            float row = (Side - 23f) / 18f;
            for (int i = 0; i < Valley.Stops.Length; i++)
            {
                var box = new Rect2(left + i % 2 * 150f, 36f + i / 2 * row, 148f, row - 2f);
                if (_hover == i)
                {
                    DrawRect(box, Highlight);
                }
                var icon = box.Position + new Vector2(16f, box.Size.Y * .5f);
                DrawCircle(icon, 9f, StopColor(i), antialiased: true);
                Text((i + 1).ToString(), icon.X - 3.6f, icon.Y + 4f, 12, Frame);
                Text(Valley.Stops[i].Name, icon.X + 17f, icon.Y + 5f, 14, Ink);
                _links.Add((box.Grow(1f), i));
            }
            float header = 37f + 4f * row;
            DrawLine(new Vector2(left, header), new Vector2(left + 295f, header), Highlight);
            Text("WILDLIFE", left + 6f, header + 24f, 14, Mint);
            Text("Select to visit", left + 191f, header + 24f, 13, Quiet);
            for (int i = 0; i < _wildlife.SiteCount; i++)
            {
                int id = Valley.Stops.Length + i;
                var box = new Rect2(left + i % 2 * 150f, header + 35f + i / 2 * row, 148f, row - 2f);
                if (_hover == id || _selected == i)
                {
                    DrawRect(box, Highlight);
                }
                var icon = box.Position + new Vector2(16f, box.Size.Y * .5f);
                DrawPaw(icon);
                Text(_wildlife.Observation(i).Name, icon.X + 17f, icon.Y + 5f, 14, Ink);
                _links.Add((box.Grow(1f), id));
            }
            Text("Wheel   Zoom     •     Drag   Pan     •     Space   Locate", 11f, Side + 51f, 12, Quiet);
        }
    }
}
