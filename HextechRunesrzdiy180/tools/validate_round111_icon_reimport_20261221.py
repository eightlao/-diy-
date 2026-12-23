#!/usr/bin/env python3
"""2026-12-21 22:44 round111: 西西弗斯白银图标未同步 — Godot --import 重导入 ctex 缓存修复 (同时 050 全神贯注)."""
import pathlib,re,json,hashlib,zipfile,sys,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
# import caches must be new (after --import); old ctex 050=13878/056=12680 → new 13998/14156
ip=SRC/".build"/"import_project"/".godot"/"imported"
c050=ip/"rzdiyHex050Rune.png-21354ddd0766b358d1f0ca5721cbf7f0.ctex"; c056=ip/"rzdiyHex056Rune.png-a8945e6e0413a0b0fcb5e2005593a8b7.ctex"
if not c050.exists() or c050.stat().st_size!=13998 or sha(c050).lower()!="9526752a6f54420459c36b2c73a127a17e3ced5b9232a32fef7c4f372afb99c9": errs.append("050 ctex not reimported")
if not c056.exists() or c056.stat().st_size!=14156 or sha(c056).lower()!="e4666616b2475b9a2b8d370ffa8fcd1ca1504ad04783882f4b9a1e20fa1a71f6": errs.append("056 ctex not reimported")
# source assets must match chosen icons
for dst,src in [("rzdiyHex050Rune.png","superBrainRune.png"),("rzdiyHex056Rune.png","eternalArmorUpgradeRune.png")]:
 a=SRC/"assets"/"images"/"relics"/dst; b=W/"repo"/"HextechRunes"/"assets"/"images"/"relics"/src
 if sha(a)!=sha(b): errs.append("source asset mismatch "+dst)
# PCK and manifest/zip
pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if ph!="977b41231119407303429ecd7d01c2937bc4dba5dbe8799cbedbd95184f016e3": errs.append("PCK hash")
if pck.stat().st_size!=7786108: errs.append("PCK size")
h=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll")
if h!="240b670be79aa4133a3642985929caf5c61b2631bab6b31e7a86564eb1af4d44": errs.append("DLL hash (should unchanged round110)")
for mp in [SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest")]:
 m=json.loads(mp.read_text(encoding="utf-8-sig"))
 if m["variants"][0]["sha256"]!=h: errs.append("manifest sha "+str(mp))
for pp in [SRC/".build"/"dist"/"HextechRunesrzdiy180.pck",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck")]:
 if pp.exists() and sha(pp)!=ph: errs.append("pck sync "+str(pp))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
 if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("zip pck")
 if hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=h: errs.append("zip dll")
if z.stat().st_size!=6979481: errs.append("zip size")
# audit doc & workbook record
rp=W/"out"/"round111_icon_reimport_fix_20261221.md"
if not rp.exists(): errs.append("round111 audit report missing")
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); rec=wb["改动记录"]; spec=wb["填写规范（必做前置）"]
allrec="\n".join(str(rec.cell(r,c).value or '') for r in range(1,rec.max_row+1) for c in range(1,rec.max_column+1)); allspec="\n".join(str(spec.cell(r,c).value or '') for r in range(1,spec.max_row+1) for c in range(1,spec.max_column+1))
for tag in ["22:44","ctex","重导入","西西弗斯"]:
 if tag not in allrec: errs.append("record missing "+tag)
if "一百零二" not in allspec: errs.append("spec 102 missing")
print("round111 icon reimport gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"pck",ph[:12],"size",pck.stat().st_size,"zip",z.stat().st_size,"dll",h[:12])
for e in errs[:40]: print("ERR",e)
sys.exit(1 if errs else 0)
