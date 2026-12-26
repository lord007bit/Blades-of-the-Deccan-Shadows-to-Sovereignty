"""Blender 4.5 LTS Wave 2B weapons/sockets and courtyard props bake.

Run with Blender's ``-- --output PATH`` arguments. A filename containing
``prop`` produces the courtyard set; otherwise it produces the weapon set.
All geometry is original, low-poly, and texture-free so each GLB stays lean.
"""

from __future__ import annotations

import argparse
from pathlib import Path
import sys

import bpy


MAX_BYTES = 10 * 1024**2


def material(name: str, color: tuple[float, float, float], metallic: float = 0.0) -> bpy.types.Material:
    result = bpy.data.materials.new(name)
    result.diffuse_color = (*color, 1.0)
    result.use_nodes = True
    shader = result.node_tree.nodes.get("Principled BSDF")
    if shader is not None:
        shader.inputs["Base Color"].default_value = (*color, 1.0)
        shader.inputs["Metallic"].default_value = metallic
        shader.inputs["Roughness"].default_value = 0.42
    return result


def empty(name: str, parent: bpy.types.Object | None = None, location=(0.0, 0.0, 0.0)) -> bpy.types.Object:
    result = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(result)
    result.empty_display_type = "PLAIN_AXES"
    result.location = location
    if parent is not None:
        result.parent = parent
    return result


def cube(
    name: str,
    location: tuple[float, float, float],
    scale: tuple[float, float, float],
    mat: bpy.types.Material,
    parent: bpy.types.Object | None = None,
) -> bpy.types.Object:
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=location)
    result = bpy.context.object
    result.name = name
    result.scale = scale
    result.data.materials.append(mat)
    if parent is not None:
        result.parent = parent
    return result


def cylinder(
    name: str,
    location: tuple[float, float, float],
    radius: float,
    depth: float,
    mat: bpy.types.Material,
    parent: bpy.types.Object | None = None,
    vertices: int = 16,
) -> bpy.types.Object:
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=location)
    result = bpy.context.object
    result.name = name
    result.data.materials.append(mat)
    if parent is not None:
        result.parent = parent
    return result


def weapon_root(name: str, weapon_id: str, x: float) -> bpy.types.Object:
    root = empty(name)
    root["weapon_id"] = weapon_id
    root["socket_name"] = f"WeaponSocket_{weapon_id}"
    root.location.x = x
    return root


def add_weapon_parts(
    root: bpy.types.Object,
    blade: bpy.types.Material,
    grip: bpy.types.Material,
    width: float,
    length: float,
    shield: bool = False,
) -> None:
    cube("Blade", (0.0, 0.0, 0.20), (width, 0.055, length), blade, root)
    cube("Guard", (0.0, 0.0, -length * 0.5 - 0.04), (width * 3.0, 0.10, 0.08), grip, root)
    cylinder("Grip", (0.0, 0.0, -length * 0.5 - 0.28), 0.055, 0.42, grip, root, vertices=12)
    empty(root["socket_name"], root, (0.0, 0.0, -length * 0.5 - 0.52))
    empty(f"GripSocket_{root['weapon_id']}", root, (0.0, 0.0, -length * 0.5 - 0.28))
    if shield:
        cylinder("Dhaal", (0.0, 0.12, -length * 0.5 - 0.10), 0.30, 0.055, grip, root, vertices=20)


def build_weapons() -> None:
    steel = material("Wave2_Steel", (0.62, 0.68, 0.74), metallic=0.75)
    dark = material("Wave2_Grip", (0.12, 0.075, 0.045))
    gold = material("Wave2_Gold", (0.72, 0.48, 0.12), metallic=0.55)
    specifications = (
        ("Talwar_Dhaal", "talwar_dhaal", -3.0, 0.12, 1.55, True),
        ("Dandpatta", "dandpatta", -1.0, 0.16, 1.35, False),
        ("Firangi", "firangi", 1.0, 0.075, 1.85, False),
        ("Khanda", "khanda", 3.0, 0.24, 1.45, False),
    )
    for name, weapon_id, x, width, length, shield in specifications:
        root = weapon_root(name, weapon_id, x)
        add_weapon_parts(root, steel if weapon_id != "khanda" else gold, dark, width, length, shield)
        if weapon_id == "dandpatta":
            cube("SecondBlade", (0.16, 0.0, 0.20), (width, 0.055, length), steel, root)


def build_props() -> None:
    stone = material("Wave2_Stone", (0.25, 0.27, 0.29))
    timber = material("Wave2_Timber", (0.20, 0.10, 0.055))
    cloth = material("Wave2_Cloth", (0.48, 0.08, 0.06))
    root = empty("Wave2CourtyardProps")
    root["asset_set"] = "courtyard_props"
    cube("ArenaBoundary", (0.0, 0.0, -0.12), (8.0, 8.0, 0.20), stone, root)
    for index, (x, y) in enumerate(((-3.5, -3.5), (3.5, -3.5), (-3.5, 3.5), (3.5, 3.5)), 1):
        cylinder(f"Pillar{index}", (x, y, 1.25), 0.22, 2.50, stone, root, vertices=12)
        cube(f"PillarCap{index}", (x, y, 2.55), (0.65, 0.65, 0.16), stone, root)
    cube("WeaponRack", (0.0, 3.0, 0.45), (2.4, 0.18, 0.90), timber, root)
    cube("Banner", (0.0, 3.15, 1.65), (1.30, 0.06, 1.10), cloth, root)
    for name, location in (
        ("PlayerSpawn", (0.0, -1.0, 0.0)),
        ("EnemySpawn1", (0.0, 1.0, 0.0)),
        ("EnemySpawn2", (1.4, 1.8, 0.0)),
        ("EnemySpawn3", (-1.4, 1.8, 0.0)),
        ("WeaponSocket", (0.0, 3.0, 1.0)),
    ):
        empty(name, root, location)


def export(output: Path) -> None:
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.gltf(
        filepath=str(output),
        export_format="GLB",
        use_selection=True,
        export_yup=True,
        export_extras=True,
    )
    if not output.is_file() or output.stat().st_size == 0:
        raise RuntimeError(f"Blender did not produce a non-empty GLB: {output}")
    if output.stat().st_size > MAX_BYTES:
        raise RuntimeError(f"Wave 2B asset exceeds 10 MB: {output} ({output.stat().st_size} bytes)")
    if output.read_bytes()[:4] != b"glTF":
        raise RuntimeError(f"Output is not a glTF binary: {output}")
    print(f"Wave 2B Blender output: {output} ({output.stat().st_size} bytes)")


def main() -> None:
    arguments = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    parser = argparse.ArgumentParser()
    parser.add_argument("--output", required=True)
    args = parser.parse_args(arguments)
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    output = Path(args.output).resolve()
    output.parent.mkdir(parents=True, exist_ok=True)
    if "prop" in output.stem.lower():
        build_props()
    else:
        build_weapons()
    export(output)


if __name__ == "__main__":
    main()
