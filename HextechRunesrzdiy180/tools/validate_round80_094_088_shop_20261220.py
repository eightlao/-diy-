#!/usr/bin/env python3
"""2026-12-20 23:05: 094 计数遗物 3→4；088 排骨汤 flavor 改；063+115 特殊商店 NRE 卡死修复（063 让位 115 + 115 不足3格补 Shop）. """
import pathlib,sys,json,subprocess
ROOT=pathlib.Path(__file__).resolve().parent; SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"; errs=[]
b094=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
if "private const int RelicGrantCount = 4;" not in b094: errs.append("094 RelicGrantCount != 4")
if "获得随机三个计数遗物" in b094: errs.append("094 summary still 3")
# localizations 088/flavor & 094 desc
newfl="奥斯提的骨头越硬，骨汤越浓。"; oldfl="骨汤越浓，奥斯提的骨头就越硬。"
for loc in ["ara","eng","esp","fra","jpn","kor","ptb","rus","spa","tha","zhs"]:
 j=json.loads((SRC/"assets/localization"/loc/"relics.json").read_text(encoding="utf-8"))
 if j.get("RZDIY_HEX088_RUNE.flavor")!=newfl: errs.append(loc+" 088 flavor not new")
 if oldfl in j.get("RZDIY_HEX088_RUNE.flavor",""): errs.append(loc+" 088 old flavor remains")
 d=j.get("RZDIY_HEX094_RUNE.description","")
 if "[blue]4[/blue]" not in d or "[blue]3[/blue]" in d: errs.append(loc+" 094 desc count not4")
# 115/063 combo fix
b115=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_093_115.cs").read_text(encoding="utf-8")
b063=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_047_069.cs").read_text(encoding="utf-8")
for n in ["internal static bool IsSpecialShopActive()","private const int SpecialShopRelicSlots = 3;","private static void EnsureSpecialShopRelicSlots(MerchantInventory inventory)","EnsureSpecialShopRelicSlots(__instance);","Rarity: RelicRarity.Shop","relicEntries.Add(new MerchantRelicEntry(chosen.ToMutable(), player));","relicEntries.Count < SpecialShopRelicSlots"]:
 if n not in b115: errs.append("115 topup missing: "+n)
for n in ["if (RzdiyHex115Rune.IsSpecialShopActive())","与 115 会员卡的特殊商店冲突","__result = BuildMixedShopRelicEntries(player);"]:
 if n not in b063: errs.append("063 special-shop deferral missing: "+n)
if b063.index("if (RzdiyHex115Rune.IsSpecialShopActive())") > b063.index("__result = BuildMixedShopRelicEntries(player);"): errs.append("063 115 guard after mixed build")
# workbook
try:
 import openpyxl
 w=openpyxl.load_workbook(ROOT.parent/"out"/"新增海克斯_文案优化_20261219.xlsx"); s=w["新增海克斯"]; ic=w["图标与描述"]
 if s.cell(120,9).value!=newfl: errs.append("I120 flavor not synced")
 if "[blue]4[/blue]" not in str(s.cell(126,8).value): errs.append("H126 not 4")
 if "四个计数遗物" not in str(s.cell(126,5).value): errs.append("E126 not 四个")
 icb="\n".join(str(c.value or "") for row in ic.iter_rows() for c in row)
 if newfl not in icb or oldfl in icb: errs.append("block 088 flavor not synced")
 if "随机[blue]4[/blue]个计数遗物" not in icb: errs.append("block 094 count not4")
except Exception as ex: errs.append("workbook "+str(ex))
# DLL freshness/content
dll=ROOT.parent/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"
if dll.exists():
 if dll.stat().st_mtime < (SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_093_115.cs").stat().st_mtime: errs.append("DLL older than 115 source")
 il=ROOT.parent.parent/"final"/"核心"/"研究笔记"/"decompile"/"tools"/"ilspycmd.exe"
 if il.exists():
  o=subprocess.run([str(il),"-t","HextechRunes.RzdiyHex115Rune",str(dll)],capture_output=True,text=True,encoding="utf-8",errors="ignore",timeout=120).stdout
  if "EnsureSpecialShopRelicSlots" not in o: errs.append("DLL missing 115 topup")
  o2=subprocess.run([str(il),"-t","HextechRunes.RzdiyHex063Rune",str(dll)],capture_output=True,text=True,encoding="utf-8",errors="ignore",timeout=120).stdout
  if "IsSpecialShopActive" not in o2: errs.append("DLL missing 063 special-shop deferral")
print("round80 094/088/063+115 shop gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
