shader_type spatial;
render_mode cull_disabled;

// Saffron Bhagwa cloth with a cheap, GTX 1650-friendly vertex wind.
uniform float wind_strength : hint_range(0.0, 2.0) = 1.0;
uniform vec4 bhagwa_tint : source_color = vec4(0.85, 0.32, 0.04, 1.0);

varying float cloth_wave;

void vertex() {
    float hang = clamp(UV.y, 0.0, 1.0);
    float wave = sin(TIME * 3.2 + UV.x * 5.0 + VERTEX.y * 1.7);
    float cross_wave = cos(TIME * 2.4 + UV.x * 4.0 + VERTEX.y);
    VERTEX.x += wave * 0.12 * hang * wind_strength;
    VERTEX.z += cross_wave * 0.05 * hang * wind_strength;
    cloth_wave = wave;
}

void fragment() {
    ALBEDO = bhagwa_tint.rgb * (0.88 + 0.12 * cloth_wave);
    ROUGHNESS = 0.88;
    METALLIC = 0.0;
}
