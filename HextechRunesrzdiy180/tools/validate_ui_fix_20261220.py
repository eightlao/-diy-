#!/usr/bin/env python3
"""2026-12-20 死亡证明三页效果 + 手摇鼓检视/真言神格图标 门禁。"""
import json, pathlib, sys
ROOT=pathlib.Path(__file__).resolve().parent
SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"
errs=[]
# Death proof effect bridge
b=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_001_023_Extra.cs").read_text(encoding="utf-8")
for needle in ["BuildRarityPages", "HextechRarityTier.Prismatic", "HextechRarityTier.Gold", "HextechRarityTier.Silver", '"棱彩"', '"黄金"', '"白银"', "RzdiyHex010RarityTabs", "SelfPickGrid", "HideDeathProofChrome", "选择一个海克斯"]:
    if needle not in b: errs.append("010 bridge missing "+needle)
a=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_001_023.cs").read_text(encoding="utf-8")
if "BuildRarityPages" not in a: errs.append("010 AfterObtained not using BuildRarityPages")
z=json.loads((SRC/"assets/localization/zhs/relics.json").read_text(encoding="utf-8"))
if "海克斯[/gold]" not in z.get("RZDIY_HEX010_RUNE.description","") or "一页" in z.get("RZDIY_HEX010_RUNE.description",""): errs.append("010 zh description not cleaned")
if z.get("RZDIY_HEX010_RUNE.flavor") != "“Where am I？”": errs.append("010 flavor not Where am I")
# Damaru inspect unlock patch
p=SRC/"src/Hooks/PackDamaruInspectFix.cs"
if not p.exists(): errs.append("missing PackDamaruInspectFix")
else:
    t=p.read_text(encoding="utf-8")
    if "UnlockState" not in t or "IsRelicSeen" not in t or "RzdiyDamaruRelic" not in t: errs.append("damaru patch incomplete")
# power icon hooks
h=(SRC/"src/Hooks/PackPowerIconHooks.cs").read_text(encoding="utf-8")
for needle in ["RzdiyMantraPower", "RzdiyDivinityPower", "PackPowerBigIconPatch", "MantraPowerIconPath", "DivinityPowerIconPath"]:
    if needle not in h: errs.append("power icon hook missing "+needle)
for f in ["rzdiyMantraPower.png","rzdiyDivinityPower.png"]:
    if not (SRC/"assets/images/powers"/f).exists(): errs.append("missing power icon "+f)
print("UI fix gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
