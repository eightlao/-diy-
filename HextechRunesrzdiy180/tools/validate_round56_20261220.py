#!/usr/bin/env python3
"""2026-12-20 Round: 安东尼的怨恨批次删牌 / 原初回归按角色文本 / 单人联机海克斯过滤 / 升级文本+footer / 无限文本."""
import json, pathlib, sys
ROOT=pathlib.Path(__file__).resolve().parent
SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"
errs=[]
b=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
for n in ["_pendingRemovalBatch","_promptingExtraRemoval","BatchRemovalSelectionPatch","nameof(CardSelectCmd.FromDeckForRemoval)"]: 
    if n not in b: errs.append("096 batch fix missing "+n)
for n in ["RZDIY_HEX075_RUNE.description_ironclad","RZDIY_HEX075_RUNE.description_silent","RZDIY_HEX075_RUNE.description_defect","PerCharacterDescriptionPatch","GetCharacterDescriptionKey"]:
    if n not in b: errs.append("075 missing "+n)
for n in ["MultiplayerOnlyTypes","IsMultiplayerOnlyType","!HextechRelicBase.IsNetworkMultiplayerRun() && IsMultiplayerOnlyType(runeType)"]:
    if n not in b: errs.append("cross-character MP filter missing "+n)
# Important MP-only types must be listed.
for n in ["InfectedPrismRune","HarmonicResonanceRune","DivineResonanceRune","EternalEchoRune","FlexibilityRune","LargesseUpgradeRune","OutrageUpgradeRune","RzdiyHex002Rune","RzdiyHex047Rune","RzdiyHex127Rune","RzdiyHex133Rune"]:
    if "typeof("+n+")" not in b: errs.append("missing MP-only type "+n)
# 18:55: text strict alignment — upgrade footer removed (no extra body text beyond H).
if "RzdiyUpgradeSelectionFooterPatch" in b or "hextechUpgradeRune.selectionFooter" in b: errs.append("extra upgrade footer still present")
# text expectations (all locales)
new149="所有消耗[gold]箭矢[/gold]的牌不再需要[gold]箭矢[/gold]。射出时，你手中每有一根[gold]箭矢[/gold]，额外造成一次伤害。"
new143="你的[gold]刀刃陷阱[/gold]能耗减[blue]1[/blue]点，每当你打出[blue]3[/blue]张[gold]小刀[/gold]，无论何处，将[gold]刀刃陷阱[/gold]置入你的手牌。"
new5={"RZDIY_HEX022_RUNE.description":"你的[gold]欺凌[/gold]会额外给予目标敌人造成伤害值一半的[gold]易伤[/gold]层数。","RZDIY_HEX029_RUNE.description":"你的[gold]新生之喜[/gold]可以额外随机生成[gold]先古卡[/gold]。","RZDIY_HEX090_RUNE.description":"你的[gold]启动流程[/gold]额外会使你抽[blue]4[/blue]张牌，获得[blue]3[/blue]点能量，恢复[blue]2[/blue]点生命，获得[blue]1[/blue]点[gold]集中[/gold]。","THRASH_UPGRADE_RUNE.description":"你的[gold]痛殴[/gold]打出后将会回到抽牌堆最顶端。"}
allloc=list((SRC/"assets/localization").iterdir())
for loc in allloc:
    if not loc.is_dir(): continue
    r=json.loads((loc/"relics.json").read_text(encoding="utf-8"))
    if r.get("RZDIY_HEX149_RUNE.description")!=new149: errs.append(f"{loc.name}: 149 new text")
    if r.get("RZDIY_HEX143_RUNE.description")!=new143: errs.append(f"{loc.name}: 143 text")
    for k,v in new5.items():
        if r.get(k)!=v: errs.append(f"{loc.name}: {k} not E-aligned")
    if "拾起时" in r.get("RZDIY_HEX143_RUNE.description",""): errs.append(f"{loc.name}: 143 stale pickup phrase")
    for k in ["RZDIY_HEX075_RUNE.description_ironclad","RZDIY_HEX075_RUNE.description_silent","RZDIY_HEX075_RUNE.description_defect"]:
        if not r.get(k): errs.append(f"{loc.name}: missing {k}")
    if r.get("RZDIY_HEX075_RUNE.description_ironclad")==r.get("RZDIY_HEX075_RUNE.description_silent"): errs.append(f"{loc.name}: 075 descriptions not distinct")
# 143 effect contract still as E
b143=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_116_136.cs").read_text(encoding="utf-8")
for n in ["AfterObtained","AddCardCopiesToDeckOrHand<KnifeTrap>(1)","ShivsPerTrap = 3","TryModifyEnergyCostInCombat","IsShivLike","PileType.Hand"]:
    if n not in b143: errs.append("143 contract mismatch: "+n)
print("round56 gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
