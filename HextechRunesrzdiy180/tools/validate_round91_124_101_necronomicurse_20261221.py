#!/usr/bin/env python3
"""2026-12-21 16:55: round91 — 祸不单行 E符号对齐；耀变结晶 15 伤害格挡前结算；死灵诅咒 永恒词条置顶 + 原版文本."""
import json,pathlib,sys
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
new124="当你生成/获得/抽到一张[gold]状态牌[/gold]时，随机生成[blue]1/1/2[/blue]张[gold]状态牌[/gold]到弃牌堆中。"
old124="当你生成、获得或抽到一张[gold]状态牌[/gold]"
for d in (SRC/"assets/localization").iterdir():
    if not d.is_dir(): continue
    for f in ["relics.json","powers.json"]:
        j=json.loads((d/f).read_text(encoding="utf-8"))
        for k,v in j.items():
            if "124" in k and isinstance(v,str) and ("状态牌" in v):
                if v!=new124: errs.append(d.name+" "+f+" "+k+" != slash E text: "+v[:90])
        raw=(d/f).read_text(encoding="utf-8")
        if old124 in raw: errs.append(d.name+" "+f+" old 124 punctuation remains")
    c=json.loads((d/"cards.json").read_text(encoding="utf-8"))
    if c.get("RZDIY_NECRONOMICURSE_CARD.description")!="这个[gold]诅咒[/gold]无法逃脱。": errs.append(d.name+" curse desc != original aligned")
    if "当这张牌被" in c.get("RZDIY_NECRONOMICURSE_CARD.description",""): errs.append(d.name+" old curse desc remains")
# 101: AfterCombatEnd (before player block clear), blockable ValueProp.Unpowered
s=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_093_115.cs").read_text(encoding="utf-8")
i=s.index("public sealed partial class RzdiyHex101Rune"); j=s.index("public sealed partial class RzdiyHex102Rune",i); b=s[i:j]
if "public override async Task AfterCombatVictory" in b: errs.append("101 still override AfterCombatVictory (block already cleared)")
if "public override async Task AfterCombatEnd(CombatRoom room)" not in b: errs.append("101 AfterCombatEnd override missing")
if "ValueProp.Unpowered, null, null" not in b: errs.append("101 not plain Unpowered blockable damage")
if "ValueProp.Unblockable" in b: errs.append("101 still has Unblockable")
if "Player.AfterCombatEnd" not in b and "LoseBlockInternal" not in b: errs.append("101 missing explanatory comment about block clear priority")
# Necronomicurse: Eternal + Unplayable; Harmony reorder patch
p=SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_001_023_Extra.cs"; x=p.read_text(encoding="utf-8")
i=x.index("public sealed class RzdiyNecronomicurseCard"); j=x.index("public sealed class RzdiyLessonLearnedCard",i); nb=x[i:j]
if "CanonicalKeywords => [CardKeyword.Eternal, CardKeyword.Unplayable]" not in nb: errs.append("Necronomicurse canonical keywords not Eternal+Unplayable")
if "RzdiyNecronomicurseEternalTopPatch" not in x: errs.append("Eternal-top Harmony patch missing")
for n in ["HarmonyTargetMethod","GetDescriptionForPile","GetCardText","CardKeyword.Eternal","lines[^1] != eternalText","__result = eternalText"]:
    if n not in x: errs.append("Eternal-top patch missing "+n)
if "当这张牌被" in nb: errs.append("old Necronomicurse text comment/old description left in class")
# workbook sync
try:
    import openpyxl
    w=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); ws=w["新增海克斯"]
    h=ws.cell(156,8).value or ""
    if h!=new124: errs.append("workbook H156 not slash text")
    if "生成、获得或" in str(h): errs.append("workbook H156 old punctuation")
    ic=w["图标与描述"]; txt="\n".join(str(c.value or "") for row in ic.iter_rows() for c in row)
    if new124 not in txt: errs.append("workbook icon block 158 not synced")
except Exception as ex: errs.append("workbook "+str(ex))
dll=W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"
if dll.exists() and dll.stat().st_mtime < p.stat().st_mtime: errs.append("DLL older than source")
print("round91 enemy124/耀变101/死灵诅咒 gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:40]: print("ERR",e)
sys.exit(1 if errs else 0)
