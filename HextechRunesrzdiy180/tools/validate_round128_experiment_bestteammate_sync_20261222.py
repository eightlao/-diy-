#!/usr/bin/env python3
"""2026-12-22 12:40 round128: 实验体 4→5 房间；亡灵契约师·最佳队友 低血量追加 骸骨军团→骸骨军团+."""
import pathlib,hashlib,json,zipfile,sys,re,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
# experiment
e=(SRC/"src/Runes/ExperimentSubjectRune.cs").read_text(encoding="utf-8")
if 'new DynamicVar("RoomsPerTail", 5m)' not in e: errs.append("Experiment RoomsPerTail not 5m")
if 'new DynamicVar("RoomsPerTail", 4m)' in e: errs.append("Experiment still 4m")
if '每经过五个房间' not in e: errs.append("Experiment comment not 5")
# best teammate
b=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_001_023.cs").read_text(encoding="utf-8")
i=b.index("public sealed partial class RzdiyHex006Rune"); j=b.index("public sealed partial class RzdiyHex007Rune",i); blk=b[i:j]
for n in ["CreateAndAutoPlay<LegionOfBone>(Owner, choiceContext, upgraded: true)","FromCard<LegionOfBone>(upgrade: true)","FromCard<GlimpseBeyond>(upgrade: true)","CreateAndAutoPlay<LegionOfBone>(Owner, choiceContext);"]:
 if n not in blk: errs.append("006 missing "+n)
if blk.count("CreateAndAutoPlay<LegionOfBone>")!=2: errs.append("006 Legion auto-play count !=2")
if blk.count("CreateAndAutoPlay<LegionOfBone>(Owner, choiceContext, upgraded: true)")!=1: errs.append("006 upgraded Legion count !=1")
if "FromCard<LegionOfBone>()" not in blk: errs.append("006 normal Legion hover missing")
# all 11 locales
locs={d.name:json.loads((d/"relics.json").read_text(encoding="utf-8")) for d in (SRC/"assets/localization").iterdir() if d.is_dir()}
if len(locs)!=11: errs.append("locale count "+str(len(locs)))
for name,j in locs.items():
 d=j.get("EXPERIMENT_SUBJECT_RUNE.description","")
 if "[blue]5[/blue]" not in d or "[blue]4[/blue]" in d: errs.append(name+" exp not 5")
 q=j.get("RZDIY_HEX006_RUNE.description","")
 if "再打出一张[gold]骸骨军团+[/gold]" not in q: errs.append(name+" best not Legion+")
 if "再打出一张[gold]骸骨军团[/gold]" in q: errs.append(name+" best still Legion")
zh=locs["zhs"]["EXPERIMENT_SUBJECT_RUNE.description"]
if zh!="每经过[blue]5[/blue]个房间，获得[blue]1[/blue]个蜥蜴尾巴。每当你触发蜥蜴尾巴时，获得[blue]3[/blue]点[gold]力量[/gold]，最大生命值提升[blue]25%[/blue]。": errs.append("zhs exp exact mismatch")
# workbook
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); s=wb["新增海克斯"]; ic=wb["图标与描述"]; rec=wb["改动记录"]; sp=wb["填写规范（必做前置）"]
h21=str(s.cell(21,8).value or ""); h38=str(s.cell(38,8).value or "")
if "[blue]5[/blue]" not in h21 or "[blue]4[/blue]" in h21: errs.append("H21 not 5")
if "再打出一张[gold]骸骨军团+[/gold]" not in h38: errs.append("H38 not Legion+")
if "5 个房间" not in str(s.cell(21,10).value or ""): errs.append("J21 not 5")
for r in range(1,ic.max_row+1):
 t=str(ic.cell(r,2).value or "")
 if t.startswith("20. 实验体 "):
  if "[blue]5[/blue]" not in t or "[blue]4[/blue]" in t: errs.append("block23 not 5")
 if t.startswith("37. 最佳队友 ｜ 骨妹"):
  if "再打出一张[gold]骸骨军团+[/gold]" not in t: errs.append("block40 not Legion+")
allrec="\n".join(str(rec.cell(r,c).value or '') for r in range(1,rec.max_row+1) for c in range(1,rec.max_column+1)); allspec="\n".join(str(sp.cell(r,c).value or '') for r in range(1,sp.max_row+1) for c in range(1,sp.max_column+1))
for tag in ["round128","实验体","最佳队友","骸骨军团+"]:
 if tag not in allrec: errs.append("record missing "+tag)
if "一百一十八" not in allspec: errs.append("spec 118 missing")
# validators updated
r60=(W/"tools"/"validate_round60_1745_sync_20261220.py").read_text(encoding="utf-8"); r96=(W/"tools"/"validate_round96_card_hover_20261221.py").read_text(encoding="utf-8")
if "每经过[blue]5[/blue]个房间" not in r60: errs.append("round60 gate not 5")
if "('LegionOfBone',False),('LegionOfBone',True),('GlimpseBeyond',True)" not in r96: errs.append("round96 gate hover not updated")
# artifacts
h=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"); pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if h!="240b670be79aa4133a3642985929caf5c61b2631bab6b31e7a86564eb1af4d44": errs.append("DLL hash")
if (W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll").stat().st_size!=577024: errs.append("DLL size")
if ph!="977b41231119407303429ecd7d01c2937bc4dba5dbe8799cbedbd95184f016e3": errs.append("PCK hash")
if pck.stat().st_size!=7786108: errs.append("PCK size")
pb=pck.read_bytes()
if "每经过[blue]5[/blue]个房间".encode() not in pb: errs.append("PCK missing exp5")
if "每经过[blue]4[/blue]个房间".encode() in pb: errs.append("PCK still old exp4")
if "再打出一张[gold]骸骨军团+[/gold]".encode() not in pb: errs.append("PCK missing best+")
for mp in [SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest")]:
 if json.loads(mp.read_text(encoding="utf-8-sig"))["variants"][0]["sha256"]!=h: errs.append("manifest "+str(mp))
for pp in [SRC/".build"/"dist"/"HextechRunesrzdiy180.pck",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck")]:
 if pp.exists() and sha(pp)!=ph: errs.append("pck sync "+str(pp))
for dp in [pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll")]:
 if not dp.exists() or sha(dp)!=h: errs.append("dll sync "+str(dp))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
 if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("zip pck")
 if hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=h: errs.append("zip dll")
if z.stat().st_size!=6979481: errs.append("zip size")
if not (W/"out"/"round128_experiment_bestteammate_sync_20261222.md").exists(): errs.append("audit missing")
print("round128 experiment/bestteammate gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",h[:12],"pck",ph[:12],"zip",z.stat().st_size)
for e2 in errs[:60]: print("ERR",e2)
sys.exit(1 if errs else 0)
