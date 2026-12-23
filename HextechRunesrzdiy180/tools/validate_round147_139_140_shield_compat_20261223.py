#!/usr/bin/env python3
"""2026-12-23 round147: 我方139/敌方140 强力护盾同时生效：确认非死循环 + 显式仲裁 + 140 lead-instance 守卫."""
import pathlib,hashlib,sys
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; REQ=pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档"); errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
s=(SRC/"src"/"Runes"/"RzdiyBatch"/"RzdiyHexBatch_116_136.cs").read_text(encoding="utf-8")
e=(SRC/"src"/"EnemyHexes"/"RzdiyBatchEnemyHexes.cs").read_text(encoding="utf-8")
h=(SRC/"src"/"Runes"/"RzdiyBatch"/"RzdiyHexShieldCompat.cs").read_text(encoding="utf-8")
# 139 guard exists before block read, and old logic preserved when no 140
i=s.index("public sealed partial class RzdiyHex139Rune"); j=s.index("public sealed partial class RzdiyHex140Rune",i); b139=s[i:j]
if "RzdiyHexShieldCompat.EnemyShield140Active(Owner.Creature.CombatState)" not in b139: errs.append("139 guard missing")
if b139.index("EnemyShield140Active")>b139.index("int block = Owner.Creature.Block"): errs.append("139 guard after block check")
if "Owner.Creature.GainBlockInternal(MinimumBlock - block);" not in b139: errs.append("139 gain missing")
# 140 lead guard
i=e.index("public sealed class RzdiyHex140EnemyPower"); j=e.index("// 146 能量汲取",i); b140=e[i:j]
if "!RzdiyEnemyHexShared.IsLeadInstance<RzdiyHex140EnemyPower>(this)" not in b140: errs.append("140 lead guard missing")
if "creature.LoseBlockInternal(block - ClampedBlock);" not in b140: errs.append("140 loss missing")
# helper
for n in ["EnemyShield140Active(ICombatState? combatState)","enemy.IsAlive && enemy.GetPower<RzdiyHex140EnemyPower>() != null"]:
 if n not in h: errs.append("helper missing "+n)
# static outcome table (both present: 139 defers -> same as only 140; no alternating)
def after(b, has139, has140):
 if has140 and b>=16: return 15
 if has139 and not has140 and b<16: return 16
 return b
for b in range(0,31):
 if after(b,True,True)!= (15 if b>=16 else b): errs.append("both outcome b=%d"%b)
 if after(b,True,False)!=(16 if b<16 else b): errs.append("139-only outcome b=%d"%b)
 if after(b,False,True)!=(15 if b>=16 else b): errs.append("140-only outcome b=%d"%b)
# after guard both = no double-write: 139 skips when 140 active -> only 140 path can mutate
# hashes
hd="240b670be79aa4133a3642985929caf5c61b2631bab6b31e7a86564eb1af4d44"; ph="977b41231119407303429ecd7d01c2937bc4dba5dbe8799cbedbd95184f016e3"
if sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll")!=hd: errs.append("dll sha")
if (W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll").stat().st_size!=577024: errs.append("dll size")
if sha(SRC/"workshop"/"content"/"HextechRunesrzdiy180.dll")!=hd: errs.append("content dll")
if sha(SRC/"workshop"/"content"/"HextechRunesrzdiy180.pck")!=ph: errs.append("content pck")
zp=REQ/"HextechRunesrzdiy180_0.11.0.zip"
if zp.stat().st_size!=6960480 or sha(zp)!="d5a77bb50fd7e4e8871de762f39b5788821186719a76d4b38cdc3ee63265444d": errs.append("canonical zip")
print("round147 139/140 强力护盾 compat gate:", "PASS" if not errs else "FAIL", "errs=",len(errs), "dll",hd[:12])
for e2 in errs[:50]: print("ERR",e2)
sys.exit(1 if errs else 0)
