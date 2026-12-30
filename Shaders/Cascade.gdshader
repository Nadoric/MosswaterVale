shader_type spatial;
render_mode cull_disabled, diffuse_burley;

float hash(vec2 p)
{
    return fract(sin(dot(p, vec2(31.81, 19.43))) * 35183.18);
}

float froth(vec2 uv)
{
    vec2 p = floor(uv);
    vec2 t = smoothstep(vec2(0.0), vec2(1.0), fract(uv));
    return mix(mix(hash(p), hash(p + vec2(1.0, 0.0)), t.x),
        mix(hash(p + vec2(0.0, 1.0)), hash(p + vec2(1.0)), t.x), t.y);
}

void vertex()
{
    VERTEX.z += UV.y * 0.07 * sin(UV.x * 48.0 + UV.y * 7.0 - TIME * 3.4);
}

void fragment()
{
    vec2 flow = vec2(UV.x, UV.y - TIME * 0.47);
    float ribbons = froth(flow * vec2(38.0, 4.5));
    float spray = froth(flow * vec2(167.0, 18.0));
    float streaks = froth(flow * vec2(380.0, 49.0));
    float air = ribbons * 0.46 + spray * 0.35 + streaks * 0.19 + UV.y * 0.21;
    float rim = min(UV.x, 1.0 - UV.x) + (ribbons - 0.5) * 0.078;
    vec3 white = vec3(0.72, 0.84, 0.86);
    ALBEDO = mix(vec3(0.10, 0.23, 0.25), white, smoothstep(0.26, 0.85, air));
    EMISSION = white * air * 0.075;
    ALPHA = smoothstep(0.0, 0.085, rim) * smoothstep(0.06, 0.58, air);
    ROUGHNESS = 0.30;
}
