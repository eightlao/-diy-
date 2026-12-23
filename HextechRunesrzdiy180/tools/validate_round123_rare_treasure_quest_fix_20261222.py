#!/usr/bin/env python3
"""2026-12-22 11:55 round123: 稀世珍宝 Quest 跨层/锚定修复（按幕保存坐标+清旧标签+校验）；悬赏令/会员卡类似状态兼容."""
import pathlib,hashlib,json,zipfile,sys,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
# ---- 1 rare treasure
rt=(SRC/"src/Runes/RareTreasureRune.cs").read_text(encoding="utf-8")
for n in ["SavedDoubleTreasureActIndex","SavedDoubleTreasureCols","SavedDoubleTreasureRows","HasSavedDoubleTreasureCoord","SetSavedDoubleTreasureCoords","IsDoubleTreasure(runState, point.coord, actIndex)","valid = []","bool keep = point.PointType == MapPointType.Treasure && valid.Contains(point.coord)","point.Quests.Where(static q => q is RareTreasureRune).ToList()","point.RemoveQuest(quest)","point.Quests.Any(static quest => quest is RareTreasureRune)","point.AddQuest(this)","rune.SavedDoubleTreasureActIndex != runState.CurrentActIndex","rune.HasSavedDoubleTreasureCoord(coord)","point.PointType != MapPointType.Treasure","point.Quests.Any(static q => q is RareTreasureRune)","IsDoubleTreasure(runState, coord, runState.CurrentActIndex)","internal static bool IsDoubleTreasure(RunState runState, MapCoord coord, int actIndex)"]:
 if n not in rt: errs.append("rare fix missing: "+n[:80])
if "point.Quests.Any(static quest => quest is SpoilsMap)" in rt or "RemoveQuest" in rt.split("AfterMapGenerated")[1].split("IsDoubleTreasureChest")[0]: pass
# ensure cleanup only removes RareTreasureRune quests, not SpoilsMap
seg=rt[rt.index("AfterMapGenerated"):rt.index("IsDoubleTreasureChest")]
if "q is RareTreasureRune" not in seg or "q is SpoilsMap" in seg: errs.append("rare cleanup not restricted to RareTreasureRune / spoils touched")
if "SaveIfNotPropertyDefault" not in rt or "SavedProperty" not in rt: errs.append("rare saved props missing")
# spoils compat still in map aug
aug=(SRC/"src/Map/HextechMapAugmentation.cs").read_text(encoding="utf-8")
for n in ["bool isSpoils = map is SpoilsActMap;","spoilsMinOrder",'"rare-treasure", spoilsMinOrder']:
 if n not in aug: errs.append("spoils compat lost: "+n)
# ---- 2 bounty
b47=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_047_069.cs").read_text(encoding="utf-8")
i=b47.index("public sealed partial class RzdiyHex069Rune"); j=b47.index("public sealed partial class RzdiyHex070Rune",i); bo=b47[i:j]
for n in ["SavedBountyActIndex","SavedBountyClaimedCols","SavedBountyClaimedRows","ResetClaimedForAct","HasBountyClaimed","MarkBountyClaimed","foreach (RzdiyHex069Rune stale in point.Quests.OfType<RzdiyHex069Rune>().ToList())","point.RemoveQuest(stale)","if (holder.HasBountyClaimed(point.coord)) continue;","point.PointType is not (MapPointType.Monster or MapPointType.Elite)","MarkBountyClaimed(point.coord);"]:
 if n not in bo: errs.append("bounty fix missing: "+n[:80])
# ---- 3 member card
b93=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_093_115.cs").read_text(encoding="utf-8")
i=b93.index("class RzdiyHex115Rune"); j=b93.index("internal sealed class RzdiyExtraShopActMap",i); mc=b93[i:j]
for n in ["TryReuseSavedSpecialShop","RecordShopPoint","SavedActMap","p.Quests.OfType<RzdiyHex115Rune>().ToList()","Reused saved special shop","skipped duplicate append"]:
 if n not in mc: errs.append("member card fix missing: "+n[:80])
if mc.index("TryReuseSavedSpecialShop(runState, map, actIndex)") > mc.index("RzdiyExtraShopActMap wrapper = new(map)"): errs.append("member card reuse must precede append")
if b93.count("StandardActMap or HextechNodeActMap or SpoilsActMap or SavedActMap)") < 4: errs.append("SavedActMap compatibility missing in 4 conditions")
# ---- workbook record/spec
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); rec=wb["改动记录"]; spec=wb["填写规范（必做前置）"]
allrec="\n".join(str(rec.cell(r,c).value or '') for r in range(1,rec.max_row+1) for c in range(1,rec.max_column+1)); allspec="\n".join(str(spec.cell(r,c).value or '') for r in range(1,spec.max_row+1) for c in range(1,spec.max_column+1))
for tag in ["稀世珍宝","SavedDoubleTreasureActIndex","悬赏令","TryReuseSavedSpecialShop","SavedActMap"]:
 if tag not in allrec: errs.append("record missing "+tag)
if "一百一十三" not in allspec: errs.append("spec 113 missing")
# ---- artifacts
h=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"); pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if h!="240b670be79aa4133a3642985929caf5c61b2631bab6b31e7a86564eb1af4d44": errs.append("DLL hash")
if ph!="977b41231119407303429ecd7d01c2937bc4dba5dbe8799cbedbd95184f016e3": errs.append("PCK hash")
if pck.stat().st_size!=7786108: errs.append("PCK size")
for mp in [SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest")]:
 if json.loads(mp.read_text(encoding="utf-8-sig"))["variants"][0]["sha256"]!=h: errs.append("manifest "+str(mp))
for pp in [SRC/".build"/"dist"/"HextechRunesrzdiy180.pck",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck")]:
 if pp.exists() and sha(pp)!=ph: errs.append("pck sync "+str(pp))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
 if hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=h: errs.append("zip dll")
 if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("zip pck")
if z.stat().st_size!=6979481: errs.append("zip size")
print("round123 rare treasure quest fix gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",h[:12],"pck",ph[:12],"zip",z.stat().st_size)
for e2 in errs[:60]: print("ERR",e2)
sys.exit(1 if errs else 0)
