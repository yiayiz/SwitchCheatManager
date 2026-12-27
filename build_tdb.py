# -*- coding: utf-8 -*-
"""Build a compact titledb.json cache from a blawar/titledb US.en.json file.

Usage:
    python build_tdb.py <US.en.json> <titledb.json>
"""
import io
import json
import os
import sys


def main():
    if len(sys.argv) < 3:
        print("Usage: python build_tdb.py <US.en.json> <titledb.json>")
        return 1

    src, out = sys.argv[1], sys.argv[2]
    with io.open(src, encoding="utf-8") as f:
        data = json.load(f)

    cache = {}
    for key, value in data.items():
        if not isinstance(value, dict):
            continue
        tid = value.get("id") or key
        name = value.get("name") or ""
        if not tid or not name:
            continue
        cat = value.get("category")
        if isinstance(cat, list):
            cat = cat[0] if cat else ""
        cache[tid] = [name, value.get("iconUrl") or "", cat or ""]

    with io.open(out, "w", encoding="utf-8") as f:
        json.dump(cache, f, ensure_ascii=False, separators=(",", ":"))

    print("titledb entries:", len(cache), "MB:", round(os.path.getsize(out) / 1024 / 1024, 1))
    return 0


if __name__ == "__main__":
    sys.exit(main())
