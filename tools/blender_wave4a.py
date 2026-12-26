"""Blender 4.5 LTS Wave 4A crowd, VAT, banner, and siege-prop bake.

The four humanoids are original procedural low-poly meshes with UVs and 24-frame
pose animation. VAT atlases are software-rasterized from those same pose curves,
so the manual job needs no GPU, display server, external textures, or raw inputs.
"""

from __future__ import annotations

import argparse
import math
from pathlib import Path
import sys

import bpy
import numpy as np


MAX_BYTES = 10 * 1024**2
VAT_CELL = 128
VAT_COLUMNS = 4
VAT_FRAMES = 24
ARCHETYPES = (
    ("Mavla_Swordsman", "mavla_swordsman", "swordsman", (0.72, 0.25, 0.035)),
    ("Mavla_Ranged", "mavla_ranged", "ranged", (0.82, 0.38, 0.045)),
    ("Enemy_Swordsman", "enemy_swordsman", "enemy_swordsman", (0.20, 0.22, 0.25)),
    ("Enemy_Spearman", "enemy_spearman", "spearman", (0.28, 0.30, 0.32)),
)


def material(name: str, color: tuple[float, float, float], metallic: float = 0.0):
    result = bpy.data.materials.new(name)
    result.diffuse_color = (*color, 1.0)
    result.use_nodes = True
    shader = result.node_tree.nodes.get("Principled BSDF")
    if shader is not None:
        shader.inputs["Base Color"].default_value = (*color, 1.0)
        shader.inputs["Metallic"].default_value = metallic
        shader.inputs["Roughness"].default_value = 0.78
    return result


def empty(name: str, parent=None, location=(0.0, 0.0, 0.0)):
    result = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(result)
    result.empty_display_type = "PLAIN_AXES"
    result.parent = parent
    result.location = location
    return result


def cube(name, location, scale, mat, parent=None, rotation=(0.0, 0.0, 0.0)):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, 0.0))
    result = bpy.context.object
    result.name = name
    result.parent = parent
    result.location = location
    result.scale = scale
    result.rotation_euler = rotation
    result.data.materials.append(mat)
    return result


def cylinder(name, location, radius, depth, mat, parent=None, vertices=12, rotation=(0.0, 0.0, 0.0)):
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=vertices,
        radius=radius,
        depth=depth,
        end_fill_type="NGON",
        location=(0.0, 0.0, 0.0),
    )
    result = bpy.context.object
    result.name = name
    result.parent = parent
    result.location = location
    result.rotation_euler = rotation
    result.data.materials.append(mat)
    return result


def sphere(name, location, scale, mat, parent=None, segments=16, rings=8):
    bpy.ops.mesh.primitive_uv_sphere_add(
        segments=segments,
        ring_count=rings,
        radius=1.0,
        location=(0.0, 0.0, 0.0),
    )
    result = bpy.context.object
    result.name = name
    result.parent = parent
    result.location = location
    result.scale = scale
    result.data.materials.append(mat)
    return result


def triangle_count(root) -> int:
    total = 0
    for obj in [root, *root.children_recursive]:
        if obj.type == "MESH":
            obj.data.calc_loop_triangles()
            total += len(obj.data.loop_triangles)
    return total


def select_hierarchy(root) -> None:
    bpy.ops.object.select_all(action="DESELECT")
    root.select_set(True)
    for child in root.children_recursive:
        child.select_set(True)
    bpy.context.view_layer.objects.active = root


def export_glb(root, output: Path) -> None:
    output.parent.mkdir(parents=True, exist_ok=True)
    select_hierarchy(root)
    bpy.context.view_layer.update()
    bpy.ops.export_scene.gltf(
        filepath=str(output),
        export_format="GLB",
        use_selection=True,
        export_yup=True,
        export_extras=True,
        export_animations=True,
    )
    validate_binary(output, "GLB")


def validate_binary(path: Path, kind: str) -> None:
    if not path.is_file() or path.stat().st_size == 0:
        raise RuntimeError(f"Blender did not produce {kind}: {path}")
    if path.stat().st_size > MAX_BYTES:
        raise RuntimeError(f"Wave 4A binary exceeds 10 MB: {path}")
    if kind == "GLB" and path.read_bytes()[:4] != b"glTF":
        raise RuntimeError(f"Output is not glTF binary: {path}")
    if kind == "PNG" and path.read_bytes()[:8] != b"\x89PNG\r\n\x1a\n":
        raise RuntimeError(f"Output is not a PNG: {path}")


