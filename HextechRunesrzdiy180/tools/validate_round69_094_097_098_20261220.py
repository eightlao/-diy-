#!/usr/bin/env python3
"""2026-12-20 20:18: 094 尖端发明家跨阈值补偿/钢笔尖buff + 097/098 互转防环."""
import pathlib,json,sys
ROOT=pathlib.Path(__file__).resolve().parent; SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"; errs=[]
t=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
for n in ["class RzdiyPenNibPower","PowerCmd.Apply<RzdiyPenNibPower>","penNibStacks","TryGetCounterClamp","ReadIntCounter","WriteIntCounter","clampThreshold - 1","BeforeAttack(AttackCommand command)","return 2m;"]:
    if n not in t: errs.append("094 missing "+n)
if "public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)" not in t: errs.append("094 AfterPlayerTurnStart not async")
h=(SRC/"src/Hooks/PackPowerIconHooks.cs").read_text(encoding="utf-8")
if h.count("RzdiyPenNibPower")<1: errs.append("PenNib power icon hook count<1")
if h.count("PenNib>().BigIcon")<1: errs.append("PenNib relic icon missing from PackPowerIconCatalog")
for loc in ["ara","eng","esp","fra","jpn","kor","ptb","rus","spa","tha","zhs"]:
    j=json.loads((SRC/"assets/localization"/loc/"powers.json").read_text(encoding="utf-8"))
    if j.get("RZDIY_PEN_NIB_POWER.title")!="钢笔尖": errs.append(loc+" PenNib buff title")
    if j.get("RZDIY_PEN_NIB_POWER.description")!="你的下一张攻击牌造成双倍伤害。": errs.append(loc+" PenNib buff desc")
b=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_093_115.cs").read_text(encoding="utf-8")
if "class RzdiyHex097098Compatibility" not in t: errs.append("guard class missing")
for fn,s in [("070/097",t),("093/098",b)]:
    if "RzdiyHex097098Compatibility.IsConverting" not in s: errs.append(fn+" no conversion guard read")
    if "RzdiyHex097098Compatibility.BeginConversion()" not in s: errs.append(fn+" no conversion scope")
if t.count("RzdiyHex097098Compatibility.IsConverting")<1 or b.count("RzdiyHex097098Compatibility.IsConverting")<1: pass
print("round69 094 threshold + PenNib buff + 097/098 guard gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
