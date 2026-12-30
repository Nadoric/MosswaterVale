shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_disabled;

uniform sampler2D foliage_texture : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform float brightness = 1.0;
uniform bool autumn = false;
varying float variation;

void vertex()
{
    vec2 location = MODEL_MATRIX[3].xz;
    variation = fract(sin(dot(location, vec2(21.42, 13.58))) * 15317.91);
    float sway = sin(TIME * 1.3 + location.x * 0.11 + location.y * 0.04)
        + 0.32 * sin(TIME * 2.7 + VERTEX.y * 0.75);
    VERTEX.x += sway * smoothstep(2.0, 15.0, VERTEX.y) * (0.05 + 0.09 * (1.0 - UV.y));
    VERTEX.z += sway * 0.04 * (1.0 - UV.y);
}

void fragment()
{
    vec4 foliage = texture(foliage_texture, UV);
    float distance_to_camera = length(VERTEX);
    // 跟随镜头穿过低枝时，让镜头前的近处叶片逐渐隐去。
    ALPHA = foliage.a * smoothstep(1.55, 2.45, distance_to_camera);
    ALPHA_SCISSOR_THRESHOLD = mix(0.43, 0.23, smoothstep(27.0, 180.0, distance_to_camera));
    ALBEDO = foliage.rgb * COLOR.rgb * brightness;
    ALBEDO *= mix(vec3(0.81, 0.89, 0.92), vec3(1.12, 1.04, 0.83), variation);
    if (autumn)
    {
        vec3 amber = mix(vec3(0.86, 0.21, 0.055), vec3(0.94, 0.56, 0.12), variation);
        ALBEDO = amber * (0.07 + foliage.g * 1.94) * COLOR.g;
    }
    BACKLIGHT = vec3(0.11, 0.15, 0.066);
    ROUGHNESS = 0.87;
}
