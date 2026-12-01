shader_type canvas_item;

uniform sampler2D mask_texture : filter_linear, repeat_disable;
uniform bool use_red_channel = false;

// xy = global top-left position, zw = global width/height of the TextureRect mask
uniform vec4 mask_rect = vec4(0.0, 0.0, 1.0, 1.0);
uniform bool has_mask_rect = false;

varying vec2 global_pos;

void vertex() {
	global_pos = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
}

void fragment() {
	vec4 base_color = texture(TEXTURE, UV);

	float mask_value = 1.0;
	if (has_mask_rect && mask_rect.z > 0.0001 && mask_rect.w > 0.0001) {
		vec2 mask_uv = (global_pos - mask_rect.xy) / mask_rect.zw;

		if (mask_uv.x >= 0.0 && mask_uv.x <= 1.0 && mask_uv.y >= 0.0 && mask_uv.y <= 1.0) {
			vec4 mask_sample = texture(mask_texture, mask_uv);
			mask_value = use_red_channel ? mask_sample.r : mask_sample.a;
		} else {
			mask_value = 0.0;
		}
	}

	base_color.a *= mask_value;
	COLOR = base_color;
}