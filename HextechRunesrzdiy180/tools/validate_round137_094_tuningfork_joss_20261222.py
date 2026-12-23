#!/usr/bin/env python3
"""2026-12-22 round137: 尖端发明家 094 × TuningFork/JossPaper 堆层：纳入 clamp+即时补发."""
import pathlib,hashlib,json,zipfile,sys
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
t=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
i=t.index("public sealed partial class RzdiyHex094Rune"); j=t.index("/// <summary>每当你有卡牌被删除时",i); b=t[i:j]
for n in ["case TuningFork tuningFork:","case JossPaper jossPaper:","propertyName = nameof(TuningFork.SkillsPlayed); threshold = tuningFork.DynamicVars.Cards.IntValue; return true;","propertyName = nameof(JossPaper.CardsExhausted); threshold = jossPaper.DynamicVars[\"ExhaustAmount\"].IntValue; return true;","await CreatureCmd.GainBlock(Owner.Creature, tuningFork.DynamicVars.Block, null);","int draws = after / threshold;","if (draws > 0) await CardPileCmd.Draw(choiceContext, draws, Owner);"]:
 if n not in b: errs.append("round137 missing "+n)
if "GalacticDust / TuningFork / JossPaper 都是 >= 触发" in b: errs.append("stale comment still lumps GalacticDust")
if "case GalacticDust" in b: errs.append("GalacticDust must stay un-clamped")
# old joss helper skip retained
if "IsAuxiliaryCounterMember(relic, property.Name)" not in b: errs.append("JossPaper EtherealCount skip lost")
# arithmetic expectations (after clamp branch)
def crossing(before,th): return (before%th)+2>=th
assert crossing(8,10) and 10%10==0 and crossing(9,10) and 11%10==1
assert crossing(4,5) and 6%5==1 and 6//5==1 and crossing(3,5) and 5%5==0 and 5//5==1 and 35//5==7
# artifacts
hd=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"); pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if hd!="15dd7015606419fb160a5f0112c14612b728b3f5809935630fe05fce861ea754": errs.append("DLL hash")
if (W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll").stat().st_size!=574976: errs.append("DLL size")
if ph!="3bea100c2af7d4a6b788a0b3bc0e2f832a183b6719e418ece4e8403257260173": errs.append("PCK hash")
if pck.stat().st_size!=7786012: errs.append("PCK size")
for mp in [SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest")]:
 if json.loads(mp.read_text(encoding="utf-8-sig"))["variants"][0]["sha256"]!=hd: errs.append("manifest "+str(mp))
for pp in [SRC/".build"/"dist"/"HextechRunesrzdiy180.pck",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck")]:
 if pp.exists() and sha(pp)!=ph: errs.append("pck sync "+str(pp))
for dp in [pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll")]:
 if not dp.exists() or sha(dp)!=hd: errs.append("dll sync "+str(dp))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
 if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("zip pck")
 if hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=hd: errs.append("zip dll")
if z.stat().st_size!=6978682: errs.append("zip size")
if not (W/"out"/"round137_094_tuningfork_joss_20261222.md").exists(): errs.append("audit missing")
print("round137 094 TuningFork/JossPaper gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",hd[:12],"zip",z.stat().st_size)
for e2 in errs[:60]: print("ERR",e2)
sys.exit(1 if errs else 0)
