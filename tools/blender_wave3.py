"""Blender 4.5 LTS Wave 3A fort, cave, and stealth-prop blockout bake.

The recipe creates original texture-free geometry. Fort modules carry explicit
2 m-grid, LOD, and convex-collision metadata for the Godot blockout adapter.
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
        shader.inputs["Roughness"].default_value = 0.72
    return result


def empty(
    name: str,
    parent: bpy.types.Object | None = None,
    location: tuple[float, float, float] = (0.0, 0.0, 0.0),
) -> bpy.types.Object:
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
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, 0.0))
    result = bpy.context.object
    result.name = name
    result.parent = parent
    result.location = location
    result.scale = scale
    result.data.materials.append(mat)
    return result


def cylinder(
    name: str,
    location: tuple[float, float, float],
    radius: float,
    depth: float,
    mat: bpy.types.Material,
    parent: bpy.types.Object | None = None,
    vertices: int = 12,
) -> bpy.types.Object:
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=vertices,
        radius=radius,
        depth=depth,
        location=(0.0, 0.0, 0.0),
    )
    result = bpy.context.object
    result.name = name
    result.parent = parent
    result.location = location
    result.data.materials.append(mat)
    return result


def module_root(name: str, module_id: str, x: float) -> bpy.types.Object:
    root = empty(name, location=(x, 0.0, 0.0))
    root["module_id"] = module_id
    root["grid_size_m"] = 2.0
    root["lod_count"] = 3
    root["collider_type"] = "convex"
    return root


def add_module_geometry(
    root: bpy.types.Object,
    kind: str,
    stone: bpy.types.Material,
    dark_stone: bpy.types.Material,
) -> None:
    """Build three explicit LOD roots and a convex blockout collision proxy."""
    for lod in range(3):
        lod_root = empty(f"{root.name}_LOD{lod}", root)
        lod_root["lod_level"] = lod
        prefix = f"{root.name}_LOD{lod}"
        if kind == "gate":
            cube(f"{prefix}_PillarLeft", (-2.0, 0.0, 2.0), (2.0, 2.0, 4.0), stone, lod_root)
            cube(f"{prefix}_PillarRight", (2.0, 0.0, 2.0), (2.0, 2.0, 4.0), stone, lod_root)
            if lod < 2:
                cube(f"{prefix}_Arch", (0.0, 0.0, 4.0), (6.0, 2.0, 2.0), dark_stone, lod_root)
        elif kind == "wall":
            cube(f"{prefix}_Wall", (0.0, 0.0, 2.0), (4.0, 2.0, 4.0), stone, lod_root)
            if lod == 0:
                cube(f"{prefix}_Coping", (0.0, 0.0, 4.2), (4.0, 2.0, 0.4), dark_stone, lod_root)
        elif kind == "battlement":
            cube(f"{prefix}_Base", (0.0, 0.0, 1.0), (4.0, 2.0, 2.0), stone, lod_root)
            for index, x in enumerate((-1.5, 0.0, 1.5)):
                if lod == 2 and index == 1:
                    continue
                cube(f"{prefix}_Merlon{index}", (x, 0.0, 2.5), (1.0, 2.0, 1.0), dark_stone, lod_root)
        elif kind == "tower":
            cylinder(f"{prefix}_Tower", (0.0, 0.0, 3.0), 2.0 if lod == 0 else 1.8, 6.0, stone, lod_root, vertices=16 if lod == 0 else 8)
            if lod < 2:
                cylinder(f"{prefix}_Cap", (0.0, 0.0, 6.2), 2.3, 0.4, dark_stone, lod_root, vertices=16 if lod == 0 else 8)
        elif kind == "postern":
            cube(f"{prefix}_Left", (-1.5, 0.0, 1.5), (1.0, 2.0, 3.0), stone, lod_root)
            cube(f"{prefix}_Right", (1.5, 0.0, 1.5), (1.0, 2.0, 3.0), stone, lod_root)
            if lod < 2:
                cube(f"{prefix}_Lintel", (0.0, 0.0, 3.2), (4.0, 2.0, 0.8), dark_stone, lod_root)
        elif kind == "vault":
            cylinder(f"{prefix}_Vault", (0.0, 0.0, 2.0), 2.0, 4.0, dark_stone, lod_root, vertices=16 if lod == 0 else 8)
            if lod == 0:
                cube(f"{prefix}_Door", (0.0, -2.05, 1.5), (2.0, 0.2, 3.0), stone, lod_root)
        elif kind == "cave":
            # A segmented convex blockout tunnel; the playable route is assembled in Wave 3B.
            for index, y in enumerate((-2.0, 0.0, 2.0)):
                if lod == 2 and index == 1:
                    continue
                cube(f"{prefix}_Floor{index}", (0.0, y, -0.5), (4.0, 2.0, 1.0), dark_stone, lod_root)
                cube(f"{prefix}_WallLeft{index}", (-2.0, y, 1.5), (1.0, 2.0, 4.0), stone, lod_root)
                cube(f"{prefix}_WallRight{index}", (2.0, y, 1.5), (1.0, 2.0, 4.0), stone, lod_root)
            if lod < 2:
                cube(f"{prefix}_Roof", (0.0, 0.0, 3.5), (4.0, 6.0, 1.0), stone, lod_root)

    collider = cube(
        f"{root.name}_Collider_Convex_LOD0",
        (0.0, 0.0, 2.0),
        (4.0, 4.0, 4.0),
        dark_stone,
        root,
    )
    collider["collision_shape"] = "convex"
    collider["lod_level"] = 0
    collider["runtime_hidden"] = True
    collider.display_type = "WIRE"
    collider.hide_render = True


def build_fort_kit() -> None:
    stone = material("Wave3_Basalt", (0.20, 0.22, 0.24))
    dark = material("Wave3_WetBasalt", (0.10, 0.12, 0.14))
    root = empty("Wave3_Sahyadri_Fort_Cave_Kit")
    root["asset_set"] = "wave3_fort_cave_kit"
    root["grid_size_m"] = 2.0
    specifications = (
        ("Gomukhi_Gate", "gomukhi_gate", "gate"),
        ("Tatbandi_Wall", "tatbandi_wall", "wall"),
        ("Charya_Battlement", "charya_battlement", "battlement"),
        ("Buruj_Tower", "buruj_tower", "tower"),
        ("Chor_Darwaja_Postern", "chor_darwaja_postern", "postern"),
        ("Toffkhaana_Vault", "toffkhaana_vault", "vault"),
        ("Basalt_Cave_Tunnel", "basalt_cave_tunnel", "cave"),
    )
    for index, (name, module_id, kind) in enumerate(specifications):
        module = module_root(name, module_id, index * 8.0)
        module.parent = root
        add_module_geometry(module, kind, stone, dark)
        empty(f"RouteMarker_{module_id}", module, (0.0, -3.0, 0.0))


def build_stealth_props() -> None:
    steel = material("Wave3_Steel", (0.55, 0.62, 0.68), metallic=0.7)
    timber = material("Wave3_MashalWood", (0.24, 0.12, 0.055))
    cloth = material("Wave3_MashalCloth", (0.55, 0.12, 0.055))
    root = empty("Wave3_Stealth_Props")
    root["asset_set"] = "wave3_stealth_props"

    wagh = empty("Wagh_Nakh", root, (-2.0, 0.0, 0.0))
    wagh["prop_id"] = "wagh_nakh"
    cube("Wagh_Nakh_Blade", (0.0, 0.0, 0.35), (0.10, 0.08, 0.70), steel, wagh)
    cube("Wagh_Nakh_Guard", (0.0, 0.0, 0.0), (0.55, 0.12, 0.10), steel, wagh)
    cylinder("Wagh_Nakh_Grip", (0.0, 0.0, -0.35), 0.07, 0.60, timber, wagh, vertices=10)
    empty("WaghNakhSocket", wagh, (0.0, 0.0, -0.70))

    mashal = empty("Mashal", root, (2.0, 0.0, 0.0))
    mashal["prop_id"] = "mashal"
    cylinder("Mashal_Handle", (0.0, 0.0, 0.0), 0.09, 1.40, timber, mashal, vertices=10)
    cylinder("Mashal_Head", (0.0, 0.0, 0.85), 0.22, 0.35, cloth, mashal, vertices=12)
    empty("MashalSocket", mashal, (0.0, 0.0, 0.85))
    empty("MashalFlame", mashal, (0.0, 0.0, 1.15))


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
        raise RuntimeError(f"Wave 3A asset exceeds 10 MB: {output} ({output.stat().st_size} bytes)")
    if output.read_bytes()[:4] != b"glTF":
        raise RuntimeError(f"Output is not a glTF binary: {output}")
    print(f"Wave 3A Blender output: {output} ({output.stat().st_size} bytes)")


def main() -> None:
    arguments = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    parser = argparse.ArgumentParser()
    parser.add_argument("--output", required=True)
    args = parser.parse_args(arguments)
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    output = Path(args.output).resolve()
    output.parent.mkdir(parents=True, exist_ok=True)
    if "props" in output.stem.lower():
        build_stealth_props()
    else:
        build_fort_kit()
    export(output)


if __name__ == "__main__":
    main()
