#!/usr/bin/env python3
"""2026-12-21 round105: 宝藏发掘 2→1 层 + 挖掘池完全隔离『海克斯遗物』标签 (IsHextechManagedRelic, 含外部事件遗物)."""
import pathlib,json,hashlib,zipfile,sys,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
b47=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_047_069.cs").read_text(encoding="utf-8")
i=b47.index("public sealed partial class RzdiyHex062Rune"); j=b47.index("public sealed partial class RzdiyHex063Rune",i); blk=b47[i:j]
for n in ["AppendRestSiteLayersBeforeBoss(1, layerKey)","IsHextechTaggedRelic(canonical)","HextechRunesApi.IsHextechRelic(relic)","IsHextechManagedRelic","typeof(HextechRelicBase).Assembly.GetType(\"HextechRunes.HextechCatalog\")","managed hextech relic check failed","private static MethodInfo? _isHextechManagedRelicMethod"]:
 if n not in blk: errs.append("062 missing "+n)
if "AppendRestSiteLayersBeforeBoss(2, layerKey)" in blk: errs.append("062 old 2-layer call remains")
if "canonical is HextechRelicBase\n\t\t\t\t|| HextechRunesApi.IsHextechRelic(canonical)" in blk: errs.append("old direct filter remains")
if "2 层全是篝火" in blk or "两层全是篝火" in blk: errs.append("062 old 2-layer comment remains")
# official predicate exists (the '海克斯遗物' inspect label uses it)
look=(W/"repo"/"HextechRunes"/"src"/"Content"/"HextechCatalog.Lookups.cs").read_text(encoding="utf-8")
if "public static bool IsHextechManagedRelic(RelicModel? relic)" not in look: errs.append("official IsHextechManagedRelic signature changed")
if "IsHextechCustomRelic" not in look: errs.append("official custom lookup missing")
new="拾起时，获得[gold]铲子[/gold]。你在休息处挖掘时，能够挖出所有遗物；本层还会额外增加[blue]1[/blue]层全是篝火的节点。"
old="拾起时，获得[gold]铲子[/gold]。你在休息处挖掘时，能够挖出所有遗物；本层还会额外增加[blue]2[/blue]层全是篝火的节点。"
locdir=SRC/"assets"/"localization"; locs={d.name:json.loads((d/"relics.json").read_text(encoding="utf-8")) for d in locdir.iterdir() if d.is_dir()}
for n,jj in locs.items():
 if jj.get("RZDIY_HEX062_RUNE.description")!=new: errs.append(n+" 062 desc")
 if old in json.dumps(jj,ensure_ascii=False): errs.append(n+" old 2-layer desc remains")
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); s=wb["新增海克斯"]; ids=wb["图标与描述"]; rec=wb["改动记录"]
if s.cell(94,8).value!=new: errs.append("workbook H94")
hit=False
for r in range(4,ids.max_row+1):
 t=str(ids.cell(r,2).value or '')
 if t.startswith('93. 宝藏发掘'):
  hit=True
  if '1[/blue]层全是篝火' not in t or '2[/blue]层全是篝火' in t: errs.append("图标与描述 93 not 1 layer")
if not hit: errs.append("图标与描述 93 missing")
titles=[str(rec.cell(r,1).value or '') for r in range(1,rec.max_row+1)]
if not any("21:13" in x and "海克斯遗物" in x for x in titles): errs.append("round105 record missing")
h=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll")
if h!="240b670be79aa4133a3642985929caf5c61b2631bab6b31e7a86564eb1af4d44": errs.append("DLL hash")
pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if ph!="977b41231119407303429ecd7d01c2937bc4dba5dbe8799cbedbd95184f016e3": errs.append("PCK hash")
if pck.stat().st_size!=7786108: errs.append("PCK size")
bb=pck.read_bytes()
if bb.count(new[20:].encode())<11: errs.append("PCK new 1-layer text x11")
if bb.count(old[20:].encode()): errs.append("PCK old 2-layer text remains")
for mp in [SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest")]:
 m=json.loads(mp.read_text(encoding="utf-8-sig"))
 if m["variants"][0]["sha256"]!=h: errs.append("manifest sha != dll "+str(mp))
for pp in [SRC/".build"/"dist"/"HextechRunesrzdiy180.pck",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck")]:
 if pp.exists() and sha(pp)!=ph: errs.append("PCK sync "+str(pp))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
 if hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=h: errs.append("zip dll")
 if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("zip pck")
print("round105 062 1-layer + managed-hextech isolation gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",h[:12],"pck",ph[:12],"zip",z.stat().st_size)
for e in errs[:40]: print("ERR",e)
sys.exit(1 if errs else 0)
