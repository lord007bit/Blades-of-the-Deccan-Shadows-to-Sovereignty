"""Blender 4.5 LTS Wave 5A Rajgad War Camp hub and station bakes.

All geometry is original procedural blockout geometry. Verified Wave 2/4 GLBs
are imported only when present, making the outputs self-contained while retaining
those assets' provenance in the bake register. No GPU, display, or raw inputs are
required. Run through the manual GitHub Actions workflow.
"""

from __future__ import annotations

import argparse
import math
from pathlib import Path
import subprocess
import sys

import bpy
from mathutils import Vector


MAX_BYTES = 10 * 1024**2
REPOSITORY = Path(__file__).resolve().parent.parent


def material(name: str, color: tuple[float, float, float], metallic: float = 0.0):
    result = bpy.data.materials.new(name)
    result.diffuse_color = (*color, 1.0)
    result.use_nodes = True
    shader = result.node_tree.nodes.get("Principled BSDF")
    if shader is not None:
        shader.inputs["Base Color"].default_value = (*color, 1.0)
        shader.inputs["Metallic"].default_value = metallic
        shader.inputs["Roughness"].default_value = 0.82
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


def cylinder(name, location, radius, depth, mat, parent=None, vertices=10, rotation=(0.0, 0.0, 0.0)):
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


def cone(name, location, radius, depth, mat, parent=None, vertices=8):
    bpy.ops.mesh.primitive_cone_add(
        vertices=vertices,
        radius1=radius,
        radius2=0.0,
        depth=depth,
        location=(0.0, 0.0, 0.0),
    )
    result = bpy.context.object
    result.name = name
    result.parent = parent
    result.location = location
    result.data.materials.append(mat)
    return result


def sphere(name, location, scale, mat, parent=None, segments=12, rings=6):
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


def reset_scene() -> None:
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    bpy.context.scene.frame_set(1)


def triangle_count(root) -> int:
    total = 0
    for obj in [root, *root.children_recursive]:
        if obj.type == "MESH":
            obj.data.calc_loop_triangles()
            total += len(obj.data.loop_triangles)
    return total


def dimensions(root) -> tuple[float, float, float]:
    bpy.context.view_layer.update()
    points = []
    for obj in [root, *root.children_recursive]:
        if obj.type != "MESH":
            continue
        points.extend(obj.matrix_world @ Vector(corner) for corner in obj.bound_box)
    if not points:
        return (0.0, 0.0, 0.0)
    minimum = Vector((min(point.x for point in points), min(point.y for point in points), min(point.z for point in points)))
    maximum = Vector((max(point.x for point in points), max(point.y for point in points), max(point.z for point in points)))
    size = maximum - minimum
    return (size.x, size.y, size.z)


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
        export_animations=False,
    )
    data = output.read_bytes()
    if len(data) < 20 or data[:4] != b"glTF" or len(data) > MAX_BYTES:
        raise RuntimeError(f"Invalid or oversized Wave 5A GLB: {output} ({len(data)} bytes)")
    print(f"Baked {output.name}: {root['triangle_count']} triangles, {list(root['dimensions_m'])} m, {len(data)} bytes")


def import_reuse(root, relative: str, offset=(0.0, 0.0, 0.0), reused: list[str] | None = None) -> None:
    path = REPOSITORY / relative
    if not path.is_file():
        return
    before = set(bpy.data.objects.keys())
    bpy.ops.import_scene.gltf(filepath=str(path))
    added = [bpy.data.objects[name] for name in bpy.data.objects.keys() if name not in before]
    added_names = {obj.name for obj in added}
    for obj in added:
        if obj.parent is None or obj.parent.name not in added_names:
            obj.parent = root
            obj.location = Vector(obj.location) + Vector(offset)
    if reused is not None:
        reused.append(relative)


def make_hub():
    root = empty("Rajgad_Foothills_War_Camp")
    root["asset_role"] = "Rajgad Foothills War Camp hub"
    root["stations"] = "war_table,armory,barracks,camp_environment"
    earth = material("Wave5A_Earth", (0.20, 0.16, 0.10))
    stone = material("Wave5A_Stone", (0.32, 0.34, 0.34))
    wood = material("Wave5A_Wood", (0.25, 0.12, 0.045))
    cloth = material("Wave5A_Canvas", (0.62, 0.30, 0.08))
    cube("Camp_Ground", (0.0, 0.0, -0.10), (12.0, 10.0, 0.20), earth, root)
    for index, x in enumerate(range(-5, 6, 2)):
        cube(f"Camp_StoneBorder_{index}", (float(x), -4.8, 0.18), (1.7, 0.45, 0.36), stone, root)
        cylinder(f"Camp_Palisade_{index}", (float(x), 4.8, 0.85), 0.10, 1.7, wood, root, vertices=8)
    for index, (x, y) in enumerate(((-3.5, -2.5), (3.5, -2.5), (-3.5, 2.5), (3.5, 2.5))):
        empty(f"Station_Marker_{index}", root, (x, y, 0.0))["station_id"] = ("war_table", "armory", "barracks", "camp_environment")[index]
        cylinder(f"Camp_Brazier_{index}", (x, y, 0.45), 0.32, 0.70, stone, root, vertices=10)
        cone(f"Camp_Flame_{index}", (x, y, 1.0), 0.22, 0.65, cloth, root, vertices=8)
    cube("Camp_Central_Table", (0.0, 0.0, 0.75), (3.0, 1.6, 0.16), wood, root)
    for index, x in enumerate((-1.2, 1.2)):
        for y in (-0.55, 0.55):
            cube(f"Camp_TableLeg_{index}_{y}", (x, y, 0.35), (0.14, 0.14, 0.70), wood, root)
    return root


