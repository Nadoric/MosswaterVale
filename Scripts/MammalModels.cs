using Godot;
using System.IO;
using static Mosswater.FaunaMesh;

namespace Mosswater
{
    internal static class MammalModels
    {
        private static readonly string[] Coats =
        [
            "ddd6bf", "c9bca0", "88452c", "bc894c", "bd682d", "543a29",
            "dab47b", "a96335", "b48347", "ba5725", "947a64"
        ];

        public static void Load(Mesh[] models)
        {
            using var stream = typeof(MammalModels).Assembly.GetManifestResourceStream("Mammals.bin")!;
            using var data = new BinaryReader(stream);
            for (int i = 0; i < Coats.Length; i++)
            {
                models[i] = Build(data, (Species)i, new Color(Coats[i]));
            }
        }

        private static Mesh Build(BinaryReader data, Species kind, Color fur)
        {
            float length = data.ReadSingle();
            float width = data.ReadSingle();
            float height = data.ReadSingle();
            float depth = data.ReadSingle();
            Vector3 head = new(data.ReadSingle(), data.ReadSingle(), 0f);
            float r = data.ReadSingle();
            float leg = data.ReadSingle();
            float muzzle = data.ReadSingle();
            Vector3 shoulder = new(.612f * length,
                height + depth * (kind == Species.Giraffe ? .43f : .14f), 0f);
            var m = new FaunaMesh();
            m.Skin(data, kind, fur, length, height, shoulder, head);
            bool hoof = kind is Species.Cow or Species.Sheep or Species.Sika or Species.Giraffe or Species.Horse;
            bool feline = kind is Species.Leopard or Species.Tiger or Species.Lion;
            m.Pivot = height;
            for (int i = 0; i < 4; i++)
            {
                m.Part = i + 1;
                bool rear = i >= 2;
                float sign = i % 2 == 0 ? -1f : 1f;
                float x = (rear ? -.707f : .642f) * length;
                float z = sign * width * (rear ? .625f : .584f);
                Vector3 foot = new(x + leg * .46f, leg * .63f, z);
                if (hoof)
                {
                    m.Oval(foot, new Vector3(leg * 1.19f, leg * .69f, leg * .91f),
                        new Color("3f342b"), -.16f, 18);
                }
                else
                {
                    for (int toe = -1; toe <= 1; toe++)
                    {
                        Vector3 center = foot + new Vector3(leg, -.23f * leg, toe * .48f * leg);
                        m.Oval(center, new Vector3(.61f, .386f, .39f) * leg, fur.Darkened(.13f));
                    }
                }
            }

            Tail(m, kind, fur, length, height, width, depth);
            m.Part = 6;
            float drop = kind == Species.Horse ? .96f : hoof ? .56f : .31f;
            Vector3 nose = head + new Vector3(muzzle, -drop, 0f) * r;
            Color leather = kind == Species.Cow ? new Color("ab7569") : new Color("2b211f");
            Vector3 noseTip = nose + new Vector3(.224f, .07f, 0f) * r;
            if (feline)
            {
                noseTip = head + new Vector3(1.23f, -.205f, 0f) * r;
                m.Oval(noseTip, new Vector3(.154f, .132f, .297f) * r, new Color("593029"), -.15f, 20);
            }
            if (hoof)
            {
                m.Oval(noseTip, new Vector3(.176f, .19f, .337f) * r, leather, -.32f, 24);
            }
            else
            {
                m.Oval(noseTip, new Vector3(.206f, .149f, .263f) * r, leather, -.25f, 20);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float eyeZ = feline ? .725f : .593f;
                Vector3 eye = head + new Vector3(.626f, .108f, eyeZ * side) * r;
                float size = kind == Species.Rabbit ? .15f : .115f;
                m.Oval(eye, new Vector3(.17f, .145f, .104f) * r, fur.Darkened(.62f), .1f, 20);
                m.Eye(eye + new Vector3(.036f, .0f, .042f * side) * r, r * size);
                if (feline)
                {
                    Vector3 cheek = head + new Vector3(.982f, -.448f, .317f * side) * r;
                    m.Oval(cheek, new Vector3(.343f, .257f, .333f) * r, new Color("ddc39c"), -.16f, 20);
                    for (int spot = 0; spot < 7; spot++)
                    {
                        Vector3 dot = cheek + new Vector3(.1f - .046f * spot, .08f * (spot % 2), .309f * side) * r;
                        m.Oval(dot, Vector3.One * r * .024f, Dark, sides: 6);
                    }
                    m.Limb(eye + new Vector3(.13f, .12f, -.02f * side) * r,
                        eye + new Vector3(-.19f, .225f, .13f * side) * r,
                        .043f * r, .08f * r, new Color("e4d7b8"));
                }
                Vector3 nostril = noseTip + new Vector3(.124f, .049f, (hoof ? .208f : .141f) * side) * r;
                m.Oval(nostril, new Vector3(.048f, .081f, .051f) * r, new Color("0d0c0b"), -.49f);
                Vector3 lip = nose + new Vector3(.245f, -.2f, .206f * side) * r;
                m.Limb(lip, lip + new Vector3(-.64f, .015f, .222f * side) * r, r * .02f, r * .01f, Dark);
                Ear(m, kind, head, r, side, fur);
                Horns(m, kind, head, r, side);
                if (feline || kind is Species.Fox or Species.Rabbit)
                {
                    for (int k = 0; k < 6; k++)
                    {
                        Vector3 start = nose + new Vector3(-.056f * k, -.074f, .414f * side) * r;
                        Vector3 end = start + new Vector3(.15f - k * .13f, .2f - k * .074f, .78f * side) * r;
                        m.Limb(start, end, .007f * r, .001f * r, Ivory, sides: 5);
                    }
                }
            }
            if (kind is Species.Horse or Species.Giraffe or Species.Lion)
            {
                Mane(m, kind, head, shoulder, r, width);
            }
            return m.Finish(kind, shoulder, length * .235f, head, new Vector3(length, height, depth));
        }

