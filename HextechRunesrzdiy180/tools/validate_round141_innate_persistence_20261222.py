#!/usr/bin/env python3
"""2026-12-22 round141: BottledStorm 固有持久化 + 035/036 CosplayInnate net-ID 载体 + 035 null guard."""
import pathlib,hashlib,json,zipfile,sys
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
bs=(SRC/"src/Runes/BottledStormRune.cs").read_text(encoding="utf-8")
for n in ["[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]","private int SavedCosplayInnateMarker","get => 0;","HextechRunesApi.TrackPersistentInnate(card);","HextechRunesApi.IsPersistentInnateTracked(deckVersion)","HextechRunesApi.RestorePersistentInnate(card);","HextechRunesApi.TrackPersistentInnate","deckVersion.Keywords.Contains(CardKeyword.Innate)"]:
 if n not in bs: errs.append("BottledStorm missing "+n)
if "SavedCosplayInnateMarker" not in bs: errs.append("carrier name missing")
# carrier is exactly a property name that is global; ensure not only in comment: attr adjacent to private property
if "[SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]\n\tprivate int SavedCosplayInnateMarker" not in bs: errs.append("carrier attribute not adjacent to property")
t=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_024_046.cs").read_text(encoding="utf-8")
i=t.index("public sealed partial class RzdiyHex035Rune"); j=t.index("public sealed partial class RzdiyHex037Rune",i); b35=t[i:j]
if "if (transformed == null) continue;" not in b35: errs.append("035 transform null guard missing")
if "HextechRunesApi.TrackPersistentInnate(transformed);" not in b35: errs.append("035 TrackPersistentInnate missing")
if "HextechRunesApi.IsPersistentInnateTracked(card.DeckVersion)" not in b35: errs.append("035 restore missing")
en=(SRC/"src/EnemyHexes/RzdiyBatchEnemyHexes.cs").read_text(encoding="utf-8")
i2=en.index("internal static class RzdiyHex036Activation"); j2=en.index("public sealed class RzdiyHex042EnemyPower",i2); b36=en[i2:j2]
if "HextechRunesApi.TrackPersistentInnate(transformed);" not in b36: errs.append("036 TrackPersistentInnate missing")
if "HextechRunesApi.RestorePersistentInnate(card);" not in b36: errs.append("036 restore missing")
# the marker name is a global recorded name, so one carrier anywhere (BottledStorm) covers 035/036 too.
# ensure no other dynamic HextechCardSavedProps key without a [SavedProperty] placeholder among the known keys
up=W/"repo"/"HextechRunes"/"src"
alltext=""
for root in [up, SRC/"src"]:
 for p in root.rglob("*.cs"): alltext+=p.read_text(encoding="utf-8",errors="ignore")+"\n"
for placeholder in ["SavedThoughtOverwriteEtherealMarker","SavedCurtainCallRetainMarker","SavedCosplayInnateMarker","SavedCorruptedBranchInnateMarker","SavedUndyingUpgradeEtherealMarker","HextechSelfUpgradeDamageBonus","HextechSelfUpgradeBlockBonus"]:
 if alltext.count("int "+placeholder) < 1: errs.append("no [SavedProperty]-style carrier for "+placeholder)
# artifacts
hd=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"); pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if hd!="15dd7015606419fb160a5f0112c14612b728b3f5809935630fe05fce861ea754": errs.append("DLL hash")
if (W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll").stat().st_size!=574976: errs.append("DLL size")
if ph!="3bea100c2af7d4a6b788a0b3bc0e2f832a183b6719e418ece4e8403257260173": errs.append("PCK hash")
for mp in [SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest")]:
 if json.loads(mp.read_text(encoding="utf-8-sig"))["variants"][0]["sha256"]!=hd: errs.append("manifest "+str(mp))
for dp in [pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll")]:
 if not dp.exists() or sha(dp)!=hd: errs.append("dll sync "+str(dp))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
 if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("zip pck")
 if hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=hd: errs.append("zip dll")
if z.stat().st_size!=6978682: errs.append("zip size")
if not (W/"out"/"round141_innate_persistence_netid_20261222.md").exists(): errs.append("audit missing")
print("round141 innate persistence/netid gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",hd[:12],"zip",z.stat().st_size)
for e2 in errs[:60]: print("ERR",e2)
sys.exit(1 if errs else 0)
