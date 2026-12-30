using Godot;

namespace Mosswater
{
    public partial class Valley : Node3D
    {
        private static readonly string[] Compass = ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];
        internal readonly record struct Stop(string Name, Vector2 Target, Vector2 Offset, float Pitch);

        internal static readonly Stop[] Stops =
        [
            new("Village", Settlements.Village, new Vector2(9f, 14f), 0.07f),
            new("Falls", Waterfall.Impact, new Vector2(-19f, 23f), 0.24f),
            new("Beach", Settlements.Pier, new Vector2(-11f, 12f), -0.09f),
            new("North Lodge", Settlements.North, new Vector2(8f, 14f), 0.065f),
            new("South Lodge", Settlements.South, new Vector2(10f, 13f), 0.065f),
            new("Slate Hollow", new Vector2(ValleyTerrain.CaveX, ValleyTerrain.CaveMouthZ),
                new Vector2(0f, 15f), 0f),
            new("High Pass", new Vector2(-16f, -1745f), new Vector2(-21f, 130f), .31f),
            new("Sea", new Vector2(216f, ValleyTerrain.Coast(216f)),
                new Vector2(-12f, -17f), -.08f)
        ];
        private readonly ValleyTerrain _terrain = new();
        private readonly ValleyPlants _plants = new();
        private Walker _walker = null!;
        private ValleyWildlife _wildlife = null!;
        private Label _location = null!;
        private Control _hud = null!;
        private CenterContainer _rest = null!;
        private ValleyMap _map = null!;
        private bool _showHud = true;

        public override void _Ready()
        {
            BuildLight();
            var ground = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/Ground.gdshader") };
            var stone = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/Stone.gdshader") };
            var slate = GD.Load<Texture2D>("res://Assets/Slate.png");
            ground.SetShaderParameter("meadow_albedo", GD.Load<Texture2D>("res://Assets/Meadow.png"));
            ground.SetShaderParameter("slate_albedo", slate);
            stone.SetShaderParameter("slate_albedo", slate);
            var landmarks = new ValleyLandmarks();

            _terrain.Build(AddGroup("ValleyTerrain"), ground);
            landmarks.Build(AddGroup("Landmarks"), _terrain, stone, _plants.MakeRock(stone));
            _plants.Build(AddGroup("Vegetation"), _terrain, stone);
            _wildlife = new ValleyWildlife(_terrain);
            _wildlife.Build(AddGroup("Wildlife"), _plants.Perches);

            Vector2 spawn = ValleyTerrain.Spawn;
            _walker = new Walker
            {
                Name = "Walker",
                Position = new Vector3(spawn.X, _terrain.Height(spawn.X, spawn.Y) + 0.45f, spawn.Y)
            };
            AddChild(_walker);
            BuildHud();
            GD.Print($"Mosswater Vale initialized: {ValleyTerrain.HalfSize * 2} m per side.");
        }

        public override void _ExitTree()
        {
            _wildlife?.Dispose();
            // 在引擎关闭脚本绑定前，等待场景生成时临时资源的终结器退出。
            System.GC.Collect();
            System.GC.WaitForPendingFinalizers();
        }

        public override void _PhysicsProcess(double delta)
        {
            _plants.UpdateTreeCollisions(this, _walker.GlobalPosition);
        }

        public override void _Process(double delta)
        {
            if (_walker == null)
            {
                return;
            }

            Vector3 position = _walker.GlobalPosition;
            _wildlife.Advance(_walker, (float)delta);
            var here = new Vector2(position.X, position.Z);
            Stop nearest = Stops[0];
            foreach (Stop stop in Stops)
            {
                if (here.DistanceSquaredTo(stop.Target) < here.DistanceSquaredTo(nearest.Target))
                {
                    nearest = stop;
                }
            }
            Vector2 offset = nearest.Target - here;
            float distance = offset.Length();
            string label = distance <= 18f
                ? nearest.Name
                : $"{nearest.Name}   {distance:0} m";
            _location.Text = $"{Bearing(_walker.Heading)}   •   {label}";
            _map.UpdatePlayer(position, _walker.Heading);
            _hud.Visible = _showHud && !_map.Expanded;
            _map.Visible = _map.Expanded || _showHud;
            _rest.Visible = Input.MouseMode == Input.MouseModeEnum.Visible && _hud.Visible;
        }

        public override void _Input(InputEvent inputEvent)
        {
            if (_map == null)
            {
                return;
            }
            if (inputEvent is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.M })
            {
                _map.ToggleOverview();
                GetViewport().SetInputAsHandled();
                return;
            }
            if (!_map.Expanded)
            {
                return;
            }

