using Godot;

namespace Mosswater
{
    public partial class Valley : Node3D
    {
        private static readonly string[] Compass = ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];
        private readonly ValleyTerrain _terrain = new();
        private Walker _walker = null!;
        private Label _location = null!;
        private Control _hud = null!;
        private CenterContainer _rest = null!;
        private ValleyMap _map = null!;

        public override void _Ready()
        {
            BuildLight();
            var ground = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/Ground.gdshader") };
            var stone = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/Stone.gdshader") };
            var slate = GD.Load<Texture2D>("res://Assets/Slate.png");
            ground.SetShaderParameter("meadow_albedo", GD.Load<Texture2D>("res://Assets/Meadow.png"));
            ground.SetShaderParameter("slate_albedo", slate);
            stone.SetShaderParameter("slate_albedo", slate);
            var plants = new ValleyPlants();
            var landmarks = new ValleyLandmarks();

            _terrain.Build(AddGroup("ValleyTerrain"), ground);
            landmarks.Build(AddGroup("Landmarks"), _terrain, stone, plants.MakeRock(stone));
            plants.Build(AddGroup("Vegetation"), _terrain, stone);

            Vector2 spawn = ValleyTerrain.Spawn;
            _walker = new Walker
            {
                Name = "Walker",
                Position = new Vector3(spawn.X, _terrain.Height(spawn.X, spawn.Y) + 0.45f, spawn.Y)
            };
            AddChild(_walker);
            BuildHud();
            GD.Print("Mosswater Vale initialized: 2000 x 2000 m; bridge and cave ready.");
        }

        public override void _Process(double delta)
        {
            if (_walker == null)
            {
                return;
            }

            Vector3 position = _walker.GlobalPosition;
            var caveOffset = new Vector2(ValleyTerrain.CaveX - position.X,
                ValleyTerrain.CaveMouthZ - position.Z);
            float distance = caveOffset.Length();
            float caveBearing = Mathf.RadToDeg(Mathf.Atan2(caveOffset.X, -caveOffset.Y));
            string label = distance <= 10f
                ? "Slate Hollow"
                : $"Slate Hollow  /  {Bearing(caveBearing)}  {distance:0} m";
            _location.Text = $"{Bearing(_walker.Heading)}   •   {label}";
            _map.UpdatePlayer(position, _walker.Heading);
            _rest.Visible = Input.MouseMode == Input.MouseModeEnum.Visible && _hud.Visible;
        }

        public override void _UnhandledInput(InputEvent inputEvent)
        {
            if (inputEvent is not InputEventKey { Pressed: true, Echo: false } key)
            {
                return;
            }

            switch (key.PhysicalKeycode)
            {
                case Key.F1:
                    _hud.Visible = !_hud.Visible;
                    break;
                case Key.M:
                    _map.ToggleOverview();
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
            _hud.AddChild(_map);
            _map.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
            _map.OffsetLeft = -252f;
            _map.OffsetRight = -20f;
            _map.OffsetTop = 21f;
            _map.OffsetBottom = 291f;
            _map.Initialize(_terrain);

            var top = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            top.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopLeft);
            top.OffsetLeft = 30f;
            top.OffsetTop = 22f;
            _hud.AddChild(top);
            var labels = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            labels.AddThemeConstantOverride("separation", 2);
            top.AddChild(labels);
            labels.AddChild(MakeLabel("MOSSWATER VALE", 25, new Color("ffffeb")));
            _location = MakeLabel("", 16, new Color("e3e9d4"));
            labels.AddChild(_location);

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
                "WASD  Walk     Shift  Sprint     Space  Jump     R  Return     F1  HUD     Esc  Cursor",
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
