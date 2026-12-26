shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

uniform sampler2D albedo_texture : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D normal_texture : hint_normal, filter_linear_mipmap, repeat_enable;
uniform float wetness : hint_range(0.0, 1.0) = 0.65;
uniform float rain_intensity : hint_range(0.0, 1.0) = 0.55;

varying vec3 world_position;

void vertex() {
    world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    vec2 flow_uv = UV + vec2(TIME * 0.015, TIME * 0.010);
    vec3 albedo = texture(albedo_texture, flow_uv).rgb;
    vec3 normal_sample = texture(normal_texture, flow_uv).rgb * 2.0 - 1.0;
    NORMAL_MAP = normal_sample;

    float rain_phase = sin(world_position.x * 3.1 + TIME * 2.0)
        * sin(world_position.z * 2.7 - TIME * 1.7);
    float sheen = wetness * (0.75 + 0.25 * rain_phase) * rain_intensity;
    ALBEDO = mix(albedo, albedo * vec3(0.48, 0.56, 0.62), wetness * 0.65);
    ROUGHNESS = clamp(mix(0.86, 0.12, wetness) - sheen * 0.12, 0.04, 1.0);
    METALLIC = 0.08;
    SPECULAR = 0.55;
}
