#!/usr/bin/env python3
"""2026-12-21 round112: 文本对齐E列 — 敌方自动防御（+通用同措辞）去掉“若你”；敌方撵轧删自行扩写仅留E原句."""
import pathlib,json,hashlib,zipfile,sys,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
A10='回合结束时，如果没有[gold]格挡[/gold]，则获得[blue]10[/blue]点[gold]格挡[/gold]。'
A15='回合结束时，如果没有[gold]格挡[/gold]，则获得[blue]5/10/15[/blue]点[gold]格挡[/gold]。'
B128='所有敌人获得[blue]50[/blue]层[gold]残酷[/gold]。'
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); s=wb["新增海克斯"]; ids=wb["图标与描述"]; rec=wb["改动记录"]; spec=wb["填写规范（必做前置）"]
def row_seq(seq):
 for r in range(2,s.max_row+1):
  if str(s.cell(r,1).value).strip()==str(seq): return r
 raise AssertionError(seq)
def blk(pref):
 for r in range(1,ids.max_row+1):
  if str(ids.cell(r,2).value or '').startswith(pref): return str(ids.cell(r,2).value)
 raise AssertionError(pref)
# E must retain source wording, H exactly follows it (tokens)
if '如果没有格挡' not in str(s.cell(row_seq(141),5).value) or '如果没有格挡' not in str(s.cell(row_seq(152),5).value): errs.append('E 自动防御 wording changed')
if '所有敌人获得50层残酷' not in str(s.cell(row_seq(159),5).value): errs.append('E 撵轧 wording changed')
expect={141:A10,152:A15,159:B128}
for seq,exp in expect.items():
 r=row_seq(seq); h=str(s.cell(r,8).value or '')
 if h!=exp: errs.append(f'H seq{seq} not E-aligned: {h[:220]}')
for pref in ['141. 自动防御 ','152. 自动防御 ','159. 撵轧 ']:
 b=blk(pref)
 if expect[int(pref.split('.')[0])] not in b: errs.append('block not aligned '+pref)
# old self-expanded text gone in workbook
if '拥有[gold]残酷[/gold]的敌人攻击' in str(s.cell(row_seq(159),8).value): errs.append('old 128 extra sentence still in H')
# locale all 11: exact keys
for d in (SRC/"assets"/"localization").iterdir():
 if not d.is_dir(): continue
 r=json.loads((d/"relics.json").read_text(encoding="utf-8")); p=json.loads((d/"powers.json").read_text(encoding="utf-8"))
 for k,v in [("RZDIY_HEX110_RUNE.description",A10),("rzdiyHex110Rune.enemyDescription",A15),("RZDIY_HEX121_RUNE.description",A15)]:
  if r.get(k)!=v: errs.append(d.name+" key wrong "+k)
 for k,v in [("RZDIY_HEX121_ENEMY_POWER.description",A15)]:
  if p.get(k)!=v: errs.append(d.name+" key wrong "+k)
 for k,v in [("RZDIY_HEX128_RUNE.description",B128),("rzdiyHex127Rune.enemyDescription",B128)]:
  if r.get(k)!=v: errs.append(d.name+" key wrong "+k)
 if p.get("RZDIY_HEX128_ENEMY_POWER.description")!=B128: errs.append(d.name+" 128 power desc wrong")
 alltxt=(d/"relics.json").read_text(encoding="utf-8")+(d/"powers.json").read_text(encoding="utf-8")
 if '若你没有[gold]格挡' in alltxt or '拥有[gold]残酷' in alltxt: errs.append(d.name+" old wording remains")
# all records/spec
allrec="\n".join(str(rec.cell(r,c).value or '') for r in range(1,rec.max_row+1) for c in range(1,rec.max_column+1)); allspec="\n".join(str(spec.cell(r,c).value or '') for r in range(1,spec.max_row+1) for c in range(1,spec.max_column+1))
for tag in ['22:56','对齐E列','自动防御','撵轧']:
 if tag not in allrec: errs.append('record missing '+tag)
if '一百零三' not in allspec: errs.append('spec 103 missing')
# artifacts
h=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"); pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if h!="240b670be79aa4133a3642985929caf5c61b2631bab6b31e7a86564eb1af4d44": errs.append("DLL hash")
if ph!="977b41231119407303429ecd7d01c2937bc4dba5dbe8799cbedbd95184f016e3": errs.append("PCK hash")
if pck.stat().st_size!=7786108: errs.append("PCK size")
for mp in [SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest")]:
 if json.loads(mp.read_text(encoding="utf-8-sig"))["variants"][0]["sha256"]!=h: errs.append("manifest "+str(mp))
for pp in [SRC/".build"/"dist"/"HextechRunesrzdiy180.pck",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck")]:
 if pp.exists() and sha(pp)!=ph: errs.append("pck sync "+str(pp))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
 if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("zip pck")
if z.stat().st_size!=6979481: errs.append("zip size")
print("round112 E-aligned text gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"pck",ph[:12],"size",pck.stat().st_size,"zip",z.stat().st_size)
for e in errs[:40]: print("ERR",e)
sys.exit(1 if errs else 0)
