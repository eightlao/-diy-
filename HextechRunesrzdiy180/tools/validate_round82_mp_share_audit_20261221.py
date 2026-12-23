#!/usr/bin/env python3
"""2026-12-21 11:55: 永恒回响 / 同协共振 联机同步审计与兼容性加固门禁."""
import pathlib,sys,re,subprocess
ROOT=pathlib.Path(__file__).resolve().parent; SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"; errs=[]
e=(SRC/"src/Runes/EternalEchoRune.cs").read_text(encoding="utf-8")
h=(SRC/"src/Runes/HarmonicResonanceRune.cs").read_text(encoding="utf-8")
# --- sync design: no LocalContext decision; fixed NetId order; AsyncLocal scoped guard; no random
for name,s in [("EternalEcho",e),("Harmonic",h)]:
 code="\n".join(l.split('//')[0] for l in s.splitlines())
 if "LocalContext" in code: errs.append(name+" uses LocalContext in logic")
 if ".OrderBy(static player => player.NetId)" not in s: errs.append(name+" teammate order not NetId-sorted")
 if "Guard.RunAsync" not in s: errs.append(name+" missing scoped guard")
 for bad in ["Random.Shared","DateTime.Now","Guid.NewGuid","new Rng"]:
  if bad in s: errs.append(name+" has unstable "+bad)
# --- hardening added
for n in ["[HarmonyPriority(Priority.High)]","HextechLog.Info(\"RzdiyEternalEcho\"","HextechLog.Warn(\"RzdiyEternalEcho\"","teammate.Creature == null || teammate.Creature.IsDead","player.Creature == null || player.Creature.IsDead","echo grant failed"]:
 if n not in e: errs.append("EternalEcho hardening missing: "+n)
for n in ["HextechLog.Info(\"RzdiyHarmonic\"","HextechLog.Warn(\"RzdiyHarmonic\"","teammate.Creature == null || teammate.Creature.IsDead","share copy failed","clonedBy: this","LocalContext 决定共享效果只在本地结算"]:
 if n not in h: errs.append("Harmonic hardening missing: "+n)
if "HarmonyPriority(Priority.High)" not in e: errs.append("Echo priority not explicit")
# Echo should not use RewardSynchronizer (cannot target teammate) — comment only; ensure no call.
for name,s in [("EternalEcho",e),("Harmonic",h)]:
 if "RewardSynchronizer" in "\n".join(l.split('//')[0] for l in s.splitlines()): errs.append(name+" unexpectedly calls RewardSynchronizer")
# --- DLL proof
dll=ROOT.parent/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"
if dll.exists():
 latest=max((SRC/"src/Runes/EternalEchoRune.cs").stat().st_mtime,(SRC/"src/Runes/HarmonicResonanceRune.cs").stat().st_mtime)
 if dll.stat().st_mtime < latest: errs.append("DLL older than echo/harmonic source")
 il=ROOT.parent.parent/"final"/"核心"/"研究笔记"/"decompile"/"tools"/"ilspycmd.exe"
 if il.exists():
  for typ in ["HextechRunes.EternalEchoRune","HextechRunes.HarmonicResonanceRune"]:
   o=subprocess.run([str(il),"-t",typ,str(dll)],capture_output=True,text=True,encoding="utf-8",errors="ignore",timeout=120).stdout
   if typ.endswith("EternalEchoRune") and ("echo start:" not in o or "HarmonyPriority" not in o and "Priority" not in o): errs.append("DLL echo hardening missing")
   if typ.endswith("HarmonicResonanceRune") and "share start:" not in o: errs.append("DLL harmonic hardening missing")
print("round82 multiplayer shared rune audit gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for x in errs[:30]: print("ERR",x)
sys.exit(1 if errs else 0)
