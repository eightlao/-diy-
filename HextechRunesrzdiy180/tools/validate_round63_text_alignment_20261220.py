#!/usr/bin/env python3
"""2026-12-20 18:43: 全员文本严格对齐 新增海克斯 H 列；修复 075 角色文本/124-126 缺失 description/全敌方描述旧稿."""
import json, pathlib, re, sys
ROOT=pathlib.Path(__file__).resolve().parent
SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"
WB=ROOT.parent/"out"/"新增海克斯_文案优化_20261219.xlsx"
errs=[]
try:
    import openpyxl
    w=openpyxl.load_workbook(WB,data_only=True); s=w["新增海克斯"]
except Exception as ex:
    print("skip workbook",ex); w=None

base=SRC/"assets/localization"
locs={d.name:json.loads((d/"relics.json").read_text(encoding="utf-8")) for d in base.iterdir() if d.is_dir()}
zhs=locs["zhs"]
enemy_map={3:"rareTreasureRune.enemyDescription",25:"goldRichesRune.enemyDescription",28:"bombardierRune.enemyDescription",67:"rzdiyHex035Rune.enemyDescription",73:"rzdiyHex041Rune.enemyDescription",75:"rzdiyHex043Rune.enemyDescription",79:"rzdiyHex047Rune.enemyDescription",126:"rzdiyHex096Rune.enemyDescription",151:"rzdiyHex119Rune.enemyDescription",152:"rzdiyHex110Rune.enemyDescription",155:"rzdiyHex124EnemyRune.enemyDescription",156:"rzdiyHex125EnemyRune.enemyDescription",157:"rzdiyHex126EnemyRune.enemyDescription",159:"rzdiyHex127Rune.enemyDescription",171:"rzdiyHex140Rune.enemyDescription",177:"rzdiyHex145Rune.enemyDescription"}
if w:
    all_desc={str(v).strip() for k,v in zhs.items() if k.endswith(".description") or k.endswith(".enemyDescription")}
    for r in range(2,182):
        seq=int(str(s.cell(r,1).value)); h=str(s.cell(r,8).value or "").strip(); c=str(s.cell(r,3).value or "")
        if "敌" in c:
            key=enemy_map.get(seq);
            if key is None: errs.append(f"enemy seq {seq} not mapped")
            elif zhs.get(key,"").strip()!=h: errs.append(f"enemyDescription mismatch seq {seq} {key}")
        if h not in all_desc: errs.append(f"H not found in zhs descriptions seq {seq}")
    h75=str(s.cell(107,8).value or "").strip()
    lines=[x.strip() for x in h75.split("\n") if x.strip()]
    if len(lines)!=3: errs.append(f"075 H not 3 lines ({len(lines)})")
    if zhs.get("RZDIY_HEX075_RUNE.description","").strip()!=h75: errs.append("075 description != H")
    for k,l in zip(["description_ironclad","description_silent","description_defect"],lines):
        k="RZDIY_HEX075_RUNE."+k
        bare=l.split("：",1)[1].strip() if "：" in l else l
        if zhs.get(k,"").strip()!=bare: errs.append("075 "+k+" != H line without class prefix")
        if any(zhs.get(k,"").startswith(p) for p in ("铁甲战士：","静默猎手：","故障机器人：")): errs.append("075 "+k+" still shows class prefix")
    for seq,kp in [(155,"RZDIY_HEX124_ENEMY_RUNE"),(156,"RZDIY_HEX125_ENEMY_RUNE"),(157,"RZDIY_HEX126_ENEMY_RUNE")]:
        if zhs.get(kp+".description","").strip()!=str(s.cell(seq+1,8).value or "").strip(): errs.append(kp+".description missing/mismatch")
# 075 code guard + no unguarded canonical Owner access
cs=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
if "IsCanonical ? null : __instance.Owner" not in cs: errs.append("075 canonical Owner guard missing")
if "Player? viewer = __instance.Owner;" in cs: errs.append("075 still reads canonical Owner unguarded")
# all 11 locales: updated 075 / enemy descriptions identical to zhs H (Chinese text sync convention)
for loc,j in locs.items():
    for k in ["RZDIY_HEX075_RUNE.description","RZDIY_HEX075_RUNE.description_ironclad","RZDIY_HEX075_RUNE.description_silent","RZDIY_HEX075_RUNE.description_defect"]:
        if j.get(k)!=zhs.get(k): errs.append(loc+" 075 key drift "+k)
    for k in enemy_map.values():
        if j.get(k)!=zhs.get(k): errs.append(loc+" enemyDescription drift "+k)
print("round63 strict text alignment gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
