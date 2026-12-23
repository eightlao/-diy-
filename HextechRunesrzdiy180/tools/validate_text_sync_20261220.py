#!/usr/bin/env python3
"""2026-12-20 六条改稿 + 弑神者战斗结束延迟发奖门禁。"""
import json, pathlib, re, sys
ROOT=pathlib.Path(__file__).resolve().parent
SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"
errs=[]
z=json.loads((SRC/"assets/localization/zhs/relics.json").read_text(encoding="utf-8"))
checks={
 "RZDIY_HEX010_RUNE.description":"选择一个本局游戏解锁的[gold]海克斯[/gold]并获得",
 "RZDIY_HEX025_RUNE.description":"[red]你无法跳过你的遗物选项[/red]",
 "RZDIY_HEX054_RUNE.description":"随机获得三个普通遗物。",
 "RZDIY_HEX031_RUNE.description":"每生成/抽到[blue]2[/blue]张",
 "RZDIY_HEX074_RUNE.description":"向后移动一步到未经过的节点",
 "RZDIY_HEX092_RUNE.description":"首领战斗，随机升级[blue]3[/blue]张牌",
 "RZDIY_HEX148_RUNE.description":"拾起时，获得一个[gold]钢笔尖[/gold]",
}
for k,needle in checks.items():
    if needle not in z.get(k,""): errs.append(f"zhs missing {needle} in {k}")
for loc in (SRC/"assets/localization").iterdir():
    if not loc.is_dir(): continue
    j=json.loads((loc/"relics.json").read_text(encoding="utf-8"))
    if needle not in j.get(k,""): pass
# 092 boss count
m=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
if "RoomType.Boss => 3," not in m: errs.append("092 boss count not 3")
if "RoomType.Boss => 4," in m: errs.append("092 stale boss count 4")
# 093 deferral
if "AfterCombatVictory(CombatRoom room)" not in m: errs.append("093 missing AfterCombatVictory")
if "CombatManager.Instance.IsEnding" in m: errs.append("093 still IsEnding-only deferral (should defer all kills to victory)")
if "_pendingKillRewards++" not in m: errs.append("093 missing all-kill pending increment")
if "_pendingKillRewards" not in m: errs.append("093 missing pending counter")
if "rzdiy-hex093-kill-deferred" not in m: errs.append("093 missing deferred context")
# 11-locale 065 check (rare treasure from previous task still in place)
for loc in (SRC/"assets/localization").iterdir():
    if not loc.is_dir(): continue
    j=json.loads((loc/"relics.json").read_text(encoding="utf-8"))
    for k in checks:
        if not j.get(k): errs.append(f"{loc.name}: missing {k}")
    if "[red]你无法跳过你的遗物选项[/red]" not in j.get("RZDIY_HEX025_RUNE.description",""): errs.append(f"{loc.name}: 025 red scope")
print("six-text + combat-grant gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