def make_war_table():
    root = empty("Wave5A_War_Table")
    root["asset_role"] = "Interactive tactical War Table station"
    wood = material("Wave5A_Table_Wood", (0.28, 0.13, 0.05))
    map_mat = material("Wave5A_Tactical_Map", (0.18, 0.30, 0.16))
    terrain = material("Wave5A_Mini_Terrain", (0.38, 0.42, 0.25))
    marker = material("Wave5A_Fort_Marker", (0.75, 0.36, 0.06), metallic=0.25)
    cube("WarTable_Top", (0.0, 0.0, 1.0), (3.4, 2.0, 0.18), wood, root)
    for x in (-1.35, 1.35):
        for y in (-0.70, 0.70):
            cube(f"WarTable_Leg_{x}_{y}", (x, y, 0.48), (0.16, 0.16, 0.95), wood, root)
    cube("WarTable_Map", (0.0, 0.0, 1.11), (2.85, 1.55, 0.05), map_mat, root)
    for index, (x, y, height) in enumerate(((-0.9, -0.35, 0.65), (-0.3, 0.25, 0.85), (0.55, -0.15, 0.55), (1.0, 0.35, 0.75))):
        cone(f"Miniature_Sahyadri_{index}", (x, y, 1.15 + height * 0.5), 0.28, height, terrain, root, vertices=7)
    for index, (x, y) in enumerate(((-0.9, -0.35), (0.55, -0.15), (1.0, 0.35))):
        cube(f"Fort_Marker_{index}", (x, y, 1.55), (0.20, 0.20, 0.30), marker, root)
        cylinder(f"Fort_Flag_{index}", (x + 0.16, y, 1.85), 0.025, 0.55, wood, root, vertices=6)
    return root


def make_armory():
    root = empty("Wave5A_Armory")
    root["asset_role"] = "Interactive Armory station"
    reused: list[str] = []
    wood = material("Wave5A_Armory_Wood", (0.24, 0.11, 0.04))
    steel = material("Wave5A_Armor_Steel", (0.42, 0.46, 0.50), metallic=0.65)
    cloth = material("Wave5A_Armor_Cloth", (0.48, 0.16, 0.055))
    for x in (-1.5, 1.5):
        cube(f"Armory_RackPost_{x}", (x, 0.0, 1.25), (0.16, 0.16, 2.5), wood, root)
    for z in (0.55, 1.25, 1.95):
        cube(f"Armory_RackShelf_{z}", (0.0, 0.0, z), (3.2, 0.22, 0.12), wood, root)
    for index, x in enumerate((-1.0, -0.5, 0.0, 0.5, 1.0)):
        cylinder(f"Armory_Spear_{index}", (x, -0.18, 1.25), 0.035, 2.1, steel, root, vertices=6)
        cone(f"Armory_Spearhead_{index}", (x, -0.18, 2.40), 0.10, 0.30, steel, root, vertices=6)
    cylinder("Armor_DisplayStand", (0.0, 1.0, 0.65), 0.45, 1.3, wood, root, vertices=10)
    sphere("Armor_DisplayTorso", (0.0, 1.0, 1.55), (0.48, 0.25, 0.62), cloth, root)
    sphere("Armor_DisplayHelmet", (0.0, 1.0, 2.25), (0.28, 0.25, 0.30), steel, root)
    import_reuse(root, "assets/blockout/wave2_weapons.glb", (0.0, 2.2, 0.0), reused)
    root["reused_assets"] = ",".join(reused)
    return root


