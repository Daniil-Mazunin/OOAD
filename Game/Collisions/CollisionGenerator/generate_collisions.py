from __future__ import annotations

import argparse
import json
import math
from pathlib import Path

ORIENTATION_COUNT = 8
INTERSECTION_EPSILON = 1e-9

DEFAULT_SHAPES: dict[str, list[tuple[int, int]]] = {
    "Ship": [(-1, 0), (0, 0), (1, 0), (0, 1)],
    "Torpedo": [(0, 0)],
    "Asteroid": [(0, 0), (1, 0), (0, 1), (1, 1)],
}


def round_away_from_zero(value: float) -> int:
    if value >= 0.0:
        return int(math.floor(value + 0.5))
    return int(math.ceil(value - 0.5))


def rotate_cells(cells: list[tuple[int, int]], angle_index: int) -> list[tuple[int, int]]:
    radians = (angle_index * math.pi * 2.0) / ORIENTATION_COUNT
    cos_a = math.cos(radians)
    sin_a = math.sin(radians)
    rotated: set[tuple[int, int]] = set()
    for x, y in cells:
        rx = round_away_from_zero(x * cos_a - y * sin_a)
        ry = round_away_from_zero(x * sin_a + y * cos_a)
        rotated.add((rx, ry))
    return sorted(rotated)


def compute_bounds(cells: list[tuple[int, int]]) -> tuple[int, int, int, int]:
    xs = [c[0] for c in cells]
    ys = [c[1] for c in cells]
    return min(xs), min(ys), max(xs), max(ys)


def intersect_axis(p: int, dv: int, t_min: float, t_max: float) -> tuple[bool, float, float]:
    if dv == 0:
        return p == 0, t_min, t_max

    if dv > 0:
        lo = (-1.0 - p) / dv
        hi = (1.0 - p) / dv
    else:
        lo = (1.0 - p) / dv
        hi = (-1.0 - p) / dv

    if lo > t_min:
        t_min = lo
    if hi < t_max:
        t_max = hi

    return t_min + INTERSECTION_EPSILON < t_max, t_min, t_max


def cells_collide_during_step(px: int, py: int, dvx: int, dvy: int) -> bool:
    ok, t_min, t_max = intersect_axis(px, dvx, 0.0, 1.0)
    if not ok:
        return False

    ok, t_min, t_max = intersect_axis(py, dvy, t_min, t_max)
    if not ok:
        return False

    return t_min + INTERSECTION_EPSILON < t_max


def compute_swept_zero_offsets(dvx: int, dvy: int) -> list[tuple[int, int]]:
    min_px = -max(0, dvx)
    max_px = -min(0, dvx)
    min_py = -max(0, dvy)
    max_py = -min(0, dvy)

    offsets: list[tuple[int, int]] = []
    for px in range(min_px, max_px + 1):
        for py in range(min_py, max_py + 1):
            if cells_collide_during_step(px, py, dvx, dvy):
                offsets.append((px, py))
    return offsets


def load_shapes(config_path: Path) -> list[tuple[str, list[tuple[int, int]]]]:
    with config_path.open("r", encoding="utf-8") as handle:
        raw = json.load(handle)

    if not isinstance(raw, dict) or not raw:
        raise ValueError("Shape configuration must be a non-empty JSON object.")

    shapes: list[tuple[str, list[tuple[int, int]]]] = []
    for shape_id, raw_cells in raw.items():
        if not isinstance(shape_id, str) or not shape_id.strip():
            raise ValueError("Shape identifier must be a non-empty string.")
        if not isinstance(raw_cells, list) or not raw_cells:
            raise ValueError(f"Shape '{shape_id}' must contain at least one cell.")
        parsed_cells: set[tuple[int, int]] = set()
        for pair in raw_cells:
            if not isinstance(pair, (list, tuple)) or len(pair) != 2:
                raise ValueError(f"Shape '{shape_id}' cells must be 2-element coordinate pairs.")
            parsed_cells.add((int(pair[0]), int(pair[1])))
        cells = sorted(parsed_cells)
        shapes.append((shape_id, cells))
    return shapes


