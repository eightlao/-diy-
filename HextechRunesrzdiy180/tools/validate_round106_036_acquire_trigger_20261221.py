#!/usr/bin/env python3
"""2026-12-21 round106: 敌方认知偏差(036) 改为 SetMonsterHexesForAct postfix「拿到就触发」；房间入口不再触发（兼容重启房间）."""
import pathlib,json,hashlib,zipfile,sys,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
f=SRC/"src"/"EnemyHexes"/"RzdiyBatchEnemyHexes.cs"; s=f.read_text(encoding="utf-8")
i=s.index("internal static class RzdiyHex036Activation"); j=s.index("public sealed class RzdiyHex036EnemyPower",i); blk=s[i:j]
for n in ["TryScheduleFromHexSet(object? modifier, int stageIndex)","GetMonsterHexesForAct","GetActiveMonsterHexesBeforeAct","ActiveRunState","AppliedStages","ContainsHexKind(nowList, wanted) || ContainsHexKind(beforeList, wanted)","TaskHelper.RunSafely(ApplyAsync(runState))","acquired at stage="]:
 if n not in blk: errs.append("036 activation missing "+n)
if "runState.CurrentActIndex" in blk and "AppliedStages" in blk: errs.append("AppliedStages still keyed only by CurrentActIndex")
if "TrySchedule(IRunState runState)" in blk: errs.append("old TrySchedule still present")
h=s.index("[HarmonyPatch]" , s.index("RzdiyHex036EnemyHexAcquiredHook")-2000); hook=s[h:s.index("// ============================================================================\n// 042 弱击（敌方，银色）",h)]
for n in ["RzdiyHex036EnemyHexAcquiredHook","HarmonyTargetMethod","SetMonsterHexesForAct","HarmonyPostfix","object[] __args","TryScheduleFromHexSet(__instance, Convert.ToInt32(__args[0]))"]:
 if n not in hook: errs.append("036 acquisition hook missing "+n)
ri=s.index("internal static class RzdiyEnemy13RoomEnteredHook"); rj=s.index("internal static class RzdiyEnemy13RewardTakenHook",ri); entered=s[ri:rj]
if "RzdiyHex036" in entered: errs.append("AfterRoomEntered hook still mentions 036")
if "RzdiyHexEternalKeyword.TryApply" not in entered: errs.append("AfterRoomEntered still needs 125/126 hook")
if "RzdiyHex036Activation.TrySchedule(" in s: errs.append("old TrySchedule call remains")
# official API shape guard
mt=(W/"repo"/"HextechRunes"/"src"/"Mayhem"/"HextechMayhem.ActStateFacade.cs").read_text(encoding="utf-8")
for n in ["public void SetMonsterHexesForAct(int actIndex, IEnumerable<MonsterHexKind> hexes)","public IReadOnlyList<MonsterHexKind> GetMonsterHexesForAct(int actIndex)","public IReadOnlyList<MonsterHexKind> GetActiveMonsterHexesBeforeAct(int actIndex)"]:
 if n not in mt: errs.append("official modifier method changed: "+n)
# workbook record/spec
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); rec=wb["改动记录"]; spec=wb["填写规范（必做前置）"]
allrec="\n".join(str(rec.cell(r,c).value or '') for r in range(1,rec.max_row+1) for c in range(1,rec.max_column+1)); allspec="\n".join(str(spec.cell(r,c).value or '') for r in range(1,spec.max_row+1) for c in range(1,spec.max_column+1))
for tag in ["21:20","拿到就触发","SetMonsterHexesForAct","AfterRoomEntered"]:
 if tag not in allrec: errs.append("record missing "+tag)
for tag in ["九十七","TryScheduleFromHexSet","AppliedStages"]:
 if tag not in allspec: errs.append("spec missing "+tag)
# artifact sync
h=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll")
if h!="240b670be79aa4133a3642985929caf5c61b2631bab6b31e7a86564eb1af4d44": errs.append("DLL hash")
pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if ph!="977b41231119407303429ecd7d01c2937bc4dba5dbe8799cbedbd95184f016e3": errs.append("PCK hash")
if pck.stat().st_size!=7786108: errs.append("PCK size")
for mp in [SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest")]:
 m=json.loads(mp.read_text(encoding="utf-8-sig"))
 if m["variants"][0]["sha256"]!=h: errs.append("manifest sha != dll "+str(mp))
for pp in [SRC/".build"/"dist"/"HextechRunesrzdiy180.pck",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck")]:
 if pp.exists() and sha(pp)!=ph: errs.append("PCK sync "+str(pp))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
 if hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=h: errs.append("zip dll")
 if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("zip pck")
print("round106 036 acquire-trigger gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",h[:12],"pck",ph[:12],"zip",z.stat().st_size)
for e in errs[:40]: print("ERR",e)
sys.exit(1 if errs else 0)
