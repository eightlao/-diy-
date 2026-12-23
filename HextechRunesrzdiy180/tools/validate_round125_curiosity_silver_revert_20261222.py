#!/usr/bin/env python3
"""2026-12-22 11:40 round125: 回调好奇 RzdiyHex024Rune Gold→Silver + 对应白银图标 CollectorRune (collectorRune.png); 移除 round124 gold gate."""
import pathlib,hashlib,json,zipfile,sys,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
cat=(SRC/"src/Content/RzdiyBatchCatalog.cs").read_text(encoding="utf-8")
if "(typeof(RzdiyHex024Rune), HextechRarityTier.Silver)" not in cat: errs.append("024 not Silver in catalog")
if "(typeof(RzdiyHex024Rune), HextechRarityTier.Gold)" in cat: errs.append("024 still Gold in catalog")
for p in [W/"tools"/"icon_assignment_20261219.json", SRC/"tools"/"icon_assignment_20261219.json"]:
 j=json.loads(p.read_text(encoding="utf-8"))
 if j.get("55")!="collectorRune.png": errs.append("assignment 55 wrong: "+str(p))
src=W/"repo"/"HextechRunes"/"assets/images/relics/collectorRune.png"; dst=SRC/"assets/images/relics/rzdiyHex024Rune.png"; imp=SRC/".build"/"import_project"/"HextechRunesrzdiy180"/"images"/"relics"/"rzdiyHex024Rune.png"
if dst.read_bytes()!=src.read_bytes(): errs.append("024 icon != collectorRune")
if not imp.exists() or imp.read_bytes()!=src.read_bytes(): errs.append("import_project 024 icon != collectorRune")
ct=SRC/".build"/"import_project"/".godot"/"imported"/"rzdiyHex024Rune.png-7f9bb793a4fcfcd8ae3da0e606c7946c.ctex"
if not ct.exists() or ct.stat().st_size!=13626 or sha(ct)!="584c1c8ca8e8b430f31a0fe8291e8057047608e879ab4bca355ec01f89280df3": errs.append("024 ctex not restored to collector silver")
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=False); s=wb["新增海克斯"]; ic=wb["图标与描述"]; lib=wb["历史图标库"]; rec=wb["改动记录"]; spec=wb["填写规范（必做前置）"]
if s.cell(56,4).value!="银": errs.append("D56 not 银")
if str(s.cell(56,4).fill.fgColor.rgb)!="FFF2F2F2": errs.append("D56 fill not silver")
if "CollectorRune" not in str(s.cell(56,7).value or "") or "collectorRune.png" not in str(s.cell(56,7).value or ""): errs.append("G56 not collector")
b58=str(ic.cell(58,2).value or "")
for n in ["55. 好奇 ｜ 通用 ｜ 银（Silver）","CollectorRune","collectorRune.png"]:
 if n not in b58: errs.append("block58 missing "+n)
if "金（Gold）" in b58 or "ColorDiscoveryRune" in b58 or "colorDiscoveryRune.png" in b58: errs.append("block58 stale gold/colorDiscovery")
if ic.cell(58,11).value!="银": errs.append("K58 not 银")
if str(ic.cell(58,11).fill.fgColor.rgb)!="FFF2F2F2": errs.append("K58 fill not silver")
coll=cd=""
for r in range(3,lib.max_row+1):
 f=str(lib.cell(r,6).value or "").strip(); g=str(lib.cell(r,7).value or "")
 if f=="collectorRune.png": coll=g
 if f=="colorDiscoveryRune.png": cd=g
if "55 好奇" not in coll: errs.append("collector usage missing 55")
if "55 好奇" in cd: errs.append("colorDiscovery usage still claims 55")
allrec="\n".join(str(rec.cell(r,c).value or "") for r in range(1,rec.max_row+1) for c in range(1,rec.max_column+1)); allspec="\n".join(str(spec.cell(r,c).value or "") for r in range(1,spec.max_row+1) for c in range(1,spec.max_column+1))
for tag in ["回调","collectorRune.png","CollectorRune","银"]:
 if tag not in allrec: errs.append("record missing "+tag)
if "一百一十五" not in allspec: errs.append("spec 115 missing")
# old gold gate must be gone; new gate is this file
for p in [W/"tools"/"validate_round124_curiosity_gold_20261222.py", SRC/"tools"/"validate_round124_curiosity_gold_20261222.py"]:
 if p.exists(): errs.append("obsolete round124 gold gate still exists "+str(p))
# artifacts / sync
h=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"); pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if h!="240b670be79aa4133a3642985929caf5c61b2631bab6b31e7a86564eb1af4d44": errs.append("DLL hash")
if (W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll").stat().st_size!=577024: errs.append("DLL size")
if ph!="977b41231119407303429ecd7d01c2937bc4dba5dbe8799cbedbd95184f016e3": errs.append("PCK hash")
if pck.stat().st_size!=7786108: errs.append("PCK size")
for mp in [SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest")]:
 if json.loads(mp.read_text(encoding="utf-8-sig"))["variants"][0]["sha256"]!=h: errs.append("manifest "+str(mp))
for pp in [SRC/".build"/"dist"/"HextechRunesrzdiy180.pck",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck")]:
 if pp.exists() and sha(pp)!=ph: errs.append("pck sync "+str(pp))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
 if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("zip pck")
 if hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=h: errs.append("zip dll")
if z.stat().st_size!=6979481: errs.append("zip size")
if not (W/"out"/"round125_curiosity_silver_revert_20261222.md").exists(): errs.append("audit missing")
print("round125 curiosity silver revert gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",h[:12],"pck",ph[:12],"pck_size",pck.stat().st_size,"zip",z.stat().st_size,"ctex",ct.stat().st_size)
for e2 in errs[:60]: print("ERR",e2)
sys.exit(1 if errs else 0)
