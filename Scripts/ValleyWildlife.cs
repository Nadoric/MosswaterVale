using System.Collections.Generic;
using Godot;

namespace Mosswater
{
    internal sealed class ValleyWildlife : System.IDisposable
    {
        private static readonly Vector2[] Meadows =
        [
            new(-62f, 22f), new(-88f, -23f), new(-125f, -58f), new(88f, 790f),
            new(-92f, -600f), new(79f, -1400f), new(106f, 725f), new(75f, -160f),
            new(-106f, 885f), new(-87f, 93f), new(-48f, 49f)
        ];
        private static readonly string[] Names =
        [
            "Cattle", "Sheep", "Horses", "Lions", "Tigers", "Bears", "Giraffes", "Sika deer",
            "Leopards", "Foxes", "Rabbits", "Fish", "Shrimp", "Crabs", "Birds", "Fan shells",
            "Spiral shells", "Sloths", "Koalas", "Monkeys", "Giant pandas", "Red pandas",
            "Elephants", "Crocodiles", "Moles", "Dogs", "Cats"
        ];

        private static readonly Vector2[] Habitats =
        [
            new(67f, 98f), new(-111f, 144f), new(137f, -176f),
            new(-82f, -389f), new(109f, -512f), ValleyTerrain.ElephantPlain,
            new(ValleyTerrain.CreekX(385f) + ValleyTerrain.CreekWidth(385f) + 8f, 385f),
            new(-62f, -126f), new(-55f, -43f), new(-110f, -99f)
        ];

        private sealed class Colony
        {
            public required Species Kind;
            public required MultiMesh Mesh;
            public required Vector3[] Homes;
            public required float[] Seeds;
            public required Vector3 Center;
            public required float Range;
            public float Time;
        }

        private readonly List<Colony> _colonies = new();
        private readonly Colony?[] _guide = new Colony?[Names.Length];
        private readonly Mesh[] _models = new Mesh[Names.Length];
        private readonly RandomNumberGenerator _random = new() { Seed = 71537 };
        private readonly ValleyTerrain _land;
        private int _page = -1;
        private float _pending;

        public ValleyWildlife(ValleyTerrain terrain)
        {
            _land = terrain;
        }

        public void Dispose()
        {
            foreach (Colony group in _colonies)
            {
                group.Mesh.Dispose();
            }
            foreach (Mesh model in _models)
            {
                model?.Dispose();
            }
        }

        public static bool InMeadow(float x, float z)
        {
            if (Mathf.Abs(x) > 175f)
            {
                return false;
            }
            Vector2 point = new(x, z);
            foreach (Vector2 center in Habitats)
            {
                float radius = center == ValleyTerrain.ElephantPlain ? 17f : 11f;
                if (point.DistanceSquaredTo(center) < radius * radius)
                {
                    return true;
                }
            }
            foreach (Vector2 center in Meadows)
            {
                if (point.DistanceSquaredTo(center) < 17f * 17f)
                {
                    return true;
                }
            }
            return false;
        }

