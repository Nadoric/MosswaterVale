shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;

varying vec3 world_position;
varying vec3 stream_normal;
uniform vec2 impact;

float swell(vec2 p)
{
    float a = sin(p.x * 0.71 + p.y * 1.91 + TIME * 0.93);
    float b = sin(p.y * 0.88 - p.x * 2.03 + TIME * 1.54 + a);
    return a + 0.62 * b + 0.31 * sin(3.67 * p.x + 2.51 * p.y + 2.1 * b);
}

void vertex()
{
    world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    stream_normal = normalize(MODEL_NORMAL_MATRIX * NORMAL);
}

void fragment()
{
    float depth = max(UV.y, 0.0);
    vec2 p = world_position.xz;
    vec2 downstream = p - vec2(0.0, TIME * 0.78) + 0.29 * vec2(swell(p), swell(p.yx));
    float meander = sin(downstream.y * 0.78 + sin(p.x * 1.9) * 1.2);
    float wave_a = sin(downstream.x * 2.64 - downstream.y * 1.31 + meander * 0.69);
    float wave_b = sin(downstream.x * 1.83 + downstream.y * 3.57 + meander * 1.21);
    float wave_c = cos(p.x * 10.7 + downstream.y * 6.41 + wave_a * 1.4);
    float sea = UV2.y;
    float tide = sin(p.y * .94 + TIME * 1.56 + .92 * sin(p.x * .32) + .52 * wave_a);
    wave_b = mix(wave_b, tide * 2.1 + wave_b * .55, sea);
    vec3 n = normalize(stream_normal + vec3(0.044 * wave_a + 0.018 * wave_c,
        0.0, 0.030 * wave_b + 0.014 * wave_c));
    NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);

    vec3 camera_direction = normalize((INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz);
    vec3 reflected = reflect(-camera_direction, n);
    float fresnel = 0.028 + 0.972 * pow(1.0 - clamp(dot(n, camera_direction), 0.0, 1.0), 5.0);
    float sky_height = smoothstep(-0.14, 0.72, reflected.y);
    vec3 reflection = mix(vec3(0.37, 0.43, 0.43), vec3(0.21, 0.32, 0.40), sky_height);
    float entrained = smoothstep(0.84, 0.99, wave_a * 0.39 + wave_b * 0.29 + wave_c * 0.32);
    float foam = entrained * smoothstep(0.04, 0.25, depth) * (1.0 - smoothstep(0.29, 1.02, depth));
    float absorption = 1.0 - exp(-depth * 0.82);

    vec3 shallow = vec3(0.16, 0.22, 0.15);
    vec3 deep = vec3(0.044, 0.139, 0.125);
    shallow = mix(shallow, vec3(0.19, 0.47, 0.39), UV2.x);
    deep = mix(deep, vec3(0.024, 0.20, 0.23), UV2.x);
    deep = mix(deep, vec3(.014,.093,.19), sea * smoothstep(.42,1.55,depth));
    float ring = length((p - impact) * vec2(0.55, 1.0));
    float turbulence = 1.0 - smoothstep(1.0, 6.4, ring + wave_a + wave_c * 0.6);
    float surge = sin(ring * 4.6 - TIME * 5.3 + wave_b);
    float breaker = 1.0 - smoothstep(0.04, 0.18, abs(depth - 0.15 + wave_a * 0.055));
    float whitewater = clamp(turbulence * (0.83 + 0.16 * surge)
        + breaker * UV2.x * (0.36 + 0.31 * wave_c), 0.0, 1.0);
    vec3 tinted = mix(shallow, deep, absorption);
    ALBEDO = mix(mix(tinted, reflection, fresnel * 0.91), vec3(0.65, 0.72, 0.66), foam * 0.38);
    ALPHA = smoothstep(0.0, 0.22, depth) * clamp(0.17 + absorption * 0.65 + fresnel * 0.57 + foam * 0.12, 0.0, 0.91);
    ALBEDO = mix(ALBEDO, vec3(0.82, 0.94, 0.93), whitewater);
    ALPHA = max(ALPHA, whitewater * smoothstep(0.0, 0.1, depth));
    float surf = sea * smoothstep(.73,1.0,tide) * (1.0 - smoothstep(.2,1.13,depth));
    ALBEDO = mix(ALBEDO,vec3(.78,.91,.89),surf * .67);
    ALPHA = mix(ALPHA,1.0,sea * smoothstep(.31,1.19,depth));
    ROUGHNESS = 0.31 + foam * 0.34;
    SPECULAR = 0.34;
}
