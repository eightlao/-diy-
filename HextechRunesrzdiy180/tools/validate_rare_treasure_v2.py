#!/usr/bin/env python3
"""稀世珍宝 v2（2026-12-20）门禁：
- 65% 双宝箱、随机把 18 个非宝箱普通节点改 Treasure（StableRandom）
- 11 语 description 含 65% 且无旧 40% / 旧“额外增加”文字
"""
import json, pathlib, re, sys
ROOT = pathlib.Path(__file__).resolve().parent
SRC = ROOT.parent / "repo" / "HextechRunesrzdiy180"
errs=[]
r=(SRC/"src/Runes/RareTreasureRune.cs").read_text(encoding="utf-8")
if "DoubleTreasureChancePercent = 65" not in r: errs.append("chance not 65")
if "40%" in r: errs.append("old 40% comment still present")
m=(SRC/"src/Map/HextechMapAugmentation.cs").read_text(encoding="utf-8")
if "ConvertNodes(runState, MapPointType.Treasure, 18" not in m: errs.append("rare treasure not calling random ConvertNodes(runState,...)")
if '"rare-treasure-nodes"' not in m: errs.append("missing stable random salt")
if "HextechStableRandom.Index(" not in m: errs.append("missing stable random pick")
for loc in (SRC/"assets/localization").iterdir():
    if not loc.is_dir(): continue
    j=json.loads((loc/"relics.json").read_text(encoding="utf-8"))
    s=j.get("RARE_TREASURE_RUNE.description","")
    if "65%" not in s: errs.append(f"{loc.name}: no 65%")
    if "[blue]18[/blue]" not in s: errs.append(f"{loc.name}: missing 18 nodes")
    if "40%" in s: errs.append(f"{loc.name}: still 40%")
    if "额外增加" in s or "extra Treasure chest" in s: errs.append(f"{loc.name}: old wording remains")
print("rare treasure v2 gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:20]: print("ERR",e)
sys.exit(1 if errs else 0)
