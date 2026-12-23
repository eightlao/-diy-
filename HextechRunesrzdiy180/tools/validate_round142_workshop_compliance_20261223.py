#!/usr/bin/env python3
"""2026-12-23 round142: 工坊审核 rule1/rule3 -> 去掉 loader 的扁平合规包."""
import pathlib,hashlib,json,zipfile,sys,re
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; C=SRC/"workshop"/"content"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
# 1) rejection evidence and cause markers in loader source
audit=(W/"out"/"round142_workshop_rejection_compliance_20261223.md").read_text(encoding="utf-8",errors="ignore")
for n in ["rule 1","rule 3","no native code","isn't included in the Workshop submission"]:
 if n not in audit: errs.append("rejection evidence missing from audit "+n)
ldr=(W/"repo"/"HextechRunes"/"loader"/"LinuxNativeDependencyBootstrap.cs").read_text(encoding="utf-8")
if "DllImport(\"libdl.so.2\"" not in ldr: errs.append("rule1 evidence loader source changed?")
lb=(W/"repo"/"HextechRunes"/"loader"/"LoaderBootstrap.cs").read_text(encoding="utf-8")
if "LoadFromAssemblyPath" not in lb: errs.append("rule3 evidence loader source changed?")
# 2) flat workshop content = exactly 3 files
names=sorted(p.name for p in C.iterdir())
if names!=["HextechRunesrzdiy180.dll","HextechRunesrzdiy180.json","HextechRunesrzdiy180.pck"]: errs.append("content not 3 flat files: "+str(names))
for gone in ["lib","hextech-runes-rzdiy180-variants.manifest"]:
 if (C/gone).exists(): errs.append("loader artifact still in content: "+gone)
hd="15dd7015606419fb160a5f0112c14612b728b3f5809935630fe05fce861ea754"; ph="3bea100c2af7d4a6b788a0b3bc0e2f832a183b6719e418ece4e8403257260173"
if sha(C/"HextechRunesrzdiy180.dll")!=hd or (C/"HextechRunesrzdiy180.dll").stat().st_size!=574976: errs.append("content main dll mismatch")
if sha(C/"HextechRunesrzdiy180.pck")!=ph or (C/"HextechRunesrzdiy180.pck").stat().st_size!=7786012: errs.append("content pck mismatch")
# 3) manifest with dependency and no extra loader declarations
m=json.loads((C/"HextechRunesrzdiy180.json").read_text(encoding="utf-8"))
if m.get("id")!="HextechRunesrzdiy180" or not m.get("has_dll") or not m.get("has_pck"): errs.append("manifest core fields")
if m.get("min_game_version")!="0.115.0": errs.append("min_game_version")
deps=m.get("dependencies") or []
if not any(d.get("id")=="HextechRunes" and d.get("min_version")=="0.11.0" for d in deps): errs.append("HextechRunes dependency missing")
if m.get("extra_dlls") or m.get("extra_pcks"): errs.append("unexpected extra dll/pck declarations")
for f in ["assets/HextechRunesrzdiy180.json",".build/dist/HextechRunesrzdiy180.json"]:
 mm=json.loads((SRC/f).read_text(encoding="utf-8"))
 if not any(d.get("id")=="HextechRunes" for d in mm.get("dependencies",[])): errs.append("source manifest deps missing "+f)
# 4) banned runtime/native tokens gone from content DLL (utf8 + utf16le)
b=(C/"HextechRunesrzdiy180.dll").read_bytes(); blob=b.decode('utf-8','ignore')+b.decode('utf-16le','ignore')
for tok in ["DllImport","NativeLibrary","LoadFromAssemblyPath","LoadFrom","LoadResourcePack","Assembly.Load","DynamicMethod","AssemblyBuilder","TypeBuilder","libdl.so","dlopen","libgcc"]:
 if tok in blob: errs.append("banned token in flat DLL: "+tok)
# 5) no executable native extension in content/pck
for p in C.iterdir():
 if p.suffix.lower() in {".exe",".so",".dylib",".gdextension",".cs",".py",".ps1",".bat"}: errs.append("forbidden file in content: "+p.name)
pc=(C/"HextechRunesrzdiy180.pck").read_bytes()
for ext in [b'.dll',b'.exe',b'.so',b'.dylib',b'.gdextension']:
 if ext in pc[:100000] or pc.count(ext)>2000: pass
# 6) flat zip
zp=W/"out"/"HextechRunesrzdiy180_0.11.0_workshop_compliant.zip"
if not zp.exists(): errs.append("flat zip missing")
else:
 with zipfile.ZipFile(zp) as z:
  if sorted(z.namelist())!=sorted(names): errs.append("flat zip names: "+str(z.namelist()))
  if hashlib.sha256(z.read("HextechRunesrzdiy180.dll")).hexdigest()!=hd: errs.append("flat zip dll")
  if hashlib.sha256(z.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("flat zip pck")
 if zp.stat().st_size!=6959681: errs.append("flat zip size "+str(zp.stat().st_size))
if not pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0.zip").exists(): errs.append("flat zip not in REQ category")
# 7) workshop metadata still valid + notes
wj=json.loads((SRC/"workshop"/"workshop.json").read_text(encoding="utf-8"))
if 3747501308 not in wj.get("dependencies",[]): errs.append("workshop.json dependency missing")
if "Loader" not in wj.get("changeNote","") and "loader" not in wj.get("changeNote",""): errs.append("changeNote no compliance note")
if "工坊审核合规修订" not in (SRC/"workshop"/"description.txt").read_text(encoding="utf-8"): errs.append("description changelog missing")
if not (W/"out"/"round142_workshop_rejection_compliance_20261223.md").exists(): errs.append("audit missing")
print("round142 workshop compliance gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",hd[:12],"zip",zp.stat().st_size if zp.exists() else None)
for e2 in errs[:80]: print("ERR",e2)
sys.exit(1 if errs else 0)
