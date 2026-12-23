#!/usr/bin/env python3
"""2026-12-21 22:31 round110: 忍术修炼/蛇吞象/能量汲取/全神贯注/瓦皮/敌方认知偏差 数值、稀有度、图标、文本同步."""
import pathlib,re,json,hashlib,zipfile,sys,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
def rd(p): return pathlib.Path(p).read_text(encoding="utf-8")
nin=rd(SRC/"src/Runes/NinjutsuTrainingRune.cs"); b47=rd(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_047_069.cs"); b116=rd(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_116_136.cs"); cat=rd(SRC/"src/Content/RzdiyBatchCatalog.cs"); enh=rd(SRC/"src/EnemyHexes/RzdiyBatchEnemyHexes.cs")
if "private const int FirstRewardCount = 3;" not in nin or "private const int SecondRewardCount = 5;" not in nin: errs.append("忍术修炼 3/5 thresholds")
if "FirstRewardCount = 6" in nin or "SecondRewardCount = 10" in nin: errs.append("忍术修炼 old thresholds remain")
i=b47.index("public sealed partial class RzdiyHex065Rune"); j=b47.index("public sealed partial class RzdiyHex066Rune",i); k=b47[i:j]
if 'new DynamicVar("PoisonPercent", 5m)' not in k: errs.append("蛇吞象 PoisonPercent != 5")
if "private const int WuppyHp = 50;" not in b116: errs.append("瓦皮 WuppyHp != 50")
if "private const int MaxTriggersPerTurn = 2;" not in b116: errs.append("能量汲取 MaxTriggersPerTurn != 2")
if "(typeof(RzdiyHex050Rune), HextechRarityTier.Gold)" not in cat: errs.append("全神贯注 not Gold")
if "(typeof(RzdiyHex050Rune), HextechRarityTier.Silver)" in cat: errs.append("全神贯注 old Silver")
if "(typeof(RzdiyHex056Rune), HextechRarityTier.Silver)" not in cat: errs.append("西西弗斯 not Silver")
if "(typeof(RzdiyHex056Rune), HextechRarityTier.Gold)" in cat: errs.append("西西弗斯 old Gold")
for n in ["private static bool IsNotAllDefectPlayers(IRunState state)","state.Players.All(static player => player.Character.Id == ModelDb.GetId<MegaCrit.Sts2.Core.Models.Characters.Defect>())","private static bool Is036Available(IRunState state)","Is036Available);"]:
 if n not in enh: errs.append("036 all-defect availability missing: "+n[:50])
if "typeof(RzdiyHex035Rune), typeof(RzdiyHex036EnemyPower), HextechRarityTier.Gold, 1, 2, 3, Is036Available" not in enh: errs.append("036 TryRegister not using Is036Available")
# icons: current files must equal chosen historical source
hist=W/"repo"/"HextechRunes"/"assets"/"images"/"relics"
for dst,src in [("rzdiyHex050Rune.png","superBrainRune.png"),("rzdiyHex056Rune.png","eternalArmorUpgradeRune.png")]:
 a=SRC/"assets"/"images"/"relics"/dst; b=hist/src; imp=SRC/".build"/"import_project"/"HextechRunesrzdiy180"/"images"/"relics"/dst
 if not a.exists() or sha(a)!=sha(b): errs.append("icon mismatch "+dst+" vs "+src)
 if not imp.exists() or sha(imp)!=sha(b): errs.append("import_project icon mismatch "+dst)
# workbook values
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); s=wb["新增海克斯"]; ids=wb["图标与描述"]; il=wb["历史图标库"]; rec=wb["改动记录"]; spec=wb["填写规范（必做前置）"]
def srow(seq):
 for r in range(2,s.max_row+1):
  if str(s.cell(r,1).value).strip()==str(seq): return r
 raise AssertionError(seq)
def blk(pref):
 for r in range(1,ids.max_row+1):
  if str(ids.cell(r,2).value or '').startswith(pref): return str(ids.cell(r,2).value)
 raise AssertionError(pref)
def has(where,needle,label):
 if needle not in where: errs.append("missing text "+label+": "+needle[:70])
