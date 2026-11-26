shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;

varying vec3 world_position;
varying vec3 stream_normal;

void vertex()
{
    world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    stream_normal = normalize(MODEL_NORMAL_MATRIX * NORMAL);
}

void fragment()
{
    float depth = max(UV.y, 0.0);
    vec2 p = world_position.xz;
    vec2 downstream = p - vec2(0.0, TIME * 0.78);
    float meander = sin(downstream.y * 0.78 + sin(p.x * 1.9) * 1.2);
    float wave_a = sin(downstream.x * 2.64 - downstream.y * 1.31 + meander * 0.69);
    float wave_b = sin(downstream.x * 1.83 + downstream.y * 3.57 + meander * 1.21);
    float wave_c = cos(p.x * 10.7 + downstream.y * 6.41 + wave_a * 1.4);
    vec3 n = normalize(stream_normal + vec3(0.070 * wave_a + 0.021 * wave_c,
        0.0, 0.048 * wave_b + 0.017 * wave_c));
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
    vec3 tinted = mix(shallow, deep, absorption);
    ALBEDO = mix(mix(tinted, reflection, fresnel * 0.91), vec3(0.65, 0.72, 0.66), foam * 0.38);
    ALPHA = smoothstep(0.0, 0.22, depth) * clamp(0.17 + absorption * 0.65 + fresnel * 0.57 + foam * 0.12, 0.0, 0.91);
    ROUGHNESS = 0.31 + foam * 0.34;
    SPECULAR = 0.34;
}
