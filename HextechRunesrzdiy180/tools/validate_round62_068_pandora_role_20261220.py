#!/usr/bin/env python3
"""2026-12-20 18:35: 068 enemy Pandora compatibility + 升级:欺凌/新生之喜 class-availability leaks (+ same-issue audit)."""
import json, pathlib, re, sys
ROOT=pathlib.Path(__file__).resolve().parent
SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"
errs=[]
b469=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_047_069.cs").read_text(encoding="utf-8")
for n in ["ShouldDeferToEnemyPandorasBox","GetActiveMonsterHexes","HextechMayhemModifier","\"PandorasBox\"","CardCreationSource.Encounter","CardCreationFlags.NoCardPoolModifications","pool => pool.IsColorless"]:
    if n not in b469: errs.append("068 pandora guard missing: "+n)
if "ShouldDeferToEnemyPandorasBox(options)" not in b469: errs.append("068 pandora guard not called")
# Role fixes for upgrade runes
b001=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_001_023.cs").read_text(encoding="utf-8")
b024=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_024_046.cs").read_text(encoding="utf-8")
b090=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
b116=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_116_136.cs").read_text(encoding="utf-8")
def seg(text,cls):
    i=text.index("class "+cls); j=text.find("class ",i+10); return text[i:(j if j>0 else len(text))]
if "IsRoleAllowed(Player player) => IsIroncladPlayer(player);" not in seg(b001,"RzdiyHex022Rune"): errs.append("022 not Ironclad-only")
if "IsRoleAllowed(Player player) => IsRegentPlayer(player);" not in seg(b024,"RzdiyHex029Rune"): errs.append("029 not Regent-only")
if "IsRoleAllowed(Player player) => IsDefectPlayer(player);" not in seg(b090,"RzdiyHex090Rune"): errs.append("090 Defect regression")
if "IsRoleAllowed(Player player) => IsSilentPlayer(player);" not in seg(b116,"RzdiyHex143Rune"): errs.append("143 Silent regression")
cat=(SRC/"src/Content/RzdiyBatchCatalog.cs").read_text(encoding="utf-8")
for n in ["[typeof(RzdiyHex022Rune)] = PlayerRuneCharacterPool.Ironclad","[typeof(RzdiyHex029Rune)] = PlayerRuneCharacterPool.Regent"]:
    if n not in cat: errs.append("character pool missing: "+n)
print("round62 pandora/role gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
