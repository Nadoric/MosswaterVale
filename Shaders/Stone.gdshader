shader_type spatial;
render_mode cull_disabled, diffuse_burley;

uniform sampler2D slate_albedo : source_color, filter_linear_mipmap_anisotropic, repeat_enable;

varying vec3 world_position;
varying vec3 world_normal;

float hash3(vec3 p)
{
    return fract(sin(dot(p, vec3(125.7, 91.2, 57.4))) * 43758.5453);
}

float rock_noise(vec3 p)
{
    vec3 i = floor(p);
    vec3 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = mix(hash3(i), hash3(i + vec3(1.0, 0.0, 0.0)), f.x);
    float b = mix(hash3(i + vec3(0.0, 0.0, 1.0)), hash3(i + vec3(1.0, 0.0, 1.0)), f.x);
    float c = mix(hash3(i + vec3(0.0, 1.0, 0.0)), hash3(i + vec3(1.0, 1.0, 0.0)), f.x);
    float d = mix(hash3(i + vec3(0.0, 1.0, 1.0)), hash3(i + vec3(1.0, 1.0, 1.0)), f.x);
    return mix(mix(a, b, f.z), mix(c, d, f.z), f.y);
}

void vertex()
{
    world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    world_normal = normalize(MODEL_NORMAL_MATRIX * NORMAL);
}

void fragment()
{
    vec3 p = world_position;
    vec3 axis = pow(abs(normalize(world_normal)), vec3(5.0));
    axis /= axis.x + axis.y + axis.z;
    vec3 slate = texture(slate_albedo, p.zy / 1.22).rgb * axis.x
        + texture(slate_albedo, p.xz / 1.38).rgb * axis.y
        + texture(slate_albedo, p.xy / 1.22).rgb * axis.z;
    float macro = rock_noise(p * 0.94);
    float lichen = smoothstep(0.49, 0.76, macro + 0.16 * rock_noise(p * 8.2));
    lichen *= smoothstep(0.36, 0.95, world_normal.y) * smoothstep(0.52, 0.78, COLOR.r);
    vec3 tone = mix(vec3(0.67, 0.72, 0.77), vec3(1.11, 1.02, 0.89), macro);
    vec3 stone = slate * tone * (0.66 + COLOR.rgb * 0.76);
    ALBEDO = mix(stone, mix(vec3(0.14, 0.19, 0.087), stone, 0.23), lichen * 0.65);
    ROUGHNESS = 0.8 + 0.15 * macro;
}
