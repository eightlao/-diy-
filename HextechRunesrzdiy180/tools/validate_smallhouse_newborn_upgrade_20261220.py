#!/usr/bin/env python3
"""2026-12-20 小屋子文本 + 升级:新生之喜无色/先古混合池 门禁."""
import json, pathlib, sys
ROOT=pathlib.Path(__file__).resolve().parent
SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"
errs=[]
new029="你的[gold]新生之喜[/gold]可以额外随机生成[gold]先古卡[/gold]。"
new112="拾起时，获得[blue]1[/blue]瓶药水，获得[blue]50[/blue]金币，最大生命值提高[blue]5[/blue]点，获得[blue]1[/blue]次卡牌奖励，随机升级[blue]1[/blue]张牌。"
for loc in (SRC/"assets/localization").iterdir():
    if not loc.is_dir(): continue
    j=json.loads((loc/"relics.json").read_text(encoding="utf-8"))
    if j.get("RZDIY_HEX029_RUNE.description")!=new029: errs.append(f"{loc.name}: 029 description not synced")
    if j.get("RZDIY_HEX112_RUNE.description")!=new112: errs.append(f"{loc.name}: 112 description not synced")
s=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_024_046.cs").read_text(encoding="utf-8")
i=s.index("public sealed partial class RzdiyHex029Rune")
part=s[i:s.index("public sealed partial class RzdiyHex030Rune",i)]
for needle in ["[HarmonyPrefix]","BuildCombinedGenerationPool","ModelDb.CardPool<ColorlessCardPool>()","CardFactory.FilterForCombat","IsAllowedInRun(owner.RunState)","Rarity == CardRarity.Ancient","CanBeGeneratedInCombat","HextechStableRandom.PickDistinct","rdiy-029-bundle","bundle.CurrentPlayIndex.ToString()","return false;","GenerateFromCombinedPoolAsync"]:
    if needle not in part: errs.append("029 mixed-pool effect missing "+needle)
if "[HarmonyPostfix]" in part: errs.append("029 still additive postfix")
if "AddAncientCardsAsync" in part: errs.append("029 still additive helper")
if "await original;" in part: errs.append("029 still awaits original generation")
if "原版数量 + 同数量" in s: errs.append("029 stale additive comment")
if "可以额外随机生成先古卡" not in s: errs.append("029 text/summary not preserved")
if "你的新生之喜可以随机生成先古卡" in s: errs.append("029 stale class summary")
s2=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_093_115.cs").read_text(encoding="utf-8")
for needle in ["PickStableOutOfCombatPotion","rdiy-112-potion-rarity","rdiy-112-potion"]:
    if needle not in s2: errs.append("112 stable pick missing "+needle)
print("smallhouse text + newborn-upgrade mixed-pool gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
