#!/usr/bin/env python3
"""2026-12-22 13:45 round130: 蓝烛药箱×死灵诅咒×痛苦永存——真实消耗触发后在 AfterCardExhausted 链末尾回手."""
import pathlib,hashlib,json,zipfile,sys,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
f=(SRC/"src/EnemyHexes/RzdiyBatchEnemyHexes.cs").read_text(encoding="utf-8")
if "RzdiyHex125ExhaustPatch" in f: errs.append("old 125 Exhaust prefix class still present")
if "HarmonyPatch(typeof(CardCmd), nameof(CardCmd.Exhaust)" in f: errs.append("125 still prefixes CardCmd.Exhaust")
if "RzdiyHex125ExhaustReturnPatch" not in f: errs.append("new 125 return patch missing")
i=f.index("public sealed class RzdiyHex125EnemyPower"); j=f.index("internal static class RzdiyHex125ExhaustHook",i); p125=f[i:j]
if "TryModifyKeywordsInCombat" in p125 or "keywords.Remove(CardKeyword.Exhaust)" in p125: errs.append("125 still removes Exhaust keyword")
if "RzdiyHex125EnemyPower : PowerModel" not in p125: errs.append("125 power marker missing")
seg=f[f.index("internal static class RzdiyHex125ExhaustReturnPatch"):f.index("public sealed class RzdiyHex126EnemyPower")]
for n in ["Postfix(CardModel card, ref Task __result)","__result = ReturnToHandAfterExhaustAsync(__result, card);","await original;","card.Pile == null || card.Pile.Type == PileType.Hand","await CardPileCmd.Add(card, PileType.Hand);","HextechLog.Info(\"RzdiyHex125\""]:
 if n not in seg: errs.append("125 return patch missing: "+n)
if "TaskHelper.RunSafely(CardPileCmd.Add(card, PileType.Hand))" in f: errs.append("old fire-and-forget fallback remains")
# necronomicurse robust return
e=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_001_023_Extra.cs").read_text(encoding="utf-8")
i=e.index("public sealed class RzdiyNecronomicurseCard"); j=e.index("public sealed class RzdiyLessonLearnedCard",i); nblk=e[i:j]
if "Pile?.Type != PileType.Exhaust" in nblk: errs.append("Necro strict Exhaust-pile condition remains")
for n in ["ReferenceEquals(card, this)","card.Pile == null","card.Pile.Type == PileType.Hand","await CardPileCmd.Add(this, PileType.Hand);"]:
 if n not in nblk: errs.append("Necro return missing: "+n)
# official BlueCandle untouched & still does playable/0-cost/exhaust result
bc=(W/"repo"/"HextechRunes"/"src"/"Runes"/"BlueCandleMedkitRune.cs").read_text(encoding="utf-8")
for n in ["TryModifyKeywordsInCombat","keywords.Remove(CardKeyword.Unplayable)","ModifyCardPlayResultPileTypeAndPositionCompat","PileType.Exhaust"]:
 if n not in bc: errs.append("BlueCandle missing "+n)
if "RzdiyHex125" in bc: errs.append("BlueCandle modified unexpectedly")
# 130 replay effect kept and guarded
r130=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_116_136.cs").read_text(encoding="utf-8")
i=r130.index("public sealed partial class RzdiyHex130Rune"); j=r130.index("public sealed partial class RzdiyHex131Rune",i); b130=r130[i:j]
for n in ["AfterCardExhausted","_replayingCards.Add(card)","CardCmd.AutoPlay"]:
 if n not in b130: errs.append("130 replay guard missing "+n)
# workbook notes/record/spec
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); s=wb["新增海克斯"]; rec=wb["改动记录"]; sp=wb["填写规范（必做前置）"]
if "round130" not in str(s.cell(157,10).value or ""): errs.append("125 note missing round130")
if "round130" not in str(s.cell(50,10).value or ""): errs.append("dead curse note missing round130")
allrec="\n".join(str(rec.cell(r,c).value or '') for r in range(1,rec.max_row+1) for c in range(1,rec.max_column+1)); allspec="\n".join(str(sp.cell(r,c).value or '') for r in range(1,sp.max_row+1) for c in range(1,sp.max_column+1))
for tag in ["round130","RzdiyHex125ExhaustReturnPatch","AfterCardExhausted","蓝烛药箱"]:
 if tag not in allrec: errs.append("record missing "+tag)
if "一百二十" not in allspec: errs.append("spec 120 missing")
# artifacts
h=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"); pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if h!="15dd7015606419fb160a5f0112c14612b728b3f5809935630fe05fce861ea754": errs.append("DLL hash")
if (W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll").stat().st_size!=574976: errs.append("DLL size")
if ph!="3bea100c2af7d4a6b788a0b3bc0e2f832a183b6719e418ece4e8403257260173": errs.append("PCK hash")
if pck.stat().st_size!=7786012: errs.append("PCK size")
for mp in [SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest")]:
 if json.loads(mp.read_text(encoding="utf-8-sig"))["variants"][0]["sha256"]!=h: errs.append("manifest "+str(mp))
for pp in [SRC/".build"/"dist"/"HextechRunesrzdiy180.pck",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck")]:
 if pp.exists() and sha(pp)!=ph: errs.append("pck sync "+str(pp))
for dp in [pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll")]:
 if not dp.exists() or sha(dp)!=h: errs.append("dll sync "+str(dp))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
 if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("zip pck")
 if hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=h: errs.append("zip dll")
if z.stat().st_size!=6978682: errs.append("zip size")
if not (W/"out"/"round130_125_exhaust_return_20261222.md").exists(): errs.append("audit missing")
print("round130 125 exhaust-return gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",h[:12],"zip",z.stat().st_size)
for e2 in errs[:60]: print("ERR",e2)
sys.exit(1 if errs else 0)
