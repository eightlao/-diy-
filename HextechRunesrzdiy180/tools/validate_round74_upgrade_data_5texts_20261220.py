#!/usr/bin/env python3
"""2026-12-20 21:40: 勤学精进/自费卡升级数据 + 九兽药升级规则 + 五条升级文本E对齐."""
import json,pathlib,sys,re
ROOT=pathlib.Path(__file__).resolve().parent; SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"; errs=[]
# 1) vet drug real upgrade code
v=(SRC/"src/Cards/NineDragonVetDrugCards.cs").read_text(encoding="utf-8")
if v.count("protected override void OnUpgrade()")!=9: errs.append("vet drug OnUpgrade count !=9")
if v.count("UpgradeValueBy(2m)")!=7: errs.append("vet drug +2 count !=7")
if v.count("UpgradeValueBy(-1m)")!=2: errs.append("vet drug -1 count !=2")
for n in ["DynamicVars[\"TempStrength\"]","DynamicVars[\"HealAmount\"]","DynamicVars[\"SelfDamage\"]","DynamicVars[\"MaxHpLoss\"]","DynamicVars.Strength"]:
 if n not in v: errs.append("vet drug var missing "+n)
if "DynamicVars[\"Strength\"]" in v: errs.append("vet drug still bad Strength key")
# 2) all custom upgradable cards have upgrade text placeholders
locs=sorted(p.name for p in (SRC/"assets/localization").iterdir() if p.is_dir())
need={
 "DEATH_REAPER_CARD.description":"{Damage:diff()}",
 "RZDIY_CONSUME_CARD.description":"{FocusPower:diff()}",
 "RZDIY_LESSON_LEARNED_CARD.description":"{Damage:diff()}",
 "DEUS_EX_MACHINA_CARD.description":"{Cards:diff()}",
 "MIRACLE_CARD.description":"{Energy:diff()}",
 "RZDIY_HEX129_CARD.description":"{Cards:diff()}",
 "RZDIY_HEX135_CARD.description":"{StrengthPower:diff()}",
}
for loc in locs:
 j=json.loads((SRC/"assets/localization"/loc/"cards.json").read_text(encoding="utf-8"))
 for k,n in need.items():
  if n not in j.get(k,""): errs.append(f"{loc} {k} missing {n}")
 if "{DexterityPower:diff()}" not in j.get("RZDIY_HEX135_CARD.description",""): errs.append(loc+" HEX135 dexterity placeholder missing")
 for k in ["QUNBOLONG_CARD.description","QUNBOLONG_ACETATE_CARD.description","TRESTOLONE_CARD.description","ORAL_METENOLONE_CARD.description"]:
  if "{StrengthPower:diff()}" not in j.get(k,""): errs.append(f"{loc} {k} missing StrengthPower placeholder")
 for k in ["METENOLONE_CARD.description","OXYMETHOLONE_CARD.description"]:
  if "{TempStrength:diff()}" not in j.get(k,""): errs.append(f"{loc} {k} missing TempStrength placeholder")
 if "{HealAmount:diff()}" not in j.get("STANOZOLOL_CARD.description",""): errs.append(loc+" STANOZOLOL missing HealAmount")
 if "{SelfDamage:diff()}" not in j.get("OXANDROLONE_CARD.description",""): errs.append(loc+" OXANDROLONE missing SelfDamage")
 if "{IfUpgraded:show:" not in j.get("WINSTROL_CARD.description",""): errs.append(loc+" WINSTROL missing IfUpgraded conditional")
# 3) five E-aligned texts, hidden-paren content excluded
five={
30:"你的[gold]痛殴[/gold]打出后将会回到抽牌堆最顶端。",
54:"你的[gold]欺凌[/gold]会额外给予目标敌人造成伤害值一半的[gold]易伤[/gold]层数。",
61:"你的[gold]新生之喜[/gold]可以额外随机生成[gold]先古卡[/gold]。",
122:"你的[gold]启动流程[/gold]额外会使你抽[blue]4[/blue]张牌，获得[blue]3[/blue]点能量，恢复[blue]2[/blue]点生命，获得[blue]1[/blue]点[gold]集中[/gold]。",
175:"你的[gold]刀刃陷阱[/gold]能耗减[blue]1[/blue]点，每当你打出[blue]3[/blue]张[gold]小刀[/gold]，无论何处，将[gold]刀刃陷阱[/gold]置入你的手牌。",
}
rkeys={30:"THRASH_UPGRADE_RUNE.description",54:"RZDIY_HEX022_RUNE.description",61:"RZDIY_HEX029_RUNE.description",122:"RZDIY_HEX090_RUNE.description",175:"RZDIY_HEX143_RUNE.description"}
for loc in locs:
 j=json.loads((SRC/"assets/localization"/loc/"relics.json").read_text(encoding="utf-8"))
 for r,k in rkeys.items():
  if j.get(k)!=five[r]: errs.append(f"{loc} {k} not synced")
# 4) workbook main H / blocks / vet table
try:
 import openpyxl
 w=openpyxl.load_workbook(ROOT.parent/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); s=w["新增海克斯"]
 for r,exp in five.items():
  if str(s.cell(r,8).value or "").strip()!=exp: errs.append(f"H{r} mismatch: "+str(s.cell(r,8).value)[:120])
  if r in (30,54,61,122) and "拾起时" in str(s.cell(r,8).value): errs.append(f"H{r} still shows hidden pickup")
  if r==175 and ("获得一张" in str(s.cell(r,8).value) or "费用降低" in str(s.cell(r,8).value)): errs.append("H175 stale")
 ic=w["图标与描述"]; allb="\n".join(str(c.value or "") for row in ic.iter_rows() for c in row)
 for r,exp in five.items():
  if exp not in allb: errs.append(f"block missing H{r} new text")
 vt=w["九种兽药卡表"]
 if vt.cell(2,9).value!="升级后游戏内描述（简中）": errs.append("vet table upgraded column missing")
 if "升级规则" not in str(vt.cell(13,1).value or ""): errs.append("vet table upgrade rule note missing")
 # spec
 sp=w["填写规范（必做前置）"]; allsp="\n".join(str(c.value or "") for row in sp.iter_rows() for c in row)
 if "六十五" not in allsp or "正面数值" not in allsp: errs.append("填写规范 missing upgrade-data rule 六十五")
except Exception as ex: errs.append("workbook "+str(ex))
print("round74 upgrade-data + 5 text gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:40]: print("ERR",e)
sys.exit(1 if errs else 0)
