import json
import math
import pathlib
import struct
from typing import Iterable


ROOT = pathlib.Path(__file__).resolve().parents[1]
SOURCE_DIR = ROOT / "Assets" / "Frame"
OUTPUT_DIR = SOURCE_DIR / "UnityReady"


COMPONENT_TYPE_INFO = {
    5121: ("B", 1),
    5123: ("H", 2),
    5125: ("I", 4),
    5126: ("f", 4),
}

TYPE_COUNTS = {
    "SCALAR": 1,
    "VEC2": 2,
    "VEC3": 3,
    "VEC4": 4,
}


def normalize_name(name: str) -> str:
    safe = []
    for ch in name:
        if ch.isalnum() or ch in ("_", "-", "."):
            safe.append(ch)
        else:
            safe.append("_")
    return "".join(safe)


def quaternion_to_matrix(qx: float, qy: float, qz: float, qw: float) -> list[list[float]]:
    xx = qx * qx
    yy = qy * qy
    zz = qz * qz
    xy = qx * qy
    xz = qx * qz
    yz = qy * qz
    wx = qw * qx
    wy = qw * qy
    wz = qw * qz

    return [
        [1.0 - 2.0 * (yy + zz), 2.0 * (xy - wz), 2.0 * (xz + wy)],
        [2.0 * (xy + wz), 1.0 - 2.0 * (xx + zz), 2.0 * (yz - wx)],
        [2.0 * (xz - wy), 2.0 * (yz + wx), 1.0 - 2.0 * (xx + yy)],
    ]


def apply_rotation(vec: Iterable[float], matrix: list[list[float]]) -> tuple[float, float, float]:
    x, y, z = vec
    return (
        (matrix[0][0] * x) + (matrix[0][1] * y) + (matrix[0][2] * z),
        (matrix[1][0] * x) + (matrix[1][1] * y) + (matrix[1][2] * z),
        (matrix[2][0] * x) + (matrix[2][1] * y) + (matrix[2][2] * z),
    )


def normalize_vector(vec: tuple[float, float, float]) -> tuple[float, float, float]:
    x, y, z = vec
    mag = math.sqrt((x * x) + (y * y) + (z * z))
    if mag == 0:
        return (0.0, 0.0, 1.0)
    return (x / mag, y / mag, z / mag)


def read_glb(glb_path: pathlib.Path) -> tuple[dict, bytes]:
    data = glb_path.read_bytes()
    magic, version, total_length = struct.unpack_from("<4sII", data, 0)
    if magic != b"glTF" or version != 2 or total_length != len(data):
        raise ValueError(f"Invalid GLB header: {glb_path}")

    offset = 12
    json_chunk_length, json_chunk_type = struct.unpack_from("<I4s", data, offset)
    offset += 8
    if json_chunk_type != b"JSON":
        raise ValueError(f"Missing JSON chunk: {glb_path}")
    document = json.loads(data[offset:offset + json_chunk_length].decode("utf-8"))
    offset += json_chunk_length

    binary_chunk_length, binary_chunk_type = struct.unpack_from("<I4s", data, offset)
    offset += 8
    if binary_chunk_type != b"BIN\x00":
        raise ValueError(f"Missing BIN chunk: {glb_path}")
    binary_blob = data[offset:offset + binary_chunk_length]
    return document, binary_blob


def read_accessor(document: dict, binary_blob: bytes, accessor_index: int) -> list[tuple]:
    accessor = document["accessors"][accessor_index]
    buffer_view = document["bufferViews"][accessor["bufferView"]]
    component_format, component_size = COMPONENT_TYPE_INFO[accessor["componentType"]]
    component_count = TYPE_COUNTS[accessor["type"]]
    element_size = component_size * component_count
    count = accessor["count"]

    buffer_offset = buffer_view.get("byteOffset", 0) + accessor.get("byteOffset", 0)
    stride = buffer_view.get("byteStride", element_size)

    values = []
    for i in range(count):
        start = buffer_offset + (i * stride)
        chunk = binary_blob[start:start + element_size]
        values.append(struct.unpack("<" + (component_format * component_count), chunk))
    return values