def make_barracks():
    root = empty("Wave5A_Barracks")
    root["asset_role"] = "Interactive Barracks station with banner sockets"
    reused: list[str] = []
    wood = material("Wave5A_Barracks_Wood", (0.25, 0.12, 0.045))
    canvas = material("Wave5A_Barracks_Canvas", (0.58, 0.28, 0.07))
    supply = material("Wave5A_Supply", (0.36, 0.25, 0.12))
    for x in (-2.0, 2.0):
        for y in (-1.3, 1.3):
            cylinder(f"Barracks_PavilionPole_{x}_{y}", (x, y, 1.35), 0.08, 2.7, wood, root, vertices=8)
    cube("Barracks_PavilionCanopy", (0.0, 0.0, 2.75), (4.5, 3.1, 0.16), canvas, root)
    cube("Barracks_TentCanopy", (0.0, 2.0, 1.25), (3.0, 2.0, 0.12), canvas, root, rotation=(0.20, 0.0, 0.0))
    for index, (x, y) in enumerate(((-1.2, -0.5), (0.0, -0.5), (1.2, -0.5), (-0.6, 0.6), (0.6, 0.6))):
        cube(f"Barracks_SupplyCrate_{index}", (x, y, 0.35), (0.65, 0.55, 0.65), supply, root)
        cylinder(f"Barracks_Barrel_{index}", (x + 0.35, y + 0.55, 0.38), 0.28, 0.72, wood, root, vertices=10)
    for index, x in enumerate((-1.5, 0.0, 1.5)):
        empty(f"BannerSocket_{index}", root, (x, -1.6, 0.0))["socket"] = "bhagwa_banner"
    import_reuse(root, "assets/blockout/wave4a_bhagwa_banners.glb", (0.0, -2.8, 0.0), reused)
    root["reused_assets"] = ",".join(reused)
    return root


def make_camp_environment():
    root = empty("Wave5A_Camp_Environment")
    root["asset_role"] = "Camp Environment Props station"
    wood = material("Wave5A_Camp_Wood", (0.25, 0.12, 0.045))
    stone = material("Wave5A_Camp_Stone", (0.32, 0.34, 0.34))
    iron = material("Wave5A_Camp_Iron", (0.22, 0.24, 0.25), metallic=0.55)
    flame = material("Wave5A_Camp_Flame", (0.90, 0.30, 0.035))
    for index, x in enumerate(range(-4, 5, 2)):
        cylinder(f"Environment_Palisade_{index}", (float(x), -3.5, 0.75), 0.11, 1.5, wood, root, vertices=8)
        cube(f"Environment_StoneBorder_{index}", (float(x), 3.5, 0.20), (1.8, 0.50, 0.40), stone, root)
    for index, (x, y) in enumerate(((-2.5, 0.0), (0.0, 0.0), (2.5, 0.0))):
        cylinder(f"Environment_Brazier_{index}", (x, y, 0.45), 0.34, 0.80, iron, root, vertices=10)
        cone(f"Environment_Flame_{index}", (x, y, 1.05), 0.24, 0.70, flame, root, vertices=8)
    for index, (x, y) in enumerate(((-1.0, 2.0), (0.0, 2.0), (1.0, 2.0))):
        cube(f"Environment_Crate_{index}", (x, y, 0.35), (0.70, 0.60, 0.70), wood, root)
        cylinder(f"Environment_Barrel_{index}", (x + 0.45, y, 0.40), 0.30, 0.75, wood, root, vertices=10)
    return root


def finalize(root, output: Path) -> None:
    triangles = triangle_count(root)
    size = dimensions(root)
    root["triangle_count"] = triangles
    root["dimensions_m"] = [float(value) for value in size]
    if triangles <= 0 or any(value <= 0.0 for value in size):
        raise RuntimeError(f"Invalid empty bake metrics for {root.name}")
    export_glb(root, output)


def stage_compatibility_outputs() -> None:
    """Register and stage the complete kit for the generic Tier 2 workflow."""
    subprocess.run(
        ["python3", "tools/register_wave5a_assets.py", "--repo-root", str(REPOSITORY), "--require"],
        cwd=REPOSITORY,
        check=True,
    )
    outputs = [
        "assets/blockout/wave5a_rajgad_war_camp.glb",
        "assets/blockout/wave5a_war_table.glb",
        "assets/blockout/wave5a_armory.glb",
        "assets/blockout/wave5a_barracks.glb",
        "assets/blockout/wave5a_camp_environment.glb",
        "docs/assets/ASSET_MANIFEST.md",
        "docs/assets/LICENSES.md",
        "docs/assets/WAVE5A_BAKES.md",
    ]
    subprocess.run(["git", "add", *outputs], cwd=REPOSITORY, check=True)


def main() -> None:
    arguments = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    parser = argparse.ArgumentParser()
    parser.add_argument("--output-dir", default="assets")
    parser.add_argument(
        "--output",
        help="Generic Tier 2 workflow compatibility path; the complete five-GLB kit is still produced",
    )
    args = parser.parse_args(arguments)
    output_root = Path(args.output_dir)
    if not output_root.is_absolute():
        output_root = REPOSITORY / output_root
    output_root.mkdir(parents=True, exist_ok=True)
    builders = (
        ("wave5a_rajgad_war_camp.glb", make_hub),
        ("wave5a_war_table.glb", make_war_table),
        ("wave5a_armory.glb", make_armory),
        ("wave5a_barracks.glb", make_barracks),
        ("wave5a_camp_environment.glb", make_camp_environment),
    )
    for filename, builder in builders:
        reset_scene()
        root = builder()
        finalize(root, output_root / "blockout" / filename)
    print("Wave 5A Blender bake complete: Rajgad hub, War Table, Armory, Barracks, and Camp Environment.")
    if args.output is not None:
        stage_compatibility_outputs()


if __name__ == "__main__":
    main()
