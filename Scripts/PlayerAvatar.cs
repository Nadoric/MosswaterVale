using Godot;
using System.Collections.Generic;

namespace Mosswater
{
    internal sealed class PlayerAvatar
    {
        private const string ScenePath =
            "res://Model/alina_ip_realistic_asian_woman_animated.glb";
        private const string MotionsPath = "res://Model/AlinaMotions.res";
        private const string Idle = "5359960820992_TempMotion";
        private const float ModelScale = 0.5f;
        private readonly Node3D _model;
        private readonly Skeleton3D _rig;
        private readonly AnimationPlayer _clips;
        private readonly OmniLight3D _fill = new();
        private readonly Vector3 _sunDirection;
        private readonly Dictionary<string, int> _indices = new();
        private readonly Basis[] _parentFrames;
        private readonly List<(int Bone, Quaternion Rotation)> _rotations = new();
        private readonly List<(int Bone, Vector3 Position)> _positions = new();
        private readonly float _thigh;
        private readonly float _shin;
        private readonly float _metersPerUnit;
        private float _heading;
        private float _phase;
        private float _stride;
        private float _run;
        private float _air;
        private float _landing;
        private float _dropSpeed;
        private bool _performing;

        public PlayerAvatar(Node3D parent)
        {
            _model = GD.Load<PackedScene>(ScenePath).Instantiate<Node3D>();
            _model.Name = "Alina";
            _model.Scale = Vector3.One * ModelScale;
            parent.AddChild(_model);
            _sunDirection = parent.GetNode<DirectionalLight3D>("../MorningSun").GlobalBasis.Z;
            RemoveShoes();
            AdaptLighting();
            _rig = (Skeleton3D)_model.FindChildren("*", "Skeleton3D", true, false)[0];
            _clips = _model.GetNode<AnimationPlayer>("AnimationPlayer");
            _clips.AddAnimationLibrary("Game", GD.Load<AnimationLibrary>(MotionsPath));
            _clips.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
            _clips.GetAnimation(Idle).LoopMode = Animation.LoopModeEnum.Linear;

            // 行走姿势的肩臂已经自然下垂，旋转轴以该姿势的父骨骼为准。
            _clips.Play("Game/Move");
            _clips.Advance(0);
            _metersPerUnit = _rig.GlobalBasis.X.Length();
            _parentFrames = new Basis[_rig.GetBoneCount()];
            for (int i = 0; i < _parentFrames.Length; i++)
            {
                string name = _rig.GetBoneName(i);
                if (!name.StartsWith("CC_Base_"))
                {
                    continue;
                }

                _indices.Add(name["CC_Base_".Length..name.LastIndexOf('_')], i);
                int parentIndex = _rig.GetBoneParent(i);
                _parentFrames[i] = _rig.GetBoneGlobalPose(parentIndex).Basis.Inverse();
            }

            _thigh = _rig.GetBoneRest(_indices["L_Calf"]).Origin.Length() * _metersPerUnit;
            _shin = _rig.GetBoneRest(_indices["L_Foot"]).Origin.Length() * _metersPerUnit;
        }

        private void RemoveShoes()
        {
            foreach (Node node in _model.FindChildren("*", "MeshInstance3D", true, false))
            {
                var part = (MeshInstance3D)node;
                string material = part.GetActiveMaterial(0).ResourceName;
                if (material == "Canvas_shoes")
                {
                    part.Free();
                }
                else if (material == "Std_Skin_Leg")
                {
                    // 按原模型脚底的高度补偿鞋底厚度，只下移显示模型。
                    float sole = part.Mesh.GetAabb().Position.Y * part.GlobalBasis.Y.Length();
                    _model.Position = Vector3.Down * sole;
                }
            }
        }

