#!/usr/bin/env python3
"""2026-12-23 round149（原 round135 gate 改）：0.11.0 DeepCloneFields 修复共享 _runContext 后，退役 round135 战斗中 restore 护栏."""
import pathlib,hashlib,json,zipfile,sys
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
ep=(SRC/"src/EnemyHexes/RzdiyBatchEnemyHexes.cs").read_text(encoding="utf-8")
me=(SRC/"src/ModEntry.cs").read_text(encoding="utf-8")
# 1) 旧护栏已彻底退役（源码、ModEntry、DLL 均无痕迹）
for n in ["PackCombatTrackingRestoreGuard","CombatTrackingGuard","Skipped mid-combat CombatTracking Restore"]:
 if n in ep or n in me: errs.append("old guard symbol still present: "+n)
dll=W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"
raw=dll.read_bytes(); blob=raw.decode("utf-8","ignore")+raw.decode("utf-16le","ignore")
for n in ["PackCombatTrackingRestoreGuard","CombatTrackingGuard","Skipped mid-combat CombatTracking Restore"]:
 if n in blob: errs.append("old guard still in DLL: "+n)
# 2) 0.11.0 官方已用 DeepCloneFields 重置每份克隆的 _runContext，根因已修，才可退役本包护栏
ss=(W/"repo"/"HextechRunes/src/Mayhem/HextechMayhem.SavedState.cs").read_text(encoding="utf-8")
if "protected override void DeepCloneFields()" not in ss: errs.append("upstream DeepCloneFields fix missing")
if "_runContext = new HextechMayhemRunContext();" not in ss: errs.append("upstream _runContext reset missing")
if "private HextechMayhemRunContext _runContext = new();" not in ss: errs.append("_runContext no longer mutable (fix not present)")
hj=json.loads((W/"repo"/"HextechRunes/assets/HextechRunes.json").read_text(encoding="utf-8"))
if hj.get("version")!="0.11.0": errs.append("upstream source not 0.11.0")
# 3) 不动旧注册数值
for n in ["TryRegister(ref failures, typeof(RzdiyHex110Rune), typeof(RzdiyHex121EnemyPower), HextechRarityTier.Silver, 5, 10, 15);","TryRegister(ref failures, typeof(RzdiyHex041Rune), typeof(RzdiyHex042EnemyPower), HextechRarityTier.Silver, 1, 1, 1);"]:
 if n not in ep: errs.append("registration changed: "+n[:80])
# 4) 当前构建产物
hd="240b670be79aa4133a3642985929caf5c61b2631bab6b31e7a86564eb1af4d44"; ph="977b41231119407303429ecd7d01c2937bc4dba5dbe8799cbedbd95184f016e3"
if sha(dll)!=hd or dll.stat().st_size!=577024: errs.append("DLL hash/size")
if sha(SRC/"workshop"/"content"/"HextechRunesrzdiy180.pck")!=ph: errs.append("pck hash")
if sha(SRC/"workshop"/"content"/"HextechRunesrzdiy180.dll")!=hd: errs.append("content dll")
zp=W/"out"/"HextechRunesrzdiy180_0.11.0_workshop_compliant.zip"
with zipfile.ZipFile(zp) as z:
 if hashlib.sha256(z.read("HextechRunesrzdiy180.dll")).hexdigest()!=hd: errs.append("flat zip dll")
if zp.stat().st_size!=6960480: errs.append("flat zip size")
print("round135(updated to 0.11.0 retirement) gate:", "PASS" if not errs else "FAIL", "errs=",len(errs), "dll",hd[:12])
for e2 in errs: print("ERR",e2)
sys.exit(1 if errs else 0)
