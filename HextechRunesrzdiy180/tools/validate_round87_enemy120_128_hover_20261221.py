#!/usr/bin/env python3
"""2026-12-21 13:06: round87 — 敌方120/128 新效果+文本 + hover 过滤程序集判定修复."""
import json,pathlib,sys
ROOT=pathlib.Path(__file__).resolve().parent; SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"
errs=[]
# --- hover filter: must compare to our own assembly (not base HextechRunes.ModEntry)
hp=(SRC/"src/Hooks/PackEnemyHexPowerHoverFix.cs").read_text(encoding="utf-8")
if "private static readonly Assembly ExpansionAssembly = typeof(PackEnemyHexPowerHoverFix).Assembly;" not in hp: errs.append("ExpansionAssembly field missing")
if "typeof(ModEntry).Assembly" in hp: errs.append("old ambiguous ModEntry assembly comparison remains")
if hp.count("ExpansionAssembly")<3: errs.append("ExpansionAssembly not used by both filters")
# --- 120: enemy-side effect: all enemies gain block and TheGambitPower on enemy turn start; player card grant removed
ep=(SRC/"src/EnemyHexes/RzdiyBatchEnemyHexes.cs").read_text(encoding="utf-8")
if "RzdiyHex120Activation" in ep: errs.append("old 120 player-card activation remains")
i=ep.index("public sealed class RzdiyHex120EnemyPower"); j=ep.index("public sealed class RzdiyHex121EnemyPower",i); b=ep[i:j]
for n in ["AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)","side != CombatSide.Enemy","combatState.Enemies.Where(static enemy => enemy.IsAlive)","CreatureCmd.GainBlock(enemy, Amount, ValueProp.Unpowered, null)","enemy.GetPower<TheGambitPower>() == null","PowerCmd.Apply<TheGambitPower>(choiceContext, enemy, 1m, Owner, null)"]:
    if n not in b: errs.append("120 new enemy effect missing: "+n)
if "AfterPlayerTurnStart" in b: errs.append("120 still has old player-turn block")
if "CreateCard<TheGambit>" in ep: errs.append("120 still creates TheGambit card")
# --- 128: actually grant vanilla CrueltyPower 50 to all enemies via placeholder AfterApplied; dedup legacy patch
i=ep.index("public sealed class RzdiyHex128EnemyPower"); j=ep.index("// 140 强力护盾",i); b=ep[i:j]
for n in ["AfterApplied(Creature? applier, CardModel? cardSource)","enemy.GetPower<CrueltyPower>() == null","PowerCmd.Apply<CrueltyPower>(choiceContext, enemy, Amount, Owner, null)","dealer.GetPower<CrueltyPower>() != null"]:
    if n not in b: errs.append("128 new Cruelty effect missing: "+n)
if b.index("dealer.GetPower<CrueltyPower>() != null") > b.index("__result += (decimal)cruelty.Amount / 100m"): errs.append("128 legacy patch dedup check must be before add")
# --- new text all 11 locales for 120
newtxt="回合开始时，所有敌人获得[blue]25/45/120[/blue]点[gold]格挡[/gold]，并获得[gold]孤注一掷[/gold]效果。"
for d in (SRC/"assets/localization").iterdir():
    if not d.is_dir(): continue
    r=json.loads((d/"relics.json").read_text(encoding="utf-8")); p=json.loads((d/"powers.json").read_text(encoding="utf-8"))
    for k,v in [("RZDIY_HEX120_RUNE.description",r),("rzdiyHex119Rune.enemyDescription",r),("RZDIY_HEX120_ENEMY_POWER.description",p)]:
        if v.get(k)!=newtxt: errs.append(d.name+" 120 text not synced "+k)
    if "你获得一张[gold]孤注一掷" in (d/"relics.json").read_text(encoding="utf-8"): errs.append(d.name+" old 120 text remains")
# 128 text still exactly H (new effect also documented)
want128="所有敌人获得[blue]50[/blue]层[gold]残酷[/gold]。"
for d in (SRC/"assets/localization").iterdir():
    if d.is_dir():
        r=json.loads((d/"relics.json").read_text(encoding="utf-8")); p=json.loads((d/"powers.json").read_text(encoding="utf-8"))
        if r.get("RZDIY_HEX128_RUNE.description")!=want128 or r.get("rzdiyHex127Rune.enemyDescription")!=want128 or p.get("RZDIY_HEX128_ENEMY_POWER.description")!=want128: errs.append(d.name+" 128 text mismatch")
# --- Bombardier: user 13:08 workbook edit 75/50/25 -> 50/25/15 (enemy threshold)
cat=(SRC/"src/Content/ExpansionCatalog.cs").read_text(encoding="utf-8")
if "typeof(BombardierEnemyPower), HextechRarityTier.Gold, 50, 25, 15" not in cat: errs.append("Bombardier registry thresholds not 50/25/15")
newb="敌人每损失[blue]50%[/blue]/[blue]25%[/blue]/[blue]15%[/blue]生命值，召唤[blue]1[/blue]个气态炸弹；场上最多同时存在[blue]1[/blue]个气态炸弹。"
for d in (SRC/"assets/localization").iterdir():
    if d.is_dir():
        r=json.loads((d/"relics.json").read_text(encoding="utf-8"))
        if r.get("bombardierRune.enemyDescription")!=newb: errs.append(d.name+" bombardier text not 50/25/15")
# compile freshness
dll=ROOT.parent/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"
if dll.exists() and dll.stat().st_mtime < (SRC/"src/EnemyHexes/RzdiyBatchEnemyHexes.cs").stat().st_mtime: errs.append("DLL older than enemy hex source")
print("round87 enemy120/128 effects + hover assembly gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:40]: print("ERR",e)
sys.exit(1 if errs else 0)