        private void AdaptLighting()
        {
            // 只调整角色实例的材质，不修改 GLB 和原始贴图。
            const uint characterLayer = 1u << 1;
            foreach (Node node in _model.FindChildren("*", "MeshInstance3D", true, false))
            {
                var part = (MeshInstance3D)node;
                part.Layers = characterLayer;
                for (int i = 0; i < part.Mesh.GetSurfaceCount(); i++)
                {
                    if (part.GetActiveMaterial(i) is not StandardMaterial3D material)
                    {
                        continue;
                    }

                    var local = (StandardMaterial3D)material.Duplicate();
                    float exposure = material.ResourceName.StartsWith("Std_Skin") ? 0.84f : 0.9f;
                    local.AlbedoColor *= new Color(exposure, exposure, exposure);
                    if (material.ResourceName == "Hair_Transparency")
                    {
                        // 刘海使用连续透明度，避免逆光下露出锯齿状空隙。
                        local.Metallic = 0f;
                        local.MetallicSpecular = 0.12f;
                        local.Roughness = 0.72f;
                        local.AlbedoColor = new Color(0.46f, 0.44f, 0.43f);
                    }
                    else if (material.ResourceName.EndsWith("_Transparency"))
                    {
                        // 发片保留原有纹理细节，压低逆光时过亮的边缘反射。
                        local.MetallicSpecular = 0.15f;
                        local.Roughness = 0.64f;
                        local.Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor;
                        local.AlphaScissorThreshold = 0.22f;
                        local.AlphaAntialiasingMode = BaseMaterial3D.AlphaAntiAliasing.AlphaToCoverage;
                        local.AlphaAntialiasingEdge = 0.13f;
                    }
                    else if (material.ResourceName == "Camisole")
                    {
                        // 保留衣物轮廓，减少大幅动作时简化网格与身体相交。
                        part.LodBias = 4f;
                        local.Metallic = 0f;
                        local.MetallicSpecular = 0.18f;
                        local.AlbedoColor = new Color(0.69f, 0.78f, 0.86f);
                        local.Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor;
                        local.AlphaScissorThreshold = 0.25f;
                    }
                    else if (material.ResourceName == "Std_Eyelash")
                    {
                        local.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
                        local.Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor;
                        local.AlphaScissorThreshold = 0.32f;
                    }
                    part.SetSurfaceOverrideMaterial(i, local);
                }
            }

            _fill.Name = "FaceFill";
            _fill.Position = new Vector3(0.36f, 1.81f, 0.96f) / ModelScale;
            _fill.LightCullMask = characterLayer;
            _fill.LightColor = new Color("ffe5d3");
            _fill.OmniRange = 2.1f;
            _model.AddChild(_fill);
        }

        public void Reset(float yaw)
        {
            RestorePose();
            _performing = false;
            _heading = yaw + Mathf.Pi;
            _phase = 0f;
            _stride = 0f;
            _run = 0f;
            _air = 0f;
            _landing = 0f;
            _dropSpeed = 0f;
            _clips.Play(Idle, 0);
            _clips.Seek(0, true);
            SetView(yaw, true);
        }

        public void SetView(float yaw, bool visible)
        {
            // 模型正面朝 +Z。环绕时只转镜头，角色保留上次行进方向。
            _model.Rotation = new Vector3(0f, _heading - yaw, 0f);
            _model.Visible = visible;
            float sunlight = _model.GlobalBasis.Z.Normalized().Dot(_sunDirection);
            _fill.LightEnergy = 0.83f * (1f - Mathf.SmoothStep(-0.52f, 0.65f, sunlight));
        }

        public void Perform(bool sweep)
        {
            if (_performing)
            {
                return;
            }

            RestorePose();
            _performing = true;
            _clips.Play(sweep ? "Game/Sweep" : "Game/PalmStrike", 0.18);
        }

