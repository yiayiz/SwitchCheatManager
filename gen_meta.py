# -*- coding: utf-8 -*-
"""Generate meta.json from a merged game list (merged3.json).

Usage:
    python gen_meta.py <merged3.json> <meta.json>
"""
import io
import json
import os
import sys


def main():
    if len(sys.argv) < 3:
        print("Usage: python gen_meta.py <merged3.json> <meta.json>")
        return 1

    src, out = sys.argv[1], sys.argv[2]
    with io.open(src, encoding="utf-8") as f:
        games = json.load(f)

    records = {}
    for game in games:
        tids = game.get("tids") or [game["u"]]
        image = os.path.basename(game.get("i") or "")
        if not image:
            image = tids[0] + ".jpg"
        zh = (game.get("zh") or "").strip()
        en = (game.get("en") or "").strip()
        cat = (game.get("c") or "未分类").strip() or "未分类"
        for tid in tids:
            records[tid] = {"zh": zh, "en": en, "c": cat, "i": image}

    data = {"build": "2026-11-28", "games": records}
    with io.open(out, "w", encoding="utf-8") as f:
        json.dump(data, f, ensure_ascii=False, separators=(",", ":"))

    print("meta entries:", len(records), "size:", os.path.getsize(out))
    return 0


if __name__ == "__main__":
    sys.exit(main())
