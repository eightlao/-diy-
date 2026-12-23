#!/usr/bin/env python3
"""2026-12-22 round140: 010 死亡证明三页自选 309 候选超过官方单次64候选上限 → 两段同步修复."""
import pathlib,hashlib,json,zipfile,sys
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
t=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_001_023_Extra.cs").read_text(encoding="utf-8")
i=t.index("internal static async Task<RelicModel?> SelectPrismaticRuneAsync"); j=t.index("private static async Task<RelicModel?> OpenLocalPrismaticSelectionAsync",i); b=t[i:j]
for n in ["SyncedChoiceBucketCapacity = 64","if (options.Count <= SyncedChoiceBucketCapacity)","SelectBoundedMultiplayerPrismaticAsync(selectAsync, kind, owner, runState, options, pages)","groupSize = (options.Count + SyncedChoiceBucketCapacity - 1) / SyncedChoiceBucketCapacity;","for (int i = 0; i < options.Count; i += groupSize) groupReps.Add(options[i]);",'"rzdiy-010-prismatic#stage1-groups"','"rzdiy-010-prismatic#stage2-{group}"',"options.GetRange(start, count)","private static int IndexOfRelicOption","options.Count > SyncedChoiceBucketCapacity * SyncedChoiceBucketCapacity"]:
 if n not in t: errs.append("round140 bucket code missing: "+n)
if "Synced prismatic selection unavailable, using local selection:" in t: errs.append("old all-exception local fallback still present")
if "throw;" not in b: errs.append("protocol failure should rethrow")
# no direct SelectAsync with unbounded options outside <=64 branch: ensure the first Invoke call in b is guarded
pos_guard=b.index("if (options.Count <= SyncedChoiceBucketCapacity)")
pos_invoke=b.index("InvokeSyncedPrismaticSelectionAsync(",pos_guard)
pos_bounded=b.index("return await SelectBoundedMultiplayerPrismaticAsync",pos_invoke)
assert pos_guard < pos_invoke < pos_bounded
# bucket arithmetic for actual counts and max guard
def bucket_shape(n):
 gs=(n+63)//64; groups=(n+gs-1)//gs
 return gs,groups
for n in [65,82,105,122,256,309,4096]:
 gs,g= bucket_shape(n); assert gs<=64 and g<=64, (n,gs,g)
assert bucket_shape(309)==(5,62)
assert bucket_shape(4096)==(64,64)
if bucket_shape(309)!=(5,62): errs.append("309 bucket shape wrong")
# artifacts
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
if not (W/"out"/"round140_010_prismatic_sync_bucket_20261222.md").exists(): errs.append("audit missing")
print("round140 010 bucket-sync gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",hd[:12],"zip",z.stat().st_size)
for e2 in errs[:60]: print("ERR",e2)
sys.exit(1 if errs else 0)
