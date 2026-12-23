#!/usr/bin/env python3
"""2026-12-21 18:00 修订（round96）：允许「卡图预览」ExtraHoverTips，其它额外文字一律不显示。

历史：2026-12-20 18:55 曾把全部 ExtraHoverTips 清空（文本严格对齐 H）；但用户 2026-12-21 要求
「如斋戒这种外来卡海克斯悬停要能弹出卡图」，所以只恢复 HoverTipFactory.FromCard<卡牌> 的卡图预览。
FromPower / FromKeyword / FromRelic / FromEnchantment / FromPotion / Static / footer 等文本提示仍然禁止。
"""
import pathlib, re, sys
ROOT=pathlib.Path(__file__).resolve().parent
SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"/"src"
errs=[]; files=list(SRC.rglob("*.cs")); extra_count=0; nonempty=0
allowed_card_blocks=0
for p in files:
    t=p.read_text(encoding="utf-8-sig")
    for m in re.finditer(r"ExtraHoverTips\s*=>\s*(.*?);", t, re.S):
        extra_count+=1
        block=m.group(1)
        if "Array.Empty<IHoverTip>()" in block: continue
        nonempty+=1
        if "HoverTipFactory.FromCard" not in block:
            errs.append(f"{p.name}: non-card ExtraHoverTips block: {block[:100]!r}"); continue
        for bad in ["FromPower", "FromKeyword", "FromRelic", "FromEnchantment", "FromPotion", "FromOrb", "HoverTipFactory.Static", "HoverTipFactory.ForArrow"]:
            if bad in block: errs.append(f"{p.name}: forbidden extra-tip type {bad}")
        # only HoverTipFactory.FromCard / Drugs.Select wrappers may remain
        allowed_card_blocks+=1
if nonempty!=42: errs.append(f"expected 42 non-empty card-preview ExtraHoverTips, got {nonempty} of {extra_count}")
# After removing old non-card stubs, every remaining Array.Empty override must be an enemy hover filter (not player rune).
for p in files:
    if "Array.Empty<IHoverTip>()" in p.read_text(encoding="utf-8-sig") and "EnemyHexes" not in p.parts:
        errs.append("player-side empty ExtraHoverTips stub remains: "+p.name)
alltxt="\n".join(p.read_text(encoding="utf-8-sig") for p in files)
for bad in ["hextechUpgradeRune.selectionFooter","body.SetTextAutoSize(body.Text"]:
    if bad in alltxt: errs.append("extra in-game body text source remains: "+bad)
print("round64 revised (card-preview-only extra hover) gate:", "PASS" if not errs else "FAIL", "errs=",len(errs), "ExtraHoverTips=",extra_count, "card-preview=",allowed_card_blocks)
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
