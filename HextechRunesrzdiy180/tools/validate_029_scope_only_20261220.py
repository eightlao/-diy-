#!/usr/bin/env python3
"""2026-12-20 升级:新生之喜 scope audit: only BundleOfJoy.OnPlay, no other card generation leak."""
import pathlib, re, sys
ROOT=pathlib.Path(__file__).resolve().parent
SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"
errs=[]
src_files=list((SRC/"src").rglob("*.cs"))
all_src="\n".join(p.read_text(encoding="utf-8") for p in src_files)
# 1. only one OnPlay patch and it is BundleOfJoy's.
onplay_patches=[p for p in src_files if '[HarmonyPatch(typeof(BundleOfJoy), "OnPlay")]' in p.read_text(encoding="utf-8")]
if len(onplay_patches)!=1: errs.append("expected exactly one BundleOfJoy.OnPlay patch")
other_onplay=re.findall(r'\[HarmonyPatch\(typeof\(([^)]+)\),\s*"OnPlay"',all_src)
if other_onplay!=["BundleOfJoy"]: errs.append(f"OnPlay patches not exclusively BundleOfJoy: {other_onplay}")
if re.search(r'HarmonyPatch\(typeof\((?:CardFactory|CardModel|AbstractModel)\).*?[\" ]OnPlay|HarmonyPatch\(typeof\(CardFactory\)',all_src): errs.append("broad CardFactory/CardModel OnPlay patch exists")
# 2. decomp: BundleOfJoy sealed, no subclasses.
decomp=ROOT.parents[1]/"final"/"核心"/"参考工程"/"当前API反编译参考_v0.115.0_ILSpy"/"MegaCrit"/"sts2"/"Core"
bj=decomp/"Models"/"Cards"/"BundleOfJoy.cs"
if bj.exists():
    b=bj.read_text(encoding="utf-8")
    if "public sealed class BundleOfJoy" not in b: errs.append("BundleOfJoy not sealed or changed")
    subs=[]
    for p in (decomp/"Models").rglob("*.cs"):
        t=p.read_text(encoding="utf-8")
        if re.search(r':\s*BundleOfJoy\b',t): subs.append(p.name)
    if subs: errs.append(f"BundleOfJoy subclasses found: {subs}")
# 3. 029 guard and locality.
p=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_024_046.cs").read_text(encoding="utf-8")
i=p.index("public sealed partial class RzdiyHex029Rune"); j=p.index("public sealed partial class RzdiyHex030Rune",i); part=p[i:j]
if "owner.GetRelic<RzdiyHex029Rune>() == null" not in part: errs.append("029 missing owner-only guard")
if "BundleOfJoyAncientGenerationPatch" not in part: errs.append("029 patch missing")
if "BuildCombinedGenerationPool" not in part: errs.append("029 combined pool helper missing")
if part.count("BuildCombinedGenerationPool(")!=2: errs.append("combined pool helper not definition+single call")
if "private static List<CardModel> BuildCombinedGenerationPool" not in part: errs.append("helper not private")
# only our 029 code uses CardFactory.FilterForCombat; other ColorlessCardPool usages are untouched read-only paths.
if all_src.count("CardFactory.FilterForCombat(")!=1: errs.append("FilterForCombat used outside 029 scope")
# no global CardPool mutation: our 029 source does not assign to ModelDb.CardPool<> nor mutate a shared list.
if re.search(r'ModelDb\.CardPool\s*<.*?>\s*\(\)[^;]{0,80}\.(Add|Remove|Clear)\b',part): errs.append("029 mutates shared CardPool")
# quick text invariants: text untouched (not asked to change)
for needle in ["可以额外随机生成先古卡"]:
    if needle not in p: errs.append("029 text/summary missing")
print("029 scope-only gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