def extract_images(document: dict, binary_blob: bytes, output_root: pathlib.Path) -> dict[int, str]:
    image_paths = {}
    for index, image in enumerate(document.get("images", [])):
        buffer_view = document["bufferViews"][image["bufferView"]]
        start = buffer_view.get("byteOffset", 0)
        end = start + buffer_view["byteLength"]
        mime_type = image.get("mimeType", "image/png")
        extension = ".png" if mime_type == "image/png" else ".bin"
        image_name = normalize_name(image.get("name", f"image_{index}")) + extension
        image_path = output_root / image_name
        image_path.write_bytes(binary_blob[start:end])
        image_paths[index] = image_name
    return image_paths


def export_obj(glb_path: pathlib.Path) -> pathlib.Path:
    document, binary_blob = read_glb(glb_path)
    output_root = OUTPUT_DIR / glb_path.stem
    output_root.mkdir(parents=True, exist_ok=True)

    primitive = document["meshes"][0]["primitives"][0]
    positions = read_accessor(document, binary_blob, primitive["attributes"]["POSITION"])
    normals = read_accessor(document, binary_blob, primitive["attributes"]["NORMAL"])
    uvs = read_accessor(document, binary_blob, primitive["attributes"]["TEXCOORD_0"])
    indices = [value[0] for value in read_accessor(document, binary_blob, primitive["indices"])]

    node = document["nodes"][document["scenes"][document.get("scene", 0)]["nodes"][0]]
    rotation = node.get("rotation", [0.0, 0.0, 0.0, 1.0])
    rotation_matrix = quaternion_to_matrix(*rotation)

    rotated_positions = [apply_rotation(position, rotation_matrix) for position in positions]
    rotated_normals = [normalize_vector(apply_rotation(normal, rotation_matrix)) for normal in normals]
    flipped_uvs = [(uv[0], 1.0 - uv[1]) for uv in uvs]

    image_names = extract_images(document, binary_blob, output_root)
    material = document["materials"][primitive["material"]]
    base_color_texture = material["pbrMetallicRoughness"]["baseColorTexture"]["index"]
    normal_texture = material.get("normalTexture", {}).get("index")
    base_color_image = image_names[document["textures"][base_color_texture]["source"]]
    normal_image = None
    if normal_texture is not None:
        normal_image = image_names[document["textures"][normal_texture]["source"]]

    obj_name = normalize_name(glb_path.stem)
    obj_path = output_root / f"{obj_name}.obj"
    mtl_path = output_root / f"{obj_name}.mtl"

    with mtl_path.open("w", encoding="utf-8", newline="\n") as mtl_file:
        mtl_file.write(f"newmtl {obj_name}\n")
        mtl_file.write("Ka 1.0000 1.0000 1.0000\n")
        mtl_file.write("Kd 1.0000 1.0000 1.0000\n")
        mtl_file.write("Ks 0.0000 0.0000 0.0000\n")
        mtl_file.write("d 1.0\n")
        mtl_file.write("illum 2\n")
        mtl_file.write(f"map_Kd {base_color_image}\n")
        if normal_image:
            mtl_file.write(f"map_Bump {normal_image}\n")

    with obj_path.open("w", encoding="utf-8", newline="\n") as obj_file:
        obj_file.write(f"mtllib {mtl_path.name}\n")
        obj_file.write(f"o {obj_name}\n")

        for vx, vy, vz in rotated_positions:
            obj_file.write(f"v {vx:.8f} {vy:.8f} {vz:.8f}\n")
        for tu, tv in flipped_uvs:
            obj_file.write(f"vt {tu:.8f} {tv:.8f}\n")
        for nx, ny, nz in rotated_normals:
            obj_file.write(f"vn {nx:.8f} {ny:.8f} {nz:.8f}\n")

        obj_file.write(f"usemtl {obj_name}\n")
        for i in range(0, len(indices), 3):
            a = indices[i] + 1
            b = indices[i + 1] + 1
            c = indices[i + 2] + 1
            obj_file.write(f"f {a}/{a}/{a} {b}/{b}/{b} {c}/{c}/{c}\n")

    return obj_path


def main() -> None:
    OUTPUT_DIR.mkdir(parents=True, exist_ok=True)
    exported = []
    for glb_path in sorted(SOURCE_DIR.glob("*.glb")):
        exported.append(export_obj(glb_path))

    for obj_path in exported:
        print(obj_path.relative_to(ROOT))


if __name__ == "__main__":
    main()