def sorted_default_shapes() -> list[tuple[str, list[tuple[int, int]]]]:
    return [(shape_id, sorted(set(cells))) for shape_id, cells in DEFAULT_SHAPES.items()]


def generate_collision_file(config_path: Path | None, output_path: Path, max_relative_speed: int) -> int:
    if max_relative_speed < 0:
        raise ValueError("Maximum relative speed must be non-negative.")

    shapes = load_shapes(config_path) if config_path is not None else sorted_default_shapes()
    shape_count = len(shapes)

    rotated_by_slot: list[list[tuple[int, int]]] = []
    bounds_by_slot: list[tuple[int, int, int, int]] = []
    for _, cells in shapes:
        for angle_index in range(ORIENTATION_COUNT):
            rotated = rotate_cells(cells, angle_index)
            rotated_by_slot.append(rotated)
            bounds_by_slot.append(compute_bounds(rotated))

    swept_cache: dict[tuple[int, int], list[tuple[int, int]]] = {}
    for dvx in range(-max_relative_speed, max_relative_speed + 1):
        for dvy in range(-max_relative_speed, max_relative_speed + 1):
            swept_cache[(dvx, dvy)] = compute_swept_zero_offsets(dvx, dvy)

    output_path.parent.mkdir(parents=True, exist_ok=True)
    collision_count = 0

    with output_path.open("w", encoding="utf-8", newline="\n") as out:
        out.write("VERSION 1\n")
        out.write(f"MAX_SPEED {max_relative_speed}\n")
        out.write(f"SHAPES {shape_count}\n")

        for shape_idx, (shape_id, _) in enumerate(shapes):
            out.write(f"SHAPE {shape_idx} {shape_id}\n")
            for angle_idx in range(ORIENTATION_COUNT):
                slot = shape_idx * ORIENTATION_COUNT + angle_idx
                min_x, min_y, max_x, max_y = bounds_by_slot[slot]
                out.write(f"BOUNDS {shape_idx} {angle_idx} {min_x} {min_y} {max_x} {max_y}\n")

        total_slots = shape_count * ORIENTATION_COUNT
        for slot_a in range(total_slots):
            shape_a, angle_a = divmod(slot_a, ORIENTATION_COUNT)
            cells_a = rotated_by_slot[slot_a]

            for slot_b in range(total_slots):
                shape_b, angle_b = divmod(slot_b, ORIENTATION_COUNT)
                cells_b = rotated_by_slot[slot_b]

                minkowski_diff = sorted({(ax - bx, ay - by) for ax, ay in cells_a for bx, by in cells_b})

                for (dvx, dvy), swept_offsets in swept_cache.items():
                    colliding_deltas: set[tuple[int, int]] = set()
                    for ox, oy in minkowski_diff:
                        for px, py in swept_offsets:
                            colliding_deltas.add((ox + px, oy + py))

                    if not colliding_deltas:
                        continue

                    coords = " ".join(f"{dx} {dy}" for dx, dy in sorted(colliding_deltas))
                    out.write(f"C {shape_a} {angle_a} {shape_b} {angle_b} {dvx} {dvy} {coords}\n")
                    collision_count += len(colliding_deltas)

    return collision_count


def main() -> None:
    script_dir = Path(__file__).resolve().parent
    parser = argparse.ArgumentParser(description="Generate discrete collision dataset file.")
    parser.add_argument(
        "--config",
        type=Path,
        default=None,
        help="Optional path to JSON file with shape cell definitions.",
    )
    parser.add_argument(
        "--output",
        type=Path,
        default=script_dir / "collisions.txt",
        help="Path to output collision dataset file.",
    )
    parser.add_argument(
        "--max-speed",
        type=int,
        default=4,
        help="Maximum relative velocity component magnitude.",
    )
    args = parser.parse_args()

    count = generate_collision_file(args.config, args.output, args.max_speed)
    print(f"Generated collision records: {count}, max_speed={args.max_speed}, output={args.output}")


if __name__ == "__main__":
    main()
