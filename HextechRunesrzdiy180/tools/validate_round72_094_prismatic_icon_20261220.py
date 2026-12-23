#!/usr/bin/env python3
"""2026-12-20 20:50: 尖端发明家 094 稀有度 金→彩 + 与彩同色系历史图标（奇点AI SingularityAIRune）."""
import json,pathlib,sys
ROOT=pathlib.Path(__file__).resolve().parent; SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"; errs=[]
cat=(SRC/"src/Content/RzdiyBatchCatalog.cs").read_text(encoding="utf-8")
if "(typeof(RzdiyHex094Rune), HextechRarityTier.Prismatic)" not in cat: errs.append("094 catalog not Prismatic")
if "(typeof(RzdiyHex094Rune), HextechRarityTier.Gold)" in cat: errs.append("094 catalog still Gold")
for p in [ROOT.parent/"tools"/"icon_assignment_20261219.json", SRC/"tools"/"icon_assignment_20261219.json"]:
 j=json.loads(p.read_text(encoding="utf-8"))
 if j.get("125")!="singularityAIRune.png": errs.append("icon assignment 125 != singularityAIRune: "+str(p))
s=ROOT.parent/"repo"/"HextechRunes"/"assets"/"images"/"relics"/"singularityAIRune.png"; d=SRC/"assets"/"images"/"relics"/"rzdiyHex094Rune.png"
if not d.exists() or d.read_bytes()!=s.read_bytes(): errs.append("094 icon bytes != singularityAIRune")
try:
 import openpyxl
 wb=ROOT.parent/"out"/"新增海克斯_文案优化_20261219.xlsx"; w=openpyxl.load_workbook(wb,data_only=True)
 main=w["新增海克斯"]
 if main.cell(126,4).value!="彩": errs.append("D126 not 彩: "+str(main.cell(126,4).value))
 if "奇点AI" not in str(main.cell(126,7).value or "") or "singularityAIRune.png" not in str(main.cell(126,7).value or ""): errs.append("G126 icon source not synced")
 if "尖端炼药" in str(main.cell(126,7).value or ""): errs.append("G126 stale cuttingEdge")
 ic=w["图标与描述"]; block=""
 for r in range(1,ic.max_row+1):
  if str(ic.cell(r,2).value or "").startswith("125. 尖端发明家"): block=str(ic.cell(r,2).value); br=r
 if "125. 尖端发明家 ｜ 通用 ｜ 彩（Prismatic）" not in block: errs.append("block rarity not 彩")
 if "奇点AI（SingularityAIRune） ｜ singularityAIRune.png" not in block: errs.append("block icon not singularityAI")
 if "尖端炼药师" in block or "金（Gold）" in block: errs.append("block stale gold/cuttingEdge")
 lib=w["历史图标库"]; cu=si=""
 for r in range(2,lib.max_row+1):
  f=str(lib.cell(r,6).value or ""); g=str(lib.cell(r,7).value or "")
  if f=="cuttingEdgeAlchemistRune.png": cu=g
  if f=="singularityAIRune.png": si=g
 if "125 尖端发明家" in cu: errs.append("history CuttingEdge still used by 125")
 if "125 尖端发明家" not in si: errs.append("history SingularityAI missing usage 125")
except Exception as ex: errs.append("workbook "+str(ex))
print("round72 094 彩 rarity + Prismatic icon gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
