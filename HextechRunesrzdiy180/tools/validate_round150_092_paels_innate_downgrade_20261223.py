#!/usr/bin/env python3
"""2026-12-23 round150: 登神长阶 092 × 佩尔之牙 × 随机降级 / 固有."""
import pathlib,hashlib,json,zipfile,sys
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; UP=W/"repo"/"HextechRunes"; REQ=pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档"); errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
b70=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
for n in ["DowngradeGraceDepth","OrphanHighLevelDowngradePatch","[HarmonyPatch(typeof(CardModel), nameof(CardModel.DowngradeInternal), typeof(int))]","CurrentUpgradeLevel > 1","__result = Math.Max(__result, __instance.CurrentUpgradeLevel);","DowngradeGraceDepth.Value++"]:
 if n not in b70: errs.append("092 round150 fix missing "+n)
if "Godot.Engine.GetProcessFrames()" in b70 or "_cachedFrame" in b70 or "_cachedOwner" in b70: errs.append("092 still has old frame cache")
# 0.11.0 PaelsTooth state hook + shared CosplayInnate tracker still present (covers 035/036)
if not (UP/"src/Hooks/Runes/HextechPaelsToothCardStateHooks.cs").exists(): errs.append("0.11.0 PaelsTooth hook missing")
kps=(UP/"src/Hooks/Runes/KeywordPersistenceCardState.cs").read_text(encoding="utf-8")
if "KeywordPersistenceTrackers.CosplayInnate" not in kps: errs.append("CosplayInnate tracker not registered")
# evidence: 6 tests passed, incl. three probes and official 3
ev=(W/"out/round150_probe_test_run.txt").read_text(encoding="utf-8")
for n in ["6/6 tests passed","PASS Round150Rzdiy092UnlimitedUpgradeDowngradeAndReload","PASS Round150CosplayInnateSurvivesPaelsToothAndDowngrade","PASS Round150Rzdiy092WithActualPaelsToothSelection","PASS CardInstanceStatesSurviveCloneSaveAndReload","PASS PaelsToothKeepsStoredCardInstanceState","PASS UnlimitedStarterCardsStepDownOneLevelInScope","ORPHAN max=3 lvl=3"]:
 if n not in ev: errs.append("test evidence missing "+n)
if not (W/"out/round150_092_innate_probe_tests.cs").exists(): errs.append("probe source archive missing")
# artifacts
hd="15dd7015606419fb160a5f0112c14612b728b3f5809935630fe05fce861ea754"; ph="3bea100c2af7d4a6b788a0b3bc0e2f832a183b6719e418ece4e8403257260173"; jh="11e70e9c837b9eddeebc132e86277d291566131c861dca8c2eaabd9d2a76cdd9"
dll=W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"
if sha(dll)!=hd or dll.stat().st_size!=574976: errs.append("DLL hash/size")
for p in [SRC/"workshop"/"content"/"HextechRunesrzdiy180.dll",SRC/".build"/"dist"/"lib"/"0.115.0"/"HextechRunesrzdiy180.dll",REQ/"HextechRunesrzdiy180_0.11.0"/"lib"/"0.115.0"/"HextechRunesrzdiy180.dll",pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll")]:
 if not p.exists() or sha(p)!=hd: errs.append("dll sync "+str(p))
if sha(SRC/"workshop"/"content"/"HextechRunesrzdiy180.pck")!=ph: errs.append("PCK changed unexpectedly")
if sha(SRC/"workshop"/"content"/"HextechRunesrzdiy180.json")!=jh: errs.append("JSON changed unexpectedly")
for z,zsize,zsha in [(W/"out"/"HextechRunesrzdiy180_0.11.0.zip",6978682,"91ea039b36e758bac82b7a7edecd6be8adc6fc7eef30025be0a96bc2db9c53d4"),(W/"out"/"HextechRunesrzdiy180_0.11.0_workshop_compliant.zip",6959681,"b5c8641bd44ca5f0f21ad35d4f90baa073f1bbbb3451af8fc0e90ff181aa558a"),(REQ/"HextechRunesrzdiy180_0.11.0.zip",6959681,"b5c8641bd44ca5f0f21ad35d4f90baa073f1bbbb3451af8fc0e90ff181aa558a")]:
 if not z.exists() or z.stat().st_size!=zsize or sha(z)!=zsha: errs.append("zip mismatch "+z.name)
if not (W/"out"/"round150_092_paels_innate_downgrade_20261223.md").exists(): errs.append("audit missing")
if "v4.18" not in (SRC/"README.md").read_text(encoding="utf-8"): errs.append("README v4.18 missing")
print("round150 092 x PaelsTooth x innate/downgrade gate:", "PASS" if not errs else "FAIL", "errs=",len(errs), "dll",hd[:12])
for e2 in errs[:80]: print("ERR",e2)
sys.exit(1 if errs else 0)
