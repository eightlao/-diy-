#!/usr/bin/env python3
"""2026-12-23 round149: 适配 HextechRunes 0.11.0（GitHub tag c9f7e1e / Steam 0.115.0 lib sha 5172512e）."""
import pathlib,hashlib,json,zipfile,sys
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; UP=W/"repo"/"HextechRunes"; REQ=pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档"); errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
# upstream 0.11.0 present
uj=json.loads((UP/"assets"/"HextechRunes.json").read_text(encoding="utf-8"))
if uj.get("version")!="0.11.0": errs.append("upstream not 0.11.0: "+str(uj.get("version")))
if not (UP/"workshop"/"changenote-0.11.0.txt").exists(): errs.append("0.11.0 changenote missing")
ss=(UP/"src"/"Mayhem"/"HextechMayhem.SavedState.cs").read_text(encoding="utf-8")
if "protected override void DeepCloneFields()" not in ss or "_runContext = new HextechMayhemRunContext();" not in ss: errs.append("upstream DeepCloneFields fix missing")
# own manifest version
oj=json.loads((SRC/"assets"/"HextechRunesrzdiy180.json").read_text(encoding="utf-8"))
if oj.get("version")!="0.11.0": errs.append("own version not 0.11.0")
if oj.get("min_game_version")!="0.115.0": errs.append("min_game_version")
if not any(d.get("id")=="HextechRunes" and d.get("min_version")=="0.11.0" for d in oj.get("dependencies",[])): errs.append("dependency not min 0.11.0")
for f in ["workshop/content/HextechRunesrzdiy180.json",".build/dist/HextechRunesrzdiy180.json"]:
 jj=json.loads((SRC/f).read_text(encoding="utf-8"))
 if jj.get("version")!="0.11.0": errs.append("synced json version "+f)
# both CompleteStageAsync postfixes adapted (not old named RunState parameter)
mp=(SRC/"src"/"Hooks"/"PackMapRuneRefreshPatch.cs").read_text(encoding="utf-8")
b115=(SRC/"src"/"Runes"/"RzdiyBatch"/"RzdiyHexBatch_093_115.cs").read_text(encoding="utf-8")
for n in ["GetSessionRun","object? __0, int __2","__result = AfterSelectionAsync(__result, runState, __2);","GetProperty(\"Run\""]:
 if n not in mp: errs.append("map refresh patch adaptation missing "+n)
if "Postfix(RunState runState, int actIndex, ref Task __result)" in mp: errs.append("old map postfix remains")
if "PackMapRuneRefreshPatch.GetSessionRun(__0)" not in b115: errs.append("115 map patch not adapted")
if "Postfix(RunState runState, int actIndex, ref Task __result)" in b115: errs.append("old 115 map postfix remains")
if (UP/"src"/"Selection"/"Coordinator"/"HextechRuneSelectionCoordinator.Core.cs").read_text(encoding="utf-8").count("StageSelectionSession session")<1: errs.append("new StageSelectionSession signature missing")
# retired guard (upstream DeepCloneFields fix)
ep=(SRC/"src"/"EnemyHexes"/"RzdiyBatchEnemyHexes.cs").read_text(encoding="utf-8")
me=(SRC/"src"/"ModEntry.cs").read_text(encoding="utf-8")
for n in ["PackCombatTrackingRestoreGuard","CombatTrackingGuard"]:
 if n in ep or n in me: errs.append("retired guard remains "+n)
# built artifacts + hashes
hd="15dd7015606419fb160a5f0112c14612b728b3f5809935630fe05fce861ea754"; ph="3bea100c2af7d4a6b788a0b3bc0e2f832a183b6719e418ece4e8403257260173"; jh="11e70e9c837b9eddeebc132e86277d291566131c861dca8c2eaabd9d2a76cdd9"
dll=W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"
if sha(dll)!=hd or dll.stat().st_size!=574976: errs.append("new DLL hash/size")
for p in [SRC/"workshop"/"content"/"HextechRunesrzdiy180.dll",SRC/".build"/"dist"/"lib"/"0.115.0"/"HextechRunesrzdiy180.dll",REQ/"HextechRunesrzdiy180_0.11.0"/"lib"/"0.115.0"/"HextechRunesrzdiy180.dll",pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll")]:
 if not p.exists() or sha(p)!=hd: errs.append("dll sync "+str(p))
if sha(SRC/"workshop"/"content"/"HextechRunesrzdiy180.pck")!=ph: errs.append("pck hash")
if sha(SRC/"workshop"/"content"/"HextechRunesrzdiy180.json")!=jh: errs.append("json hash")
if not sha(SRC/".build"/"dist"/"HextechRunesrzdiy180.dll").startswith("b95fe77245ffa5ac2bc9") or (SRC/".build"/"dist"/"HextechRunesrzdiy180.dll").stat().st_size!=47104: errs.append("dist root shim dll changed?")
for zpath,zsize,zsha in [(W/"out"/"HextechRunesrzdiy180_0.11.0.zip",6978682,"91ea039b36e758bac82b7a7edecd6be8adc6fc7eef30025be0a96bc2db9c53d4"),(W/"out"/"HextechRunesrzdiy180_0.11.0_workshop_compliant.zip",6959681,"b5c8641bd44ca5f0f21ad35d4f90baa073f1bbbb3451af8fc0e90ff181aa558a"),(REQ/"HextechRunesrzdiy180_0.11.0.zip",6959681,"b5c8641bd44ca5f0f21ad35d4f90baa073f1bbbb3451af8fc0e90ff181aa558a")]:
 if not zpath.exists() or zpath.stat().st_size!=zsize or sha(zpath)!=zsha: errs.append("zip mismatch "+zpath.name)
if not (W/"out"/"round149_reflect_harness_summary_20261223.txt").exists(): errs.append("harness summary missing")
print("round149 HextechRunes 0.11.0 compatibility gate:", "PASS" if not errs else "FAIL", "errs=",len(errs), "dll",hd[:12])
for e2 in errs[:50]: print("ERR",e2)
sys.exit(1 if errs else 0)