        public void Build(Node3D parent, List<Vector3> perches)
        {
            MammalModels.Load(_models);
            WildlifeModels.Load(_models);
            for (int i = (int)Species.Fish; i <= (int)Species.Whelk; i++)
            {
                Species kind = (Species)i;
                _models[i] = ValleyAnimals.Small(kind);
            }

            for (int i = 0; i < Meadows.Length; i++)
            {
                Vector2 center = Meadows[i];
                int count = i is 0 or 1 or 2 or 6 or 7 or 10 ? 5 : 2;
                var homes = new List<Vector3>();
                for (int j = 0; j < count; j++)
                {
                    Vector2 at = center + new Vector2((j % 3 - 1) * 4.9f, j / 3 * 5.6f);
                    homes.Add(new Vector3(at.X, _land.Height(at.X, at.Y), at.Y));
                }
                Add(parent, (Species)i, homes, 220f);
            }

            foreach (float z in new[] { 11f, -43f, 73f, -188f, -545f, 637f, -1350f, 1138f })
            {
                foreach (Species kind in new[] { Species.Fish, Species.Shrimp, Species.Crab })
                {
                    var homes = new List<Vector3>();
                    int count = kind == Species.Fish ? 20 : 9;
                    for (int j = 0; j < count; j++)
                    {
                        float row = z + _random.RandfRange(-2.9f, 2.9f);
                        float width = ValleyTerrain.CreekWidth(row);
                        float side = kind == Species.Fish ? -.22f : kind == Species.Crab ? -.68f : -.54f;
                        float x = ValleyTerrain.CreekX(row) + width * side + _random.RandfRange(-.54f, .54f);
                        homes.Add(new Vector3(x, ValleyTerrain.WaterY(row), row));
                    }
                    Add(parent, kind, homes, 55f);
                }
            }

            foreach (float lake in new[] { ValleyTerrain.BeachZ, ValleyTerrain.SouthZ })
            {
                for (int patch = -4; patch <= 4; patch++)
                {
                    foreach (Species kind in new[] { Species.Scallop, Species.Whelk })
                    {
                        var homes = new List<Vector3>();
                        for (int j = 0; j < 31; j++)
                        {
                            float z = lake + patch * 21f + _random.RandfRange(-5f, 5f) + 9f;
                            float x = ValleyTerrain.CreekX(z) - ValleyTerrain.CreekWidth(z)
                                - _random.RandfRange(4.8f, 11f);
                            homes.Add(new Vector3(x, _land.Height(x, z) + .009f, z));
                        }
                        Add(parent, kind, homes, 45f);
                    }
                }
            }

            perches.Sort((a, b) => a.DistanceSquaredTo(Vector3.Zero).CompareTo(b.DistanceSquaredTo(Vector3.Zero)));
            foreach (Vector3 perch in perches)
            {
                Add(parent, Species.Bird, new List<Vector3> { perch }, 65f);
            }

            AddHabitats(parent);
        }

        private void AddHabitats(Node3D parent)
        {
            var oak = new TreeMeshes().MakeBroadleaf(false, false);
            for (int i = 0; i < Habitats.Length; i++)
            {
                var kind = (Species)((int)Species.Sloth + i);
                Vector2 center = Habitats[i];
                var homes = new List<Vector3>();
                int count = kind is Species.Elephant or Species.Crocodile ? 2 : 3;
                for (int j = 0; j < count; j++)
                {
                    float separation = kind == Species.Elephant ? 8f : 4.6f;
                    Vector2 offset = j switch
                    {
                        1 => new Vector2(-separation, -separation),
                        2 => new Vector2(separation, -separation),
                        _ => Vector2.Zero
                    };
                    Vector2 p = center + offset;
                    Vector3 home = new(p.X, _land.Height(p.X, p.Y), p.Y);
                    if (kind <= Species.Monkey)
                    {
                        var tree = new MeshInstance3D
                        {
                            Mesh = oak,
                            Position = home,
                            VisibilityRangeEnd = 530f
                        };
                        parent.AddChild(tree);
                        var trunk = new StaticBody3D();
                        trunk.AddChild(new CollisionShape3D
                        {
                            Shape = new CylinderShape3D { Radius = .48f, Height = 4f },
                            Position = new Vector3(.21f, 1.85f, .07f)
                        });
                        tree.AddChild(trunk);
                        Vector3 branch = new Vector3(.28f, 1.85f, .10f).Lerp(ValleyPlants.Perch, .76f);
                        home += branch + Vector3.Up * (kind == Species.Sloth ? -.49f : .066f);
                    }
                    homes.Add(home);
                }
                Add(parent, kind, homes, kind == Species.Elephant ? 330f : 150f);
            }
        }

        private void Add(Node3D parent, Species kind, List<Vector3> homes, float range)
        {
            var mesh = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                UseCustomData = true,
                Mesh = _models[(int)kind],
                InstanceCount = homes.Count
            };
            var node = new MultiMeshInstance3D
            {
                Name = kind.ToString(),
                Multimesh = mesh,
                Position = homes[0],
                VisibilityRangeEnd = range
            };
            parent.AddChild(node);
            var group = new Colony
            {
                Kind = kind,
                Mesh = mesh,
                Homes = homes.ToArray(),
                Seeds = new float[homes.Count],
                Center = homes[0],
                Range = range
            };
            for (int i = 0; i < homes.Count; i++)
            {
                group.Seeds[i] = _random.RandfRange(.01f, .99f);
                Pose(group, i);
            }
            _colonies.Add(group);
            int index = (int)kind;
            if (_guide[index] == null || (kind is Species.Scallop or Species.Whelk
                && group.Center.DistanceSquaredTo(new Vector3(Settlements.Pier.X, 0f, Settlements.Pier.Y))
                < _guide[index]!.Center.DistanceSquaredTo(new Vector3(Settlements.Pier.X, 0f, Settlements.Pier.Y))))
            {
                _guide[index] = group;
            }
        }

