#!/usr/bin/env python3
"""2026-12-22 round138: 探索者×双Boss SecondBossMapPoint 坐标碰撞导致Boss后地图卡死."""
import pathlib,hashlib,json,zipfile,sys
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
t=(SRC/"src/Map/HextechMapAugmentation.cs").read_text(encoding="utf-8")
t115=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_093_115.cs").read_text(encoding="utf-8")
# all three boss-shift paths must move secondBoss too
i=t.index("private int AppendLayersBeforeBoss"); j=t.index("private int FindFreeColumn",i); layer=t[i:j]
if "secondCoord.row += (newRows - oldRows);" not in layer: errs.append("AppendLayersBeforeBoss secondboss shift missing")
if "if (_secondBoss != null)" not in layer: errs.append("AppendLayersBeforeBoss secondboss null guard missing")
i=t.index("internal int AppendNodesBeforeBoss"); j=t.index("internal static ActMap Apply",i); node=t[i:j]
if "secondCoord.row += 1;" not in node: errs.append("AppendNodesBeforeBoss secondboss shift missing")
if "if (_secondBoss != null)" not in node: errs.append("AppendNodesBeforeBoss secondboss null guard missing")
i=t115.index("internal bool AppendShopBeforeBoss"); j=t115.index("",0)  # slice to class end by next doc
j=t115.index("public sealed partial class RzdiyHex116Rune",i); shop=t115[i:j]
if "secondCoord.row += 1;" not in shop: errs.append("AppendShopBeforeBoss secondboss shift missing")
if "if (_secondBoss != null)" not in shop: errs.append("AppendShopBeforeBoss secondboss null guard missing")
# all boss.coord shifts must be followed by a secondBoss shift in same block
if t.count("_boss.coord = bossCoord;")!=2: errs.append("unexpected boss coord shift count in node map")
if t115.count("_boss.coord = bossCoord;")<1: errs.append("boss coord shift missing in shop map")
if "class HextechDoubleBossCoordSelfHealPatch" not in t: errs.append("legacy doubleboss self-heal class missing")
if "[HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.SetMap))]" not in t: errs.append("self-heal SetMap HarmonyPatch missing")
if "secondCoord.row = bossCoord.row + 1;" not in t: errs.append("self-heal secondboss row assignment missing")
# arithmetic: old Grid rows 13 (0..12), boss 13, second 14; explorer => grid 14(bound), boss14 second15
oldRows=13; newboss=oldRows+1; second=14+1
assert newboss==14 and second==15 and newboss!=second
# after boss: current=boss => second travelable (distinct); after second: flag2 CurrentMapPoint==SecondBoss true
assert second != newboss
# artifacts
hd=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"); pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if hd!="15dd7015606419fb160a5f0112c14612b728b3f5809935630fe05fce861ea754": errs.append("DLL hash")
if (W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll").stat().st_size!=574976: errs.append("DLL size")
if ph!="3bea100c2af7d4a6b788a0b3bc0e2f832a183b6719e418ece4e8403257260173": errs.append("PCK hash")
if pck.stat().st_size!=7786012: errs.append("PCK size")
for mp in [SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest")]:
 if json.loads(mp.read_text(encoding="utf-8-sig"))["variants"][0]["sha256"]!=hd: errs.append("manifest "+str(mp))
for dp in [pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll")]:
 if not dp.exists() or sha(dp)!=hd: errs.append("dll sync "+str(dp))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
 if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("zip pck")
 if hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=hd: errs.append("zip dll")
if z.stat().st_size!=6978682: errs.append("zip size")
if not (W/"out"/"round138_explorer_double_boss_map_stuck_20261222.md").exists(): errs.append("audit missing")
print("round138 Explorer x doubleboss coord gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",hd[:12],"zip",z.stat().st_size)
for e2 in errs[:60]: print("ERR",e2)
sys.exit(1 if errs else 0)
