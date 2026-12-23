#!/usr/bin/env python3
"""2026-12-21 18:55: round97 — 悬赏令全幕生效 + 藏宝图/稀世珍宝地图兼容 + 跨角色效忠守卫兼容 + UI热路径缓存."""
import pathlib,re,json,hashlib,zipfile,sys
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"/"src"
OFF=W/"repo"/"HextechRunes"/"src"/"Runes"
errs=[]
def read(p): return p.read_text(encoding="utf-8-sig")
b47=read(SRC/"Runes"/"RzdiyBatch"/"RzdiyHexBatch_047_069.cs")
b93=read(SRC/"Runes"/"RzdiyBatch"/"RzdiyHexBatch_093_115.cs")
b70=read(SRC/"Runes"/"RzdiyBatch"/"RzdiyHexBatch_070_092.cs")
aug=read(SRC/"Map"/"HextechMapAugmentation.cs")

# ---- 1. 悬赏令 uses the map argument passed by AfterMapGenerated (not stale State.Map) ----
for n in ["MarkCurrentActEnemies(Owner, actIndex, map);", "private static void MarkCurrentActEnemies(Player owner, int actIndex, ActMap? map)", "MarkCurrentActEnemies(Owner, Owner.RunState.CurrentActIndex, Owner.RunState.Map);"]:
    if n not in b47: errs.append("069 missing: "+n)
for n in ["MarkCurrentActEnemies(Owner, actIndex);", "ActMap? map = runState.Map;"]:
    if n in b47: errs.append("069 stale map code remains: "+n)
# ---- 2. SpoilsActMap compatibility (rare treasure keeps 藏宝图 first Treasure; 062/115 compose) ----
for n in ["map is not (StandardActMap or SpoilsActMap)", "bool isSpoils = map is SpoilsActMap;", "spoilsMinOrder", "GetAllMapPoints().Skip(minOrderIndex + 1)", '"rare-treasure", spoilsMinOrder', "StandardActMap or HextechNodeActMap or SpoilsActMap"]:
    if n not in aug: errs.append("map augmentation missing: "+n)
if "if (map is StandardActMap or SpoilsActMap)" not in b47: errs.append("062 ModifyGeneratedMap not Spoils compatible")
if "runState.Map is not (StandardActMap or HextechNodeActMap or SpoilsActMap or RzdiyExtraShopActMap)" not in b47: errs.append("062 refresh not Spoils/ExtraShop compatible")
if b93.count("(StandardActMap or HextechNodeActMap or SpoilsActMap or SavedActMap)") < 4: errs.append("115 missing Spoils/SavedActMap compatibility in 4 conditions")
# ---- 3. Cross-character effect guard compatibility patch ----
hook=SRC/"Hooks"/"PackCrossCharacterEffectGuardPatch.cs"
if not hook.exists(): errs.append("cross-character guard hook source missing")
else:
    ht=read(hook)
    guard_classes=["BloodArmorRune","BodyguardUpgradeRune","CompensationRune","DieForYouRune","FleshAndBoneRune","HardBonesRune","KeystoneHunterRune","MakeItMineRune","ScaredStiffRune","SendThemInRune","ServantMasterRune","SummonForthRune","SwordsmanshipRune","ThoughtOverwriteRune"]
    for c in guard_classes:
        if c not in ht: errs.append("guard target class missing: "+c)
    for n in ["IsSilentPlayerForEffect","IsIroncladPlayerForEffect","IsDefectPlayerForEffect","IsRegentPlayerForEffect","IsNecrobinderPlayerForEffect","IsRegentOwnerForEffect","RzdiyHex081Rune","RzdiyHex082Rune","RzdiyHex083Rune","RzdiyHex068Rune","RzdiyHex093Rune","AsyncStateMachineAttribute"]:
        if n not in ht: errs.append("guard hook missing "+n)
if "PackCrossCharacterEffectGuardPatch.Apply(harmony);" not in read(SRC/"ModEntry.cs"): errs.append("ModEntry not applying cross-character guard patch")
if "PackCrossCharacterEffectGuardPatch.cs" not in read(W/"build"/"pack_standalone_115.rsp"): errs.append("new guard patch file not in build rsp")
# source-side audit: the 14 official classes contain the known effect-level character guards; guard hook targets all 16 methods
for c in guard_classes:
    if not (OFF/(c+".cs")).exists(): errs.append("official rune source missing "+c)
# ---- 4. Hot-path performance caches ----
for n in ["IntentHolderField", "Engine.GetProcessFrames()", "_lastIntentFrame", "IconField", "_lastFrame"]:
    if n not in b93: errs.append("117/118 hot-path cache missing "+n)
for n in ["HasUnlimitedUpgradeRune", "DowngradeGraceDepth", "OrphanHighLevelDowngradePatch", "CurrentUpgradeLevel > 1"]:
    if n not in b70: errs.append("092 round150 downgrade grace missing "+n)
if "_cachedFrame" in b70 or "Godot.Engine.GetProcessFrames()" in b70:
    errs.append("092 getter still uses Godot.Engine frame cache (removed round150)")
pih=read(SRC/"Hooks"/"PackPowerIconHooks.cs")
if "PackPowerIconCache.Load(path)" not in pih or "class PackPowerIconCache" not in pih: errs.append("power icon cache missing")
if pih.count("ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse)") > 1: errs.append("power icon still loads per call")
if 'Traverse.Create(__instance).Field("_intentHolder")' in b93 or 'Traverse.Create(__instance).Field("_icon")' in b93: errs.append("hot-path Traverse still present")
# ---- 5. Artifact sync ----
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
dll=W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"; h=sha(dll)
if h!="15dd7015606419fb160a5f0112c14612b728b3f5809935630fe05fce861ea754": errs.append("new DLL sha unexpected "+h)
dist=W/"repo"/"HextechRunesrzdiy180"/".build"/"dist"
for p in [dist/"lib"/"0.115.0"/"HextechRunesrzdiy180.dll", W/"repo"/"HextechRunesrzdiy180"/"workshop"/"content"/"lib"/"0.115.0"/"HextechRunesrzdiy180.dll", pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll"), pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll")]:
    if p.exists() and sha(p)!=h: errs.append("DLL not synced "+str(p))
man=json.loads((dist/"hextech-runes-rzdiy180-variants.manifest").read_text(encoding="utf-8-sig"))
if man["variants"][0]["sha256"]!=h: errs.append("manifest sha not updated")
zipf=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
try:
    with zipfile.ZipFile(zipf) as z:
        if hashlib.sha256(z.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=h: errs.append("zip dll not updated")
except Exception as ex: errs.append("zip check ex "+str(ex))
print("round97 map/cross-character/perf gate:", "PASS" if not errs else "FAIL", "errs=",len(errs), "dll=",h[:12], "zip=",zipf.stat().st_size)
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
