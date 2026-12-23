#!/usr/bin/env python3
"""敌方海克斯稀有度外观门禁（2026-12-19，强力护盾 棱彩→黄金 后新增）。
官方 HextechRunes 的 EnemyPreview 用无参 CreateRarityPill() 取玩家选项 _rarityKey；我们的包不能改官方源码，
所以在自己的 Harmony patch 里按 MonsterHexCatalog.GetMonsterHexRarity 逐敌方 hex 生成 rarity pill。
"""
import pathlib, sys
HERE = pathlib.Path(__file__).resolve().parent
ROOT = HERE.parent / "repo" / "HextechRunesrzdiy180" / "src"
P = ROOT / "Hooks" / "PackEnemyHexRarityDisplayFix.cs"
if not P.exists():
    P = pathlib.Path(r"C:\Users\何睿豪\Documents\deepseek-harness\default-workspace\sts2_research\hextech_task\repo\HextechRunesrzdiy180\src\Hooks\PackEnemyHexRarityDisplayFix.cs")
s = P.read_text(encoding="utf-8") if P.exists() else ""
errs=[]
if not s: errs.append(f"missing {P}")
for token in ["AddEnemyPreviewTextColumn", "CreateRarityPill", "MonsterHexCatalog.GetMonsterHexRarity", "GetMonsterHexRarity"]:
    if token not in s: errs.append(f"patch missing {token}")
mod=ROOT/"ModEntry.cs"
if not mod.exists() or "PackEnemyHexRarityDisplayFix.Apply" not in mod.read_text(encoding="utf-8"):
    errs.append("ModEntry 未调用 PackEnemyHexRarityDisplayFix.Apply")
print(f"enemy rarity display gate: {'PASS' if not errs else 'FAIL'} ({P.name})")
for e in errs: print("ERR", e)
sys.exit(1 if errs else 0)
