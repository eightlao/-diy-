#!/usr/bin/env python3
"""2026-12-20 18:14 创造与匕首：彩→金 稀有度 + 金色对应图标（致命节奏 LethalTempoRune）门禁."""
import json, pathlib, sys
ROOT=pathlib.Path(__file__).resolve().parent
SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"
errs=[]
cat=(SRC/"src/Content/RzdiyBatchCatalog.cs").read_text(encoding="utf-8")
if "(typeof(RzdiyHex068Rune), HextechRarityTier.Gold)" not in cat: errs.append("068 catalog not Gold")
if "(typeof(RzdiyHex068Rune), HextechRarityTier.Prismatic)" in cat: errs.append("068 catalog still Prismatic")
ia=json.loads((SRC/"tools/icon_assignment_20261219.json").read_text(encoding="utf-8"))
if ia.get("99")!="lethalTempoRune.png": errs.append("068 icon assignment not lethalTempoRune")
hist=ROOT.parent/"repo"/"HextechRunes"/"assets/images/relics/lethalTempoRune.png"
icon=SRC/"assets/images/relics/rzdiyHex068Rune.png"
if hist.exists() and hist.read_bytes()!=icon.read_bytes(): errs.append("068 icon bytes != lethalTempoRune")
# Workbook (optional; present in workspace builds)
wb=ROOT.parent/"out"/"新增海克斯_文案优化_20261219.xlsx"
try:
    import openpyxl
    if wb.exists():
        w=openpyxl.load_workbook(wb,data_only=True)
        if w["新增海克斯"].cell(100,4).value!="金": errs.append("workbook D100 not 金")
        block=next((str(w["图标与描述"].cell(r,2).value or "") for r in range(1,w["图标与描述"].max_row+1) if str(w["图标与描述"].cell(r,2).value or "").startswith("99. 创造与匕首")), "")
        for n in ["金（Gold）","LethalTempoRune","lethalTempoRune.png"]:
            if n not in block: errs.append("icon block missing "+n)
        if "大号匕首" in block or "彩（Prismatic）" in block: errs.append("icon block stale")
except Exception as ex: errs.append("workbook check "+str(ex))
print("068 gold rarity/icon gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
