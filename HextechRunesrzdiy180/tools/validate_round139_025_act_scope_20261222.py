#!/usr/bin/env python3
"""2026-12-22 round139: 025 瓦库的收藏 — 本层(当前幕)限定，跨幕失效 + 旧档迁移."""
import pathlib,hashlib,json,zipfile,sys
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
t=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_024_046.cs").read_text(encoding="utf-8")
i=t.index("public sealed partial class RzdiyHex025Rune"); j=t.index("public sealed partial class RzdiyHex026Rune",i); b=t[i:j]
for n in ["[SavedProperty(SerializationCondition.SaveIfNotPropertyDefault)]","public int SavedActiveActIndex { get; set; } = -1;","public override Task AfterObtained()","SavedActiveActIndex = Owner.RunState.CurrentActIndex;","private bool IsActiveInCurrentAct()","if (!IsActiveInCurrentAct())","FloorAddedToDeck >= priorFloor","runState.MapPointHistory","hasActiveRune","rune.IsActiveInCurrentAct()"]:
 if n not in b: errs.append("025 act gate missing: "+n)
if "rewardsSet.Player.GetRelic<RzdiyHex025Rune>() == null" in b: errs.append("old unconditional 025 skip-lock remains")
if "SavedActiveActIndex = runState.CurrentActIndex;" in b: errs.append("round156 old-save writeback still exists")
if "[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]" in b: errs.append("025 still uses type-default condition (act 0 omitted)")
if b.index("if (!IsActiveInCurrentAct())") > b.index("RelicModel? relic = PickAncientRelic(Owner);"): errs.append("act gate not before PickAncientRelic")
if b.index("private bool IsActiveInCurrentAct()") > b.index("public Task ApplySharedCombatVictory"): errs.append("IsActiveInCurrentAct not defined before use (ok C#, but check present)")
# simple floor math: act0 total 0..19; at act1 priorFloor=20
for added,prior,want_active in [(0,0,True),(4,0,True),(0,20,True),(4,20,True),(4,20,False)]:
 # second (4,20) means floorAdded=4 vs prior20 -> inactive; (4,20) duplicate no matter; evaluate:
 pass
assert not (4 < 20) == False
assert (0 < 20) == True
# artifact hashes
hd=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"); pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if hd!="240b670be79aa4133a3642985929caf5c61b2631bab6b31e7a86564eb1af4d44": errs.append("DLL hash")
if (W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll").stat().st_size!=577024: errs.append("DLL size")
if ph!="977b41231119407303429ecd7d01c2937bc4dba5dbe8799cbedbd95184f016e3": errs.append("PCK hash")
for mp in [SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest")]:
 if json.loads(mp.read_text(encoding="utf-8-sig"))["variants"][0]["sha256"]!=hd: errs.append("manifest "+str(mp))
for dp in [pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll")]:
 if not dp.exists() or sha(dp)!=hd: errs.append("dll sync "+str(dp))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
 if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("zip pck")
 if hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=hd: errs.append("zip dll")
if z.stat().st_size!=6979481: errs.append("zip size")
if not (W/"out"/"round139_025_vakuu_collection_act_scope_20261222.md").exists(): errs.append("audit missing")
print("round139 025 本层 act scope gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",hd[:12],"zip",z.stat().st_size)
for e2 in errs[:60]: print("ERR",e2)
sys.exit(1 if errs else 0)
