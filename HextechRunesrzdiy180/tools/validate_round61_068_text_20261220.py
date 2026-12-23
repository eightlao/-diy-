#!/usr/bin/env python3
"""2026-12-20 18:00 创造与匕首：新术语 毒体系/辉星体系 文本同步门禁."""
import json, pathlib, sys
ROOT=pathlib.Path(__file__).resolve().parent
SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"
new="若你为猎人：移除你的毒体系，你可以获得储君的无色流牌和海克斯。\n若你为储君：移除你的辉星体系，你可以获得猎人的小刀流牌和海克斯。"
errs=[]
for d in (SRC/"assets/localization").iterdir():
    if not d.is_dir(): continue
    j=json.loads((d/"relics.json").read_text(encoding="utf-8"))
    if j.get("RZDIY_HEX068_RUNE.description")!=new: errs.append(d.name+" 068 description not synced")
    if "毒流牌" in j.get("RZDIY_HEX068_RUNE.description","") or "辉星流牌" in j.get("RZDIY_HEX068_RUNE.description",""): errs.append(d.name+" stale flow wording")
s=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_047_069.cs").read_text(encoding="utf-8")
for n in ["毒体系","辉星体系","SilentPoisonFlowCards","RegentColorlessFlowCards","RegentStarFlowCards","SilentShivFlowCards","AfterObtained","ModifyCardRewardCreationOptions","ModifyMerchantCardPool"]:
    if n not in s: errs.append("068 source missing "+n)
if "毒流牌" in s or "辉星流牌" in s: errs.append("068 source comment stale")

for n in ["IsOwnArchetypeHolding","IsOtherArchetypeHex","GetPlayerRuneTagKey","PoisonArchetypeRelicTypeNames","StarArchetypeRelicTypeNames","PoisonExtraHexTypeNames","ColorlessExtraHexTypeNames","ShivExtraHexTypeNames","ArchetypeTagAvailabilityPatch","RelicCmd.Remove(relic)"]:
    if n not in s: errs.append("068 archetype isolation missing "+n)
if s.count("!ownFlow.Contains(card.Id.Entry)")<2: errs.append("068 own-flow card pool isolation missing")
if "HextechRelicBase.IsNetworkMultiplayerRun()" not in s: errs.append("068 allowed-hex multiplayer-only guard missing")

star_cost=["ALIGNMENT","ASTRAL_PULSE","CLOAK_OF_STARS","COMET","CONSTELLATION","CRESCENT_SPEAR","DECISIONS_DECISIONS","DEVASTATE","DYING_STAR","FALLING_STAR","GAMMA_BLAST","GUIDING_STAR","METEOR_SHOWER","NEUTRON_AEGIS","PARTICLE_WALL","QUASAR","REFLECT","RESONANCE","ROYAL_GAMBLE","SEVEN_STARS","STARDUST","THE_SEALED_THRONE","THE_SMITH"]
start=s.index("RegentStarFlowCards = new")
end=s.index("};",start)
star_block=s[start:end]
for cid in star_cost:
    if '"'+cid+'"' not in star_block: errs.append("068 star-cost card missing "+cid)

if "RZDIY_HEX068" in s: pass

print("068 text + archetype isolation gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
