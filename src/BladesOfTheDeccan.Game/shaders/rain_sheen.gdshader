shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, unshaded;

uniform float rain_intensity : hint_range(0.0, 1.0) = 0.55;
uniform vec4 sheen_color : source_color = vec4(0.62, 0.72, 0.80, 1.0);

varying vec3 world_position;

void vertex() {
    world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    float bands = sin(world_position.x * 18.0 + world_position.z * 11.0 + TIME * 3.0);
    float droplets = smoothstep(0.72, 1.0, bands) * rain_intensity;
    ALBEDO = sheen_color.rgb;
    ALPHA = clamp(droplets * 0.28, 0.0, 0.28);
}
