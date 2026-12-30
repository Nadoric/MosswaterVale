using Godot;
using System.IO;
using static Mosswater.FaunaMesh;

namespace Mosswater
{
    internal static class WildlifeModels
    {
        private static readonly string[] Coats =
        [
            "907657", "99948a", "966438", "f3ebd9", "b95023",
            "89827b", "56623c", "483c38", "cb8947", "c87938"
        ];

        public static void Load(Mesh[] models)
        {
            using var file = typeof(WildlifeModels).Assembly.GetManifestResourceStream("Wildlife.bin")!;
            using var data = new BinaryReader(file);
            for (int i = 0; i < Coats.Length; i++)
            {
                var kind = (Species)((int)Species.Sloth + i);
                Color fur = new(Coats[i]);
                float length = data.ReadSingle();
                float width = data.ReadSingle();
                float height = data.ReadSingle();
                float depth = data.ReadSingle();
                Vector3 head = new(data.ReadSingle(), data.ReadSingle(), 0f);
                float radius = data.ReadSingle();
                float foot = data.ReadSingle();
                float muzzle = data.ReadSingle();
                Vector3 joint = new(.612f * length, height + depth * .14f, 0f);
                if (kind <= Species.Monkey)
                {
                    joint = head - new Vector3(radius * .6f, radius * .58f, 0f);
                }
                var mesh = new FaunaMesh();
                mesh.Skin(data, kind, fur, length, height, joint, head);
                mesh.Part = 6;
                switch (kind)
                {
                    case Species.Elephant:
                        Elephant(mesh, fur);
                        break;
                    case Species.Crocodile:
                        Crocodile(mesh, fur);
                        break;
                    case Species.Mole:
                        Mole(mesh);
                        break;
                    default:
                        Face(mesh, kind, fur, head, radius, muzzle);
                        break;
                }
                if (kind is Species.Panda or Species.RedPanda or Species.Cat or Species.Dog)
                {
                    Paws(mesh, kind, length, width, height, foot);
                }
                Tail(mesh, kind, fur, length, height);
                float stride = kind == Species.Crocodile ? .08f : .225f * length;
                models[(int)kind] = mesh.Finish(kind, joint, stride, head,
                    new Vector3(length, height, depth));
            }
        }

