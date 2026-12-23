#!/usr/bin/env python3
"""2026-12-21 20:20 round100: 宝藏发掘回金+金牌顾客图标 / 3层全是篝火 / 极速追杀·会员卡层级兼容."""
import pathlib,json,hashlib,zipfile,sys,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
b47=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_047_069.cs").read_text(encoding="utf-8")
aug=(SRC/"src/Map/HextechMapAugmentation.cs").read_text(encoding="utf-8")
b93=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_093_115.cs").read_text(encoding="utf-8")
# 062 new layers
for n in ["string layerKey = MapKey + \"-layers\";","AppendRestSiteLayersBeforeBoss(1, layerKey)"]:
    if n not in b47: errs.append("062 missing "+n)
for n in ["AppendNodesBeforeBoss(MapPointType.RestSite","ConvertNodes(MapPointType.RestSite, 2 - added"]:
    if n in b47: errs.append("062 old 2-node path remains: "+n)
for n in ["internal int AppendEliteLayersBeforeBoss(int layerCount, string key)","AppendLayersBeforeBoss(MapPointType.Elite, layerCount, key)","internal int AppendRestSiteLayersBeforeBoss(int layerCount, string key)","AppendLayersBeforeBoss(MapPointType.RestSite, layerCount, key)","private int AppendLayersBeforeBoss(MapPointType pointType, int layerCount, string key)","PointType = pointType,"]:
    if n not in aug: errs.append("aug missing "+n)
if "if (hasRapidHunt) wrapper.AppendEliteLayersBeforeBoss(2, \"rapid-hunt\");" not in aug: errs.append("Apply lost rapid-hunt layering")
# compatibility: ExtraShop in refresh + inner_node bridge
for n in ["runState.Map is not (StandardActMap or HextechNodeActMap or SpoilsActMap or RzdiyExtraShopActMap)","runState.Map is HextechNodeActMap || runState.Map is RzdiyExtraShopActMap","private static bool IsFullyApplied(ActMap map, IRunState runState)","extraShopMap.HasAppliedFromNode(key)"]:
    if n not in aug: errs.append("refresh compat missing: "+n)
for n in ["private readonly HextechNodeActMap? _innerNodeMap;","_innerNodeMap = inner as HextechNodeActMap;","internal bool HasAppliedFromNode(string key) => _innerNodeMap?.HasApplied(key) == true;"]:
    if n not in b93: errs.append("ExtraShop bridge missing: "+n)
if "runState.Map is not (StandardActMap or HextechNodeActMap or SpoilsActMap or RzdiyExtraShopActMap)" not in b47: errs.append("062 refresh does not accept ExtraShop")
# locales
locdir=SRC/"assets"/"localization"; locs={d.name:json.loads((d/"relics.json").read_text(encoding="utf-8")) for d in locdir.iterdir() if d.is_dir()}
new62="拾起时，获得[gold]铲子[/gold]。你在休息处挖掘时，能够挖出所有遗物；本层还会额外增加[blue]1[/blue]层全是篝火的节点。"
old2="拾起时，获得[gold]铲子[/gold]。你在休息处挖掘时，能够挖出所有遗物；本层还会额外增加[blue]3[/blue]层全是篝火的节点。"
old3="拾起时，获得[gold]铲子[/gold]。你在休息处挖掘时，能够挖出所有遗物；本层还会额外增加[blue]3[/blue]个火堆节点。"
for name,j in locs.items():
    if j.get("RZDIY_HEX062_RUNE.description")!=new62: errs.append(name+" 062 desc")
    if old2 in json.dumps(j,ensure_ascii=False) or old3 in json.dumps(j,ensure_ascii=False): errs.append(name+" old 062 text remains")
# rarity + icon
cat=(SRC/"src/Content/RzdiyBatchCatalog.cs").read_text(encoding="utf-8")
if "(typeof(RzdiyHex062Rune), HextechRarityTier.Gold)" not in cat: errs.append("062 not Gold")
if "(typeof(RzdiyHex062Rune), HextechRarityTier.Silver)" in cat: errs.append("062 still Silver")
icon=SRC/"assets"/"images"/"relics"/"rzdiyHex062Rune.png"
if sha(icon)!="bc0149074c0f769aa49cab03220b1965659182900a219e14b324d29befaa89df": errs.append("062 icon not GoldCardCustomer")
if sha(SRC/".build/import_project/HextechRunesrzdiy180/images/relics/rzdiyHex062Rune.png")!=sha(icon): errs.append("import_project 062 icon mismatch")
# workbook
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); s=wb["新增海克斯"]; ids=wb["图标与描述"]; rec=wb["改动记录"]
if s.cell(94,8).value!=new62: errs.append("workbook H94")
if str(s.cell(94,4).value)!="金": errs.append("workbook D94 not Gold")
if "GoldCardCustomerRune" not in str(s.cell(94,7).value): errs.append("workbook G94 icon")
hit=False; hitg=False
for r in range(4,ids.max_row+1):
    t=str(ids.cell(r,2).value or '')
    if t.startswith('93. 宝藏发掘'):
        hit=True
        if '金（Gold）' not in t or 'goldCardCustomerRune.png' not in t or '1[/blue]层全是篝火' not in t: errs.append("图标与描述 93 wrong")
    if t.startswith('171. 强力护盾 ｜ 敌方'):
        hitg=True
if not(hit and hitg): errs.append("icon desc targets missing")
titles=[str(rec.cell(r,1).value or '') for r in range(1,rec.max_row+1)]
for tag in ["19:52","19:42","19:10","18:55"]:
    if not any(tag in x for x in titles): errs.append("record missing "+tag)
# artifact hashes/sync
h=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll")
if h!="15dd7015606419fb160a5f0112c14612b728b3f5809935630fe05fce861ea754": errs.append("DLL hash")
pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if ph!="3bea100c2af7d4a6b788a0b3bc0e2f832a183b6719e418ece4e8403257260173": errs.append("PCK hash")
if pck.stat().st_size!=7786012: errs.append("PCK size")
b=pck.read_bytes()
if b.count(new62[20:].encode())<11: errs.append("PCK new text x11")
if b.count(old2.encode()) or b.count(old3.encode()): errs.append("PCK old text remains")
for p in [SRC/".build"/"dist"/"lib"/"0.115.0"/"HextechRunesrzdiy180.dll",SRC/".build"/"dist"/"lib"/"0.115.0"/"HextechRunesrzdiy180.dll",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll")]:
    if p.exists() and sha(p)!=h: errs.append("DLL sync "+str(p))
for p in [SRC/".build"/"dist"/"HextechRunesrzdiy180.pck",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck")]:
    if p.exists() and sha(p)!=ph: errs.append("PCK sync "+str(p))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
    if hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=h: errs.append("zip dll")
    if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("zip pck")
print("round100 062 gold/3-layers/layer-compat gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",h[:12],"pck",ph[:12],"zip",z.stat().st_size)
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