        private void Pose(Colony group, int i)
        {
            Species kind = group.Kind;
            Vector3 p = group.Homes[i];
            float seed = group.Seeds[i];
            float t = group.Time;
            float angle = seed * Mathf.Tau;
            float move = 0f;
            float cycle = seed;
            float size = .85f + .29f * seed;
            bool perched = kind is >= Species.Sloth and <= Species.Monkey;
            if (perched)
            {
                size = 1f;
                angle = -.116f;
            }
            else if (kind <= Species.Rabbit || kind >= Species.Panda)
            {
                float speed = kind switch
                {
                    Species.Rabbit or Species.Mole => .84f,
                    Species.Elephant or Species.Crocodile => .14f,
                    Species.Dog or Species.Cat => .47f,
                    _ => .29f
                };
                float time = angle + speed * t;
                float phase = time + .94f * Mathf.Sin(time);
                float radius = kind switch
                {
                    Species.Elephant => 2.1f,
                    Species.Mole => .19f,
                    <= Species.Leopard or Species.Panda or Species.Dog => 1.56f,
                    _ => .78f
                };
                p.X += radius * Mathf.Cos(phase);
                p.Z += radius * Mathf.Sin(phase);
                angle = -phase - Mathf.Pi * .5f;
                move = .515f + .485f * Mathf.Cos(time);
                float stepLength = _models[(int)kind].GetAabb().Size.X * .336f * size;
                cycle = Mathf.PosMod(radius * phase / stepLength, 1f);
                p.Y = _land.Height(p.X, p.Z);
                if (kind == Species.Rabbit)
                {
                    p.Y += .092f * Mathf.Max(0f, Mathf.Sin(cycle * Mathf.Tau)) * move;
                }
            }
            else if (kind <= Species.Crab)
            {
                float phase = t * (kind == Species.Fish ? .73f : .24f) + angle;
                float distance = kind == Species.Fish ? 1.16f : .16f;
                p.X += distance * .41f * Mathf.Cos(phase);
                p.Z += distance * Mathf.Sin(phase);
                angle = Mathf.Atan2(-Mathf.Cos(phase), -.41f * Mathf.Sin(phase));
                if (kind == Species.Crab)
                {
                    angle += Mathf.Pi * .5f;
                }
                float bed = _land.Height(p.X, p.Z);
                float water = ValleyTerrain.WaterY(p.Z);
                p.Y = kind == Species.Fish ? Mathf.Lerp(bed, water, .61f + .16f * Mathf.Sin(phase)) : bed + .012f;
                move = 1f;
            }
            Basis basis = new Basis(Vector3.Up, angle);
            if (perched)
            {
                basis *= new Basis(Vector3.Back, .24f);
            }
            else if (kind <= Species.Rabbit || kind is Species.Crab or Species.Shrimp || kind >= Species.Scallop)
            {
                Vector3 normal = _land.Normal(p.X, p.Z);
                Vector3 forward = basis.X.Slide(normal).Normalized();
                basis = new Basis(forward, normal, forward.Cross(normal));
            }
            basis = basis.Scaled(Vector3.One * size);
            group.Mesh.SetInstanceTransform(i, new Transform3D(basis, p - group.Center));
            group.Mesh.SetInstanceCustomData(i, new Color(cycle, move, seed, 1f));
        }

