using Godot;

namespace Mosswater
{
    public partial class Walker : CharacterBody3D
    {
        private const float MouseSensitivity = 0.00225f;
        private readonly SpringArm3D _boom = new();
        private readonly Camera3D _camera = new();
        private PlayerAvatar _hero = null!;
        private Vector3 _spawn;
        private float _yaw = -0.51f;
        private float _pitch = -0.16f;
        private float _distance = 3.65f;
        private bool _firstPerson;
        private bool _wildlifeView;
        private float _wildlifeHeight;
        private float _wildlifeFov;
        private bool _trackSubject;
        private bool _observing;
        private bool _jumpRequested;

        public float Heading => -Mathf.RadToDeg(_yaw);
        internal bool TrackingWildlife => _wildlifeView && _trackSubject;

        public override void _Ready()
        {
            _spawn = GlobalPosition;
            FloorMaxAngle = Mathf.DegToRad(55f);
            FloorSnapLength = 0.55f;

            var collision = new CollisionShape3D
            {
                Position = new Vector3(0f, 0.86f, 0f),
                Shape = new CapsuleShape3D { Radius = 0.37f, Height = 1.72f }
            };
            AddChild(collision);

            _hero = new PlayerAvatar(this);
            _hero.Reset(_yaw);
            _boom.Name = "Orbit";
            _boom.Shape = new SphereShape3D { Radius = 0.21f };
            _boom.CollisionMask = CollisionMask | ValleyPlants.CanopyLayer;
            _boom.AddExcludedObject(GetRid());
            AddChild(_boom);
            _camera.Fov = 59f;
            _camera.Near = 0.065f;
            _camera.Far = 2400f;
            _boom.AddChild(_camera);
            _camera.MakeCurrent();
            ApplyLook();

            if (DisplayServer.GetName() != "headless")
            {
                Input.MouseMode = Input.MouseModeEnum.Captured;
            }
        }

