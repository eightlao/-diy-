#!/usr/bin/env python3
"""2026-12-20 22:30: 094 尖端发明家 五轮书跨5补回血(不再卡4) + 吃不完的糖+2变就绪并建 RzdiyLastingCandyPower buff."""
import pathlib,sys,json,subprocess
ROOT=pathlib.Path(__file__).resolve().parent; SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"; errs=[]
s=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
for n in ["int bookOfFiveRingsHeals = 0;","bool lastingCandyArmed = false;","relic is BookOfFiveRings bookOfFiveRings","bookOfFiveRingsHeals += crossed;","bookOfFiveRings.DynamicVars[\"Heal\"].BaseValue * bookOfFiveRingsHeals","case LastingCandy lastingCandy:","propertyName = nameof(LastingCandy.CombatRewardsSeen); threshold = 2;","lastingCandyArmed = true;","Owner.Creature.GetPower<RzdiyLastingCandyPower>() == null","PowerCmd.Apply<RzdiyLastingCandyPower>","public sealed class RzdiyLastingCandyPower : PowerModel"]:
 if n not in s: errs.append("094 fix missing: "+n)
# Book branch must happen before generic clamp (so it is not frozen at 4)
ib=s.find("relic is BookOfFiveRings bookOfFiveRings"); ig=s.find("else if (clamp", ib)
if ib<0 or ig<0: errs.append("book crossing branch/else-if missing")
elif "WriteIntCounter(relic, clampProperty, clampThreshold - 1);" in s[ib:ig]: errs.append("book still gets threshold-1 clamp first")
if "after % clampThreshold" not in s: errs.append("book remainder not set")
# LastingCandy clamp switch was present before generic default
if s.count("case LastingCandy lastingCandy:")!=1: errs.append("LastingCandy clamp count !=1")
# icon hooks (both Icon and BigIcon)
h=(SRC/"src/Hooks/PackPowerIconHooks.cs").read_text(encoding="utf-8")
if h.count("RzdiyLastingCandyPower")<1: errs.append("LastingCandy power icon hook <1")
if h.count("Models.Relics.LastingCandy>().BigIcon")<1: errs.append("LastingCandy icon target <1")
# localizations
for loc in ["ara","eng","esp","fra","jpn","kor","ptb","rus","spa","tha","zhs"]:
 j=json.loads((SRC/"assets/localization"/loc/"powers.json").read_text(encoding="utf-8"))
 if j.get("RZDIY_LASTING_CANDY_POWER.title")!="吃不完的糖": errs.append(loc+" LastingCandy power title")
 if "能力牌" not in j.get("RZDIY_LASTING_CANDY_POWER.description",""): errs.append(loc+" LastingCandy power desc")
# numerical cycles: Book 0→2→4→(cross,heal)1; never stuck at4
state=0; healed=0; seq=[]
for _ in range(4):
 after=state+2; crossed=after//5-state//5
 if crossed: state=after%5; healed+=crossed
 else: state=after
 seq.append(state)
if seq[:3]!=[2,4,1] or healed!=1: errs.append("book simulation unexpected "+str(seq))
if (0+2)//2-(0//2)!=1: errs.append("lasting clamp math")
# built dll freshness and content (if ilspy available)
dll=ROOT.parent/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"
if dll.exists():
 if dll.stat().st_mtime < (SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").stat().st_mtime: errs.append("DLL older than 094 source: rerun csc")
 il=ROOT.parent.parent/"final"/"核心"/"研究笔记"/"decompile"/"tools"/"ilspycmd.exe"
 if il.exists():
  out=subprocess.run([str(il),"-t","HextechRunes.RzdiyHex094Rune",str(dll)],capture_output=True,text=True,encoding="utf-8",errors="ignore",timeout=120).stdout
  if "BookOfFiveRings &&" not in out or "CreatureCmd.Heal" not in out: errs.append("DLL 094 missing Book fix")
  if "RzdiyLastingCandyPower" not in out: errs.append("DLL 094 missing LastingCandy buff")
  out2=subprocess.run([str(il),"-t","HextechRunes.RzdiyLastingCandyPower",str(dll)],capture_output=True,text=True,encoding="utf-8",errors="ignore",timeout=60).stdout
  if "class RzdiyLastingCandyPower" not in out2: errs.append("DLL missing RzdiyLastingCandyPower class")
print("round78 094 BookOfFiveRings/LastingCandy gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
