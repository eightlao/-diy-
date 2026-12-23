#!/usr/bin/env python3
"""2026-12-21 19:50 round99: 死灵之书(018) 每回合重置 + 宝藏发掘(062) 火堆节点 3→2."""
import pathlib,json,hashlib,zipfile,sys,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
# 018 code block
b18=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_001_023.cs").read_text(encoding="utf-8")
i=b18.find("public sealed partial class RzdiyHex018Rune"); blk=b18[i:i+6000]
for n in ["private bool _triggeredThisTurn;","EnsureTurnScopedStateCurrent(ResetTurnScopedTrigger)","TryConsumeTurnProc(ref _triggeredThisTurn)","UpdateTurnScopedStateIdentity();","private void ResetTurnScopedTrigger()"]:
    if n not in blk: errs.append("018 missing "+n)
if "_triggeredThisCombat" in blk: errs.append("018 old per-combat field remains")
# 062 code
b47=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_047_069.cs").read_text(encoding="utf-8")
for n in ["AppendRestSiteLayersBeforeBoss(1, layerKey)","map.HasApplied(layerKey)","AppendLayersBeforeBoss(MapPointType.RestSite"]:
    if n not in b47 and n not in (SRC/"src/Map/HextechMapAugmentation.cs").read_text(encoding="utf-8"): errs.append("062 missing "+n)
for n in ["AppendNodesBeforeBoss(MapPointType.RestSite, 2, appendKey)","ConvertNodes(MapPointType.RestSite, 2 - added, convertKey)"]:
    if n in b47: errs.append("062 old node append remains: "+n)
# locale
locdir=SRC/"assets"/"localization"; locs={d.name:json.loads((d/"relics.json").read_text(encoding="utf-8")) for d in locdir.iterdir() if d.is_dir()}
new18="每回合你打出的第一张耗能[blue]2[/blue]点或以上的攻击牌会被连续打出[blue]2[/blue]次。拾起时，将[blue]1[/blue]张[gold]死灵诅咒[/gold]加入你的[gold]牌组[/gold]。"
new62="拾起时，获得[gold]铲子[/gold]。你在休息处挖掘时，能够挖出所有遗物；本层还会额外增加[blue]1[/blue]层全是篝火的节点。"
old18="每场战斗中，你打出的第一张耗能[blue]2[/blue]点或以上的攻击牌会被连续打出[blue]2[/blue]次。拾起时，将[blue]1[/blue]张[gold]死灵诅咒[/gold]加入你的[gold]牌组[/gold]。"
old62="拾起时，获得[gold]铲子[/gold]。你在休息处挖掘时，能够挖出所有遗物；本层还会额外增加[blue]2[/blue]个火堆节点。"
for name,j in locs.items():
    if j.get("RZDIY_HEX018_RUNE.description")!=new18: errs.append(name+" 018 desc")
    if j.get("RZDIY_HEX062_RUNE.description")!=new62: errs.append(name+" 062 desc")
    if old18 in json.dumps(j,ensure_ascii=False) or old62 in json.dumps(j,ensure_ascii=False): errs.append(name+" old text remains")
# workbook
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True)
s=wb["新增海克斯"]; ids=wb["图标与描述"]; rec=wb["改动记录"]
if s.cell(50,8).value!=new18: errs.append("workbook H50")
if s.cell(94,8).value!=new62: errs.append("workbook H94")
titles=[str(rec.cell(r,1).value or '') for r in range(1,rec.max_row+1)]
if not any("19:42" in x for x in titles): errs.append("round99 record missing")
if not any("19:10" in x for x in titles): errs.append("round98 record lost")
if not any("18:55" in x for x in titles): errs.append("round97 record lost")
hit18=False; hit62=False
for r in range(4,ids.max_row+1):
    t=str(ids.cell(r,2).value or '')
    if t.startswith('49. 死灵之书'):
        hit18=True
        if '每场战斗中' in t or '每回合你打出的第一张' not in t: errs.append('图标与描述 49 not updated')
    if t.startswith('93. 宝藏发掘'):
        hit62=True
        if '额外增加[blue]1[/blue]层全是篝火的节点' not in t: errs.append('图标与描述 93 not 1 layer')
if not(hit18 and hit62): errs.append("icon desc target missing")
# artifacts
h=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll")
if h!="240b670be79aa4133a3642985929caf5c61b2631bab6b31e7a86564eb1af4d44": errs.append("DLL hash")
pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if ph!="977b41231119407303429ecd7d01c2937bc4dba5dbe8799cbedbd95184f016e3": errs.append("PCK hash")
if pck.stat().st_size!=7786108: errs.append("PCK size")
b=pck.read_bytes()
if b.count(new18[0:50].encode())<11: errs.append("PCK missing 018 new x11")
if b.count(new62[20:].encode())<11: errs.append("PCK missing 062 new x11")
if b.count(old18.encode()) or b.count(old62.encode()): errs.append("PCK old text remains")
paths=[SRC/".build"/"dist"/"lib"/"0.115.0"/"HextechRunesrzdiy180.dll",SRC/".build"/"dist"/"lib"/"0.115.0"/"HextechRunesrzdiy180.dll",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll")]
for p in paths:
    if p.exists() and sha(p)!=h: errs.append("DLL sync "+str(p))
paths=[SRC/".build"/"dist"/"HextechRunesrzdiy180.pck",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck")]
for p in paths:
    if p.exists() and sha(p)!=ph: errs.append("PCK sync "+str(p))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
    if hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=h: errs.append("zip dll")
    if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("zip pck")
print("round99 018/062 gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",h[:12],"pck",ph[:12],"zip",z.stat().st_size)
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