        public void Advance(float dt, Vector3 velocity, bool grounded)
        {
            RestorePose();
            Vector2 planar = new(velocity.X, velocity.Z);
            float speed = planar.Length();
            bool moving = !grounded || speed > 0.1f;
            if (_performing && (moving || !_clips.IsPlaying()))
            {
                _performing = false;
            }

            if (!_performing)
            {
                string next = moving || _air > 0f || _landing > 0f ? "Game/Move" : Idle;
                if (_clips.CurrentAnimation != next)
                {
                    _clips.Play(next, 0.18);
                }
            }

            _clips.Advance(dt);
            if (_performing)
            {
                return;
            }

            if (speed > 0.1f)
            {
                float target = Mathf.Atan2(planar.X, planar.Y);
                _heading = Mathf.LerpAngle(_heading, target, 1f - Mathf.Exp(-19f * dt));
            }

            if (grounded && _dropSpeed > 2f)
            {
                _landing = Mathf.Min(_dropSpeed / 6f, 1f);
            }
            _dropSpeed = grounded ? 0f : -velocity.Y;
            _landing = Mathf.MoveToward(_landing, 0f, dt * 4.6f);
            _air = Mathf.MoveToward(_air, grounded ? 0f : 1f, dt * 8f);
            _stride = Mathf.MoveToward(_stride, Mathf.Clamp(speed / 1.65f, 0f, 1f), dt * 7f);
            _run = Mathf.MoveToward(_run, Mathf.SmoothStep(1.65f, 5.2f, speed), dt * 6f);

            if (_stride + _air + _landing < 0.001f)
            {
                _phase = 0f;
                return;
            }

            float cycles = Mathf.Min(speed / (1.52f + 1.46f * _run), 2.12f);
            _phase = Mathf.PosMod(_phase + dt * Mathf.Tau * cycles * (1f - _air), Mathf.Tau);
            float gait = _stride * (1f - _air);
            float swing = Mathf.Cos(_phase) * gait;
            float lean = _run * gait * 0.15f + _air * 0.12f + _landing * 0.18f;
            float crouch = (0.016f + _run * 0.028f) * gait
                + swing * swing * (0.048f + _run * 0.047f) + _landing * 0.085f;
            Shift(_indices["Hip"], new Vector3(0.016f * Mathf.Sin(_phase) * gait, -crouch, 0f));
            Turn("Waist", Vector3.Right, lean);
            Turn("Spine02", Vector3.Up, swing * (0.08f + 0.1f * _run));
            Turn("NeckTwist01", Vector3.Right, -lean * 0.7f);
            Turn("Head", Vector3.Up, -swing * 0.08f);

            PoseSide("L_", 1f, gait, crouch);
            PoseSide("R_", -1f, gait, crouch);
        }

        private void PoseSide(string side, float sign, float gait, float crouch)
        {
            float swing = sign * Mathf.Cos(_phase) * gait;
            float lift = Mathf.Max(0f, -sign * Mathf.Sin(_phase)) * gait;
            float reach = swing * (0.285f + _run * 0.13f) - lift * 0.075f
                + _air * (sign * 0.16f - 0.09f);
            float liftHeight = 0.075f + _run * 0.11f;
            float rise = lift * liftHeight * (1f - 0.72f * Mathf.SmoothStep(0f, 0.28f, reach))
                + _air * (0.15f + sign * 0.025f);

            // 按骨架实测腿长解算膝盖，支撑脚抵消骨盆的上下移动。
            float height = _thigh + _shin - crouch - rise;
            float distance = Mathf.Min(Mathf.Sqrt(height * height + reach * reach), _thigh + _shin);
            float bend = Mathf.Acos(Mathf.Clamp(
                (distance * distance - _thigh * _thigh - _shin * _shin) / (2f * _thigh * _shin),
                -1f, 1f));
            float forward = Mathf.Atan2(reach, height)
                + Mathf.Atan2(_shin * Mathf.Sin(bend), _thigh + _shin * Mathf.Cos(bend));
            Turn(side + "Thigh", Vector3.Right, -forward);
            Turn(side + "Calf", Vector3.Right, bend);
            Turn(side + "Foot", Vector3.Right, forward - bend + 0.38f * lift + 0.35f * _air);

            float arm = swing * (0.27f + _run * 0.36f) + _run * gait * 0.2f;
            Turn(side + "Upperarm", Vector3.Right, arm + sign * _air * 0.35f);
            Turn(side + "Upperarm", Vector3.Back, sign * (0.13f * gait + 0.58f * _air));
            Turn(side + "Forearm", Vector3.Right, -gait * (0.09f + 0.68f * _run));
        }

        // 每帧从原动画取样后叠加步态，避免未打关键帧的骨骼累积偏移。
        private void RestorePose()
        {
            for (int i = _rotations.Count - 1; i >= 0; i--)
            {
                var (bone, rotation) = _rotations[i];
                _rig.SetBonePoseRotation(bone, rotation);
            }
            _rotations.Clear();

            foreach (var (bone, position) in _positions)
            {
                _rig.SetBonePosePosition(bone, position);
            }
            _positions.Clear();
        }

        private void Shift(int bone, Vector3 offset)
        {
            Vector3 position = _rig.GetBonePosePosition(bone);
            _positions.Add((bone, position));
            _rig.SetBonePosePosition(bone, position + _parentFrames[bone] * offset / _metersPerUnit);
        }

        private void Turn(string name, Vector3 axis, float angle)
        {
            int bone = _indices[name];
            Quaternion rotation = _rig.GetBonePoseRotation(bone);
            _rotations.Add((bone, rotation));
            var turn = new Quaternion((_parentFrames[bone] * axis).Normalized(), angle);
            _rig.SetBonePoseRotation(bone, turn * rotation);
        }
    }
}
