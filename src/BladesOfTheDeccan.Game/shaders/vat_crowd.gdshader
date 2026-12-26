shader_type spatial;
render_mode cull_back;

// INSTANCE_CUSTOM = (clip phase, clip frame, frames in clip, battlefield tier).
// MultiMesh instance COLOR supplies the per-fighter linear tint.
uniform sampler2D vat_texture : source_color, filter_linear, repeat_disable;
uniform float atlas_columns = 4.0;
uniform float wind_strength : hint_range(0.0, 2.0) = 0.35;
uniform vec4 fallback_tint : source_color = vec4(0.85, 0.32, 0.04, 1.0);

varying vec2 vat_uv;
varying vec3 instance_tint;

void vertex() {
    float frame = max(INSTANCE_CUSTOM.y, 0.0);
    float frames = max(INSTANCE_CUSTOM.z, 1.0);
    float columns = max(atlas_columns, 1.0);
    float rows = max(ceil(frames / columns), 1.0);
    float column = mod(frame, columns);
    float row = floor(frame / columns);
    vat_uv = vec2((UV.x + column) / columns, (UV.y + row) / rows);
    instance_tint = mix(fallback_tint.rgb, COLOR.rgb, step(0.001, COLOR.a));

    // Low-cost cloth/body motion; no screen texture or GPU readback.
    float sway = sin(TIME * 2.1 + VERTEX.y * 2.7 + UV.x * 6.2831);
    VERTEX.x += sway * 0.025 * UV.y * wind_strength;
}

void fragment() {
    vec3 vat_color = texture(vat_texture, vat_uv).rgb;
    ALBEDO = mix(vat_color, instance_tint, 0.28);
    ROUGHNESS = 0.82;
    METALLIC = 0.0;
}
