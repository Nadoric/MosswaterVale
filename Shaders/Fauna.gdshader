shader_type spatial;
render_mode cull_disabled, diffuse_burley;

uniform int pattern;
uniform vec3 joint;
uniform vec3 body;
uniform vec3 head;
uniform float stride;
uniform sampler2D palette : source_color, filter_nearest, repeat_disable;
varying vec3 local;
varying float individual;
varying vec3 rest_normal;

void vertex()
{
    local = VERTEX;
    rest_normal = NORMAL;
    individual = INSTANCE_CUSTOM.b;
    float idle = TIME * 1.65 + individual * 19.0;
    float cycle = INSTANCE_CUSTOM.r * 6.283185;
    float walk = INSTANCE_CUSTOM.g;
    bool legs = UV.x > 0.5 && UV.x < 4.5;
    bool skin = (pattern <= 10 || pattern >= 17) && legs && UV2.x < 0.5;
    if ((pattern <= 10 || pattern >= 20) && legs)
    {
        float phase = cycle + (UV.x > 2.5 ? 1.47 : 0.0) + mod(UV.x, 2.0) * 3.14159;
        if (pattern == 10)
        {
            phase = cycle + (UV.x > 2.5 ? 1.72 : -0.44);
        }
        float lift = max(0.0, cos(phase));
        float swing = stride * smoothstep(0.0, 0.36, walk);
        float flex = sin(UV.y * 3.14159) * (UV.x > 2.5 ? -0.38 : 0.26);
        if (pattern == 23 && VERTEX.x < -0.72)
        {
            swing = 0.0;
        }
        VERTEX.x += swing * (sin(phase) * UV.y + flex * lift);
        VERTEX.y += swing * lift * UV.y * 0.39;
        VERTEX.y += body.z * 0.021 * sin(cycle * 2.0) * walk * (1.0 - UV.y);
        VERTEX.z *= 1.0 + 0.019 * sin(idle) * (1.0 - UV.y);
    }
    if (UV.x == 5.0)
    {
        VERTEX.z += UV.y * stride * 0.68 * sin(idle * 1.25 + VERTEX.x * 2.3);
    }
    if (pattern == 22 && VERTEX.x > 2.1 && VERTEX.y < 1.61)
    {
        VERTEX.z += 0.32 * sin(idle * 0.73) * (1.0 - smoothstep(0.35, 1.61, VERTEX.y));
    }
    if (pattern == 23)
    {
        VERTEX.z += 0.16 * smoothstep(0.66, 2.31, -VERTEX.x) * sin(idle + VERTEX.x * 1.8);
    }
    if (UV.x == 6.0 || skin)
    {
        float pitch = sin(idle) * 0.044 + 0.028 * sin(cycle * 2.0) * walk;
        if (pattern <= 2 || pattern == 7)
        {
            pitch -= 0.46 * smoothstep(0.4, 0.95, sin(idle * 0.32)) * (1.0 - walk);
        }
        if (pattern == 17 || pattern == 23)
        {
            pitch *= 0.36;
        }
        if (skin)
        {
            pitch *= UV2.y;
        }
        if (pattern == 14)
        {
            pitch = sin(idle * 2.4) * 0.14;
        }
        mat2 nod = mat2(vec2(cos(pitch), sin(pitch)), vec2(-sin(pitch), cos(pitch)));
        VERTEX.xy = joint.xy + nod * (VERTEX.xy - joint.xy);
        NORMAL.xy = nod * NORMAL.xy;
    }
    if (pattern == 11 || pattern == 12)
    {
        float rear = smoothstep(-0.015, 0.22, -VERTEX.x);
        float flex = pattern == 11 ? 0.057 : 0.014;
        VERTEX.z += sin(idle * 5.2 + 13.0 * VERTEX.x) * (0.002 + flex * rear);
    }
    if (pattern == 13 && UV.x == 7.0)
    {
        VERTEX.y += 0.013 * walk * sin(idle * 7.0 + VERTEX.x * 42.0);
    }
}

vec2 seed(vec2 p)
{
    vec2 r = vec2(dot(p, vec2(13.41, 43.83)), dot(p, vec2(74.62, 25.24)));
    return fract(sin(r) * 24487.21);
}

// 最近两颗斑点中心的距离差决定长颈鹿斑块间的浅色边缘。
vec2 spots(vec2 p)
{
    vec2 nearest = vec2(5.0);
    for (int i = -1; i <= 1; i++)
    {
        for (int j = -1; j <= 1; j++)
        {
            vec2 q = vec2(float(i), float(j));
            float d = length(q + 0.18 + 0.64 * seed(floor(p) + q) - fract(p));
            nearest.y = min(nearest.y, max(nearest.x, d));
            nearest.x = min(nearest.x, d);
        }
    }
    return nearest;
}

