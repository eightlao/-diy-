#!/usr/bin/env python3
"""2026-12-20 20:28: 094 尖端发明家 计数满值/溢出防护 + 其它模组 ShowCounter 兼容."""
import pathlib,sys
ROOT=pathlib.Path(__file__).resolve().parent; SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"; errs=[]
t=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
for n in ["CaptureIntFields","RestoreIntFields","claimedFields","touched.Any(claimedFields.Contains)","(long)value + delta > int.MaxValue","TryGetCounterHardCap","Girya.maxLifts","WingedBoots.TimesUsed","SwordOfStone.ElitesDefeated","Wuppy.strongHp","ReadDisplayAmountSafe","displayBefore","TryInferForeignCounterClamp","relic.GetType().Assembly != typeof(RelicModel).Assembly","displayAfter == int.MinValue","Counter bump rolled back"]:
    if n not in t: errs.append("094 safety missing "+n)
# round79 rewrite: the old blanket rollback on unchanged display is intentionally gone (it killed other mods' counters)
if "isForeignMod" in t or "ReadDisplayAmountSafe(relic) == displayBefore" in t: errs.append("old foreign rollback still present")
if "foreach (RelicModel relic in Owner.Relics.ToList())" not in t: errs.append("Owner.Relics loop lost (other mod relics not covered)")
if "TryGetCounterClamp(relic" not in t or "TryGetCounterHardCap(relic" not in t: errs.append("threshold/cap helpers not invoked")
for n in ["case BrilliantScarf","case PollinousCore","if (relic is TrueNineDragonPowerRune)","if (relic is NinjutsuTrainingRune ninjutsu)","SavedNinjutsuCount"]:
    if n not in t: errs.append("missing guard "+n)
if "fieldName.Contains(\"last\"" not in t or "fieldName.Contains(\"round\"" not in t: errs.append("last/round field skip missing")
print("round70 094 overflow guard + other-mod compatibility gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
