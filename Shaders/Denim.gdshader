shader_type spatial;
render_mode diffuse_burley;

uniform vec3 indigo : source_color = vec3(0.17, 0.34, 0.52);
uniform vec3 washed : source_color = vec3(0.52, 0.70, 0.82);
uniform vec3 thread : source_color = vec3(0.93, 0.71, 0.40);

float fleck(vec2 p)
{
    vec3 q = fract(p.xyx * vec3(0.1031, 0.1030, 0.0973));
    q += dot(q, q.yzx + 33.33);
    return fract((q.x + q.y) * q.z);
}

float line_mask(float d, float width, float pixel)
{
    return 1.0 - smoothstep(width - pixel, width + pixel, abs(d));
}

void fragment()
{
    // 两组 UV 记录绑定时的位置，使纹理与口袋跟随裤腿一起变形。
    float x = abs(UV.x - 0.5);
    float y = UV2.x - 0.5;
    float h = UV.y;
    vec2 p = vec2(UV.x + 0.28 * y, h);
    float pixel = max(0.0002, fwidth(h) * 0.56 + fwidth(x) * 0.28);
    float detail = 1.0 - smoothstep(0.001, 0.006, pixel);
    float weave = sin(1100.0 * (p.x + 0.70 * h));
    float grain = fleck(floor(p * vec2(290.0, 630.0))) - 0.5;
    float fade = 0.23 + 0.13 * sin(13.0 * x + 8.0 * h) + 0.05 * sin(53.0 * h - x * 11.0);
    float cuff = 1.0 - smoothstep(0.249 - pixel, 0.249 + pixel, h);
    float back = smoothstep(0.01, 0.09, y);
    float side = line_mask(y - 0.008, 0.008, pixel) * smoothstep(0.19, 0.27, x);

    // 后袋的双线、前袋弧线和侧缝。
    float u = x - 0.151;
    float v = h + 0.11 * u;
    float bottom = 0.315 + abs(u) * 0.36;
    float edge = max(max(abs(u) - 0.077, v - 0.468), bottom - v);
    float pocket = back * (1.0 - smoothstep(-pixel, pixel, edge));
    float cut = h - 0.377 - 2.8 * (x - 0.10) * (x - 0.10);
    float front = (1.0 - back) * smoothstep(0.078, 0.12, x);
    float seam = max(line_mask(edge, 0.004, pixel) * back,
        line_mask(cut, 0.005, pixel) * front);
    seam = max(seam, max(side, line_mask(h - 0.254, 0.004, pixel)));
    seam = max(seam, line_mask(x, 0.005, pixel) * smoothstep(0.29, 0.36, h));

    float stitch = line_mask(edge + 0.009, 0.0019, pixel) * back;
    stitch = max(stitch, line_mask(v - 0.448, 0.0018, pixel) * pocket);
    stitch = max(stitch, line_mask(cut + 0.011, 0.002, pixel) * front);
    stitch = max(stitch, line_mask(h - 0.214, 0.002, pixel));
    stitch *= 0.78 + 0.22 * cos((x + h) * 475.0) * detail;
    vec3 denim = mix(indigo, washed, clamp(fade + 0.42 * cuff - 0.12 * pocket, 0.0, 1.0));
    denim *= 1.0 - 0.4 * seam + (grain * 0.26 + weave * 0.058) * detail;
    ALBEDO = mix(denim, thread, 0.68 * stitch);
    ROUGHNESS = 0.86;
    SPECULAR = 0.17;
}