float noise2(vec2 p)
{
    vec2 cell = floor(p);
    vec2 t = smoothstep(vec2(0.0), vec2(1.0), fract(p));
    return mix(mix(seed(cell).x, seed(cell + vec2(1.0, 0.0)).x, t.x),
        mix(seed(cell + vec2(0.0, 1.0)).x, seed(cell + vec2(1.0)).x, t.x), t.y);
}

void fragment()
{
    vec3 coat = texelFetch(palette, ivec2(int(UV2.x + 0.5), 0), 0).rgb;
    vec2 p = local.xy + vec2(0.29, 0.66) * abs(local.z);
    if (pattern <= 10)
    {
        float y = local.y - body.y;
        float arc = body.z * atan(y, max(abs(local.z), .001));
        float torso = 1.0 - smoothstep(.7, 1.05, abs(local.x) / body.x);
        torso *= smoothstep(-1.12, -.39, y / body.z);
        p.y = mix(p.y, body.y + arc, torso);
    }
    float length_scale = max(0.25, body.x);
    vec2 hair = vec2(p.x + p.y * 0.6, p.y - p.x * .38) / length_scale;
    float clump = noise2(hair * vec2(34.0, 128.0));
    float fiber = noise2(hair * vec2(85.0, 390.0) + clump * 1.27);
    float detail = 1.0 - smoothstep(3.0, 15.0, length(VERTEX));
    bool skin = pattern <= 10 && UV2.x < 0.5;
    if (skin)
    {
        vec2 uv = p + individual * 5.1;
        uv += .066 * vec2(noise2(uv * 8.0), noise2(uv * 12.0)) + .012 * fiber;
        float back = (local.y - body.y) / body.z;
        float face = 1.0 - smoothstep(0.12, 0.48, length((local - head) / length_scale));
        float upper = smoothstep(-1.55, -0.25, back);
        float tummy = smoothstep(.32,.79,-rest_normal.y) * (1.0 - face);
        if (pattern == 0)
        {
            float patch = sin(uv.x * 7.9 + sin(uv.y * 10.5)) + cos(uv.y * 8.1 + uv.x * 3.2)
                + 0.23 * sin(uv.y * 21.3 + uv.x * 17.7);
            coat = mix(vec3(0.105, 0.086, 0.079), coat, smoothstep(-0.16, -0.07, patch));
        }
        if (pattern == 4)
        {
            float t = 38.0 * uv.x + 2.3 * sin(local.y * 5.0 + local.x * 6.2)
                + .89 * sin(uv.y * 13.0 + local.x * 9.0);
            float stripe = cos(t) + 0.47 * cos(2.0 * t + uv.y * 10.0) + 0.35 * clump;
            float bars = smoothstep(0.78, 1.02, stripe + .41 * rest_normal.y);
            coat = mix(coat, vec3(.105,.079,.063), bars * (1.0 - .48 * face));
        }
        if (pattern == 6)
        {
            vec2 cell = spots(uv * 3.18);
            coat = mix(coat, vec3(0.49, 0.247, 0.096), smoothstep(.048,.128,cell.y - cell.x)
                * (1.0 - .69 * face) * smoothstep(.8,1.58,local.y));
        }
        if (pattern == 7)
        {
            float d = spots(uv * 9.5).x;
            coat = mix(coat, vec3(.93,.85,.69), (1.0 - smoothstep(.11,.22,d))
                * upper * (1.0 - face));
        }
        if (pattern == 8)
        {
            float d = spots(uv * 10.4).x;
            float ring = smoothstep(.07,.17,d + face) * (1.0 - smoothstep(.27,.35,d))
                * smoothstep(.18,.51,noise2(uv * 53.0) + .31);
            coat = mix(coat, vec3(0.105, 0.076, 0.045), ring);
        }
        if (pattern == 1)
        {
            float curls = noise2(p * 79.0 + noise2(p * 34.0) * 1.4);
            coat *= .66 + .41 * curls;
            coat *= 1.0 - .44 * face;
        }
        if (pattern == 2 || pattern == 9)
        {
            coat *= mix(.28,1.0,upper);
        }
        if (pattern != 5 && pattern != 2)
        {
            coat = mix(coat, vec3(.91,.835,.72), tummy * .52);
        }
        if (pattern == 4 || pattern == 8 || pattern == 3)
        {
            vec3 skull = (local - head) / length_scale;
            float chin = smoothstep(.02, .16, skull.x) * (1.0 - smoothstep(-.13,-.02,skull.y));
            coat = mix(coat, vec3(.86,.78,.63), chin * face * .87);
        }
        coat *= 0.78 + .16 * individual + .057 * rest_normal.y;
    }
    if (pattern == 11 && UV2.x < .5)
    {
        float height = clamp(local.y * 7.7 + .5, 0.0, 1.0);
        vec3 silver = mix(vec3(.81,.78,.65), vec3(.24,.34,.30), height);
        vec2 scales = vec2(local.x, local.y + .39 * abs(local.z)) * vec2(129.0, 171.0);
        scales.x += mod(floor(scales.y), 2.0) * .5;
        float edge = length(fract(scales) - .5);
        float specks = 1.0 - smoothstep(.12,.19,spots(p * 47.0).x);
        float band = 1.0 - smoothstep(.001,.018,abs(local.y + .004));
        coat = mix(silver,vec3(.65,.37,.30),band * .73);
        coat *= .89 + .18 * smoothstep(.36,.48,edge) - .52 * specks * height;
    }
    if (pattern == 12 || pattern == 13)
    {
        float mottling = noise2(p * 93.0) * .35 + noise2(p * 231.0) * .22;
        coat *= .72 + mottling;
        if (pattern == 13)
        {
            coat *= vec3(.79, .91, .82);
        }
    }
    if (pattern >= 17 && UV2.x < 0.5 && UV.x > 0.5 && UV.x < 4.5)
    {
        float x = local.x / body.x;
        float y = (local.y - body.y) / body.z;
        float noise = clump * 0.06 + fiber * 0.035;
        vec3 dark = vec3(.018, .014, .014);
        if (pattern == 20)
        {
            float shoulder = 1.0 - smoothstep(.31,.38,abs(x - .50 + y * .08) + noise);
            float legs = 1.0 - smoothstep(-.54,-.41,y + .5 * x + noise);
            coat = mix(coat, dark, max(shoulder,legs));
            vec3 face = (local - head) / .239;
            vec2 eye = vec2(abs(face.z) - .68, face.y - .04);
            eye.y += eye.x * .66;
            float patch = length(eye / vec2(.259,.336)) + noise;
            coat = mix(coat,dark,(1.0 - smoothstep(.85,1.06,patch)) * smoothstep(.14,.43,face.x));
        }
        if (pattern == 21)
        {
            float legs = 1.0 - smoothstep(-.34,-.18,y + .12 * cos(x * 5.0) + noise);
            coat = mix(coat, dark, legs);
            vec3 face = (local - head) / .094;
            vec2 brow = vec2(abs(face.z) - .59, face.y - .425);
            float stripe = length(brow / vec2(.256,.152));
            float cheek = abs(abs(face.z) - .80 - .32 * face.y);
            float white = max(1.0 - smoothstep(.74,1.15,stripe),
                (1.0 - smoothstep(.09,.27,cheek)) * (1.0 - smoothstep(-.34,.08,face.y)));
            coat = mix(coat,vec3(.92,.81,.68),white * smoothstep(-.41,.27,face.x));
        }
        if (pattern == 26)
        {
            float stripe = sin(34.0 * x + 2.1 * sin(y * 2.7) + 9.0 * noise);
            coat *= 1.0 - .56 * smoothstep(.43,.98,stripe) * smoothstep(-.6,.15,y);
        }
        if (pattern == 25 || pattern == 26)
        {
            float socks = 1.0 - smoothstep(.21,.31,local.y / body.y + noise);
            coat = mix(coat,vec3(.87,.78,.67),max(socks, .62 * smoothstep(.43,.92,-rest_normal.y)));
        }
        if (pattern == 18 || pattern == 19)
        {
            coat = mix(coat,vec3(.74,.64,.47),smoothstep(.55,.96,rest_normal.x) *
                (1.0 - smoothstep(0.8,1.14,local.y / body.y)));
        }
        coat *= .78 + .17 * individual;
    }
    if (pattern == 22 || pattern == 23)
    {
        vec2 scales = spots((p + local.z * vec2(.42,.96)) * (pattern == 22 ? 41.0 : 32.0));
        float border = smoothstep(.01, .103, scales.y - scales.x);
        coat *= .66 + .25 * border + .17 * fiber;
    }
    if (pattern <= 10 || pattern == 14 || pattern >= 17)
    {
        coat *= 1.0 + detail * (.20 * (fiber - .5) + .12 * (clump - .5));
        RIM = .08;
        RIM_TINT = .75;
    }
    ALBEDO = coat;
    ROUGHNESS = pattern >= 11 && pattern <= 13 ? 0.34 : 0.81;
}
