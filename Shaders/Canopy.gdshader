shader_type spatial;
render_mode diffuse_burley;

varying vec3 local_position;

void vertex()
{
    local_position = VERTEX;
}

void fragment()
{
    vec3 p = local_position;
    float grain = sin(p.x * 62.0 + p.z * 17.0 + sin(p.y * 4.1) * 0.8)
        * sin(p.z * 52.0 + p.x * 22.0 - sin(p.y * 3.2) * 1.2);
    float cracks = smoothstep(0.55, 0.88, grain);
    float birch = smoothstep(0.45, 0.75, COLOR.r);
    float lenticels = smoothstep(0.72, 0.93, sin(p.y * 46.0 + p.x * 9.0))
        * smoothstep(0.2, 0.9, sin(p.z * 25.0 - p.x * 14.0 + p.y * 3.0)) * birch;
    float variation = 1.02 + grain * 0.13 - 0.33 * cracks - 0.60 * lenticels;
    ALBEDO = COLOR.rgb * mix(variation, 0.95, smoothstep(18.0, 50.0, length(VERTEX)));
    ROUGHNESS = 0.93;
}
