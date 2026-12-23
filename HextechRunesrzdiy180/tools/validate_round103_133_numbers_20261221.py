#!/usr/bin/env python3
"""2026-12-21 20:48 round103: 礼炮齐鸣(133) 数值 伤害20→15 / 格挡20→25."""
import pathlib,json,hashlib,zipfile,sys,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
b=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_116_136.cs").read_text(encoding="utf-8"); i=b.index("public sealed partial class RzdiyHex133Rune"); j=b.index("public sealed partial class RzdiyHex134Rune",i); blk=b[i:j]
for n in ["DamageAmount = 15m","BlockAmount = 25m","combatState.Creatures","all-unit block failed"]:
 if n not in blk: errs.append("133 missing "+n)
for n in ["DamageAmount = 20m","BlockAmount = 20m"]:
 if n in blk: errs.append("133 old 20 remains: "+n)
new="回合结束时对所有单位造成[blue]15[/blue]点伤害，再给予所有单位[blue]25[/blue]点[gold]格挡[/gold]。"
old="回合结束时对所有单位造成[blue]20[/blue]点伤害，再给予所有单位[blue]20[/blue]点[gold]格挡[/gold]。"
locdir=SRC/"assets"/"localization"; locs={d.name:json.loads((d/"relics.json").read_text(encoding="utf-8")) for d in locdir.iterdir() if d.is_dir()}
for n,j in locs.items():
 if j.get("RZDIY_HEX133_RUNE.description")!=new: errs.append(n+" 133 desc")
 if old in json.dumps(j,ensure_ascii=False): errs.append(n+" old 20 desc remains")
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); s=wb["新增海克斯"]; ids=wb["图标与描述"]; rec=wb["改动记录"]
if s.cell(165,8).value!=new: errs.append("workbook H165")
hit=False
for r in range(4,ids.max_row+1):
 t=str(ids.cell(r,2).value or '')
 if t.startswith('164. 礼炮齐鸣'):
  hit=True
  if new not in t: errs.append("图标与描述 164 new text")
if not hit: errs.append("图标与描述 164 missing")
titles=[str(rec.cell(r,1).value or '') for r in range(1,rec.max_row+1)]
for tag in ["20:48","20:40","20:26"]:
 if not any(tag in x for x in titles): errs.append("record missing "+tag)
h=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll")
if h!="15dd7015606419fb160a5f0112c14612b728b3f5809935630fe05fce861ea754": errs.append("DLL hash")
pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if ph!="3bea100c2af7d4a6b788a0b3bc0e2f832a183b6719e418ece4e8403257260173": errs.append("PCK hash")
if pck.stat().st_size!=7786012: errs.append("PCK size")
bb=pck.read_bytes()
if bb.count(new[12:].encode())<11: errs.append("PCK new 133 text x11")
if bb.count(old.encode()): errs.append("PCK old 20 text remains")
for mp in [SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest")]:
 m=json.loads(mp.read_text(encoding="utf-8-sig"))
 if m["variants"][0]["sha256"]!=h: errs.append("manifest sha != dll "+str(mp))
for p in [SRC/".build"/"dist"/"lib"/"0.115.0"/"HextechRunesrzdiy180.dll",SRC/".build"/"dist"/"lib"/"0.115.0"/"HextechRunesrzdiy180.dll",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll")]:
 if p.exists() and sha(p)!=h: errs.append("DLL sync "+str(p))
for p in [SRC/".build"/"dist"/"HextechRunesrzdiy180.pck",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck")]:
 if p.exists() and sha(p)!=ph: errs.append("PCK sync "+str(p))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
 if hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=h: errs.append("zip dll")
 if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("zip pck")
print("round103 133 numbers gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",h[:12],"pck",ph[:12],"zip",z.stat().st_size)
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