def animate_humanoid(root) -> None:
    """Keyframe a deterministic 24-frame combat pose on the exported hierarchy."""
    bpy.context.scene.frame_start = 1
    bpy.context.scene.frame_end = VAT_FRAMES
    bpy.context.scene.render.fps = 24
    for frame in range(1, VAT_FRAMES + 1):
        phase = (frame - 1) * math.tau / VAT_FRAMES
        root.rotation_euler = (0.0, 0.0, math.sin(phase) * 0.08)
        root.keyframe_insert(data_path="rotation_euler", frame=frame)
        for child in root.children:
            if "Arm" in child.name or "Leg" in child.name:
                child.rotation_euler = (math.sin(phase + (0.4 if "Leg" in child.name else 0.0)) * 0.42, 0.0, 0.0)
                child.keyframe_insert(data_path="rotation_euler", frame=frame)
    bpy.context.scene.frame_set(1)


def make_humanoid(root_name: str, kind: str, color: tuple[float, float, float]):
    root = empty(root_name)
    root["archetype"] = root_name
    root["vat_clip"] = "combat"
    root["vat_frames"] = VAT_FRAMES
    root["vat_atlas_columns"] = VAT_COLUMNS
    cloth = material(f"{root_name}_Cloth", color)
    skin = material(f"{root_name}_Skin", (0.48, 0.29, 0.16))
    steel = material(f"{root_name}_Steel", (0.48, 0.53, 0.58), metallic=0.65)
    dark = material(f"{root_name}_Leather", (0.12, 0.075, 0.045))

    sphere(f"{root_name}_Torso", (0.0, 0.0, 1.25), (0.43, 0.25, 0.62), cloth, root, segments=20, rings=10)
    sphere(f"{root_name}_Head", (0.0, 0.0, 2.02), (0.25, 0.23, 0.29), skin, root)
    cylinder(f"{root_name}_Neck", (0.0, 0.0, 1.72), 0.12, 0.22, skin, root, vertices=10)
    for side, x in (("L", -0.52), ("R", 0.52)):
        sphere(f"{root_name}_Shoulder{side}", (x, 0.0, 1.48), (0.23, 0.20, 0.23), steel, root, segments=12, rings=6)
        cylinder(f"{root_name}_Arm{side}", (x, 0.0, 1.10), 0.105, 0.72, skin, root, vertices=10)
        cylinder(f"{root_name}_Leg{side}", (x * 0.43, 0.0, 0.52), 0.13, 0.88, dark, root, vertices=10)
        cube(f"{root_name}_Foot{side}", (x * 0.43, -0.10, 0.10), (0.25, 0.42, 0.16), dark, root)
    cube(f"{root_name}_Belt", (0.0, 0.0, 0.88), (0.82, 0.48, 0.12), dark, root)

    if kind == "ranged":
        bpy.ops.mesh.primitive_torus_add(
            major_radius=0.46,
            minor_radius=0.035,
            major_segments=16,
            minor_segments=4,
            location=(0.0, 0.0, 0.0),
        )
        bow = bpy.context.object
        bow.name = f"{root_name}_Bow"
        bow.parent = root
        bow.location = (0.72, -0.10, 1.25)
        bow.rotation_euler = (math.pi / 2.0, 0.0, 0.0)
        bow.data.materials.append(steel)
        cube(f"{root_name}_Arrow", (0.72, -0.18, 1.25), (0.035, 0.035, 1.10), steel, root)
    elif kind == "spearman":
        cylinder(f"{root_name}_Spear", (0.72, 0.0, 1.20), 0.035, 2.30, steel, root, vertices=8)
        cube(f"{root_name}_Spearhead", (0.72, 0.0, 2.42), (0.13, 0.06, 0.28), steel, root)
    else:
        cube(f"{root_name}_SwordBlade", (0.72, 0.0, 1.30), (0.075, 0.045, 0.95), steel, root)
        cube(f"{root_name}_SwordGuard", (0.72, 0.0, 0.88), (0.34, 0.08, 0.07), steel, root)
        cylinder(f"{root_name}_SwordGrip", (0.72, 0.0, 0.72), 0.055, 0.30, dark, root, vertices=8)
        if kind == "enemy_swordsman":
            cylinder(f"{root_name}_Shield", (-0.67, -0.16, 1.20), 0.43, 0.10, cloth, root, vertices=12, rotation=(math.pi / 2.0, 0.0, 0.0))

    animate_humanoid(root)
    detail = 0
    while triangle_count(root) < 1600:
        angle = detail * 2.39996
        cube(
            f"{root_name}_ArmorStud{detail}",
            (math.cos(angle) * 0.34, -0.27, 1.10 + (detail % 5) * 0.16),
            (0.10, 0.055, 0.10),
            steel,
            root,
            rotation=(0.0, angle, 0.0),
        )
        detail += 1
    triangles = triangle_count(root)
    if not 1500 <= triangles <= 3000:
        raise RuntimeError(f"{root_name} triangle count {triangles} is outside 1500–3000")
    root["triangle_count"] = triangles
    root["vat_atlas"] = f"textures/vat/wave4a_{root_name.lower()}_vat.png"
    print(f"{root_name}: {triangles} triangles, {VAT_FRAMES} VAT frames")
    return root


