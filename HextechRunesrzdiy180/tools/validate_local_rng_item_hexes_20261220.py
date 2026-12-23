#!/usr/bin/env python3
"""Local RNG / sudden item-gain hexes multiplayer sync audit gate (2026-12-20)."""
import pathlib,re,sys
ROOT=pathlib.Path(__file__).resolve().parent
SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"
errs=[]
b93=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_093_115.cs").read_text(encoding="utf-8")
b24=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_024_046.cs").read_text(encoding="utf-8")
b116=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_116_136.cs").read_text(encoding="utf-8")
# 112: no local PlayerRng potion generation; stable weighted pick.
if "PotionFactory.CreateRandomPotionsOutOfCombat" in b93: errs.append("112 still uses CreateRandomPotionsOutOfCombat")
for n in ["rdiy-112-potion-rarity","rdiy-112-potion","PotionRarity.Rare","PotionRarity.Uncommon","PotionRarity.Common","PickStableOutOfCombatPotion"]:
    if n not in b93: errs.append("112 stable potion pick missing "+n)
# 029: no shared CombatCardGeneration rng NextItem
if "var rng = owner.RunState.Rng.CombatCardGeneration" in b24: errs.append("029 still uses shared rng")
if "rng.NextItem(candidates)" in b24: errs.append("029 still uses rng.NextItem")
for n in ["rdiy-029-bundle","bundle.CurrentPlayIndex","PickDistinct"]:
    if n not in b24: errs.append("029 stable card pick missing "+n)
# 123 再来一杯 already stable: chance + potion pick use PlayerKey and saved ordinal
for n in ["rzdiy-123-potion","rzdiy-123-roll","PotionChancePercent = 50","SavedRzdiy123PotionUses"]:
    if n not in b116: errs.append("123 audit missing "+n)
# 132 stable soul upgrade
for n in ["rzdiy-132-soul","SavedRzdiy132SoulRolls"]:
    if n not in b116: errs.append("132 audit missing "+n)
# no local random constructs across source (ignoring comments not needed for random tokens)
for p in (SRC/"src").rglob("*.cs"):
    t=p.read_text(encoding="utf-8")
    for tok in ["new Random(", "Random.Shared", "Guid.NewGuid", "DateTime.Now"]:
        if tok in t: errs.append(f"{p.name}: local random token {tok}")
# Blitz-only SetRng path is exempt: Blitz is explicitly unsupported by mod.
print("local-rng item hexes gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
