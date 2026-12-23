#!/usr/bin/env python3
"""2026-12-20 21:10: 会员卡商店筛选/文本E对齐 + 神格特效音效真正可见(手驱VFX) + 手摇鼓检视补丁编译 + 094星系尘埃卡9."""
import pathlib,sys,json
ROOT=pathlib.Path(__file__).resolve().parent; SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"; errs=[]
# 1) member card shop filter
x=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_093_115.cs").read_text(encoding="utf-8")
for n in ["SpecialShopInventorySetupPatch","MerchantInventory.Setup","rune.rdiy-115.shop-inventory-setup","SavedShopAct == runState.CurrentActIndex","new[] { typeof(RelicRarity), typeof(IEnumerable<RelicModel>) }","FilterSpecialShopInventory(__instance)"]:
 if n not in x: errs.append("115 shop fix missing "+n)
if x.count("FilterSpecialShopInventory(")<3: errs.append("115 filter not wired in setup/postfix")
# 1b) E-exact text
try:
 import openpyxl
 w=openpyxl.load_workbook(ROOT.parent/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); s=w["新增海克斯"]
 e=str(s.cell(147,5).value or "").strip(); h=str(s.cell(147,8).value or "").strip()
 if h!=e: errs.append("H147 != E147: "+repr(h))
 ic=w["图标与描述"]; block=""
 for row in ic.iter_rows():
  for c in row:
   if c.value and "146. 会员卡" in str(c.value): block=str(c.value)
 if e not in block: errs.append("会员卡 block not E-exact")
except Exception as ex: errs.append("workbook "+str(ex))
for loc in ["ara","eng","esp","fra","jpn","kor","ptb","rus","spa","tha","zhs"]:
 j=json.loads((SRC/"assets/localization"/loc/"relics.json").read_text(encoding="utf-8"))
 if j.get("RZDIY_HEX115_RUNE.description")!=e: errs.append(loc+" 会员卡 desc != E147")
# 2) divinity feedback manually driven sprite VFX
fb=(SRC/"src/Runes/RzdiyBatch/RzdiyDivinityFeedback.cs").read_text(encoding="utf-8")
for n in ["public void Begin()","LoopAsync()","ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame)","Sprite2D","vfx.Begin();","SceneTree.SignalName.ProcessFrame","Begin failed"]:
 if n not in fb: errs.append("divinity manual vfx missing "+n)
for n in ["override void _Ready","override void _Process","override void _Draw"]:
 if n in fb: errs.append("divinity still relies on auto Godot callback "+n)
if "RzdiyDivinityFeedback.PlayEnter(Owner.Player);" not in (SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_001_023_Extra.cs").read_text(encoding="utf-8"): errs.append("PlayEnter not wired")
# 3) Damaru inspect sources actually compiled (rsp includes missing file)
rsp=(ROOT.parent/"build"/"pack_standalone_115.rsp").read_text(encoding="utf-8")
if "PackDamaruInspectFix.cs" not in rsp: errs.append("PackDamaruInspectFix.cs missing from csc rsp")
df=(SRC/"src/Hooks/PackDamaruInspectFix.cs").read_text(encoding="utf-8")
if "HextechLog.Warn" not in df: errs.append("PackDamaruInspectFix logger wrong")
# also all src cs present in rsp (catch future omissions)
srcs={p.name for p in (SRC/"src").rglob("*.cs")}; rspnames={l.split('/')[-1].split('\\')[-1].strip().strip('"') for l in rsp.splitlines() if l.strip().startswith('"') and l.rstrip().endswith('.cs"')}
missing=sorted(srcs-rspnames)
if missing: errs.append("src cs missing from rsp: "+",".join(missing[:10]))
# 4) 094 GalacticDust no >= clamp (卡9 cause), TuningFork/JossPaper also naturally >=
t=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
if "case GalacticDust" in t: errs.append("094 still clamps GalacticDust (卡9)")
for n in ["case TuningFork tuningFork:","case JossPaper jossPaper:"]:
 if n not in t: errs.append("round137 094 clamp missing "+n)
if "private static bool TryGetCounterClamp" not in t: errs.append("094 clamp function missing")
print("round73 4-fix gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:40]: print("ERR",e)
sys.exit(1 if errs else 0)
