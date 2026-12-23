#!/usr/bin/env python3
"""2026-12-20 19:31: 斋戒 buff 图标 (StS1 Icon_Fasting.png) + 勤学精进 斩杀升级 IsEnding 修复."""
import pathlib,sys,hashlib
ROOT=pathlib.Path(__file__).resolve().parent
SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"
errs=[]
# 135 icon source and wiring
icon=SRC/"assets/images/powers/rzdiyFastingPower.png"
src=ROOT.parent/"art_src"/"sts1"/"Icon_Fasting.png"
if not icon.exists(): errs.append("missing rzdiyFastingPower.png")
elif not src.exists() or icon.read_bytes()!=src.read_bytes(): errs.append("rzdiyFastingPower.png != StS1 Icon_Fasting.png")
pa=(SRC/"src/Assets/PackAssets.cs").read_text(encoding="utf-8")
hp=(SRC/"src/Hooks/PackPowerIconHooks.cs").read_text(encoding="utf-8")
if 'FastingPowerIconPath = PowerImages + "rzdiyFastingPower.png"' not in pa: errs.append("PackAssets missing FastingPowerIconPath")
if hp.count("RzdiyHex135Power => HextechAssets.FastingPowerIconPath")<1: errs.append("135 icon hook missing in PackPowerIconCatalog")
# 023 fatal upgrade ending-safe
x=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_001_023_Extra.cs").read_text(encoding="utf-8")
for n in ["ShouldOwnerDeathTriggerFatal","shouldTriggerFatal && fatal","CombatManager.Instance.IsEnding","UpgradeInternal()","FinalizeUpgradeInternal()","UpgradedCards.Add(card.Id)","CardCmd.Upgrade(card, CardPreviewStyle.EventLayout)","ApplyUpgrade(chosen)"]:
    if n not in x: errs.append("lesson-learned fatal fix missing "+n)
if "CardCmd.Upgrade(chosen, CardPreviewStyle.None);\n\t}" in x: errs.append("lesson-learned still only CardCmd.Upgrade (blocked on IsEnding)")
print("round67 135 icon + lesson-learned fatal upgrade gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
