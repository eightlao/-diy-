#!/usr/bin/env python3
"""2026-12-21 23:52 round116: 同步敌方孤注一掷 120 数值 25/40/60 -> 25/45/120 (源码+11语+工作簿)."""
import pathlib,hashlib,json,zipfile,sys,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
ep=(SRC/"src/EnemyHexes/RzdiyBatchEnemyHexes.cs").read_text(encoding="utf-8")
if "TryRegister(ref failures, typeof(RzdiyHex119Rune), typeof(RzdiyHex120EnemyPower), HextechRarityTier.Gold, 25, 45, 120);" not in ep: errs.append("120 TryRegister not 25,45,120")
if "typeof(RzdiyHex119Rune), typeof(RzdiyHex120EnemyPower), HextechRarityTier.Gold, 25, 40, 60" in ep: errs.append("120 old 25,40,60 remains")
if "25/45/120 格挡" not in ep or "25/40/60 格挡" in ep: errs.append("120 comments not synced")
cat=(SRC/"src/Content/ExpansionCatalog.cs").read_text(encoding="utf-8")
if "typeof(GoldRichesRune), typeof(GoldRichesEnemyPower), HextechRarityTier.Gold, 25, 40, 60" not in cat: errs.append("GoldRiches 25/40/60 accidentally changed")
old='回合开始时，所有敌人获得[blue]25/40/60[/blue]点[gold]格挡[/gold]，并获得[gold]孤注一掷[/gold]效果。'
new='回合开始时，所有敌人获得[blue]25/45/120[/blue]点[gold]格挡[/gold]，并获得[gold]孤注一掷[/gold]效果。'
for d in (SRC/"assets"/"localization").iterdir():
 if not d.is_dir(): continue
 r=json.loads((d/"relics.json").read_text(encoding="utf-8")); p=json.loads((d/"powers.json").read_text(encoding="utf-8"))
 for k in ("rzdiyHex119Rune.enemyDescription","RZDIY_HEX120_RUNE.description"):
  if r.get(k)!=new: errs.append(d.name+" wrong "+k)
 if p.get("RZDIY_HEX120_ENEMY_POWER.description")!=new: errs.append(d.name+" wrong 120 power desc")
 if old in (d/"relics.json").read_text(encoding="utf-8") or old in (d/"powers.json").read_text(encoding="utf-8"): errs.append(d.name+" old 120 text remains")
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); s=wb["新增海克斯"]; ids=wb["图标与描述"]; rec=wb["改动记录"]; spec=wb["填写规范（必做前置）"]
if "25/45/120" not in str(s.cell(152,5).value): errs.append("E row152 not 25/45/120")
if str(s.cell(152,8).value)!=new: errs.append("H row152 not synced")
for i in range(1,ids.max_row+1):
 t=str(ids.cell(i,2).value or '')
 if t.startswith('151. 孤注一掷 ') and '敌方' in t and new not in t: errs.append("block154 not synced")
allrec="\n".join(str(rec.cell(r,c).value or '') for r in range(1,rec.max_row+1) for c in range(1,rec.max_column+1)); allspec="\n".join(str(spec.cell(r,c).value or '') for r in range(1,spec.max_row+1) for c in range(1,spec.max_column+1))
for tag in ["23:52","孤注一掷","25/45/120"]:
 if tag not in allrec: errs.append("record missing "+tag)
if "一百零七" not in allspec: errs.append("spec 107 missing")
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
 if hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=h: errs.append("zip dll")
 if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("zip pck")
if z.stat().st_size!=6979481: errs.append("zip size")
print("round116 120-gambit values gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",h[:12],"pck",ph[:12],"zip",z.stat().st_size)
for e in errs[:50]: print("ERR",e)
sys.exit(1 if errs else 0)
