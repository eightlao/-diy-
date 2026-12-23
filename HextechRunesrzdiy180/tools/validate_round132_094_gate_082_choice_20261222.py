#!/usr/bin/env python3
"""2026-12-22 round132: 尖端发明家 094 Hextech/锻造器计数门禁 + 苦无手里剑锁镰入池/跨阈值触发；棱光残块 082 两轮二选一."""
import pathlib,hashlib,json,zipfile,sys,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
t=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
# 094 block
i=t.index("public sealed partial class RzdiyHex094Rune"); j=t.index("/// <summary>每当你有卡牌被删除时",i); b=t[i:j]
for n in ["private static bool IsCounterRelicCandidate(RelicModel relic)","relic.ShowCounter || relic is Kunai or Shuriken or Kusarigama",".Where(static relic => IsCounterRelicCandidate(relic))","if (relic is HextechRelicBase || HextechRunesApi.IsHextechRelic(relic))","TryTriggerCounterThresholdEffectAsync(PlayerChoiceContext choiceContext, RelicModel relic, string propertyName, int before, int threshold)","PowerCmd.Apply<DexterityPower>(choiceContext, kunai.Owner.Creature, kunai.DynamicVars.Dexterity.BaseValue, kunai.Owner.Creature, null)","PowerCmd.Apply<StrengthPower>(choiceContext, shuriken.Owner.Creature, shuriken.DynamicVars.Strength.BaseValue, shuriken.Owner.Creature, null)","kusarigama.Owner.RunState.Rng.CombatTargets.NextItem(","CreatureCmd.Damage(choiceContext, target, kusarigama.DynamicVars.Damage, kusarigama.Owner.Creature)","relic is Kunai or Shuriken or Kusarigama","int after = before + CounterBonus;","WriteIntCounter(relic, propertyName, after % threshold);","&& await TryTriggerCounterThresholdEffectAsync(choiceContext, relic, clampProperty, clampBefore, clampThreshold)","threshold crossing effect triggered"]:
 if n not in b: errs.append("094 missing "+n)
ig=b.index("if (relic is HextechRelicBase"); ib=b.index("relicChanged |= BumpCounterState(relic, CounterBonus) > 0;")
if ig>ib: errs.append("HextechRelicBase gate must precede BumpCounterState")
if "case Kunai kunai:" not in b or 'case Shuriken shuriken:' not in b or "case Kusarigama kusarigama:" not in b: errs.append("clamp cases for kunai family missing")
if b.count("WriteIntCounter(relic, clampProperty, clampThreshold - 1);")<1: errs.append("generic threshold-1 clamp lost")
# 082 block
i=t.index("public sealed partial class RzdiyHex082Rune"); j=t.index("public sealed partial class RzdiyHex083Rune",i); b82=t[i:j]
for n in ["for (int round = 0; round < 2; round++)","GetOtherCharacterExclusiveTypes(Owner, HextechRarityTier.Gold)","Math.Min(2, candidates.Count)","HextechStableRandom.PickDistinct(","\"rzdiy-hex082-options\"","HextechRunesApi.SelectRelicOption(Owner, options, \"rzdiy-hex082-selection-\" + round)","RelicCmd.Obtain(toObtain, Owner)"]:
 if n not in b82: errs.append("082 missing "+n)
if "ObtainRandomRunes(Owner, candidates, 2, \"rzdiy-hex082\")" in b82: errs.append("082 old random-2 remains")
# locale/workbook
newdesc="你现在可以获得其他角色的专属海克斯。进行两次同品级其他角色专属的海克斯二选一。"
locdir=SRC/"assets/localization"; locs={d.name:json.loads((d/"relics.json").read_text(encoding="utf-8")) for d in locdir.iterdir() if d.is_dir()}
if len(locs)!=11: errs.append("locale count")
for name,jj in locs.items():
 if jj.get("RZDIY_HEX082_RUNE.description")!=newdesc: errs.append(name+" 082 desc mismatch")
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); s=wb["新增海克斯"]; ic=wb["图标与描述"]; rec=wb["改动记录"]; sp=wb["填写规范（必做前置）"]
if str(s.cell(114,8).value or "")!=newdesc: errs.append("H114 != newdesc")
if "进行两次同品级其他角色专属的海克斯二选一" not in str(s.cell(114,5).value or ""): errs.append("E114 missing user text")
blk=[str(ic.cell(r,2).value or "") for r in range(1,ic.max_row+1) if "棱光残块" in str(ic.cell(r,2).value or "").split("\n")[0]]
if not blk or "游戏内描述："+newdesc not in blk[0]: errs.append("块116 desc mismatch")
allrec="\n".join(str(rec.cell(r,c).value or '') for r in range(1,rec.max_row+1) for c in range(1,rec.max_column+1)); allspec="\n".join(str(sp.cell(r,c).value or '') for r in range(1,sp.max_row+1) for c in range(1,sp.max_column+1))
for tag in ["round132","HextechRelicBase","Kunai","SelectRelicOption"]:
 if tag not in allrec: errs.append("record missing "+tag)
if "一百二十二" not in allspec: errs.append("spec 122 missing")
# artifacts
h=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"); pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if h!="240b670be79aa4133a3642985929caf5c61b2631bab6b31e7a86564eb1af4d44": errs.append("DLL hash")
if (W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll").stat().st_size!=577024: errs.append("DLL size")
if ph!="977b41231119407303429ecd7d01c2937bc4dba5dbe8799cbedbd95184f016e3": errs.append("PCK hash")
if pck.stat().st_size!=7786108: errs.append("PCK size")
pb=pck.read_bytes()
if "进行两次同品级其他角色专属的海克斯二选一".encode() not in pb: errs.append("PCK missing 082 new text")
if "立即随机获得[blue]2[/blue]".encode() in pb: errs.append("PCK old 082 text remains")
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
if not (W/"out"/"round132_094_gate_082_choice_20261222.md").exists(): errs.append("audit missing")
# arithmetic expectation: +2 crossing 3 -> trigger + write remainder
for before in range(3):
 after=before+2; crosses=(before%3)+2>=3; assert crosses == (after//3>0)
 assert after%3 == (0 if before==1 else 1 if before==2 else 2)
print("round132 094 gate + 082 two-choice gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",h[:12],"pck",ph[:12],"zip",z.stat().st_size)
for e2 in errs[:60]: print("ERR",e2)
sys.exit(1 if errs else 0)
