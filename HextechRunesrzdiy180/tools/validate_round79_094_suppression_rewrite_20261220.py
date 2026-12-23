#!/usr/bin/env python3
"""2026-12-20 22:45: 094 压制逻辑重写（不再 DisplayAmount 未变就回滚其它模组；异常事务恢复；DynamicVars 通用阈值推断；天鹅绒颈圈真实计数 patch）."""
import pathlib,subprocess,sys
ROOT=pathlib.Path(__file__).resolve().parent; SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"; errs=[]
s=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
if "isForeignMod" in s: errs.append("old blanket foreign rollback still in source")
for n in ["TryInferForeignCounterClamp","foreach (var pair in relic.DynamicVars)","candidates.Count != 1","RelicModel).Assembly","relic.GetType().Assembly != typeof(RzdiyHex094Rune).Assembly","displayAfter == int.MinValue","Counter bump rolled back","fieldsBefore != null","RestoreIntFields(relic, fieldsBefore)"]:
 if n not in s: errs.append("new suppression missing: "+n)
for n in ["RzdiyHex094VelvetChokerCounterPatch","HarmonyPatch(typeof(VelvetChoker), \"GetCardsPlayedThisTurn\")","__result = Math.Min(__instance.DynamicVars.Cards.IntValue, __result + 2);","__instance.Owner?.GetRelic<RzdiyHex094Rune>() == null"]:
 if n not in s: errs.append("VelvetChoker patch missing: "+n)
# ensure generic inference comes after bump/clamp and before hasHardCap (we inspect order via indices)
ib=s.find("TryInferForeignCounterClamp(relic"); ic=s.find("if (hasHardCap && hardCapBefore > 0)"); ibump=s.find("relicChanged |= BumpCounterState(relic, CounterBonus) > 0;")
if not (0 <= ibump < ib < ic): errs.append("foreign inference placement wrong")
# Ensure known strict clamp/hardcap is still intact
for n in ["clampThreshold - 1","TryGetCounterHardCap","WriteIntCounter(relic, clampProperty, clampThreshold - 1);"]:
 if n not in s: errs.append("old precise clamp lost: "+n)
# DLL decompile content
dll=ROOT.parent/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"
if dll.exists():
 if dll.stat().st_mtime < (SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").stat().st_mtime: errs.append("DLL older than 094 source")
 il=ROOT.parent.parent/"final"/"核心"/"研究笔记"/"decompile"/"tools"/"ilspycmd.exe"
 if il.exists():
  o=subprocess.run([str(il),"-t","HextechRunes.RzdiyHex094VelvetChokerCounterPatch",str(dll)],capture_output=True,text=True,encoding="utf-8",errors="ignore",timeout=90).stdout
  if "GetCardsPlayedThisTurn" not in o or "Math.Min" not in o: errs.append("DLL VelvetChoker patch missing")
  o2=subprocess.run([str(il),"-t","HextechRunes.RzdiyHex094Rune",str(dll)],capture_output=True,text=True,encoding="utf-8",errors="ignore",timeout=120).stdout
  if "TryInferForeignCounterClamp" not in o2: errs.append("DLL generic foreign clamp missing")
print("round79 094 suppression rewrite gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