        public void Advance(Walker walker, float delta)
        {
            Vector3 player = walker.GlobalPosition;
            _pending += delta;
            if (_pending < 1f / 30f)
            {
                return;
            }
            foreach (Colony group in _colonies)
            {
                if (group.Kind is >= Species.Bird and <= Species.Monkey ||
                    player.DistanceSquaredTo(group.Center) > group.Range * group.Range)
                {
                    continue;
                }
                bool closeUp = walker.TrackingWildlife && (int)group.Kind == _page
                    && group.Kind >= Species.Panda;
                group.Time += _pending * (closeUp ? .22f : 1f);
                for (int i = 0; i < group.Homes.Length; i++)
                {
                    Pose(group, i);
                }
            }
            _pending = 0f;
            if (_page >= (int)Species.Sloth)
            {
                var group = _guide[_page]!;
                var subject = group.Mesh.GetInstanceTransform(0);
                Vector3 focus = _models[_page].GetAabb().GetCenter();
                if (group.Kind == Species.Monkey)
                {
                    focus.Y = .34f;
                }
                walker.TrackWildlife(group.Center + subject * focus);
            }
        }

        public int CurrentPage => _page;
        public int SiteCount => _guide.Length;

        public (Vector2 Point, string Name) Observation(int index)
        {
            Colony site = _guide[index]!;
            Vector3 at = site.Center + site.Mesh.GetInstanceTransform(0).Origin;
            return (new Vector2(at.X, at.Z), Names[index]);
        }

        public void Visit(Walker walker, int direction)
        {
            int next = _page < 0 && direction < 0 ? -1 : _page + direction;
            VisitPage(walker, Mathf.PosMod(next, _guide.Length));
        }

        public void VisitPage(Walker walker, int page)
        {
            _page = page;
            Colony site = _guide[_page]!;
            Transform3D subject = site.Mesh.GetInstanceTransform(0);
            Vector3 at = site.Center + subject.Origin;
            float distance = Mathf.Clamp(_models[_page].GetAabb().Size.Length() * .89f, .58f, 6.7f);
            Vector2 offset = new Vector2(-.40f, site.Kind <= Species.Rabbit ? -1f : 1f)
                .Normalized() * distance;
            if (site.Kind <= Species.Rabbit || site.Kind >= Species.Panda)
            {
                Vector2 facing = new Vector2(subject.Basis.X.X, subject.Basis.X.Z).Normalized();
                float angle = site.Kind >= Species.Panda ? .78f : 1.05f;
                Vector2 left = facing.Rotated(-angle);
                Vector2 right = facing.Rotated(angle);
                offset = (left.X < right.X ? left : right) * distance;
                if (site.Kind is Species.Fox or Species.Rabbit)
                {
                    offset = offset.Normalized() * 1.62f;
                }
                if (site.Kind == Species.Giraffe)
                {
                    offset *= 1.19f;
                }
                if (site.Kind >= Species.Panda)
                {
                    float minimum = site.Kind == Species.Dog ? 1.9f : 1.32f;
                    offset = offset.Normalized() * Mathf.Max(distance * 1.17f, minimum);
                }
            }
            bool tree = site.Kind is >= Species.Sloth and <= Species.Monkey;
            if (tree)
            {
                offset = new Vector2(1.32f, .98f);
            }
            if (site.Kind == Species.Bird)
            {
                offset = new Vector2(1.0f, .95f);
            }
            Vector3 eye = at + new Vector3(offset.X, 0f, offset.Y);
            eye.Y = _land.Height(eye.X, eye.Z) + .25f;
            float height = _models[_page].GetAabb().Size.Y * subject.Basis.Y.Length();
            float center = at.Y + height * .52f;
            float camera = site.Kind switch
            {
                >= Species.Sloth and <= Species.Monkey => center - eye.Y + .24f,
                Species.Mole => .31f,
                >= Species.Panda => Mathf.Clamp(height * .95f + .18f, .45f, 2.4f),
                _ => 1.57f
            };
            float fov = site.Kind switch
            {
                Species.Mole => 16f,
                Species.Cat => 30f,
                Species.RedPanda => 39f,
                >= Species.Sloth and <= Species.Monkey => 40f,
                >= Species.Panda => 54f,
                _ => 77f
            };
            if (tree)
            {
                Vector3 focus = subject.Basis * new Vector3(.09f, height * .55f, 0f);
                center = at.Y + focus.Y;
                offset -= new Vector2(focus.X, focus.Z);
            }
            float pitch = Mathf.Atan2(center - eye.Y + .25f - camera, offset.Length());
            walker.Travel(eye, -offset, pitch, true, camera, fov);
        }
    }
}
