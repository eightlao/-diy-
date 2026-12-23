#!/usr/bin/env python3
"""2026-12-21 12:06: 神圣共鸣 & 同类全队共享海克斯 联机同步审计/加固门禁."""
import pathlib,sys
ROOT=pathlib.Path(__file__).resolve().parent; SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"; errs=[]
def rd(rel): return (SRC/rel).read_text(encoding="utf-8")
def require(rel, needles, tag):
    s=rd(rel)
    for n in needles:
        if n not in s: errs.append(f"{tag} missing: {n}")
    return s
# 1) 神圣共鸣: GainMaxHp postfix explicit Low (after base combat.gain-max-hp postfix 400) + prefix High + finalizer
d=require("src/Runes/DivineResonanceRune.cs", [
  "[HarmonyPriority(Priority.High)]","[HarmonyPriority(Priority.Low)]","[HarmonyFinalizer]",
  "GainMaxHpDepth.Value = Math.Max(0, GainMaxHpDepth.Value - 1);",
  "teammate == null || teammate.IsDead","player.Creature != null && !player.Creature.IsDead",
  "heal share failed","maxhp share failed","RzdiyDivineResonance","ShareGuard.RunAsync"], "Divine")
code_lines="\n".join(l.split("//")[0] for l in d.splitlines())
if "LocalContext" in code_lines: errs.append("Divine logic uses LocalContext")
if "GainMaxHpGuard" in d: pass
# 2) 同类全队共享符文: null-safe + 逐目标 try/catch + 日志
b=require("src/Runes/RzdiyBatch/RzdiyHexBatch_001_023.cs", ["player.Creature != null && player.Creature.IsAlive","ApplyGuard.RunAsync","ApplyGuard.IsActive","VulnerableApplyGuard.RunAsync","all-player dex/thorns apply failed","Largesse auto-play failed"], "Batch001_023")
if "private bool _applying" in b or "_applyingVulnerable" in b: errs.append("Batch001_023 old bool guard remains")
b24=require("src/Runes/RzdiyBatch/RzdiyHexBatch_024_046.cs", ["ally.Creature != null && !ally.Creature.IsDead","all-ally Strength apply failed"], "047")
c=require("src/Runes/CalamityMageRune.cs", ["SummonGuard.RunAsync","SummonGuard.IsActive","ally summon failed"], "Calamity")
if "private bool _summoning" in c: errs.append("Calamity old bool guard remains")
g=require("src/Runes/GoldRichesRune.cs", ["other.Creature != null && !other.Creature.IsDead","gold share failed"], "GoldRiches")
b133=require("src/Runes/RzdiyBatch/RzdiyHexBatch_116_136.cs", ["all-unit block failed"], "133")
# 133's all-player target list must be NetId-ordered, null safe
ci=b133.index("public sealed partial class RzdiyHex133Rune"); ce=b133.index("public sealed partial class RzdiyHex134Rune",ci); p133=b133[ci:ce]
for n in ["creature != null && !creature.IsDead","OrderBy(static creature => creature.Side)","all-unit block failed"]:
    if n not in p133: errs.append("133 missing: "+n)
# 3) SacredBark priority explicit (locking documented order vs base combat.heal/combat.gain-max-hp)
s=require("src/Runes/SacredBarkRune.cs", ["[HarmonyPriority(Priority.Normal)]"], "SacredBark")
if s.count("[HarmonyPriority(Priority.Normal)]")<2: errs.append("SacredBark needs 2 explicit Normal priorities")
# 4) previous round priority contract remains
e=rd("src/Runes/EternalEchoRune.cs")
if "[HarmonyPriority(Priority.High)]" not in e: errs.append("EternalEcho Priority.High missing")
# 5) DLL compiled after latest edited source
dll=ROOT.parent/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"
if not dll.exists(): errs.append("DLL missing")
else:
    for rel in ["src/Runes/DivineResonanceRune.cs","src/Runes/CalamityMageRune.cs","src/Runes/GoldRichesRune.cs","src/Runes/RzdiyBatch/RzdiyHexBatch_001_023.cs","src/Runes/RzdiyBatch/RzdiyHexBatch_024_046.cs","src/Runes/RzdiyBatch/RzdiyHexBatch_116_136.cs","src/Runes/SacredBarkRune.cs"]:
        if (SRC/rel).stat().st_mtime > dll.stat().st_mtime: errs.append("DLL older than "+rel)
print("round83 divine/team shared sync audit gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for x in errs[:40]: print("ERR",x)
sys.exit(1 if errs else 0)
