#!/usr/bin/env python3
"""2026-12-22 round131: 火堆地图兼容（boss前快路径 + 重访已访问节点）与 弑神者 093 只对非爪牙敌人."""
import pathlib,hashlib,json,zipfile,sys,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
# ---- map compat source ----
m=(SRC/"src/Map/HextechMapAugmentation.cs").read_text(encoding="utf-8")
for n in ["HextechMapBossRestTravelCompat","HextechMapRevisitCompat","[HarmonyPatch(typeof(NMapScreen), \"RecalculateTravelability\")]","runState.Map.GetRowCount() - 1","point.PointType != MapPointType.RestSite","MapTravel.GetTravelablePointsFrom(runState, point)","node.State = MapPointState.Travelable","_runState","_mapPointDictionary","[HarmonyPatch(typeof(RunState), nameof(RunState.AddVisitedMapCoord))]","VisitedMapCoordsField","list.Add(coord)","NextRoomIdProperty?.SetValue(__instance, 0)","__result = true;"]:
 if n not in m: errs.append("map compat missing: "+n)
if "去重" in m and "追加而非去重" not in m: errs.append("revisit comment missing")
if "if (!visited.Contains(coord) || __instance.CurrentMapCoord == coord)" not in m: errs.append("revisit prefix guard missing")
# original map fire hooks retained + 062 append still present
f47=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_047_069.cs").read_text(encoding="utf-8"); f70=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
for n in ["RzdiyHex072TravelPatch","sideways-travel","RzdiyHex073Rune","ShouldAllowFreeTravel","RzdiyHex062Rune","AppendRestSiteLayersBeforeBoss"]:
 if n not in f47: errs.append("047_069 missing "+n)
for n in ["RestSiteBacktrackPatch","rest-site-backtrack","rzdiy-hex074.rest-site-backtrack"]:
 if n not in f70: errs.append("070_092 missing "+n)
if "ShouldAllowFreeTravel()" not in f47: errs.append("073 free travel missing")
# ---- 093 non-minion ----
i=f70.index("public sealed partial class RzdiyHex093Rune"); j=f70.index("/// <summary>所有遗物每回合计数额外加二",i); b=f70[i:j]
for n in ["private static bool IsNonMinionEnemy(Creature target)","target.Side == CombatSide.Enemy && target.Powers.All(static power => power.ShouldOwnerDeathTriggerFatal())","|| !IsNonMinionEnemy(target)","DoomNonMinionPreKillCombatIds","bool nonMinion = DoomNonMinionPreKillCombatIds.Remove(combatId);","|| !nonMinion","if (IsNonMinionEnemy(creature))"]:
 if n not in b: errs.append("093 non-minion missing: "+n)
if b.count("DoomNonMinionPreKillCombatIds.Clear();")<2: errs.append("nonminion set not cleared")
if "|| !nonMinion\n\t\t\t\t|| !_rewardedDoomKillIds.Add(combatId)" not in b: errs.append("nonminion not guarding AfterDiedToDoom")
# ---- descriptions 11 locale + workbook ----
locdir=SRC/"assets/localization"; locs={d.name:json.loads((d/"relics.json").read_text(encoding="utf-8")) for d in locdir.iterdir() if d.is_dir()}
if len(locs)!=11: errs.append("locale count")
for name,jj in locs.items():
 s=jj.get("RZDIY_HEX093_RUNE.description","")
 if "当你击杀非爪牙敌人并且没有伤害溢出时" not in s: errs.append(name+" 093 非爪牙 desc missing")
 if "当你击杀敌人并且" in s: errs.append(name+" 093 old desc remains")
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); s=wb["新增海克斯"]; ic=wb["图标与描述"]; rec=wb["改动记录"]; sp=wb["填写规范（必做前置）"]
zh=locs["zhs"]["RZDIY_HEX093_RUNE.description"]
if str(s.cell(125,8).value or "")!=zh: errs.append("H125 != zhs description")
if "非爪牙敌人" not in str(s.cell(125,5).value or ""): errs.append("E125 非爪牙 not preserved")
blk=[str(ic.cell(r,2).value or "") for r in range(1,ic.max_row+1) if str(ic.cell(r,2).value or "").startswith("124. 弑神者 ")]
if not blk or "非爪牙敌人" not in blk[0]: errs.append("block127 非爪牙 missing")
allrec="\n".join(str(rec.cell(r,c).value or '') for r in range(1,rec.max_row+1) for c in range(1,rec.max_column+1)); allspec="\n".join(str(sp.cell(r,c).value or '') for r in range(1,sp.max_row+1) for c in range(1,sp.max_column+1))
for tag in ["round131","非爪牙","ShouldOwnerDeathTriggerFatal","第二次进入火堆"]:
 if tag not in allrec: errs.append("record missing "+tag)
if "一百二十一" not in allspec: errs.append("spec 121 missing")
# ---- artifacts ----
h=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"); pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if h!="15dd7015606419fb160a5f0112c14612b728b3f5809935630fe05fce861ea754": errs.append("DLL hash")
if (W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll").stat().st_size!=574976: errs.append("DLL size")
if ph!="3bea100c2af7d4a6b788a0b3bc0e2f832a183b6719e418ece4e8403257260173": errs.append("PCK hash")
if pck.stat().st_size!=7786012: errs.append("PCK size")
pb=pck.read_bytes()
if "当你击杀非爪牙敌人并且".encode() not in pb: errs.append("PCK missing 非爪牙")
if "当你击杀敌人并且".encode() in pb: errs.append("PCK old 弑神者 text remains")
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
if not (W/"out"/"round131_fire_map_093_nonminion_20261222.md").exists(): errs.append("audit missing")
print("round131 fire-map + 093 non-minion gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",h[:12],"pck",ph[:12],"zip",z.stat().st_size)
for e2 in errs[:60]: print("ERR",e2)
sys.exit(1 if errs else 0)
