#!/usr/bin/env python3
"""2026-12-22 round133: 尖端发明家 094 阈值触发通用化——除 PaelsWing 状态位外全部即时触发原版效果."""
import pathlib,hashlib,json,zipfile,sys
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
t=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
i=t.index("public sealed partial class RzdiyHex094Rune"); j=t.index("/// <summary>每当你有卡牌被删除时",i); b=t[i:j]
for n in ["TryTriggerCounterThresholdEffectAsync(PlayerChoiceContext choiceContext, RelicModel relic, string propertyName, int before, int threshold)","&& await TryTriggerCounterThresholdEffectAsync(choiceContext, relic, clampProperty, clampBefore, clampThreshold))","relic is PaelsWing or BrilliantScarf or LastingCandy","int armed = clampBefore + CounterBonus;","if (armed % 2 == 0) armed++;","WriteIntCounter(relic, clampProperty, armed);","lastingCandyArmed = true;","threshold crossing effect triggered"]:
 if n not in b: errs.append("094 missing "+n)
if "TriggerKunaiFamilyCounterAsync" in b: errs.append("old Kunai-only helper still present")
if b.count("WriteIntCounter(relic, clampProperty, clampThreshold - 1);")!=1: errs.append("threshold-1 write count != 1")
hstart=b.index("TryTriggerCounterThresholdEffectAsync("); hend=b.index("private static bool TryGetCounterClamp",hstart); h=b[hstart:hend]
for n in ["case Nunchaku nunchaku:","case IronClub:","case Metronome metronome:","case HappyFlower flower:","case FakeHappyFlower fakeFlower:","case Pendulum pendulum:","case PollinousCore core:","case FishingRod fishingRod:","case ToyBox toyBox:","case SwordOfStone sword:","case Kunai kunai:","case Shuriken shuriken:","case OrnamentalFan fan:","case Kusarigama kusarigama:","case LetterOpener opener:","default:"]:
 if n not in h: errs.append("dispatch missing "+n)
for n in ["PlayerCmd.GainEnergy(nunchaku.DynamicVars.Energy.BaseValue, Owner)","PlayerCmd.GainEnergy(flower.DynamicVars.Energy.BaseValue, Owner)","PlayerCmd.GainEnergy(fakeFlower.DynamicVars.Energy.BaseValue, Owner)","CardPileCmd.Draw(choiceContext, 1m, Owner)","CardPileCmd.Draw(choiceContext, pendulum.DynamicVars.Cards.BaseValue, Owner)","CardPileCmd.Draw(choiceContext, core.DynamicVars.Cards.BaseValue, Owner)","Owner.PlayerRng.NonCombatGeneration.NextItem(items)","CardCmd.Upgrade(card)","RelicCmd.Melt(wax)","after >= cap ? cap : after","RelicCmd.Replace(sword, ModelDb.Relic<SwordOfJade>().ToMutable())","PowerCmd.Apply<DexterityPower>(choiceContext, kunai.Owner.Creature, kunai.DynamicVars.Dexterity.BaseValue, kunai.Owner.Creature, null)","PowerCmd.Apply<StrengthPower>(choiceContext, shuriken.Owner.Creature, shuriken.DynamicVars.Strength.BaseValue, shuriken.Owner.Creature, null)","CreatureCmd.GainBlock(Owner.Creature, fan.DynamicVars.Block, null)","CreatureCmd.Damage(choiceContext, Owner.Creature.CombatState.HittableEnemies, opener.DynamicVars.Damage, Owner.Creature)","CreatureCmd.Damage(choiceContext, Owner.Creature.CombatState.HittableEnemies, metronome.DynamicVars.Damage, Owner.Creature)"]:
 if n not in h: errs.append("dispatch effect missing "+n)
# 3 state types; PaelsWing keeps threshold-1 and BrilliantScarf state 5; LastingCandy arms odd
if b.count("WriteIntCounter(relic, clampProperty, clampThreshold - 1);")!=1: errs.append("state branch threshold-1 count wrong")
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
if not (W/"out"/"round133_094_all_threshold_triggers_20261222.md").exists(): errs.append("audit missing")
print("round133 094 all-threshold-trigger gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",hd[:12],"zip",z.stat().st_size)
for e2 in errs[:60]: print("ERR",e2)
sys.exit(1 if errs else 0)