        private static void Ear(FaunaMesh m, Species kind, Vector3 head, float r, int side, Color fur)
        {
            bool round = kind is Species.Tiger or Species.Lion or Species.Leopard or Species.Bear;
            bool lateral = kind is Species.Cow or Species.Sika or Species.Giraffe or Species.Sheep;
            Vector3 root = head + new Vector3(-.39f, round ? .595f : .456f, .487f * side) * r;
            Vector3 axis = kind switch
            {
                Species.Rabbit => new Vector3(-.54f, 1.93f, side * .225f),
                Species.Fox => new Vector3(-.198f, 1.09f, side * .258f),
                Species.Sheep => new Vector3(-.19f, -.14f, side * .941f),
                _ when round => new Vector3(-.196f, .39f, .24f * side),
                _ when lateral => new Vector3(-.19f, .41f, .904f * side),
                _ => new Vector3(-.196f, .837f, .215f * side)
            };
            Vector3 center = root + axis * r * .58f;
            float width = round ? .323f : .235f;
            Vector3 shape = lateral
                ? new Vector3(.15f, .226f, .553f)
                : new Vector3(width, axis.Y * .58f + .073f, .188f);
            Color edge = kind is Species.Fox or Species.Tiger ? Dark : fur.Darkened(.21f);
            m.Oval(center, shape * r, edge, .26f, 20);
            m.Oval(center + new Vector3(.073f, -.016f, .071f * side) * r,
                shape * r * .79f, new Color("a57964"), .26f, 18);
        }

        private static void Horns(FaunaMesh m, Species kind, Vector3 head, float r, int side)
        {
            if (kind is not (Species.Giraffe or Species.Sika or Species.Cow))
            {
                return;
            }
            Vector3 root = head + new Vector3(-.178f, .58f, .331f * side) * r;
            Vector3 fork = root + new Vector3(-.29f, .59f, side * .349f) * r;
            if (kind == Species.Giraffe)
            {
                Vector3 top = root + new Vector3(-.135f, .785f, .12f * side) * r;
                m.Limb(root, top, .156f * r, .089f * r, new Color("95612e"));
                m.Oval(top, Vector3.One * .128f * r, Dark);
                return;
            }
            Color horn = new("92734e");
            if (kind == Species.Cow)
            {
                fork = root + new Vector3(-.086f, .216f, .621f * side) * r;
                m.Limb(root, fork, r * .153f, r * .09f, Ivory);
                m.Limb(fork, fork + new Vector3(.103f, .39f, .202f * side) * r, r * .093f, .002f, horn);
                return;
            }
            m.Limb(root, fork, r * .153f, r * .113f, horn);
            Vector3 prior = fork;
            for (int i = 0; i < 4; i++)
            {
                Vector3 next = prior + new Vector3(-.51f + i * .19f, .501f, .32f * side) * r;
                m.Limb(prior, next, r * (.121f - .022f * i), r * (.098f - .022f * i), horn);
                Vector3 tip = prior + new Vector3(.603f, .695f + i * .094f, .117f * side) * r;
                m.Limb(prior, tip, r * .08f, .002f, horn);
                prior = next;
            }
        }

