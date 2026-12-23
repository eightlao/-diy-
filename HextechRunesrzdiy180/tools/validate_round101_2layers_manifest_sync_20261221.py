#!/usr/bin/env python3
"""2026-12-21 20:26 round101: 宝藏发掘 3→2 层 + 修复扩展包加载失败（variant manifest 与 DLL 哈希不一致）."""
import pathlib,json,hashlib,zipfile,sys,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
b47=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_047_069.cs").read_text(encoding="utf-8"); aug=(SRC/"src/Map/HextechMapAugmentation.cs").read_text(encoding="utf-8")
if "AppendRestSiteLayersBeforeBoss(1, layerKey)" not in b47: errs.append("062 not 1 layer")
if "AppendRestSiteLayersBeforeBoss(3, layerKey)" in b47: errs.append("062 old 3 layers remains")
if "三层" in b47 or "3 层" in b47: errs.append("062 old 3-layer comments remain")
locdir=SRC/"assets"/"localization"; locs={d.name:json.loads((d/"relics.json").read_text(encoding="utf-8")) for d in locdir.iterdir() if d.is_dir()}
new62="拾起时，获得[gold]铲子[/gold]。你在休息处挖掘时，能够挖出所有遗物；本层还会额外增加[blue]1[/blue]层全是篝火的节点。"
old3lay="拾起时，获得[gold]铲子[/gold]。你在休息处挖掘时，能够挖出所有遗物；本层还会额外增加[blue]3[/blue]层全是篝火的节点。"
for n,j in locs.items():
    if j.get("RZDIY_HEX062_RUNE.description")!=new62: errs.append(n+" 062 desc")
    if old3lay in json.dumps(j,ensure_ascii=False): errs.append(n+" old 3 layer remains")
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); s=wb["新增海克斯"]; ids=wb["图标与描述"]; rec=wb["改动记录"]
if s.cell(94,8).value!=new62: errs.append("workbook H94")
hit=False
for r in range(4,ids.max_row+1):
 t=str(ids.cell(r,2).value or '')
 if t.startswith('93. 宝藏发掘'):
  hit=True
  if '1[/blue]层全是篝火的节点' not in t or '3[/blue]层全是篝火' in t: errs.append("图标与描述 93 not 1 layer")
if not hit: errs.append("图标与描述 93 missing")
titles=[str(rec.cell(r,1).value or '') for r in range(1,rec.max_row+1)]
for tag in ["20:26","19:52","19:42","19:10","18:55"]:
 if not any(tag in x for x in titles): errs.append("record missing "+tag)
# artifact
h=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll")
if h!="15dd7015606419fb160a5f0112c14612b728b3f5809935630fe05fce861ea754": errs.append("DLL hash")
pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if ph!="3bea100c2af7d4a6b788a0b3bc0e2f832a183b6719e418ece4e8403257260173": errs.append("PCK hash")
if pck.stat().st_size!=7786012: errs.append("PCK size")
b=pck.read_bytes()
if b.count(new62[20:].encode())<11: errs.append("PCK new text x11")
if b.count(old3lay.encode()): errs.append("PCK old 3-layer text remains")
# manifest sync: the exact root cause fix
man=json.loads((SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest").read_text(encoding="utf-8-sig"))
if man["variants"][0]["sha256"]!=h: errs.append("dist manifest sha mismatch")
for mp in [SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest", pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest"), pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest")]:
 if not mp.exists(): errs.append("manifest missing "+str(mp)); continue
 m=json.loads(mp.read_text(encoding="utf-8-sig"))
 if m["variants"][0]["sha256"]!=h: errs.append("manifest sha != DLL sha: "+str(mp))
for p in [SRC/".build"/"dist"/"lib"/"0.115.0"/"HextechRunesrzdiy180.dll",SRC/".build"/"dist"/"lib"/"0.115.0"/"HextechRunesrzdiy180.dll",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll")]:
 if p.exists() and sha(p)!=h: errs.append("DLL sync "+str(p))
for p in [SRC/".build"/"dist"/"HextechRunesrzdiy180.pck",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck")]:
 if p.exists() and sha(p)!=ph: errs.append("PCK sync "+str(p))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
 if hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=h: errs.append("zip dll")
 if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("zip pck")
print("round101 2-layer + manifest sync gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",h[:12],"pck",ph[:12],"zip",z.stat().st_size)
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
