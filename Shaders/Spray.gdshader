shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;

varying float age;

void vertex()
{
    age = INSTANCE_CUSTOM.y;
    float size = length(MODEL_MATRIX[0].xyz);
    MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0] * size, INV_VIEW_MATRIX[1] * size,
        INV_VIEW_MATRIX[2] * size, MODEL_MATRIX[3]);
}

void fragment()
{
    vec2 p = UV * 2.0 - 1.0;
    float edge = 1.0 - smoothstep(0.0, 1.0, dot(p, p));
    ALBEDO = vec3(0.87, 0.96, 0.98);
    ALPHA = edge * edge * 0.18 * (1.0 - smoothstep(0.46, 1.0, age));
}
