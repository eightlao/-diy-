#!/usr/bin/env python3
"""2026-12-23 round145: Android 启动卡在 31 条 → 136/28 条海克斯批量登记快通道."""
import pathlib,hashlib,json,zipfile,sys
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; REQ=pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档"); errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
hd="15dd7015606419fb160a5f0112c14612b728b3f5809935630fe05fce861ea754"
if (W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll").stat().st_size!=574976: errs.append("dll size")
if sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll")!=hd: errs.append("dll hash")
for p in [SRC/"workshop"/"content"/"HextechRunesrzdiy180.dll",SRC/".build"/"dist"/"lib"/"0.115.0"/"HextechRunesrzdiy180.dll",REQ/"HextechRunesrzdiy180_0.11.0"/"lib"/"0.115.0"/"HextechRunesrzdiy180.dll",pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll")]:
 if p.exists() and sha(p)!=hd: errs.append("dll sync "+str(p))
# source fast path
fp=(SRC/"src"/"Content"/"RzdiyBatchCatalog.FastPath.cs").read_text(encoding="utf-8")
for n in ["TryRegisterAll", "TryRegisterExpansion", "ValidateExternalModelIds", "ValidateConfigurablePlayerRuneIds", "HextechExternalContentRegistry", "RegisterPlayerRuneModels", "EnumerateLoadedAbstractModelTypes"]:
 if n not in fp: errs.append("FastPath missing "+n)
cat=(SRC/"src"/"Content"/"RzdiyBatchCatalog.cs").read_text(encoding="utf-8")
if "RzdiyBatchFastRegistration.TryRegisterAll(Entries, CharacterPools) is int fastFailures" not in cat: errs.append("catalog not wired to fastpath")
if "HextechRunesApi.RegisterPlayerRune(rune, rarity, flags: flags, characterPool: characterPool, tagKey: \"COMPREHENSIVE\", assetModId: ModInfo.Id);" not in cat: errs.append("fallback missing")
if "if (!characterPool.HasValue) { try { HextechRunesInterop.SetPlayerRunePoolLabel(rune, PoolLabelKey); } catch { } }" not in cat: errs.append("pool label line lost")
exp=(SRC/"src"/"Content"/"ExpansionCatalog.cs").read_text(encoding="utf-8")
if "RzdiyBatchFastRegistration.TryRegisterExpansion(PlayerRunes)" not in exp: errs.append("expansion not wired")
if "HextechRunesApi.RegisterPlayerRune(rune, rarity, characterPool: pool, characterOrder: order, tagKey: tag, assetModId: ModInfo.Id);" not in exp: errs.append("expansion fallback missing")
if "if (pool.HasValue) continue;" not in exp: errs.append("expansion pool label guard lost")
# compiled DLL has fast path type, bans absent
b=(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll").read_bytes(); blob=b.decode('utf-8','ignore')+b.decode('utf-16le','ignore')
for tok in ["RzdiyBatchFastRegistration","TryRegisterExpansion"]:
 if tok not in blob: errs.append("compiled fast path missing "+tok)
for tok in ["DllImport","NativeLibrary","LoadFromAssemblyPath","LoadResourcePack","DynamicMethod","AssemblyBuilder","TypeBuilder"]:
 if tok in blob: errs.append("banned token "+tok)
# flat artifact / zip hashes
if sha(SRC/"workshop"/"content"/"HextechRunesrzdiy180.dll")!=hd: errs.append("content dll")
if sha(SRC/"workshop"/"content"/"HextechRunesrzdiy180.pck")!="3bea100c2af7d4a6b788a0b3bc0e2f832a183b6719e418ece4e8403257260173": errs.append("content pck")
zp=REQ/"HextechRunesrzdiy180_0.11.0.zip"
if not zp.exists() or zp.stat().st_size!=6959681 or sha(zp)!="b5c8641bd44ca5f0f21ad35d4f90baa073f1bbbb3451af8fc0e90ff181aa558a": errs.append("canonical zip")
with zipfile.ZipFile(zp) as z:
 if hashlib.sha256(z.read("HextechRunesrzdiy180.dll")).hexdigest()!=hd: errs.append("zip dll")
 if sorted(z.namelist())!=["HextechRunesrzdiy180.dll","HextechRunesrzdiy180.json","HextechRunesrzdiy180.pck"]: errs.append("zip not flat")
if (W/"out"/"HextechRunesrzdiy180_0.11.0.zip").stat().st_size!=6978682: errs.append("loader zip size")
# metadata + evidence
wj=json.loads((SRC/"workshop"/"workshop.json").read_text(encoding="utf-8"))
if "Android" not in wj.get("changeNote","") and "安卓" not in wj.get("changeNote",""): errs.append("changeNote android note missing")
if "安卓启动卡死修复" not in (SRC/"workshop"/"description.txt").read_text(encoding="utf-8"): errs.append("description android note missing")
ev=W/"out"/"round145_android_evidence"
g=(ev/"godot.log.txt").read_text(encoding="utf-8",errors="ignore")
if not g.rstrip().endswith("Registered 31-hex expansion content: 28 player runes; 0 failure(s)."): errs.append("evidence log ending unexpected")
if "Registered 136 new batch" in g: errs.append("evidence log should stop before 136")
if "Exception" in g or "ERROR" in g: errs.append("evidence log has exception/error?")
if "external player rune count=164" not in (ev/"harness_bench.txt").read_text(encoding="utf-8"): errs.append("bench count evidence")
if not (W/"out"/"round145_android_startup_freeze_batch_registration_20261223.md").exists(): errs.append("audit missing")
print("round145 Android registration fast-path gate:", "PASS" if not errs else "FAIL", "errs=",len(errs), "dll",hd[:12])
for e in errs[:60]: print("ERR",e)
sys.exit(1 if errs else 0)
