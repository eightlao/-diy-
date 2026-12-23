#!/usr/bin/env python3
"""2026-12-20 19:57: 勤学精进事件式升级展示 + 神格原版音效特效 + 手摇鼓检视解锁/文案 + 会员卡E147文本."""
import pathlib,sys,json
ROOT=pathlib.Path(__file__).resolve().parent
SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"
errs=[]
# --- 1 lesson learned event-style upgrade display
x=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_001_023_Extra.cs").read_text(encoding="utf-8")
for n in ["CardCmd.Upgrade(card, CardPreviewStyle.EventLayout)","ShowEventUpgradeVfx(card)","NCardUpgradeVfx.Create(card)","EventCardPreviewContainer","ApplyUpgrade(chosen)"]:
    if n not in x: errs.append("lesson display missing "+n)
if "CardPreviewStyle.None" in x: errs.append("lesson still uses CardPreviewStyle.None")
# --- 2 divinity original SFX/VFX
fb=(SRC/"src/Runes/RzdiyBatch/RzdiyDivinityFeedback.cs")
if not fb.exists(): errs.append("missing RzdiyDivinityFeedback.cs")
else:
    t=fb.read_text(encoding="utf-8")
    for n in ["sts1_divinity_enter.ogg","sts1_divinity_loop.ogg","sts1_divinity_borderGlow2.png","sts1_divinity_eye","sts1_divinity_bigBlur.png","sts1_divinity_strikeLine2.png","AudioStreamOggVorbis","ogg.Loop = true","CanvasItemMaterial.BlendModeEnum.Add","SpawnBurst()"]:
        if n not in t: errs.append("divinity feedback missing "+n)
for p,n in [("audio/divinity/sts1_divinity_enter.ogg",34908),("audio/divinity/sts1_divinity_loop.ogg",123776)]:
    f=SRC/"assets"/p
    if not f.exists() or f.stat().st_size!=n: errs.append("divinity audio missing/size "+p)
    elif f.read_bytes()[:4]!=b"OggS": errs.append("not OggS "+p)
for f in ["borderGlow2","eye0","eye1","eye2","eye3","eye4","eye5","eye6","bigBlur","strikeLine2"]:
    f=SRC/"assets/images/divinity"/("sts1_divinity_"+f+".png")
    if not f.exists(): errs.append("divinity image missing "+f.name)
if "RzdiyDivinityFeedback.PlayEnter(Owner.Player);" not in x: errs.append("PlayEnter not wired after Apply")
if x.count("RzdiyDivinityFeedback.Stop();")<2: errs.append("Stop not wired in AfterRemoved/AfterCombatEnd")
if "AfterRemoved(Creature oldOwner)" not in x or "AfterCombatEnd(CombatRoom room)" not in x: errs.append("divinity cleanup hooks missing")
# --- 3 Damaru inspect + same-gen text
df=(SRC/"src/Hooks/PackDamaruInspectFix.cs").read_text(encoding="utf-8")
for n in ["UnlockState", "SaveManager", "IsRelicSeen", "NInspectRelicScreen", "_allUnlockedRelics", "UpdateRelicDisplay"]:
    if n not in df: errs.append("damaru inspect fix missing "+n)
fl="这面小鼓的声音让你时刻保持神志清醒，仿佛能看见前方何处才有道路。"
de="在你的回合开始时，获得1层[gold]真言[/gold]。"
for loc in ["ara","eng","esp","fra","jpn","kor","ptb","rus","spa","tha","zhs"]:
    j=json.loads((SRC/"assets/localization"/loc/"relics.json").read_text(encoding="utf-8"))
    if j.get("RZDIY_DAMARU_RELIC.flavor")!=fl: errs.append(loc+" damaru flavor mismatch")
    if j.get("RZDIY_DAMARU_RELIC.description")!=de: errs.append(loc+" damaru description mismatch")
# --- 4 member card E147 sync
try:
    import openpyxl
    w=openpyxl.load_workbook(ROOT.parent/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); s=w["新增海克斯"]
    e=str(s.cell(147,5).value or "").strip(); h=str(s.cell(147,8).value or "").strip()
    if "每章额外增加一个特殊的商店节点" not in e: errs.append("E147 not newest")
    if h!="每章额外增加一个特殊的商店节点，里面只会售卖商店遗物": errs.append("H147 mismatch "+h)
    ic=w["图标与描述"]
    block=next((str(c.value) for row in ic.iter_rows() for c in row if c.value and "146. 会员卡" in str(c.value)),"")
    if h not in block or "每章开始后" in block: errs.append("会员卡 block not synced")
except Exception as ex: errs.append("workbook "+str(ex))
nm="每章额外增加一个特殊的商店节点，里面只会售卖商店遗物"
for loc in ["ara","eng","esp","fra","jpn","kor","ptb","rus","spa","tha","zhs"]:
    j=json.loads((SRC/"assets/localization"/loc/"relics.json").read_text(encoding="utf-8"))
    if j.get("RZDIY_HEX115_RUNE.description")!=nm: errs.append(loc+" 会员卡 description mismatch")
print("round68 4-in-1 gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:40]: print("ERR",e)
sys.exit(1 if errs else 0)
