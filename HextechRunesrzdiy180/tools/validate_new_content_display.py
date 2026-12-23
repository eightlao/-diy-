#!/usr/bin/env python3
"""2026-12-21 18:00 修订（round96）：新卡/新遗物显示界面 —— 只允许 HoverTipFactory.FromCard 卡图预览，
不再要求旧规则里的 FromRelic / FromPower / keyword 之类文字提示。"""
import pathlib, re, sys
HERE=pathlib.Path(__file__).resolve().parent
SRC=HERE.parent/"repo"/"HextechRunesrzdiy180"/"src"
if not SRC.exists(): SRC=pathlib.Path(r"C:\Users\何睿豪\Documents\deepseek-harness\default-workspace\sts2_research\hextech_task\repo\HextechRunesrzdiy180\src")
errs=[]
txt="\n".join(p.read_text(encoding="utf-8-sig") for p in SRC.rglob("*.cs"))
for name in ["RzdiyConsumeCard","RzdiyNecronomicurseCard","RzdiyLessonLearnedCard","DeusExMachinaCard","MiracleCard","RzdiyHex085Card","RzdiyHex129Card","RzdiyHex135Card","DeathReaperCard"]:
    if ("HoverTipFactory.FromCard<"+name+">") not in txt: errs.append("missing card preview "+name)
for p in SRC.rglob("*.cs"):
    t=p.read_text(encoding="utf-8-sig")
    for m in re.finditer(r"ExtraHoverTips\s*=>\s*(.*?);",t,re.S):
        block=m.group(1)
        if "Array.Empty<IHoverTip>()" in block: continue
        for bad in ["FromPower","FromKeyword","FromRelic","FromEnchantment","FromPotion","FromOrb","HoverTipFactory.Static"]:
            if bad in block: errs.append(p.name+" forbidden hover extra "+bad)
        if "HoverTipFactory.FromCard" not in block: errs.append(p.name+" non-card ExtraHoverTips")
if "hextechUpgradeRune.selectionFooter" in txt: errs.append("selection footer remains")
print("new content display (card-preview-only) gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:20]: print("ERR",e)
sys.exit(1 if errs else 0)
