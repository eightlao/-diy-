#!/usr/bin/env python3
"""敌方海克斯多出一栏悬浮提示的回归门禁（2026-12-19）。
官方 GetEnemyHexHoverTips 会给外部敌方 hex 自动追加 Power 提示，导致多一栏并暴露 missing powers key。
我们的扩展包必须安装 PackEnemyHexPowerHoverFix 兜底过滤；并且 13 个 enemy power 的 powers.json 必须有 title/description。
"""
import json, pathlib, sys
HERE = pathlib.Path(__file__).resolve().parent
SRC = HERE.parent / "repo" / "HextechRunesrzdiy180"
P = SRC / "src" / "Hooks" / "PackEnemyHexPowerHoverFix.cs"
errs = []
if not P.exists(): errs.append("missing PackEnemyHexPowerHoverFix.cs")
else:
    s = P.read_text(encoding="utf-8")
    if "GetEnemyHexPowerHoverTipTypes" not in s: errs.append("hover patch missing target")
    if "Array.Empty<Type>()" not in s: errs.append("hover patch does not clear extra power tips")
    if "GetEnemyHexHoverTipsPostfix" not in s: errs.append("missing top-level GetEnemyHexHoverTips postfilter (round84)")
me = (SRC/"src"/"ModEntry.cs").read_text(encoding="utf-8")
if "PackEnemyHexPowerHoverFix.Apply" not in me: errs.append("ModEntry missing PackEnemyHexPowerHoverFix.Apply")
names = ["036","042","044","048","095","120","121","124","125","126","128","140","146"]
for loc in (SRC/"assets"/"localization").iterdir():
    if not loc.is_dir(): continue
    j = json.loads((loc/"powers.json").read_text(encoding="utf-8"))
    for n in names:
        k = f"RZDIY_HEX{n}_ENEMY_POWER"
        if k+".title" not in j or k+".description" not in j: errs.append(f"{loc.name}: missing {k} loc")
print(f"enemy hover gate: {'PASS' if not errs else 'FAIL'} errors={len(errs)}")
for e in errs[:20]: print("ERR",e)
sys.exit(1 if errs else 0)
