#!/usr/bin/env python3
"""2026-12-20 23:25: 孤注一掷 150 文本隐藏括号 + 效果改为战斗开始无视人工制品施加 TheGambitPower."""
import pathlib,sys,json,subprocess
ROOT=pathlib.Path(__file__).resolve().parent; SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"; errs=[]
p=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_093_115.cs").read_text(encoding="utf-8")
i=p.index("public sealed partial class RzdiyHex119Rune"); j=p.index("public sealed partial class RzdiyHex122Rune",i); seg=p[i:j]
for n in ["public override async Task BeforeCombatStart()","PowerCmd.Apply<TheGambitPower>","BypassArtifactForGambit","AsyncLocal<bool>","ArtifactPower.TryModifyPowerAmountReceived","canonicalPower is not TheGambitPower","modifiedAmount = amount;","HarmonyPrefix"]:
 if n not in seg: errs.append("119 new effect missing: "+n)
if "HasUponPickupEffect" in seg: errs.append("119 still HasUponPickupEffect")
if "AddCardCopiesToDeckOrHand<TheGambit>" in seg: errs.append("119 still grants TheGambit card")
# text localization
old="回合开始时，移除所有[gold]格挡[/gold]；回合结束时，获得[blue]40[/blue]点[gold]格挡[/gold]。你获得一张[gold]孤注一掷[/gold]。"
new="回合开始时，移除所有[gold]格挡[/gold]；回合结束时，获得[blue]40[/blue]点[gold]格挡[/gold]。你获得[gold]孤注一掷[/gold]效果。"
for loc in ["ara","eng","esp","fra","jpn","kor","ptb","rus","spa","tha","zhs"]:
 jj=json.loads((SRC/"assets/localization"/loc/"relics.json").read_text(encoding="utf-8"))
 if jj.get("RZDIY_HEX119_RUNE.description")!=new: errs.append(loc+" 119 desc not new")
# workbook
try:
 import openpyxl
 w=openpyxl.load_workbook(ROOT.parent/"out"/"新增海克斯_文案优化_20261219.xlsx"); s=w["新增海克斯"]; ic=w["图标与描述"]
 if "括号内容不显示" not in str(s.cell(151,5).value or ""): errs.append("E151 not synced with hidden note")
 if s.cell(151,8).value!=new: errs.append("H151 not new text")
 ic150 = ""
 for row in ic.iter_rows():
  for c in row:
   if str(c.value or '').startswith('150. 孤注一掷'): ic150 = str(c.value)
 if '你获得一张[gold]孤注一掷[/gold]' in ic150: errs.append("block still old 119 text")
 if '你获得[gold]孤注一掷[/gold]效果。' not in ic150: errs.append("block missing new 119 text")
except Exception as ex: errs.append("workbook "+str(ex))
# dll
dll=ROOT.parent/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"
if dll.exists():
 if dll.stat().st_mtime < (SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_093_115.cs").stat().st_mtime: errs.append("DLL older than 119 source")
 il=ROOT.parent.parent/"final"/"核心"/"研究笔记"/"decompile"/"tools"/"ilspycmd.exe"
 if il.exists():
  o=subprocess.run([str(il),"-t","HextechRunes.RzdiyHex119Rune",str(dll)],capture_output=True,text=True,encoding="utf-8",errors="ignore",timeout=120).stdout
  if "TheGambitPower" not in o or "BypassArtifactForGambit" not in o: errs.append("DLL 119 missing new effect")
  o2=subprocess.run([str(il),"-t","HextechRunes.RzdiyHex119Rune+ArtifactBypassForGambitPatch",str(dll)],capture_output=True,text=True,encoding="utf-8",errors="ignore",timeout=60).stdout
  if "TryModifyPowerAmountReceived" not in o2: errs.append("DLL 119 artifact patch missing")
print("round81 孤注一掷 gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
