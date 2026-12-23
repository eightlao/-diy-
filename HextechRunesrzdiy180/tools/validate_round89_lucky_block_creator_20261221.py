#!/usr/bin/env python3
"""2026-12-21 16:20: round89 — 幸运方块(040)在敌方塞状态牌时也触发（creator=null）修复."""
import pathlib,sys,re
ROOT=pathlib.Path(__file__).resolve().parent; SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"; errs=[]
p=SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_024_046.cs"; s=p.read_text(encoding="utf-8")
i=s.index("public sealed partial class RzdiyHex040Rune"); j=s.index("public sealed partial class RzdiyHex041Rune",i); b=s[i:j]
if "creator != Owner" not in b: errs.append("040 missing creator == Owner gate")
if "creator != null && creator != Owner" in b: errs.append("040 old null-accepting creator condition remains")
if "AfterCardGeneratedForCombat" not in b: errs.append("040 hook missing")
if "BonusGenerationGuard" not in b: errs.append("040 BonusGenerationGuard missing")
# same-hook audit: 132 Soul must also only take player-generated cards (031 already had the guard)
p2=SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_116_136.cs"; s2=p2.read_text(encoding="utf-8")
i2=s2.index("public sealed partial class RzdiyHex132Rune"); j2=s2.index("public sealed partial class RzdiyHex133Rune",i2); b2=s2[i2:j2]
if "creator != Owner" not in b2 or "AfterCardGeneratedForCombat" not in b2: errs.append("132 Soul creator guard missing")
s3=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_024_046.cs").read_text(encoding="utf-8")
i3=s3.index("public sealed partial class RzdiyHex031Rune"); j3=s3.index("public sealed partial class RzdiyHex032Rune",i3); b3=s3[i3:j3]
if "creator != Owner" not in b3: errs.append("031 status creator guard regressed")
# all AfterCardGeneratedForCombat handlers: ensure 124 (enemy hex deliberately sees all status generation) untouched docs
e4=(SRC/"src/EnemyHexes/RzdiyBatchEnemyHexes.cs").read_text(encoding="utf-8")
if "AfterCardGeneratedForCombat" not in e4: errs.append("124 handler missing")
# display H text still says 每当你 (consistent with new player-only semantics)
try:
 import openpyxl
 w=openpyxl.load_workbook(ROOT.parent/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); h=w["新增海克斯"].cell(72,8).value or ""
 if "每当你生成牌时" not in str(h): errs.append("H72 text changed unexpectedly: "+str(h)[:100])
except Exception as ex: errs.append("workbook check "+str(ex))
dll=ROOT.parent/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"
if dll.exists() and dll.stat().st_mtime < p.stat().st_mtime: errs.append("DLL older than 040 source")
print("round89 LuckyBlock enemy-status creator gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
