shader_type spatial;
render_mode diffuse_burley;

varying vec3 local_position;
varying vec3 local_normal;

void vertex()
{
    local_position = VERTEX;
    local_normal = NORMAL;
}

void fragment()
{
    vec3 p = local_position;
    float board = floor(p.x / 0.43 + 28.0);
    float across = abs(local_normal.y) > 0.6 && abs(p.y) < 0.16 ? p.x : p.z + p.y * 0.47;
    float along = abs(local_normal.y) > 0.6 && abs(p.y) < 0.16 ? p.z : p.x + p.y * 0.22;
    float scatter = fract(sin(board * 16.17) * 4863.1);
    float meander = sin(along * 1.77 + scatter * 7.9) + 0.24 * sin(along * 7.44);
    float grain = sin(across * 158.0 + meander * 1.38 + scatter * 4.8);
    float rings = sin(across * 38.0 + meander * 0.72 + scatter * 8.1);
    float split = smoothstep(0.78, 0.98, grain) * smoothstep(0.4, 0.93, rings);
    float detail = 0.93 + 0.072 * rings + 0.044 * grain - 0.28 * split;
    detail = mix(detail, 0.96, smoothstep(18.0, 46.0, length(VERTEX)));
    vec3 weathered_wood = mix(COLOR.rgb, vec3(dot(COLOR.rgb, vec3(0.35, 0.53, 0.12))), 0.28);
    ALBEDO = weathered_wood * detail;
    ROUGHNESS = 0.92;
}
