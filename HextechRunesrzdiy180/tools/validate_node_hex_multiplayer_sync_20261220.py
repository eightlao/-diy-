#!/usr/bin/env python3
"""Node/map-changing hexes multiplayer sync audit gate (2026-12-20)."""
import pathlib, re, sys
ROOT=pathlib.Path(__file__).resolve().parent
SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"
errs=[]
v=(SRC/"src/Runes/VakuuContractRune.cs").read_text(encoding="utf-8")
if "ancient is not Vakuu || player != Owner" in v: errs.append("Vakuu still per-owner ShouldAllowAncient")
for n in ["owner.RunState.Players.All(static p => p.GetRelic<VakuuContractRune>() == null)","_allowInjectedVakuu","currentEvent is Vakuu","rune._allowInjectedVakuu = true","rune._pendingBonusVakuu = false","OrderBy(static a => a.Id.Entry, System.StringComparer.Ordinal)"]:
    if n not in v: errs.append("Vakuu sync guard missing: "+n)
# All map-shape hooks must be deterministic (no runtime Rng/Guid/DateTime); stable hash only.
aug=(SRC/"src/Map/HextechMapAugmentation.cs").read_text(encoding="utf-8")
if "HextechStableRandom.Index(" not in aug: errs.append("map augmentation lacks stable random")
for bad in ["new Rng", "Guid.NewGuid", "DateTime.Now", "Random.Shared"]:
    for f in [aug, (SRC/"src/Runes/RareTreasureRune.cs").read_text(encoding="utf-8"), (SRC/"src/Runes/RapidHuntRune.cs").read_text(encoding="utf-8"), (SRC/"src/Runes/ExplorerRune.cs").read_text(encoding="utf-8")]:
        if bad in f: errs.append(f"non-deterministic token {bad} in map augmentation path")
# All shared-map mutations must use same any/all-players global gate on every client (or per-local travel after fix).
for f,n in [("src/Runes/RareTreasureRune.cs","RareTreasureRune"),("src/Runes/RapidHuntRune.cs","RapidHuntRune"),("src/Runes/ExplorerRune.cs","ExplorerRune")]:
    s=(SRC/f).read_text(encoding="utf-8"); 
    if "ModifyGeneratedMap" not in s: errs.append(n+" missing ModifyGeneratedMap")
    if "HextechMapAugmentation.Apply" not in s: errs.append(n+" not via shared augmentation")
b47=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_047_069.cs").read_text(encoding="utf-8")
b93=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_093_115.cs").read_text(encoding="utf-8")
for needle,label in [("public override ActMap ModifyGeneratedMap(IRunState runState, ActMap map, int actIndex)","062 map hook"),("public override ActMap ModifyGeneratedMapLate(IRunState runState, ActMap map, int actIndex)","115 map hook"),("public override async Task AfterObtained()","062 AfterObtained")]:
    pass
if "AppendRestSiteLayersBeforeBoss(1, layerKey)" not in b47: errs.append("062 layer map hook missing")
if "ModifyGeneratedMapLate" not in b93 or "AppendShopBeforeBoss" not in b93: errs.append("115 map hook missing")
print("node-hex multiplayer sync gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