        private static void Tail(FaunaMesh m, Species kind, Color fur, float l, float h, float w, float d)
        {
            m.Part = 5;
            m.Pivot = l * .86f;
            Vector3 start = new(-.906f * l, h + d * .4f, 0f);
            if (kind is Species.Rabbit or Species.Sika or Species.Bear or Species.Sheep)
            {
                m.Oval(start, new Vector3(.61f, .72f, .46f) * w,
                    kind == Species.Bear ? fur : Ivory, .41f, 18);
                return;
            }
            bool longHair = kind is Species.Fox or Species.Horse;
            bool hanging = kind is Species.Cow or Species.Giraffe or Species.Horse;
            Vector3 prior = start;
            float previous = w * .215f;
            for (int i = 1; i <= 26; i++)
            {
                float t = i / 26f;
                float drop = hanging ? .98f * t : .68f * Mathf.Sin(t * 2.33f);
                float run = hanging ? .34f * Mathf.Sqrt(t) : t * 1.16f;
                Vector3 next = start + new Vector3(-l * run, -h * drop, w * .48f * Mathf.Sin(t * 4f));
                float radius = w * (longHair ? .1f + .472f * Mathf.Sin(t * 2.97f) : .198f - t * .09f);
                Color color = kind == Species.Horse ? Dark : fur;
                if (t > .8f && kind != Species.Horse)
                {
                    color = kind == Species.Fox ? Ivory : Dark;
                }
                m.Limb(prior, next, previous, radius, color);
                m.Oval(next, Vector3.One * radius, color, sides: 10);
                previous = radius;
                prior = next;
            }
            if (kind is Species.Lion or Species.Cow or Species.Giraffe)
            {
                m.Oval(prior, new Vector3(.19f, .4f, .16f) * w, Dark, -.37f);
            }
        }

        private static void Mane(FaunaMesh m, Species kind, Vector3 head, Vector3 shoulder, float r, float w)
        {
            var brown = new Color(kind == Species.Lion ? "714223" : "38261d");
            var rng = new RandomNumberGenerator { Seed = 173u };
            if (kind == Species.Lion)
            {
                Vector3 center = head - Vector3.Right * r * .65f;
                m.Oval(center, new Vector3(1.25f, 1.59f, 1.239f) * r, brown, .29f, 26);
                for (int i = 0; i < 3200; i++)
                {
                    float angle = i * 2.39996f;
                    float x = rng.RandfRange(-.92f, .72f);
                    float spread = Mathf.Sqrt(1f - x * x);
                    Vector3 axis = new(x, Mathf.Sin(angle) * spread, Mathf.Cos(angle) * spread);
                    Vector3 start = center + axis * new Vector3(1.25f, 1.59f, 1.24f) * r * .94f;
                    Vector3 fall = new(-.58f, -.49f, .02f);
                    Vector3 end = start + (axis * .35f + fall) * r * rng.RandfRange(.53f, 1.38f);
                    Vector3 across = axis.Cross(fall).Normalized() * r * .039f;
                    Color strand = brown.Lightened(rng.RandfRange(-.28f, .12f));
                    m.Face(start - across, start + across, end, strand);
                }
                return;
            }
            for (int i = 0; i < 88; i++)
            {
                float t = i / 88f;
                Vector3 at = shoulder.Lerp(head, t);
                at += new Vector3(-.64f * w, .50f * w, .0f);
                Vector3 tip = at + new Vector3(-.38f * w, w * rng.RandfRange(.18f, .45f),
                    w * rng.RandfRange(-.28f, .28f));
                m.Limb(at + Vector3.Right * w * .53f, tip, w * .18f, .004f,
                    brown.Lightened(rng.RandfRange(-.08f, .08f)));
            }
        }
    }
}
