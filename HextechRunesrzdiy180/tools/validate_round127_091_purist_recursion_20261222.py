#!/usr/bin/env python3
"""2026-12-22 12:00 round127: 功能饮料(RzdiyHex091Rune) × 纯粹主义者(PuristRune 抽牌=能量) 无限递归保护."""
import pathlib,hashlib,json,zipfile,sys,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
b7=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
i=b7.index("public sealed partial class RzdiyHex091Rune"); j=b7.index("public sealed partial class RzdiyHex092Rune",i); blk=b7[i:j]
need=["MaxEnergyDrawNesting = 1","RecursionCompensationEnergy = 99m","AsyncLocal<int> EnergyDrawNesting","AsyncLocal<ulong> EnergyDrawOwnerNetId","AsyncLocal<bool> SuppressEnergyDraw","if (SuppressEnergyDraw.Value","if (nesting >= MaxEnergyDrawNesting)","int nesting = EnergyDrawOwnerNetId.Value == player.NetId ? EnergyDrawNesting.Value : 0;","EnergyDrawNesting.Value = nesting + 1;","EnergyDrawNesting.Value = previousNesting;","EnergyDrawOwnerNetId.Value = previousOwner;","await GrantRecursionCompensationAsync(player);","SuppressEnergyDraw.Value = true;","await PlayerCmd.GainEnergy(RecursionCompensationEnergy, player);","SuppressEnergyDraw.Value = previous;","HextechLog.Warn(\"RzdiyHex091\"","HextechLog.Info(\"RzdiyHex091\"","if (gained <= 0)","player.Creature.CombatState.CurrentSide != CombatSide.Player"]
for n in need:
 if n not in blk: errs.append("091 recursion guard missing: "+n[:90])
if blk.count("CardPileCmd.Draw(new BlockingPlayerChoiceContext(), gained, player, fromHandDraw: false);")!=1: errs.append("unexpected Draw count in 091")
if blk.index("if (nesting >= MaxEnergyDrawNesting)") > blk.index("CardPileCmd.Draw(new BlockingPlayerChoiceContext()"): errs.append("depth guard must precede Draw")
if blk.index("await GrantRecursionCompensationAsync(player);") > blk.index("CardPileCmd.Draw(new BlockingPlayerChoiceContext()"): errs.append("99 compensation after draw / wrong order")
# ensure final restoration after wait
if "finally\n\t\t\t{\n\t\t\t\tEnergyDrawNesting.Value = previousNesting;" not in blk.replace("\r\n","\n"): errs.append("depth restore finally missing")
# official Purist untouched/still source contract
p=(W/"repo"/"HextechRunes"/"src"/"Runes"/"PuristRune.cs").read_text(encoding="utf-8")
for n in ["ShouldDraw","AfterPreventingDraw","await PlayerCmd.GainEnergy(energy, Owner);"]:
 if n not in p: errs.append("official Purist contract changed: "+n)
# workbook
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); rec=wb["改动记录"]; sp=wb["填写规范（必做前置）"]; sh=wb["新增海克斯"]
allrec="\n".join(str(rec.cell(r,c).value or '') for r in range(1,rec.max_row+1) for c in range(1,rec.max_column+1)); allspec="\n".join(str(sp.cell(r,c).value or '') for r in range(1,sp.max_row+1) for c in range(1,sp.max_column+1))
for tag in ["round127","功能饮料","纯粹主义者","递归","99"]:
 if tag not in allrec: errs.append("record missing "+tag)
if "一百一十七" not in allspec: errs.append("spec 117 missing")
if "round127" not in str(sh.cell(123,10).value or ''): errs.append("091 note missing")
# artifacts
h=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"); pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if h!="240b670be79aa4133a3642985929caf5c61b2631bab6b31e7a86564eb1af4d44": errs.append("DLL hash")
if (W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll").stat().st_size!=577024: errs.append("DLL size")
if ph!="977b41231119407303429ecd7d01c2937bc4dba5dbe8799cbedbd95184f016e3": errs.append("PCK hash")
if pck.stat().st_size!=7786108: errs.append("PCK size")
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
if not (W/"out"/"round127_091_purist_recursion_20261222.md").exists(): errs.append("audit missing")
print("round127 091 Purist recursion gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",h[:12],"zip",z.stat().st_size)
for e2 in errs[:60]: print("ERR",e2)
sys.exit(1 if errs else 0)
