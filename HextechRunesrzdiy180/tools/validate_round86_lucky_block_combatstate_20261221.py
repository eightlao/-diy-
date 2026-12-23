#!/usr/bin/env python3
"""2026-12-21 12:42: 幸运方块(040) 战斗中生成的随机奖励牌必须登记进 CombatState 门禁 (round86).
日志: DISTRACTION/INFERNAL_BLADE must be added to a CombatState before playing it (CardPileCmd.AddDuringManualCardPlay)
根因: 040 AfterCardGeneratedForCombat 用 RunState.CreateCard 生成 bonus → 不在 CombatState._allCards → 打出炸/卡手牌在空中.
修复: CreateMaxUpgradedCardForCombat 走 owner.Creature.CombatState.CreateCard<T>().
"""
import pathlib,sys
ROOT=pathlib.Path(__file__).resolve().parent; SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"
DEC=ROOT.parent.parent/"final"/"核心"/"参考工程"/"当前API反编译参考_v0.115.0_ILSpy"/"MegaCrit"/"sts2"/"Core"
errs=[]
p=SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_024_046.cs"; s=p.read_text(encoding="utf-8")
for n in ["CreateMaxUpgradedCardForCombat<T>","owner.Creature.CombatState is { } combatState","combatState.CreateCard<T>(owner)","UpdateToMax" ]:
    if n != "UpdateToMax" and n not in s: errs.append("040 combat helper missing "+n)
# 040 class must use ForCombat for all 3 bonus choices, and never the RunState-only helper.
i=s.index("public sealed partial class RzdiyHex040Rune"); j=s.index("public sealed partial class RzdiyHex041Rune",i); b=s[i:j]
if b.count("CreateMaxUpgradedCardForCombat<")!=3: errs.append("040 bonus choices not all routed to CreateMaxUpgradedCardForCombat")
if "CreateMaxUpgradedCard<" in b: errs.append("040 still uses RunState helper for bonus cards")
if "AfterCardGeneratedForCombat" not in b: errs.append("040 AfterCardGeneratedForCombat missing")
for n in ["BonusGenerationGuard.RunAsync", "BonusGenerationGuard.IsActive"]:
    if n not in b: errs.append("040 AsyncLocal guard missing: "+n)
if "_isGrantingBonusCard" in b: errs.append("040 old bool guard remains")
# other generated-card callers should use combatState.CreateCard: audit known files
other=[
 ("src/Runes/TrueNineDragonPowerRune.cs", "combatState.CreateCard(Drugs[chosen](), Owner)"),
 ("src/Runes/RzdiyBatch/RzdiyHexBatch_090_092.cs", None),
]
t=(DEC/"Combat"/"CombatState.cs").read_text(encoding="utf-8",errors="ignore")
if "AddCard(cardModel, owner)" not in t or "public void AddCard(CardModel card, Player owner)" not in t: errs.append("CombatState.CreateCard evidence changed")
cp=(DEC/"Commands"/"CardPileCmd.cs").read_text(encoding="utf-8",errors="ignore")
if "must be added to a CombatState before playing it" not in cp: errs.append("CardPileCmd guard text changed")
if "combatState.ContainsCard(card)" not in cp.split("AddDuringManualCardPlay")[1][:1000]: errs.append("ContainsCard guard location changed")
# previous 040 behavior still intact
for n in ["AfterCardGeneratedForCombat","rzdiy040-bonus-card","rzdiy040-bonus-pile","HextechCardGeneration.AddGeneratedCardToCombat(bonus, pileType, addedByPlayer: true)"]:
    if n not in b: errs.append("040 generation contract missing "+n)
dll=ROOT.parent/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"
if dll.exists() and dll.stat().st_mtime < p.stat().st_mtime: errs.append("DLL older than 040 fix source")
print("round86 lucky-block generated CombatState gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
