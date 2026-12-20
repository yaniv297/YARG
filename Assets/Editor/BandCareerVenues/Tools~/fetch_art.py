"""Fetch the CC0 art Band Career's venue generator uses, from Poly Haven's official API.

Run: python -I fetch_art.py <YARG project folder> <sources.csv path>
Puts textures under Assets/BandCareerVenueArt/PolyHaven/textures/<id>/ and models under
Assets/BandCareerVenueArt/PolyHaven/models/<id>/ (1k), and writes one row per asset to sources.csv.
Everything on Poly Haven is CC0 (https://polyhaven.com/license).
"""
import csv, json, os, sys, time, urllib.request

TEXTURES = [
    # walls
    "red_brick_03", "dark_brick_wall", "painted_brick", "whitewashed_brick", "decrepit_wallpaper",
    "plastered_wall_02", "beige_wall_001", "concrete_wall_008", "wood_plank_wall", "patterned_plaster_wall",
    "corrugated_iron_02", "brick_wall_02",
    # floors
    "wood_floor_worn", "dark_wooden_planks", "old_wood_floor", "wood_floor", "concrete_floor_worn_001",
    "dirty_concrete", "dirty_carpet", "rubber_tiles", "black_painted_planks", "sparse_grass", "metal_plate",
    "worn_planks",
    # fabric
    "velour_velvet", "leather_red_02",
]
MODELS = [
    "bar_chair_round_01", "metal_stool_01", "round_wooden_table_01", "Chandelier_02", "lantern_chandelier_01",
    "caged_hanging_light", "hanging_industrial_lamp", "mounted_fluorescent_lights", "modular_industrial_pipes_01",
    "dartboard", "hanging_picture_frame_01", "hanging_picture_frame_02", "Barrel_01", "trashbag",
    "wooden_crate_01", "plastic_crate_01", "industrial_wall_lamp", "Sofa_01", "painted_wooden_bench",
    "wine_bottles_01", "flood_lights",
]
UA = {"User-Agent": "BandCareerVenueGenerator/1.0"}


def get(url):
    for attempt in range(4):
        try:
            with urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=120) as r:
                return r.read()
        except Exception as e:  # network hiccup: retry
            if attempt == 3:
                raise
            time.sleep(2 + attempt * 3)


def save(url, path):
    if os.path.exists(path) and os.path.getsize(path) > 0:
        return
    os.makedirs(os.path.dirname(path), exist_ok=True)
    data = get(url)
    with open(path, "wb") as f:
        f.write(data)


def main():
    project, sources = sys.argv[1], sys.argv[2]
    root = os.path.join(project, "Assets", "BandCareerVenueArt", "PolyHaven")
    rows = []
    for tid in TEXTURES:
        files = json.loads(get(f"https://api.polyhaven.com/files/{tid}"))
        info = json.loads(get(f"https://api.polyhaven.com/info/{tid}"))
        out = os.path.join(root, "textures", tid)
        for key, short in (("Diffuse", "diff"), ("nor_gl", "nor"), ("Rough", "rough")):
            if key not in files:
                continue
            entry = files[key]["1k"]
            fmt = "jpg" if "jpg" in entry else "png"
            save(entry[fmt]["url"], os.path.join(out, f"{tid}_{short}.{fmt}"))
        rows.append(["texture", tid, info.get("name", tid), "; ".join(info.get("authors", {}).keys()),
                     f"https://polyhaven.com/a/{tid}", "CC0 1.0", f"Assets/BandCareerVenueArt/PolyHaven/textures/{tid}"])
        print("texture", tid, flush=True)
    for mid in MODELS:
        files = json.loads(get(f"https://api.polyhaven.com/files/{mid}"))
        info = json.loads(get(f"https://api.polyhaven.com/info/{mid}"))
        out = os.path.join(root, "models", mid)
        fbx = files["fbx"]["1k"]["fbx"]
        save(fbx["url"], os.path.join(out, os.path.basename(fbx["url"])))
        for rel, inc in fbx.get("include", {}).items():
            save(inc["url"], os.path.join(out, rel))
        rows.append(["model", mid, info.get("name", mid), "; ".join(info.get("authors", {}).keys()),
                     f"https://polyhaven.com/a/{mid}", "CC0 1.0", f"Assets/BandCareerVenueArt/PolyHaven/models/{mid}"])
        print("model", mid, flush=True)
    with open(sources, "w", newline="", encoding="utf-8") as f:
        w = csv.writer(f)
        w.writerow(["kind", "id", "name", "authors", "source", "licence", "local_path"])
        w.writerows(rows)
        w.writerow(["generated", "BandCareerVenues", "Procedural geometry, people, instruments, palettes and shaders",
                    "made in code by the venue generator", "Assets/Editor/BandCareerVenues", "own work (CC0)", "-"])


if __name__ == "__main__":
    main()