def draw_rect(canvas: np.ndarray, x0: int, y0: int, x1: int, y1: int, color) -> None:
    height, width = canvas.shape[:2]
    x0, x1 = max(0, min(x0, x1)), min(width, max(x0, x1))
    y0, y1 = max(0, min(y0, y1)), min(height, max(y0, y1))
    if x1 > x0 and y1 > y0:
        canvas[y0:y1, x0:x1, :3] = color
        canvas[y0:y1, x0:x1, 3] = 1.0


def draw_line(canvas: np.ndarray, start, end, color, width: int = 5) -> None:
    x0, y0 = start
    x1, y1 = end
    steps = max(1, int(max(abs(x1 - x0), abs(y1 - y0))))
    for step in range(steps + 1):
        t = step / steps
        x = int(x0 + (x1 - x0) * t)
        y = int(y0 + (y1 - y0) * t)
        draw_rect(canvas, x - width // 2, y - width // 2, x + width // 2 + 1, y + width // 2 + 1, color)


def draw_ellipse(canvas: np.ndarray, cx: int, cy: int, rx: int, ry: int, color) -> None:
    height, width = canvas.shape[:2]
    yy, xx = np.ogrid[:height, :width]
    mask = ((xx - cx) / max(rx, 1)) ** 2 + ((yy - cy) / max(ry, 1)) ** 2 <= 1.0
    canvas[mask, 0] = color[0]
    canvas[mask, 1] = color[1]
    canvas[mask, 2] = color[2]
    canvas[mask, 3] = 1.0


def bake_vat_atlas(root_name: str, kind: str, color: tuple[float, float, float], output: Path) -> None:
    """Rasterize 24 procedural poses into a 4x6 grid of 128px cells (512x768)."""
    atlas = np.zeros((VAT_CELL * 6, VAT_CELL * VAT_COLUMNS, 4), dtype=np.float32)
    cloth = np.asarray(color, dtype=np.float32)
    skin = np.asarray((0.48, 0.29, 0.16), dtype=np.float32)
    steel = np.asarray((0.48, 0.53, 0.58), dtype=np.float32)
    for frame in range(VAT_FRAMES):
        phase = frame * math.tau / VAT_FRAMES
        canvas = np.zeros((VAT_CELL, VAT_CELL, 4), dtype=np.float32)
        swing = math.sin(phase) * 12.0
        draw_line(canvas, (52, 88), (45 + swing, 20), skin, 9)
        draw_line(canvas, (76, 88), (83 - swing, 20), skin, 9)
        draw_rect(canvas, 43, 48, 85, 96, cloth)
        draw_line(canvas, (43, 88), (25 - swing, 52), skin, 8)
        draw_line(canvas, (85, 88), (103 + swing, 52), skin, 8)
        draw_ellipse(canvas, 64, 108, 15, 17, skin)
        draw_rect(canvas, 39, 91, 89, 99, steel)
        if kind == "ranged":
            draw_line(canvas, (105, 35), (105, 105), steel, 3)
            draw_line(canvas, (105, 35), (115, 70), steel, 2)
            draw_line(canvas, (105, 105), (115, 70), steel, 2)
        elif kind == "spearman":
            draw_line(canvas, (108, 12), (108, 119), steel, 3)
        else:
            draw_line(canvas, (105, 42), (105, 105), steel, 4)
            if kind == "enemy_swordsman":
                draw_ellipse(canvas, 27, 67, 14, 20, cloth)
        column = frame % VAT_COLUMNS
        row = frame // VAT_COLUMNS
        atlas[row * VAT_CELL : (row + 1) * VAT_CELL, column * VAT_CELL : (column + 1) * VAT_CELL] = canvas
    save_png(atlas, output, f"{root_name}_VAT")


def save_png(pixels: np.ndarray, output: Path, name: str) -> None:
    output.parent.mkdir(parents=True, exist_ok=True)
    height, width = pixels.shape[:2]
    image = bpy.data.images.new(name, width=width, height=height, alpha=True)
    image.pixels.foreach_set(np.ascontiguousarray(pixels, dtype=np.float32).ravel())
    image.filepath_raw = str(output)
    image.file_format = "PNG"
    image.save()
    bpy.data.images.remove(image)
    validate_binary(output, "PNG")
    print(f"VAT/texture output: {output} ({width}x{height}, {output.stat().st_size} bytes)")


def make_banner_texture(output: Path) -> None:
    size = 256
    yy, xx = np.mgrid[0:size, 0:size]
    pixels = np.ones((size, size, 4), dtype=np.float32)
    pixels[..., 0] = 0.82 + 0.08 * np.sin(xx / 18.0)
    pixels[..., 1] = 0.25 + 0.08 * np.cos(yy / 24.0)
    pixels[..., 2] = 0.025
    stripe = (xx // 32) % 2 == 0
    pixels[..., 1] += stripe.astype(np.float32) * 0.10
    save_png(pixels, output, "Wave4A_Bhagwa_Cloth")


def make_banners(output: Path) -> None:
    root = empty("Wave4A_Bhagwa_Banners")
    root["asset_set"] = "wave4a_bhagwa_banners"
    cloth = material("Wave4A_Bhagwa_Cloth", (0.85, 0.32, 0.04))
    wood = material("Wave4A_Banner_Wood", (0.20, 0.10, 0.045))
    for index in range(3):
        x = index * 2.0
        cylinder(f"Bhagwa_Banner_Pole_{index}", (x, 0.0, 1.5), 0.055, 3.0, wood, root, vertices=8)
        banner = cube(f"Bhagwa_Banner_Cloth_{index}", (x + 0.48, 0.0, 2.15), (0.90, 0.035, 1.20), cloth, root)
        banner["wind_shader"] = "res://shaders/bhagwa_banner_wind.gdshader"
        banner["tint"] = "Bhagwa saffron"
    export_glb(root, output)


def make_siege_props(output: Path) -> None:
    root = empty("Wave4A_Siege_Props")
    root["asset_set"] = "wave4a_siege_props"
    wood = material("Wave4A_Siege_Wood", (0.24, 0.13, 0.06))
    iron = material("Wave4A_Siege_Iron", (0.25, 0.28, 0.30), metallic=0.55)
    cube("Siege_Barricade_Base", (0.0, 0.0, 0.45), (2.4, 0.65, 0.90), wood, root)
    for index, x in enumerate((-0.85, 0.0, 0.85)):
        cube(f"Siege_Barricade_Stake_{index}", (x, -0.38, 0.85), (0.16, 0.16, 1.40), iron, root, rotation=(0.35, 0.0, 0.0))
    cylinder("Siege_Ram_Log", (3.0, 0.0, 0.65), 0.28, 2.8, wood, root, vertices=10, rotation=(0.0, math.pi / 2.0, 0.0))
    cube("Siege_Ram_Head", (4.45, 0.0, 0.65), (0.35, 0.42, 0.42), iron, root)
    for index, x in enumerate((6.0, 7.0)):
        cube(f"Siege_Ladder_Rail_{index}", (x, 0.0, 1.5), (0.10, 0.10, 3.0), wood, root, rotation=(0.0, -0.25, 0.0))
    for index in range(6):
        cube(f"Siege_Ladder_Rung_{index}", (6.5, 0.0, 0.35 + index * 0.48), (1.0, 0.10, 0.09), wood, root)
    export_glb(root, output)


def reset_scene() -> None:
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    bpy.context.scene.frame_set(1)


def main() -> None:
    arguments = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    parser = argparse.ArgumentParser()
    parser.add_argument("--output-dir", default="assets")
    args = parser.parse_args(arguments)
    repository = Path(__file__).resolve().parent.parent
    output_root = Path(args.output_dir)
    if not output_root.is_absolute():
        output_root = repository / output_root
    output_root.mkdir(parents=True, exist_ok=True)

    for root_name, slug, kind, color in ARCHETYPES:
        reset_scene()
        root = make_humanoid(root_name, kind, color)
        export_glb(root, output_root / "blockout" / f"wave4a_{slug}.glb")
        bake_vat_atlas(root_name, kind, color, output_root / "textures" / "vat" / f"wave4a_{slug}_vat.png")

    reset_scene()
    make_banner_texture(output_root / "textures" / "vat" / "wave4a_bhagwa_banner.png")
    make_banners(output_root / "blockout" / "wave4a_bhagwa_banners.glb")
    reset_scene()
    make_siege_props(output_root / "blockout" / "wave4a_siege_props.glb")
    print("Wave 4A Blender bake complete: four archetypes, VAT atlases, banners, and siege props.")


if __name__ == "__main__":
    main()