        public override void _UnhandledInput(InputEvent inputEvent)
        {
            if (inputEvent is InputEventMouseButton button && button.Pressed)
            {
                if (button.ButtonIndex == MouseButton.Left)
                {
                    Input.MouseMode = Input.MouseModeEnum.Captured;
                }
                else if (Input.MouseMode == Input.MouseModeEnum.Captured
                    && button.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
                {
                    float change = button.ButtonIndex == MouseButton.WheelUp ? -0.3f : 0.3f;
                    _distance = Mathf.Clamp(_distance + change, 1.15f, 6f);
                    ApplyLook();
                }
            }

            if (inputEvent is InputEventMouseMotion motion
                && Input.MouseMode == Input.MouseModeEnum.Captured)
            {
                if (motion.Relative.LengthSquared() > 1f)
                {
                    _trackSubject = false;
                }
                _yaw -= motion.Relative.X * MouseSensitivity;
                _pitch = Mathf.Clamp(_pitch - motion.Relative.Y * MouseSensitivity, -1.47f, 1.47f);
                ApplyLook();
            }

            if (inputEvent is InputEventKey key && key.Pressed && !key.Echo)
            {
                switch (key.PhysicalKeycode)
                {
                    case Key.Escape:
                        Input.MouseMode = Input.MouseModeEnum.Visible;
                        break;
                    case Key.Space:
                        _jumpRequested = Input.MouseMode == Input.MouseModeEnum.Captured;
                        break;
                    case Key.C:
                        _firstPerson = !(_firstPerson || _wildlifeView);
                        _wildlifeView = false;
                        ApplyLook();
                        break;
                    case Key.Q:
                    case Key.E:
                        if (Input.MouseMode == Input.MouseModeEnum.Captured && IsOnFloor()
                            && Velocity.LengthSquared() < 0.02f)
                        {
                            _wildlifeView = false;
                            _hero.Perform(key.PhysicalKeycode == Key.E);
                        }
                        break;
                    case Key.R:
                        ResetPosition();
                        break;
                }
            }
        }

        public override void _PhysicsProcess(double delta)
        {
            float step = (float)delta;
            _observing = Input.MouseMode == Input.MouseModeEnum.Captured
                && Input.IsMouseButtonPressed(MouseButton.Right);
            var direction = Vector2.Zero;
            if (Input.MouseMode == Input.MouseModeEnum.Captured)
            {
                direction = new Vector2(
                    Axis(Key.D, Key.A, Key.Right, Key.Left),
                    Axis(Key.S, Key.W, Key.Down, Key.Up)).LimitLength();
            }

            float speed = Input.IsPhysicalKeyPressed(Key.Shift) ? 10.5f : 5.2f;
            if (Input.IsPhysicalKeyPressed(Key.Ctrl))
            {
                speed = 1.65f;
            }
            if (direction != Vector2.Zero || _jumpRequested)
            {
                _wildlifeView = false;
            }
            Vector3 move = Transform.Basis * new Vector3(direction.X, 0f, direction.Y) * speed;
            Vector3 velocity = Velocity;
            float acceleration = IsOnFloor() ? 31f : 10f;
            velocity.X = Mathf.MoveToward(velocity.X, move.X, acceleration * step);
            velocity.Z = Mathf.MoveToward(velocity.Z, move.Z, acceleration * step);
            velocity.Y = IsOnFloor() ? 0f : velocity.Y - 19.6f * step;
            if (_jumpRequested && IsOnFloor())
            {
                velocity.Y = 5.5f;
            }
            _jumpRequested = false;

            Vector3 previous = GlobalPosition;
            Velocity = velocity;
            MoveAndSlide();

            const float boundary = ValleyTerrain.HalfSize - 1f;
            Vector3 position = GlobalPosition;
            GlobalPosition = new Vector3(
                Mathf.Clamp(position.X, -boundary, boundary),
                position.Y,
                Mathf.Clamp(position.Z, -boundary, boundary));
            if (position.Y < -140f)
            {
                ResetPosition();
                return;
            }

            _hero.Advance(step, (GlobalPosition - previous) / step, IsOnFloor());
            ApplyLook();
            float fov = _wildlifeView ? _wildlifeFov : _firstPerson ? 77f : 59f;
            _camera.Fov = Mathf.MoveToward(_camera.Fov, _observing ? 32f : fov, step * 220f);
        }

        private void ApplyLook()
        {
            Rotation = new Vector3(0f, _yaw, 0f);
            bool close = _firstPerson || _wildlifeView || _observing;
            float height = _wildlifeView ? _wildlifeHeight : close ? 1.57f : 1.33f;
            _boom.Position = new Vector3(0f, height, 0f);
            _boom.Rotation = new Vector3(_pitch, 0f, 0f);
            _boom.Margin = close ? 0f : 0.06f;
            _boom.SpringLength = close ? 0.001f : _distance;
            _hero.SetView(_yaw, !close && _boom.GetHitLength() > 0.82f);
        }

        internal void TrackWildlife(Vector3 target)
        {
            if (!_wildlifeView || !_trackSubject)
            {
                return;
            }
            Vector3 look = target - GlobalPosition - Vector3.Up * _wildlifeHeight;
            _yaw = Mathf.Atan2(-look.X, -look.Z);
            _pitch = Mathf.Atan2(look.Y, new Vector2(look.X, look.Z).Length());
            ApplyLook();
        }

        public void Travel(Vector3 destination, Vector2 facing, float pitch, bool wildlife = false,
            float eyeHeight = 1.57f, float fov = 77f)
        {
            GlobalPosition = destination;
            Velocity = Vector3.Zero;
            _jumpRequested = false;
            _yaw = Mathf.Atan2(-facing.X, -facing.Y);
            _wildlifeView = wildlife;
            _trackSubject = wildlife;
            _wildlifeHeight = eyeHeight;
            _wildlifeFov = fov;
            if (wildlife)
            {
                _camera.Fov = fov;
            }
            _pitch = wildlife || _firstPerson ? pitch : pitch - 0.13f;
            _hero.Reset(_yaw);
            ApplyLook();
        }

        private void ResetPosition()
        {
            GlobalPosition = _spawn;
            Velocity = Vector3.Zero;
            _jumpRequested = false;
            _yaw = -0.51f;
            _wildlifeView = false;
            _pitch = _firstPerson ? -0.025f : -0.16f;
            _hero.Reset(_yaw);
            ApplyLook();
        }

        private static float Axis(Key positive, Key negative, Key alternatePositive, Key alternateNegative)
        {
            bool rising = Input.IsPhysicalKeyPressed(positive) || Input.IsPhysicalKeyPressed(alternatePositive);
            bool falling = Input.IsPhysicalKeyPressed(negative) || Input.IsPhysicalKeyPressed(alternateNegative);
            return (rising ? 1f : 0f) - (falling ? 1f : 0f);
        }
    }
}
