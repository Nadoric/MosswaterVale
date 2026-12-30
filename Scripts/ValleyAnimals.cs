using Godot;

namespace Mosswater
{
    internal static class ValleyAnimals
    {
        public static Mesh Small(Species kind)
        {
            var m = new FaunaMesh();
            Color coral = new("a56143");
            Color teal = new("355666");
            Color gold = new("c49352");
            if (kind == Species.Fish)
            {
                m.TroutBody(new Color("829682"));
                Color fins = new("96714c");
                foreach (int side in new[] { -1, 1 })
                {
                    Fan(m, new Vector3(-.173f, 0f, 0f), new Vector3(-.249f, 0f, 0f),
                        new Vector3(-.278f, side * .061f, 0f), fins);
                    Fan(m, new Vector3(.079f, -.008f, .031f * side),
                        new Vector3(-.001f, -.013f, .057f * side),
                        new Vector3(.024f, -.051f, .066f * side), fins);
                    m.Eye(new Vector3(.141f, .011f, side * .026f), .011f);
                    m.Limb(new Vector3(.182f, -.009f, side * .011f),
                        new Vector3(.157f, -.017f, side * .024f), .0018f, .001f, FaunaMesh.Dark);
                }
                Fan(m, new Vector3(.032f, .046f, 0f), new Vector3(-.041f, .096f, 0f),
                    new Vector3(-.093f, .039f, 0f), fins);
            }
            else if (kind == Species.Shrimp || kind == Species.Crab)
            {
                bool crab = kind == Species.Crab;
                m.Oval(new Vector3(0f, .058f, 0f), crab ? new Vector3(.088f, .041f, .113f)
                    : new Vector3(.095f, .034f, .032f), coral, sides: 22);
                if (crab)
                {
                    for (int i = 0; i < 26; i++)
                    {
                        float t = i * Mathf.Tau / 26f;
                        Vector3 at = new(.079f * Mathf.Cos(t), .059f, .104f * Mathf.Sin(t));
                        m.Oval(at, new Vector3(.011f, .009f, .014f), new Color("82523d"));
                    }
                }
                if (!crab)
                {
                    for (int i = 1; i <= 6; i++)
                    {
                        float k = 1f - i * .092f;
                        m.Oval(new Vector3(-.044f - i * .021f, .058f - i * i * .00085f, 0f),
                            new Vector3(.033f, .032f, .033f) * k, coral.Lightened(i * .043f));
                    }
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    m.Limb(new Vector3(.052f, .071f, .021f * side),
                        new Vector3(.077f, .092f, .033f * side), .009f, .006f, coral);
                    m.Eye(new Vector3(.077f, .092f, .033f * side), .009f);
                    m.Part = 7;
                    for (int i = 0; i < 4; i++)
                    {
                        float x = -.062f + .032f * i;
                        Vector3 root = new(x, .051f, side * (crab ? .072f : .017f));
                        Vector3 knee = root + new Vector3((i - 1.7f) * .023f, .012f, side * .046f);
                        Vector3 ankle = knee + new Vector3(-.014f, -.034f, side * .034f);
                        m.Limb(root, knee, .009f, .007f, coral);
                        m.Oval(knee, Vector3.One * .008f, coral.Darkened(.13f), sides: 8);
                        m.Limb(knee, ankle, .007f, .005f, gold);
                        m.Limb(ankle, ankle + new Vector3(.009f, -.028f, -.008f * side),
                            .005f, .001f, FaunaMesh.Dark);
                    }
                    m.Part = 0;
                    Vector3 hand = new(.13f, .086f, side * .105f);
                    if (crab)
                    {
                        m.Limb(new Vector3(.046f, .05f, side * .065f), hand, .022f, .018f, coral);
                        m.Oval(hand, new Vector3(.036f, .026f, .022f), coral);
                        for (int finger = -1; finger <= 1; finger += 2)
                        {
                            m.Limb(hand + Vector3.Up * .015f * finger, hand + new Vector3(.069f, .01f * finger, 0f),
                                .012f, .003f, FaunaMesh.Ivory);
                        }
                    }
                    else
                    {
                        Fan(m, new Vector3(-.156f, .032f, 0f),
                            new Vector3(-.211f, .029f, side * .039f),
                            new Vector3(-.202f, .014f, 0f), coral);
                        m.Limb(new Vector3(.075f, .076f, side * .014f), new Vector3(.26f, .098f, side * .08f),
                            .0032f, .001f, FaunaMesh.Ivory);
                    }
                }
            }
            else if (kind == Species.Bird)
            {
                m.Oval(new Vector3(0f, .103f, 0f), new Vector3(.117f, .074f, .062f), teal, .25f);
                m.Oval(new Vector3(.033f, .092f, 0f), new Vector3(.088f, .059f, .057f), gold, .25f);
                for (int i = -3; i <= 3; i++)
                {
                    m.Oval(new Vector3(-.151f, .126f, i * .008f),
                        new Vector3(.084f, .005f, .012f), teal.Lightened(.025f * i), -.15f);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    m.Oval(new Vector3(-.031f, .112f, .045f * side), new Vector3(.097f, .038f, .025f),
                        new Color("34566a"), .22f);
                    m.Limb(new Vector3(.009f, .078f, .023f * side), new Vector3(.017f, 0f, .024f * side),
                        .005f, .004f, gold);
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 plumage = new(-.069f + i * .011f, .107f - i * .003f,
                            (.051f + i * .002f) * side);
                        m.Oval(plumage, new Vector3(.072f - i * .004f, .011f, .008f),
                            teal.Lightened(.026f * i), .11f + i * .057f);
                    }
                    Vector3 foot = new(.017f, 0f, .024f * side);
                    for (int toe = -1; toe <= 1; toe++)
                    {
                        m.Limb(foot, foot + new Vector3(.029f, -.01f, .011f * toe),
                            .003f, .001f, new Color("634936"));
                    }
                }
                m.Part = 6;
                m.Oval(new Vector3(.077f, .167f, 0f), new Vector3(.058f, .059f, .052f), teal);
                m.Limb(new Vector3(.118f, .16f, 0f), new Vector3(.187f, .153f, 0f), .017f, .001f, FaunaMesh.Dark);
                foreach (int sign in new[] { -1, 1 })
                {
                    m.Oval(new Vector3(.072f, .161f, .044f * sign), new Vector3(.036f, .013f, .009f),
                        FaunaMesh.Ivory, .21f);
                    m.Eye(new Vector3(.102f, .18f, .041f * sign), .009f);
                }
            }
            else if (kind == Species.Scallop)
            {
                for (int i = -6; i <= 6; i++)
                {
                    float t = i * .143f;
                    Vector3 end = new(.119f * Mathf.Cos(t), .005f, .113f * Mathf.Sin(t));
                    if (i < 6)
                    {
                        float next = t + .143f;
                        Vector3 rim = new(.119f * Mathf.Cos(next), .005f, .113f * Mathf.Sin(next));
                        m.Face(Vector3.Up * .007f, end, rim, coral.Lightened(.29f));
                    }
                    m.Limb(Vector3.Zero, end, .008f, .014f, coral.Lightened(.35f + .14f * Mathf.Cos(i)), .55f);
                    m.Oval(end, new Vector3(.014f, .008f, .014f), FaunaMesh.Ivory);
                }
            }
            else
            {
                for (int i = 0; i < 44; i++)
                {
                    float k = 1f - i / 46f;
                    float t = i * .42f;
                    m.Oval(new Vector3(i * .0025f, k * .025f * (1f + Mathf.Cos(t)), k * .028f * Mathf.Sin(t)),
                        Vector3.One * (.004f + .037f * k), gold.Lightened(.25f + .2f * Mathf.Cos(t)));
                }
            }
            return m.Finish(kind, new Vector3(.045f, .13f, 0f));
        }

        private static void Fan(FaunaMesh m, Vector3 basePoint, Vector3 first, Vector3 last, Color tint)
        {
            for (int i = 0; i < 10; i++)
            {
                Vector3 a = first.Lerp(last, i * .1f);
                Vector3 b = first.Lerp(last, (i + 1) * .1f);
                m.Face(basePoint, a, b, tint.Lightened(.05f * (i % 2)));
                m.Limb(basePoint, a, .0015f, .00045f, tint.Darkened(.24f), sides: 5);
            }
        }
    }
}
