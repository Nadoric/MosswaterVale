shader_type spatial;
render_mode diffuse_burley;

uniform sampler2D meadow_albedo : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D slate_albedo : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 world_position;
varying vec3 world_normal;

float hash2(vec2 p)
{
    return fract(sin(dot(p, vec2(113.7, 51.2))) * 43758.5453);
}

float terrain_noise(vec2 p)
{
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash2(i), hash2(i + vec2(1.0, 0.0)), f.x),
        mix(hash2(i + vec2(0.0, 1.0)), hash2(i + vec2(1.0, 1.0)), f.x), f.y);
}

void vertex()
{
    world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    world_normal = normalize(MODEL_NORMAL_MATRIX * NORMAL);
}

void fragment()
{
    vec2 ground = world_position.xz;
    float macro = terrain_noise(ground * 0.028);
    float patch = terrain_noise(ground * 0.43);
    float detail_fade = 1.0 - smoothstep(28.0, 100.0, length(VERTEX));
    float grit = mix(0.5, terrain_noise(ground * 14.0), detail_fade);
    float grain = mix(0.5, terrain_noise((ground + world_position.y * 0.4) * 4.7), detail_fade);
    float slope = 1.0 - normalize(world_normal).y;
    float exposure = smoothstep(0.15, 0.41, slope + 0.10 * macro);
    vec3 grass = mix(vec3(0.125, 0.177, 0.068), vec3(0.30, 0.34, 0.166), macro);
    vec3 sample_a = texture(meadow_albedo, ground / 1.5).rgb;
    vec3 sample_b = texture(meadow_albedo, vec2(ground.y, -ground.x) / 2.65).rgb;
    vec3 turf = mix(sample_a, sample_b, 0.19 + patch * 0.63);
    grass *= 0.71 + 0.48 * patch;
    grass = mix(grass, turf * mix(vec3(0.59, 0.70, 0.55), vec3(0.93, 0.98, 0.74), macro),
        detail_fade * 0.75);
    vec3 stone = mix(vec3(0.18, 0.20, 0.18), vec3(0.42, 0.40, 0.35),
        grain * 0.45 + 0.22 * patch + 0.33 * macro);
    vec3 sediment = texture(slate_albedo, ground / 2.13).rgb;
    stone = mix(stone, sediment * vec3(1.02, 0.96, 0.84), detail_fade * 0.68);
    vec3 dirt = mix(vec3(0.255, 0.202, 0.145), vec3(0.49, 0.39, 0.27),
        patch * 0.35 + grit * 0.40 + grain * 0.25);
    dirt *= 0.87 + 0.25 * (sediment.r + sediment.g);
    vec3 gravel = mix(vec3(0.095, 0.108, 0.084), sediment * vec3(0.86, 0.91, 0.76), grit);
    float trail = smoothstep(0.23, 0.78, COLOR.g + (patch - 0.5) * 0.31);
    ALBEDO = mix(mix(grass, stone, exposure), dirt, trail * (1.0 - COLOR.r));
    ALBEDO = mix(ALBEDO, gravel, COLOR.r * 0.88);
    vec3 cave_floor = mix(vec3(0.11, 0.10, 0.085), sediment * vec3(0.84, 0.77, 0.64),
        0.55 + grain * 0.35);
    ALBEDO = mix(ALBEDO, cave_floor, smoothstep(0.06, 0.88, COLOR.b));
    float shore = smoothstep(0.07, 0.96, COLOR.a + 0.24 * (patch - 0.5));
    float ripples = sin(ground.x * 14.0 + sin(ground.y * 2.2) + patch * 5.7);
    float flecks = mix(terrain_noise(ground * 57.0), 0.5,
        smoothstep(2.5, 11.0, length(VERTEX)));
    vec3 sand = mix(vec3(0.37, 0.275, 0.17), vec3(0.76, 0.67, 0.49),
        0.27 * macro + 0.32 * patch + 0.24 * grain + 0.17 * flecks);
    sand *= 1.0 + detail_fade * (0.025 * ripples + 0.09 * (grit - 0.5));
    float damp = smoothstep(0.015, 0.79, COLOR.r + (patch - 0.5) * 0.21);
    ALBEDO = mix(ALBEDO, sand * (1.0 - damp * 0.48), shore);
    float altitude = world_position.y + 56.0 * (macro - .5) + 24.0 * (grain - .5);
    ALBEDO = mix(ALBEDO, stone * vec3(.81,.86,.96),smoothstep(300.0,425.0,altitude));
    float snow = smoothstep(410.0,550.0,altitude) * (1.0 - smoothstep(.14,.53,slope));
    ALBEDO = mix(ALBEDO,vec3(.86,.91,.96) * (.81 + .19 * patch),snow);
    ROUGHNESS = 0.94 - shore * damp * 0.56;
}
