shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_disabled;

uniform sampler2D foliage_texture : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform float brightness = 1.0;

void vertex()
{
    vec2 location = MODEL_MATRIX[3].xz;
    float sway = sin(TIME * 1.3 + location.x * 0.11 + location.y * 0.04)
        + 0.32 * sin(TIME * 2.7 + VERTEX.y * 0.75);
    VERTEX.x += sway * smoothstep(2.0, 15.0, VERTEX.y) * (0.05 + 0.09 * (1.0 - UV.y));
    VERTEX.z += sway * 0.04 * (1.0 - UV.y);
}

void fragment()
{
    vec4 foliage = texture(foliage_texture, UV);
    float distance_to_camera = length(VERTEX);
    ALPHA = foliage.a;
    ALPHA_SCISSOR_THRESHOLD = mix(0.43, 0.23, smoothstep(27.0, 180.0, distance_to_camera));
    ALBEDO = foliage.rgb * COLOR.rgb * brightness;
    BACKLIGHT = vec3(0.11, 0.15, 0.066);
    ROUGHNESS = 0.87;
}