            // 地图独占鼠标，滚轮和拖动不会同时改变第三人称镜头。
            if (inputEvent is InputEventKey { Pressed: true, Echo: false } key
                && (key.PhysicalKeycode is Key.V or Key.R
                    || key.PhysicalKeycode is >= Key.Key1 and <= Key.Key8))
            {
                _map.ToggleOverview();
                return;
            }
            int destination = _map.HandleInput(inputEvent);
            if (destination >= 0)
            {
                _map.ToggleOverview();
                if (destination < Stops.Length)
                {
                    TravelTo(destination);
                }
                else
                {
                    int page = destination - Stops.Length;
                    _wildlife.VisitPage(_walker, page);
                    _map.SelectObservation(page);
                }
            }
            GetViewport().SetInputAsHandled();
        }

        private void TravelTo(int destination)
        {
            Stop stop = Stops[destination];
            _map.ClearObservation();
            Vector2 at = stop.Target + stop.Offset;
            float height = _terrain.Height(at.X, at.Y);
            _walker.Travel(new Vector3(at.X, height + 0.35f, at.Y), -stop.Offset, stop.Pitch);
        }

        public override void _UnhandledInput(InputEvent inputEvent)
        {
            if (inputEvent is not InputEventKey { Pressed: true, Echo: false } key)
            {
                return;
            }

            int destination = (int)key.PhysicalKeycode - (int)Key.Key1;
            if (destination >= 0 && destination < Stops.Length)
            {
                TravelTo(destination);
                return;
            }

            switch (key.PhysicalKeycode)
            {
                case Key.V:
                    _wildlife.Visit(_walker, key.ShiftPressed ? -1 : 1);
                    _map.SelectObservation(_wildlife.CurrentPage);
                    break;
                case Key.R:
                    _map.ClearObservation();
                    break;
                case Key.F1:
                    _showHud = !_showHud;
                    break;
            }
        }

        private void BuildLight()
        {
            var sky = new ShaderMaterial
            {
                Shader = GD.Load<Shader>("res://Shaders/ValleySky.gdshader")
            };
            var environment = new Environment
            {
                BackgroundMode = Environment.BGMode.Sky,
                Sky = new Sky { SkyMaterial = sky },
                AmbientLightSource = Environment.AmbientSource.Color,
                AmbientLightColor = new Color("b4c6ce"),
                AmbientLightEnergy = 0.44f,
                FogEnabled = true,
                FogLightColor = new Color("a1b5bf"),
                FogDensity = 0.00083f,
                FogSunScatter = 0.12f,
                FogSkyAffect = 0.16f
            };

            AddChild(new WorldEnvironment { Environment = environment });
            AddChild(new DirectionalLight3D
            {
                Name = "MorningSun",
                RotationDegrees = new Vector3(-39f, -52f, 0f),
                LightColor = new Color("fff0d8"),
                LightEnergy = 1.04f,
                ShadowEnabled = true,
                DirectionalShadowMaxDistance = 180f
            });
        }

        private Node3D AddGroup(string name)
        {
            var group = new Node3D { Name = name };
            AddChild(group);
            return group;
        }

        private void BuildHud()
        {
            var canvas = new CanvasLayer();
            AddChild(canvas);
            _hud = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
            canvas.AddChild(_hud);
            _hud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _map = new ValleyMap();
            canvas.AddChild(_map);
            _map.Initialize(_terrain, _wildlife);

            var top = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            top.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopLeft);
            top.OffsetLeft = 30f;
            top.OffsetTop = 22f;
            _hud.AddChild(top);
            _location = MakeLabel("", 15, new Color("f4f0da"));
            top.AddChild(_location);

            var bottom = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            bottom.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomLeft);
            bottom.OffsetLeft = 28f;
            bottom.OffsetTop = -62f;
            bottom.OffsetBottom = -19f;
            _hud.AddChild(bottom);
            var panel = new StyleBoxFlat
            {
                BgColor = new Color(0.055f, 0.084f, 0.073f, 0.77f),
                ContentMarginLeft = 14f,
                ContentMarginRight = 14f,
                ContentMarginTop = 7f,
                ContentMarginBottom = 7f,
                CornerRadiusTopLeft = 5,
                CornerRadiusTopRight = 5,
                CornerRadiusBottomLeft = 5,
                CornerRadiusBottomRight = 5
            };
            bottom.AddThemeStyleboxOverride("panel", panel);
            bottom.AddChild(MakeLabel(
                "WASD  Move    Ctrl  Walk    Shift  Sprint    Space  Jump    Q / E  Moves    "
                    + "C  View    V  Wildlife    M  Map    F1  HUD    Esc  Cursor",
                14, new Color("eef1e0")));

            _rest = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            _rest.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _hud.AddChild(_rest);
            _rest.AddChild(MakeLabel("Click to return to the valley", 24, new Color("ffffeb")));
        }

        private static Label MakeLabel(string text, int size, Color color)
        {
            var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
            label.AddThemeColorOverride("font_color", color);
            label.AddThemeColorOverride("font_outline_color", new Color(0.05f, 0.08f, 0.08f, 0.91f));
            label.AddThemeConstantOverride("outline_size", 4);
            label.AddThemeFontSizeOverride("font_size", size);
            return label;
        }

        private static string Bearing(float degrees)
        {
            int sector = (int)Mathf.PosMod(Mathf.Round(degrees / 45f), 8f);
            return Compass[sector];
        }
    }
}
