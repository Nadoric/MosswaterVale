shader_type sky;

float sky_hash(vec2 cell)
{
    return fract(sin(dot(cell, vec2(45.121, 79.47))) * 4358.5453);
}

float sky_noise(vec2 point)
{
    vec2 cell = floor(point);
    vec2 offset = fract(point);
    offset = offset * offset * (3.0 - 2.0 * offset);
    return mix(mix(sky_hash(cell), sky_hash(cell + vec2(1.0, 0.0)), offset.x),
        mix(sky_hash(cell + vec2(0.0, 1.0)), sky_hash(cell + vec2(1.0, 1.0)), offset.x),
        offset.y);
}

void sky()
{
    vec3 direction = normalize(EYEDIR);
    float height = max(0.0, direction.y);
    vec3 horizon = vec3(0.69, 0.78, 0.80);
    vec3 zenith = vec3(0.22, 0.47, 0.65);
    vec3 sky_color = mix(horizon, zenith, pow(height, 0.47));
    float to_sun = max(0.0, dot(direction, LIGHT0_DIRECTION));
    sky_color += vec3(0.19, 0.12, 0.07) * pow(to_sun, 14.0);

    vec2 cloud_uv = direction.xz / (height + 0.32) * 3.5 + vec2(3.7, 10.2);
    float cloud_noise = sky_noise(cloud_uv) * 0.57
        + sky_noise(cloud_uv * 2.1 + 8.4) * 0.26
        + sky_noise(cloud_uv * 4.3 + 2.9) * 0.12
        + sky_noise(cloud_uv * 8.3) * 0.05;
    float cloud = smoothstep(0.52, 0.73, cloud_noise) * smoothstep(0.025, 0.21, height);
    vec3 cloud_color = mix(vec3(0.61, 0.67, 0.70), vec3(0.94, 0.93, 0.88),
        smoothstep(0.55, 0.78, cloud_noise));
    COLOR = mix(sky_color, cloud_color, cloud * 0.83);
    COLOR += vec3(1.0, 0.83, 0.57) * smoothstep(0.9992, 0.99985, to_sun);
}