r=srow(9); has(str(s.cell(r,8).value),'达到[blue]3[/blue]时','忍术H'); has(str(s.cell(r,8).value),'达到[blue]5[/blue]时','忍术H')
has(blk('9. 忍术修炼 '),'达到[blue]3[/blue]时','忍术block'); has(blk('9. 忍术修炼 '),'达到[blue]5[/blue]时','忍术block')
r=srow(96); has(str(s.cell(r,8).value),'[blue]5%[/blue]','蛇吞象H'); has(blk('96. 蛇吞象 '),'[blue]5%[/blue]','蛇吞象block')
r=srow(176); has(str(s.cell(r,8).value),'至多触发[blue]2[/blue]次','能量H'); has(blk('176. 能量汲取 '),'至多触发[blue]2[/blue]次','能量block')
r=srow(175); v=str(s.cell(r,8).value); has(v,'获得一只[blue]50[/blue]点生命','瓦皮H'); has(v,'增加[blue]50[/blue]点','瓦皮H'); has(blk('175. 升级：瓦皮 '),'[blue]50[/blue]点生命','瓦皮block'); has(blk('175. 升级：瓦皮 '),'五十点命','瓦皮flavor block')
if '五十点命' not in str(s.cell(r,9).value): errs.append('瓦皮flavor H')
# rarity + icon blocks
r=srow(81); 
if s.cell(r,4).value!='金' or 'superBrainRune.png' not in str(s.cell(r,7).value): errs.append('全神贯注 workbook rarity/icon')
b=blk('81. 全神贯注 '); has(b,'金（Gold）','全神贯注block'); has(b,'superBrainRune.png','全神贯注block')
r=srow(87)
if s.cell(r,4).value!='银' or 'eternalArmorUpgradeRune.png' not in str(s.cell(r,7).value): errs.append('西西弗斯 workbook rarity/icon')
b=blk('87. 西西弗斯 '); has(b,'银（Silver）','西西弗斯block'); has(b,'eternalArmorUpgradeRune.png','西西弗斯block')
# classification
if '所有角色都是故障机器人时不出现' not in str(s.cell(srow(67),3).value): errs.append('036 classification C')
has(blk('67. 认知偏差 '),'所有角色都是故障机器人时不出现','036 block header')
# icon usage
uses={}
for r in range(3,il.max_row+1): uses[str(il.cell(r,1).value or '')]=str(il.cell(r,7).value or '')
for cls,val in [('WizardlyThinkingRune',''),('LoopRune',''),('SuperBrainRune','81 全神贯注'),('EternalArmorUpgradeRune','87 西西弗斯')]:
 if uses.get(cls)!=val: errs.append(f'icon usage {cls}={uses.get(cls)!r} != {val!r}')
allrec="\n".join(str(rec.cell(r,c).value or '') for r in range(1,rec.max_row+1) for c in range(1,rec.max_column+1)); allspec="\n".join(str(spec.cell(r,c).value or '') for r in range(1,spec.max_row+1) for c in range(1,spec.max_column+1))
for t in ['22:31','忍术修炼','蛇吞象','能量汲取','全神贯注','瓦皮','偏差认知']:
 if t not in allrec: errs.append('record missing '+t)
if '一百零一' not in allspec: errs.append('spec 101 missing')
# 11 locale strings
loc=SRC/"assets"/"localization"; langs=[p.name for p in loc.iterdir() if p.is_dir()]
for l in langs:
 t=rd(loc/l/"relics.json")
 for seq,needle in [('nin3','[blue]3[/blue]'),('nin5','[blue]5[/blue]'),('snake','[blue]5%[/blue]'),('energy','至多触发[blue]2[/blue]次'),('wup','[blue]50[/blue]'),('flav','五十')]:
  if needle not in t: errs.append(l+' missing '+seq)
# artifacts
h=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll")
if h!="240b670be79aa4133a3642985929caf5c61b2631bab6b31e7a86564eb1af4d44": errs.append("DLL hash")
pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if ph!="977b41231119407303429ecd7d01c2937bc4dba5dbe8799cbedbd95184f016e3": errs.append("PCK hash")
if pck.stat().st_size!=7786108: errs.append("PCK size")
for mp in [SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest")]:
 if json.loads(mp.read_text(encoding="utf-8-sig"))["variants"][0]["sha256"]!=h: errs.append("manifest "+str(mp))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
 if hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=h: errs.append("zip dll")
print("round110 numeric/rarity/icon/036 gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",h[:12],"pck",ph[:12],"zip",z.stat().st_size,"langs",len(langs))
for e in errs[:50]: print("ERR",e)
sys.exit(1 if errs else 0)
