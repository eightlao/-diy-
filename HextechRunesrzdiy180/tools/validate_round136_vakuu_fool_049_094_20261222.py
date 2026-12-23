#!/usr/bin/env python3
"""2026-12-22 round136: 瓦库收藏可重复 + Fool/049 跨角色修复 + 094 计数审计修复."""
import pathlib,hashlib,json,zipfile,sys
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
t=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
t24=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_024_046.cs").read_text(encoding="utf-8")
tcat=(SRC/"src/Content/RzdiyBatchCatalog.cs").read_text(encoding="utf-8")
tg=(SRC/"src/Hooks/PackCrossCharacterEffectGuardPatch.cs").read_text(encoding="utf-8")
# 1 025 repeat
b25=t24[t24.index("public sealed partial class RzdiyHex025Rune"):t24.index("public sealed partial class RzdiyHex026Rune")]
if "unowned" in b25: errs.append("025 unowned preference still present")
if "List<RelicModel> candidates = pool;" not in b25: errs.append("025 full pool candidates missing")
if "round136：用户要求" not in b25: errs.append("025 round136 comment missing")
# 2 cross-character
for n in ['["IsFoolPlayer"] =','IsFoolPlayerForEffect','PatchFoolGuardMethods','ContainsToken(il, token)','typeof(Fool)']:
 if n not in tg: errs.append("Fool guard patch missing "+n)
if "player.RunState.CurrentActIndex == 0" in tg: pass
if "RzdiyHexCrossCharacterSupport.GetPlayerCharacterPool" in t and "PlayerRuneCharacterPool.Fool" not in t: errs.append("Fool player pool mapping missing")
i=t.index("private static PlayerRuneCharacterPool? GetPlayerCharacterPool"); j=t.index("private static bool IsAvailable(Type",i); clause=t[i:j]
if "GetId<Fool>()" not in clause: errs.append("Fool branch not in GetPlayerCharacterPool")
seg=t[t.index("internal static bool IsOtherCharacterExclusiveType"):t.index("internal static List<Type> GetOtherCharacterExclusiveTypes")]
if "RzdiyBatchCatalog.GetCharacterPool(runeType)" not in seg: errs.append("CharacterPools classification missing")
if "return !IsAvailable(runeType, player);" in seg: errs.append("old !IsAvailable classification remains")
if "GetCharacterPool(Type runeType)" not in tcat: errs.append("catalog GetCharacterPool missing")
b49=t24[t24.index("public sealed partial class RzdiyHex049Rune"):t24.index("public sealed partial class RzdiyHex050Rune")]
for n in ["IsStrikeTarget(CardModel card)","IsDefendTarget(CardModel card)",'StartsWith("STRIKE_"','StartsWith("DEFEND_"','Rzdiy049", $"transform targets=']:
 if n not in b49: errs.append("049 fallback/log missing "+n)
# 3 094
i=t.index("public sealed partial class RzdiyHex094Rune"); j=t.index("/// <summary>每当你有卡牌被删除时",i); b=t[i:j]
for n in ["relic is HextechRelicBase || HextechRunesApi.IsHextechRelic(relic)","!HextechRunesApi.IsHextechRelic(relic)","if (relic is LetterOpener)","RzdiyHex094LetterOpenerLateBumpPatch","AfterSideTurnStart","TurnNumber == 1","relic is MegaCrit.Sts2.Core.Models.Relics.PaelsLegion)","WriteIntCounter(relic, propertyName, after % threshold);","BindingFlags.DeclaredOnly","IsAuxiliaryCounterMember(relic, property.Name)","IsAuxiliaryCounterMember(relic, field.Name)","EtherealCount","TreasureRoomsEntered","RelicStatus statusBefore = relic.Status;","relic.Status = statusBefore;"]:
 if n not in b and n not in t: errs.append("094 fix missing "+n)
if "case PollinousCore core:\n\t\t\t\tWriteIntCounter(relic, propertyName, 0);" in b: errs.append("PollinousCore still writes 0")
if b.count("BindingFlags.DeclaredOnly")<2: errs.append("DeclaredOnly not on both properties+fields")
if "if (relic is LetterOpener)\n\t\t\t{\n\t\t\t\tcontinue;" not in b: errs.append("LetterOpener skip not in main loop")
# artifacts
hd=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"); pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if hd!="15dd7015606419fb160a5f0112c14612b728b3f5809935630fe05fce861ea754": errs.append("DLL hash")
if (W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll").stat().st_size!=574976: errs.append("DLL size")
if ph!="3bea100c2af7d4a6b788a0b3bc0e2f832a183b6719e418ece4e8403257260173": errs.append("PCK hash")
if pck.stat().st_size!=7786012: errs.append("PCK size")
for mp in [SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest")]:
 if json.loads(mp.read_text(encoding="utf-8-sig"))["variants"][0]["sha256"]!=hd: errs.append("manifest "+str(mp))
for pp in [SRC/".build"/"dist"/"HextechRunesrzdiy180.pck",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck")]:
 if pp.exists() and sha(pp)!=ph: errs.append("pck sync "+str(pp))
for dp in [pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll")]:
 if not dp.exists() or sha(dp)!=hd: errs.append("dll sync "+str(dp))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
 if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("zip pck")
 if hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=hd: errs.append("zip dll")
if z.stat().st_size!=6978682: errs.append("zip size")
if not (W/"out"/"round136_vakuu_ribbit049_094_audit_20261222.md").exists(): errs.append("audit missing")
print("round136 vakuu/Fool/049/094 audit gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",hd[:12],"zip",z.stat().st_size)
for e2 in errs[:60]: print("ERR",e2)
sys.exit(1 if errs else 0)
