#!/usr/bin/env python3
"""飞翔之火/联谊之火/回溯之火 多人可兼容路径：per-local 可走点（2026-12-20）"""
import pathlib, sys
ROOT=pathlib.Path(__file__).resolve().parent
SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"
f47=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_047_069.cs").read_text(encoding="utf-8")
f70=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
a=f47.index("class RzdiyHex072Rune"); b=f47.index("class RzdiyHex073Rune"); s72=f47[a:b]; s73=f47[b:b+2000]; s74=f70[:f70.index("class RzdiyHex075Rune")]
errs=[]
if "LocalContext.GetMe(runState)" not in s72 or "localPlayer?.GetRelic<RzdiyHex072Rune>() == null" not in s72: errs.append("072 not per-local")
if "runState.Players.All" in s72: errs.append("072 still global Any")
if "LocalContext.IsMe(Owner)" not in s73 or "ShouldAllowFreeTravel()" not in s73: errs.append("073 not per-local")
if "LocalContext.GetMe(runState)" not in s74 or "localPlayer?.GetRelic<RzdiyHex074Rune>() == null" not in s74: errs.append("074 not per-local")
if "runState.Players.Any" in s74: errs.append("074 still global Any")
print("fire runes per-local gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs: print("ERR",e)
sys.exit(1 if errs else 0)
