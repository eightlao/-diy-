#!/usr/bin/env python3
"""检测卡片说明中重复声明 CanonicalKeywords 自带的整句关键词（如“消耗。”“保留。”“不能被打出。”），
因为 StS2 会把 CanonicalKeywords 在卡面单独显示一次，文字再来一句就会“消耗出现两次”。
用法: python validate_card_keyword_text.py
exit 0 通过 / 1 失败。
"""
import re, json, pathlib, sys
HERE = pathlib.Path(__file__).resolve().parent
LOC = HERE.parent / "repo" / "HextechRunesrzdiy180" / "assets" / "localization"
if not LOC.exists(): LOC = HERE.parent / "assets" / "localization"
KEYWORD_LINES = {"消耗", "保留", "不能被打出", "无法打出", "固有", "虚无"}
def norm(x): return re.sub(r"[\[][^]]+[\]]", "", x).strip().strip("。.!！ ")
hits=[]
for p in sorted(LOC.glob("*/cards.json")):
    j=json.loads(p.read_text(encoding="utf-8"))
    for k,v in j.items():
        if not k.endswith(".description"): continue
        for line in str(v).splitlines():
            if norm(line) in KEYWORD_LINES:
                hits.append((p.parent.name,k,line.strip()))
print(f"scanned {len(list(LOC.glob('*/cards.json')))} locales; duplicate-keyword description lines: {len(hits)}")
for h in hits[:40]: print("DUP", h)
sys.exit(1 if hits else 0)
