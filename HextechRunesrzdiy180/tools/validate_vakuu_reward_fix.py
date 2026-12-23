#!/usr/bin/env python3
"""瓦库的收藏 战后卡死回归门禁（2026-12-20）。
根因：AncientEventModel.AllPossibleOptions 的 EventOption.Relic 是 mutable clone；
直接 relic.ToMutable() 抛 MutableModelException 使 AfterCombatVictory 中断→战后卡死。
修复：PickAncientRelic 先 ModelDb.GetById 回 canonical，再 Pick/ToMutable。
"""
import pathlib, sys
ROOT=pathlib.Path(__file__).resolve().parent
SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"
f=SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_024_046.cs"
t=f.read_text(encoding="utf-8")
errs=[]
i=t.index("public sealed partial class RzdiyHex025Rune")
j=t.index("public sealed partial class RzdiyHex026Rune")
s=t[i:j]
if "Select(static relic => ModelDb.GetById<RelicModel>(relic.Id))" not in s: errs.append("missing canonicalization after EventOption.Relic")
if ".Select(static option => option.Relic)\n\t\t\t\t.OfType<RelicModel>()" not in s: errs.append("unexpected pick pool shape")
if "room.AddExtraReward(Owner, new RelicReward(relic.ToMutable(), Owner))" not in s: errs.append("missing reward addition")
if "RelicRewardCannotBeSkippedPatch" not in s: errs.append("missing cannot-skip patch")
print("vakuu reward gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs: print("ERR",e)
sys.exit(1 if errs else 0)
