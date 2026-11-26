using Godot;

namespace Mosswater
{
    public partial class Walker : CharacterBody3D
    {
        private const float MouseSensitivity = 0.00225f;
        private readonly Camera3D _camera = new();
        private Vector3 _spawn;
        private float _yaw = -0.51f;
        private float _pitch = -0.025f;
        private bool _jumpRequested;

        public float Heading => -Mathf.RadToDeg(_yaw);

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

            _camera.Position = new Vector3(0f, 1.57f, 0f);
            _camera.Fov = 77f;
            _camera.Near = 0.065f;
            _camera.Far = 2400f;
            AddChild(_camera);
            _camera.MakeCurrent();
            ApplyLook();

            if (DisplayServer.GetName() != "headless")
            {
                Input.MouseMode = Input.MouseModeEnum.Captured;
            }
        }

        public override void _UnhandledInput(InputEvent inputEvent)
        {
            if (inputEvent is InputEventMouseButton button && button.Pressed
                && button.ButtonIndex == MouseButton.Left)
            {
                Input.MouseMode = Input.MouseModeEnum.Captured;
            }

            if (inputEvent is InputEventMouseMotion motion
                && Input.MouseMode == Input.MouseModeEnum.Captured)
            {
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
                    case Key.R:
                        ResetPosition();
                        break;
                }
            }
        }

        public override void _PhysicsProcess(double delta)
        {
            float step = (float)delta;
            var direction = Vector2.Zero;
            if (Input.MouseMode == Input.MouseModeEnum.Captured)
            {
                direction = new Vector2(
                    Axis(Key.D, Key.A, Key.Right, Key.Left),
                    Axis(Key.S, Key.W, Key.Down, Key.Up)).LimitLength();
            }

            float speed = Input.IsPhysicalKeyPressed(Key.Shift) ? 10.5f : 5.2f;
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

            Velocity = velocity;
            MoveAndSlide();

            const float boundary = ValleyTerrain.HalfSize - 1f;
            Vector3 position = GlobalPosition;
            GlobalPosition = new Vector3(
                Mathf.Clamp(position.X, -boundary, boundary),
                position.Y,
                Mathf.Clamp(position.Z, -boundary, boundary));
            if (position.Y < -35f)
            {
                ResetPosition();
            }
        }

        private void ApplyLook()
        {
            Rotation = new Vector3(0f, _yaw, 0f);
            _camera.Rotation = new Vector3(_pitch, 0f, 0f);
        }

        private void ResetPosition()
        {
            GlobalPosition = _spawn;
            Velocity = Vector3.Zero;
            _yaw = -0.51f;
            _pitch = -0.025f;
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
