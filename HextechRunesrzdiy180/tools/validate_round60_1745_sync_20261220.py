#!/usr/bin/env python3
"""2026-12-20 17:45 batch: 注能 text, Calamity/Experiment/PenNib/BestTeammate numbers, 寰宇之王 021 + icon + flavor."""
import json, pathlib, sys
ROOT=pathlib.Path(__file__).resolve().parent
SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"
errs=[]
locdirs=[d for d in (SRC/"assets/localization").iterdir() if d.is_dir()]
locs={d.name:json.loads((d/"relics.json").read_text(encoding="utf-8")) for d in locdirs}
z=locs.get("zhs",{})
zh_checks={
 "IMBUED_TRIO_RUNE.description":"拾起时，从[gold]牌组[/gold]中选择[blue]3[/blue]张牌，为其[gold]附魔[/gold]：注能。",
 "CALAMITY_MAGE_RUNE.description":"每当敌人失去生命时，己方全体队友获得等量的[gold]召唤[/gold]。在你的回合结束时，奥斯提失去其当前最大生命值[blue]70%[/blue]的生命值。",
 "EXPERIMENT_SUBJECT_RUNE.description":"每经过[blue]5[/blue]个房间，获得[blue]1[/blue]个蜥蜴尾巴。每当你触发蜥蜴尾巴时，获得[blue]3[/blue]点[gold]力量[/gold]，最大生命值提升[blue]25%[/blue]。",
 "RZDIY_HEX003_RUNE.description":"每当你获得[gold]格挡[/gold]时，给予所有人[blue]1[/blue]点临时[gold]敏捷[/gold]和[blue]1[/blue]点临时[gold]荆棘[/gold]。",
 "RZDIY_HEX020_RUNE.flavor":"娃娃替你挨咒，你替它攥紧拳头。",
 "RZDIY_HEX021_RUNE.title":"寰宇之王",
 "RZDIY_HEX021_RUNE.description":"你的职业牌可以变成其他职业的牌。回合结束时，变化你的所有[gold]手牌[/gold]并升级，然后将其全部打出。",
 "RZDIY_HEX021_RUNE.flavor":"王座之上，万界之牌皆听调遣。",
 "RZDIY_HEX148_RUNE.description":"拾起时，获得一个[gold]钢笔尖[/gold]。你的[gold]钢笔尖[/gold]触发频率改为每[blue]2[/blue]次攻击后，下一次攻击伤害翻倍。",
 "RZDIY_HEX148_RUNE.flavor":"两笔落定，下一笔直取性命。",
}
for k,v in zh_checks.items():
    if z.get(k)!=v: errs.append("zhs mismatch "+k)
for name,j in locs.items():
    for k in ["RZDIY_HEX003_RUNE.description","RZDIY_HEX020_RUNE.flavor","RZDIY_HEX021_RUNE.title","RZDIY_HEX021_RUNE.description","RZDIY_HEX021_RUNE.flavor","RZDIY_HEX148_RUNE.description","RZDIY_HEX148_RUNE.flavor"]:
        if j.get(k)!=zh_checks[k]: errs.append(f"{name} not synced {k}")
    if "[blue]25%[/blue]" not in j.get("EXPERIMENT_SUBJECT_RUNE.description",""): errs.append(name+" experiment 25% missing")
    if "[blue]20%[/blue]" in j.get("EXPERIMENT_SUBJECT_RUNE.description",""): errs.append(name+" experiment 20% stale")
    if "[blue]70%[/blue]" not in j.get("CALAMITY_MAGE_RUNE.description",""): errs.append(name+" calamity 70% missing")
# source numeric/timing changes
p=(SRC/"src/Runes/CalamityMageRune.cs").read_text(encoding="utf-8")
for n in ['new DynamicVar("OstyHpLossPercent", 70m)',"BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)"]:
    if n not in p: errs.append("calamity code missing "+n)
if "AfterPlayerTurnStart" in p: errs.append("calamity still start-turn hook")
p=(SRC/"src/Runes/ExperimentSubjectRune.cs").read_text(encoding="utf-8")
if 'new DynamicVar("MaxHpPercent", 25m)' not in p or '20m' in p: errs.append("experiment code not 25m")
p=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_116_136.cs").read_text(encoding="utf-8")
for n in ["attacksPlayed >= 2 && attacksPlayed < 9","PenNibTwoAttackPatch"]:
    if n not in p: errs.append("pennib 2 missing "+n)
if "PenNibThreeAttackPatch" in p: errs.append("pennib old class remains")
i=p.index("public sealed partial class RzdiyHex148Rune"); j=p.index("public sealed partial class RzdiyHex149Rune",i); part=p[i:j]
if '3 次' in part or '每3次' in part: errs.append("pennib stale comment")
p=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_001_023.cs").read_text(encoding="utf-8")
i=p.index("public sealed partial class RzdiyHex003Rune"); j=p.index("public sealed partial class RzdiyHex004Rune",i); b=p[i:j]
if "OtherAlivePlayers(Owner)" in b: errs.append("003 still other-only")
if "targets" not in b or "PowerCmd.Apply<RzdiyHex003TemporaryDexterityPower>(target.Creature, 1m" not in b: errs.append("003 all-player dex 1 missing")
if "PowerCmd.Apply<RzdiyHex003TemporaryDexterityPower>(target.Creature, 2m" in b: errs.append("003 dex 2 stale")
i=p.index("public sealed partial class RzdiyHex021Rune"); j=p.index("public sealed partial class RzdiyHex022Rune",i); b=p[i:j]
for n in ["IsRegentPlayer(player)","BeforeTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)","GetTransformationOptionsForEndTurn","ModelDb.AllCharacters","CardCmd.Transform(transformations, null)","CardCmd.Upgrade(card, CardPreviewStyle.None)","CardCmd.AutoPlay(choiceContext, card, target)"]:
    if n not in b: errs.append("021 missing "+n)
if "OtherClassTransformationPoolPatch" in p or "HarmonyPatch(typeof(CardFactory)" in p: errs.append("021 leaked global transform patch")
if "BeforeCombatStart" in b: errs.append("021 still old voodoo effect")
p=(SRC/"src/Content/RzdiyBatchCatalog.cs").read_text(encoding="utf-8")
if "(typeof(RzdiyHex021Rune), HextechRarityTier.Prismatic)" not in p: errs.append("021 not Prismatic")
if "[typeof(RzdiyHex021Rune)] = PlayerRuneCharacterPool.Regent" not in p: errs.append("021 not Regent pool")
# icon assignment + actual icon bytes equal source historical icon if present
try:
    ia=json.loads((SRC/"tools/icon_assignment_20261219.json").read_text(encoding="utf-8"))
    if ia.get("52")!="unsealedThroneRune.png": errs.append("icon assignment not unsealedThrone")
    hist=ROOT.parent/"repo"/"HextechRunes"/"assets/images/relics/unsealedThroneRune.png"
    icon=SRC/"assets/images/relics/rzdiyHex021Rune.png"
    if hist.exists() and hist.read_bytes()!=icon.read_bytes(): errs.append("021 icon bytes != unsealedThrone")
except Exception as ex: errs.append("icon audit "+str(ex))
print("1745 batch gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:40]: print("ERR",e)
sys.exit(1 if errs else 0)
