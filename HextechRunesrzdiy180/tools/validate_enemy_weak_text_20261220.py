#!/usr/bin/env python3
"""敌方弱击 E74 新文本同步门禁（2026-12-20）"""
import json, pathlib, sys
ROOT=pathlib.Path(__file__).resolve().parent
SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"
new="给予[gold]虚弱[/gold]时，使其层数翻倍。"
old="敌人给予你的[gold]虚弱[/gold]层数翻倍。"
errs=[]
for loc in (SRC/"assets/localization").iterdir():
    if not loc.is_dir(): continue
    r=json.loads((loc/"relics.json").read_text(encoding="utf-8"))
    p=json.loads((loc/"powers.json").read_text(encoding="utf-8"))
    if r.get("RZDIY_HEX042_RUNE.description")!=new: errs.append(f"{loc.name}: relics 042 != new")
    if p.get("RZDIY_HEX042_ENEMY_POWER.description")!=new: errs.append(f"{loc.name}: powers 042 != new")
if old in (SRC/"assets/localization/zhs/relics.json").read_text(encoding="utf-8"): errs.append("old text still in zhs relics")
print("enemy weak text gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:20]: print("ERR",e)
sys.exit(1 if errs else 0)