        private static void Face(FaunaMesh m, Species kind, Color fur, Vector3 head, float r, float snout)
        {
            bool round = kind is Species.Panda or Species.RedPanda or Species.Cat;
            bool monkey = kind == Species.Monkey;
            bool sloth = kind == Species.Sloth;
            bool koala = kind == Species.Koala;
            Color skin = new("bb8565");
            Color mask = monkey ? skin : Ivory;
            float reach = round ? 1.25f : snout + .24f;
            if (monkey || sloth || koala)
            {
                reach = koala ? 1f : 1.28f;
                m.Oval(head + new Vector3(.69f, -.13f, 0f) * r,
                    new Vector3(.51f, .71f, .82f) * r, mask, sides: 26);
            }
            Vector3 nose = head + new Vector3(reach, koala ? -.03f : -.22f, 0f) * r;
            Vector3 noseSize = koala ? new(.30f, .42f, .25f) : new(.176f, .132f, .241f);
            m.Oval(nose, noseSize * r, kind == Species.Cat ? new Color("9b5a4d") : Dark,
                -.12f, 24);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 eye = head + new Vector3(.68f, .12f, (round ? .695f : .54f) * s) * r;
                if (monkey || sloth || koala)
                {
                    eye = head + new Vector3(1.04f, .067f, .49f * s) * r;
                }
                if (sloth || monkey)
                {
                    Vector3 patch = sloth ? new(.155f, .21f, .39f) : new(.26f, .37f, .272f);
                    m.Oval(eye - Vector3.Right * .114f * r, patch * r,
                        monkey ? new Color("76412b") : Dark, .54f, 24);
                    eye.X += r * .081f;
                }
                m.Eye(eye, r * (koala ? .101f : .145f));
                if (round || kind == Species.Dog)
                {
                    Vector3 cheek = nose + new Vector3(-.235f, -.2f, .29f * s) * r;
                    m.Oval(cheek, new Vector3(.334f, .257f, .316f) * r, Ivory, -.12f, 20);
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 start = cheek + new Vector3(.19f, 0f, .23f * s) * r;
                        Vector3 tip = start + new Vector3(-.32f * k, .16f - .136f * k, .84f * s) * r;
                        m.Limb(start, tip, .009f * r, .002f * r, Ivory, sides: 5);
                    }
                }
                Vector3 lip = nose + new Vector3(-.06f, -.27f, 0f) * r;
                m.Limb(lip, lip + new Vector3(-.22f, .05f, .4f * s) * r,
                    .022f * r, .011f * r, Dark);
                if (sloth)
                {
                    for (int end = -1; end <= 1; end += 2)
                    {
                        for (int finger = -1; finger <= 1; finger++)
                        {
                            var claw = new Vector3(.23f * end + finger * .014f, .553f, .035f * s);
                            m.Part = 0;
                            m.Limb(claw, claw + new Vector3(.014f, -.012f, -.041f * s),
                                .007f, .001f, Ivory);
                            m.Part = 6;
                        }
                    }
                    continue;
                }
                Vector3 ear = head + new Vector3(-.14f, .68f, s * .76f) * r;
                if (kind is Species.Cat or Species.RedPanda)
                {
                    float rise = kind == Species.RedPanda ? .49f : .67f;
                    Vector3 tip = ear + new Vector3(-.21f, rise, .15f * s) * r;
                    Color rim = kind == Species.Cat ? fur : Ivory;
                    m.Limb(ear - Vector3.Up * .24f * r, tip, .41f * r, .093f * r, rim, .83f, 20);
                    m.Oval(tip, Vector3.One * .094f * r, rim);
                    m.Limb(ear + Vector3.Right * .29f * r, tip + new Vector3(.164f, -.11f, 0f) * r,
                        .196f * r, .054f * r, new Color("8d5247"), 1.12f);
                }
                else if (kind == Species.Dog)
                {
                    m.Oval(ear + new Vector3(-.025f, -.51f, .014f * s) * r,
                        new Vector3(.43f, .76f, .192f) * r, new Color("793c21"), -.39f, 24);
                }
                else
                {
                    float size = koala ? .54f : .36f;
                    if (monkey)
                    {
                        ear = head + new Vector3(-.12f, .022f, .899f * s) * r;
                    }
                    Color rim = kind == Species.Panda ? Dark : koala ? Ivory : skin;
                    m.Oval(ear, new Vector3(.68f, 1f, 1f) * r * size, rim, sides: 24);
                    m.Oval(ear + Vector3.Right * r * size * .41f,
                        new Vector3(.33f, .71f, .73f) * r * size, rim.Darkened(.43f), sides: 18);
                }
            }
        }

        private static void Paws(FaunaMesh m, Species kind, float length, float w, float h, float foot)
        {
            Color color = kind is Species.Panda or Species.RedPanda ? Dark : Ivory;
            m.Pivot = h;
            for (int i = 0; i < 4; i++)
            {
                m.Part = 1 + i;
                float x = (i >= 2 ? -.707f : .642f) * length;
                float z = (i % 2 == 0 ? -w : w) * (i >= 2 ? .625f : .584f);
                for (int toe = -1; toe <= 1; toe++)
                {
                    Vector3 at = new(x + foot * 1.34f, foot * .397f, z + toe * .47f * foot);
                    m.Oval(at, new Vector3(.62f, .4f, .38f) * foot, color);
                }
            }
        }

        private static void Tail(FaunaMesh m, Species kind, Color fur, float length, float h)
        {
            if (kind is Species.Koala or Species.Sloth or Species.Crocodile)
            {
                return;
            }
            m.Part = 5;
            m.Pivot = .83f * length;
            Vector3 root = new(-length * .91f, h * 1.11f, 0f);
            if (kind == Species.Panda)
            {
                m.Oval(root, Vector3.One * .103f, Ivory);
                return;
            }
            float radius = kind switch
            {
                Species.RedPanda => .233f,
                Species.Dog => .124f,
                Species.Elephant => .029f,
                _ => .075f
            };
            if (kind == Species.Monkey)
            {
                root = new Vector3(-.132f, .091f, 0f);
            }
            Vector3 last = root;
            for (int j = 1; j <= 28; j++)
            {
                float t = j / 28f;
                float a = Mathf.Pi * t;
                Vector3 offset = kind switch
                {
                    Species.Monkey => new(-t - .31f * Mathf.Sin(a), -1.46f * t, .32f * Mathf.Sin(a)),
                    Species.Cat => new(-.28f * Mathf.Sin(a) - .35f * t, 1.26f * t, .16f * t),
                    Species.Dog => new(-t, .43f * t + .22f * Mathf.Sin(a), .24f * t),
                    Species.Elephant => new(-.18f * Mathf.Sin(a) - .17f * t, -1.14f * t, .1f * t),
                    Species.Mole => new(-.44f * t, -.16f * t, .12f * t),
                    _ => new(-1.38f * t, -.42f * Mathf.Sin(a * .83f), .53f * t)
                };
                Vector3 p = root + offset * length;
                Color color = kind switch
                {
                    Species.RedPanda => j / 3 % 2 == 0 ? new("8c321c") : new("e58f4b"),
                    Species.Cat => j / 3 % 2 == 0 ? fur : new("8a4223"),
                    Species.Dog when j > 20 => Ivory,
                    Species.Elephant when j > 24 => Dark,
                    _ => fur
                };
                float width = radius * length * (1f - .58f * Mathf.Pow(t, 4f));
                m.Limb(last, p, width, width, color);
                m.Oval(p, Vector3.One * width, color);
                last = p;
            }
        }

        private static void Elephant(FaunaMesh m, Color skin)
        {
            Vector3 last = new(2.1f, 2.37f, 0f);
            for (int i = 1; i <= 34; i++)
            {
                float t = i / 34f;
                float curl = Mathf.SmoothStep(.68f, 1f, t);
                Vector3 next = new(2.1f + .36f * Mathf.Sin(t * 2.61f) + .48f * curl,
                    2.37f - 2.32f * t + .62f * curl * curl, .106f * Mathf.Sin(4f * t));
                float r = .26f - .174f * Mathf.Sqrt(t);
                m.Limb(last, next, r + .011f, r, skin, sides: 24);
                m.Oval(next, Vector3.One * r, skin.Darkened(.048f), sides: 16);
                last = next;
            }
            for (int s = -1; s <= 1; s += 2)
            {
                m.Oval(new Vector3(1.42f, 2.35f, .706f * s), new Vector3(.38f, .751f, .432f),
                    skin.Darkened(.15f), -.25f, 38);
                m.Oval(new Vector3(1.52f, 2.53f, .76f * s), new Vector3(.28f, .52f, .42f),
                    skin, -.23f, 30);
                m.Eye(new Vector3(2.111f, 2.41f, .464f * s), .056f);
                Vector3 root = new(2.112f, 2.041f, .26f * s);
                for (int j = 1; j <= 15; j++)
                {
                    float t = j / 15f;
                    Vector3 tip = new(2.112f + .84f * t, 2.041f - .83f * t + .48f * t * t,
                        (.26f + .23f * t) * s);
                    m.Limb(root, tip, .102f - .092f * t, .096f - .092f * t, Ivory, sides: 16);
                    root = tip;
                }
            }
        }

        private static void Crocodile(FaunaMesh m, Color skin)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                m.Oval(new Vector3(.977f, .394f, .117f * s),
                    new Vector3(.112f, .081f, .069f), skin);
                m.Eye(new Vector3(1.029f, .426f, .152f * s), .037f);
                m.Oval(new Vector3(1.48f, .307f, .058f * s),
                    new Vector3(.033f, .014f, .016f), Dark);
                for (int i = 0; i < 17; i++)
                {
                    float t = i / 17f;
                    Vector3 tooth = new(1.017f + .48f * t, .244f, s * (.192f - .081f * t));
                    m.Limb(tooth, tooth + new Vector3(.008f, -.027f, 0f), .009f, .001f, Ivory);
                    m.Limb(tooth, tooth + new Vector3(.031f, 0f, -.005f * s), .009f, .007f, Dark);
                }
            }
            m.Part = 0;
            for (int i = 0; i < 32; i++)
            {
                float t = i / 32f;
                float x = .64f - t * 2.78f;
                float y = x > -.53f ? .246f + .18f * Mathf.Sqrt(1f - x * x / .75f)
                    : .436f + (x + .53f) * .217f;
                for (int j = -2; j <= 2; j++)
                {
                    float size = 1f - t * .62f;
                    m.Oval(new Vector3(x, y - .016f * j * j * size, .065f * j * size),
                        new Vector3(.079f, .049f, .034f) * size, skin.Darkened(.26f), -.34f);
                }
            }
        }

        private static void Mole(FaunaMesh m)
        {
            Color pink = new("c98978");
            m.Oval(new Vector3(.136f, .06f, 0f), new Vector3(.009f, .008f, .012f), pink);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Eye(new Vector3(.091f, .081f, .032f * s), .004f);
                m.Part = s < 0 ? 1 : 2;
                m.Pivot = .056f;
                m.Oval(new Vector3(.072f, .023f, .07f * s), new Vector3(.027f, .016f, .018f), pink);
                for (int toe = -2; toe <= 2; toe++)
                {
                    Vector3 start = new(.089f, .02f, (.07f + toe * .006f) * s);
                    m.Limb(start, start + new Vector3(.019f, -.015f, .004f * toe * s),
                        .0035f, .0006f, Ivory);
                }
                m.Part = 6;
            }
        }
    }
}
