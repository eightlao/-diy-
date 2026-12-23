#!/usr/bin/env python3
"""2026-12-20 19:17: E列→游戏文本对齐（10条 E/H 不一致修复）+ 075 隐藏职业前缀."""
import json,pathlib,re,sys
ROOT=pathlib.Path(__file__).resolve().parent
SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"
errs=[]
fixed={
10:"战斗开始时，随机将[blue]1[/blue]张兽药加入你的手牌。每张兽药被消耗后，随机将[blue]1[/blue]张尚未获得的兽药加入你的手牌，直到九种全部获得。所有兽药牌的耗能为[blue]0[/blue]。",
29:"你的[gold]痛殴[/gold]打出后将会回到抽牌堆最顶端。",
40:"拾起时，获得[blue]2[/blue]个[gold]手摇鼓[/gold]。",
53:"你的[gold]欺凌[/gold]会额外给予目标敌人造成伤害值一半的[gold]易伤[/gold]层数。",
55:"你每打出一张[gold]能力牌[/gold]，获得[blue]2[/blue]点[gold]力量[/gold]。",
59:"获得一张[gold]机械降神[/gold]。",
60:"你的[gold]新生之喜[/gold]可以额外随机生成[gold]先古卡[/gold]。",
104:"位于火堆节点时，你下一步行动可以无视当前的路线。",
121:"你的[gold]启动流程[/gold]额外会使你抽[blue]4[/blue]张牌，获得[blue]3[/blue]点能量，恢复[blue]2[/blue]点生命，获得[blue]1[/blue]点[gold]集中[/gold]。",
174:"你的[gold]刀刃陷阱[/gold]能耗减[blue]1[/blue]点，每当你打出[blue]3[/blue]张[gold]小刀[/gold]，无论何处，将[gold]刀刃陷阱[/gold]置入你的手牌。",
}
seq2key={10:"TRUE_NINE_DRAGON_POWER_RUNE.description",29:"THRASH_UPGRADE_RUNE.description",40:"RZDIY_HEX009_RUNE.description",53:"RZDIY_HEX022_RUNE.description",55:"RZDIY_HEX024_RUNE.description",59:"RZDIY_HEX028_RUNE.description",60:"RZDIY_HEX029_RUNE.description",104:"RZDIY_HEX073_RUNE.description",121:"RZDIY_HEX090_RUNE.description",174:"RZDIY_HEX143_RUNE.description"}
try:
 import openpyxl
 w=openpyxl.load_workbook(ROOT.parent/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); s=w["新增海克斯"]
 for seq,exp in fixed.items():
  if str(s.cell(seq+1,8).value or "").strip()!=exp: errs.append(f"H seq{seq} not E-aligned")
except Exception as ex: errs.append("workbook "+str(ex))
for d in (SRC/"assets/localization").iterdir():
 if not d.is_dir(): continue
 j=json.loads((d/"relics.json").read_text(encoding="utf-8"))
 for seq,k in seq2key.items():
  if j.get(k)!=fixed[seq]: errs.append(f"{d.name} {k} not E-aligned")
# 075: per-character descriptions must not show class prefixes; generic H stays full for reference
z=json.loads((SRC/"assets/localization/zhs/relics.json").read_text(encoding="utf-8"))
for k in ["description_ironclad","description_silent","description_defect"]:
 v=z.get("RZDIY_HEX075_RUNE."+k,"")
 if any(v.startswith(p) for p in ("铁甲战士：","静默猎手：","故障机器人：")): errs.append("075 prefix still visible "+k)
 if k=="description_ironclad" and "腐化" not in v: errs.append("075 ironclad wrong text")
for bad in ("群博龙","醋酸群博龙","括号内容不显示"):
    if bad in z.get("TRUE_NINE_DRAGON_POWER_RUNE.description",""): errs.append("九龙 H含应隐藏括号内容: "+bad)
print("round65 E-alignment + 075 prefix-hide gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
