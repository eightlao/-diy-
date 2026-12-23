#!/usr/bin/env python3
"""2026-12-20 20:45: 尖端发明家 094 与 升级：钢笔尖 148 的交互修复."""
import pathlib,sys
ROOT=pathlib.Path(__file__).resolve().parent; SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"; errs=[]
t=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
for n in ["Owner.GetRelic<RzdiyHex148Rune>() != null","WriteIntCounter(relic, nameof(PenNib.AttacksPlayed), 9)","penNib.ModifyDamageMultiplicative(target, amount, props, dealer, cardSource, cardPlay) > 1m","return 1m;"]:
    if n not in t: errs.append("interaction fix missing "+n)
# 148 分支出现后，原版 10 阈值 buff 的赋值应仍只在 else 分支
needle="else if (crossed > 0)"
if needle not in t: errs.append("base PenNib buff branch missing")
# ensure 148 rule is before base branch
if t.find("Owner.GetRelic<RzdiyHex148Rune>() != null") > t.find("else if (crossed > 0)"): errs.append("148 rule ordering wrong")
print("round71 094+148 PenNib interaction gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
