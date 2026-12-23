#!/usr/bin/env python3
"""2026-12-21 19:20 round98: 极速翻滚奇巧打出 + 敌强力护盾风味 + 宝藏发掘改银/图标 + 敌金币灿灿数值 + 魔方永恒变化 + 敌稀世珍宝1/2/2."""
import pathlib,json,hashlib,zipfile,sys,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
locdir=SRC/"assets"/"localization"
locs={d.name:json.loads((d/"relics.json").read_text(encoding="utf-8")) for d in locdir.iterdir() if d.is_dir()}
zhs=locs["zhs"]
new134="你每丢弃一张牌，便丢弃抽牌堆顶的一张牌。以此法丢弃的[gold]奇巧[/gold]牌会打出。"
new122="能量上限提高[blue]1[/blue]点。将三张不同稀有度的随机牌加入牌组；这些牌附带[gold]永恒[/gold]，每场战斗结束后都会变化。"
newgold="玩家获得的金币减少[blue]25%[/blue]/[blue]40%[/blue]/[blue]60%[/blue]。"
newrare="每幕你开启的第[blue]1[/blue]/[blue]2[/blue]/[blue]2[/blue]个宝箱是空的。"
if len(locs)!=11: errs.append(f"locale dirs={len(locs)}")
for name,j in locs.items():
    for k,want in [("RZDIY_HEX134_RUNE.description",new134),("RZDIY_HEX122_RUNE.description",new122),("goldRichesRune.enemyDescription",newgold),("rareTreasureRune.enemyDescription",newrare),("RZDIY_HEX140_RUNE.flavor","以父之名")]:
        if j.get(k)!=want: errs.append(f"{name} {k} mismatch")
    if "铁壁再高" in json.dumps(j,ensure_ascii=False): errs.append(name+" old 140 flavor remains")
# code facts
b116=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_116_136.cs").read_text(encoding="utf-8")
for n in ["topCard.IsSlyThisTurn","topCard.Pile?.Type == PileType.Discard","CardCmd.AutoPlay(choiceContext, topCard, null, AutoPlayType.SlyDiscard)"]:
    if n not in b116: errs.append("134 missing "+n)
b93=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_093_115.cs").read_text(encoding="utf-8")
for n in ["CardCmd.ApplyKeyword(result.cardAdded, CardKeyword.Eternal);","bool hadEternal = card.Keywords.Contains(CardKeyword.Eternal);","if (!card.IsTransformable && !hadEternal)","CardCmd.RemoveKeyword(card, CardKeyword.Eternal);","CardCmd.ApplyKeyword(result.cardAdded, CardKeyword.Eternal);"]:
    if n not in b93: errs.append("122 missing "+n)
bex=(SRC/"src/EnemyHexes/ExternalEnemyHexes.cs").read_text(encoding="utf-8")
for n in ["0 => 0.25m","1 => 0.40m","2 => 0.60m","int emptyChestCount","0 => 1","1 => 2","2 => 2","treasureRooms <= emptyChestCount"]:
    if n not in bex: errs.append("enemy hook missing "+n)
cat=(SRC/"src/Content/RzdiyBatchCatalog.cs").read_text(encoding="utf-8")
if "(typeof(RzdiyHex062Rune), HextechRarityTier.Gold)" not in cat: errs.append("062 catalog not Gold (round100)")
if "(typeof(RzdiyHex062Rune), HextechRarityTier.Silver)" in cat: errs.append("062 catalog still Silver (round100 revert)")
exp=(SRC/"src/Content/ExpansionCatalog.cs").read_text(encoding="utf-8")
if "HextechRarityTier.Gold, 25, 40, 60, assetModId: ModInfo.Id" not in exp: errs.append("GoldRiches amountAct not 25/40/60")
if "HextechRarityTier.Gold, 25, 25, 40" in exp: errs.append("GoldRiches older amountAct remains")
# 2026-12-21 round100: back to Gold + GoldCardCustomerRune
icon=SRC/"assets"/"images"/"relics"/"rzdiyHex062Rune.png"
if sha(icon)!="bc0149074c0f769aa49cab03220b1965659182900a219e14b324d29befaa89df": errs.append("062 icon not GoldCardCustomer gold")
if sha(SRC/".build/import_project/HextechRunesrzdiy180/images/relics/rzdiyHex062Rune.png")!=sha(icon): errs.append("import_project 062 icon mismatch")
# workbook (out) verify values and restored round97
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True)
s=wb["新增海克斯"]; ids=wb["图标与描述"]; rec=wb["改动记录"]
for seq,want in [(3,newrare),(25,newgold),(153,new122),(165,new134)]:
    if str(s.cell(seq+1,8).value)!=want: errs.append(f"workbook H{seq+1} mismatch")
if str(s.cell(94,4).value)!="金": errs.append("workbook D94 not 金 (round100)")
if "GoldCardCustomerRune" not in str(s.cell(94,7).value): errs.append("workbook G94 icon not GoldCardCustomer")
for r in range(4,ids.max_row+1):
    t=str(ids.cell(r,2).value or '')
    if t.startswith("93. 宝藏发掘") and ("金（Gold）" not in t or "goldCardCustomerRune.png" not in t): errs.append("图标与描述 93 not Gold/icon (round100)")
    if t.startswith("171. 强力护盾 ｜ 敌方") and "风味文本：以父之名" not in t: errs.append("图标与描述 171 flavor not updated")
rec_titles=[str(rec.cell(rr,1).value or "") for rr in range(1,rec.max_row+1)]
if not any("19:10" in x for x in rec_titles): errs.append("round98 workbook record missing")
if not any("18:55" in x for x in rec_titles): errs.append("round97 workbook record lost")
# artifacts
h=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll")
if h!="240b670be79aa4133a3642985929caf5c61b2631bab6b31e7a86564eb1af4d44": errs.append("DLL hash unexpected "+h)
pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"
if sha(pck)!="977b41231119407303429ecd7d01c2937bc4dba5dbe8799cbedbd95184f016e3": errs.append("PCK hash unexpected")
if pck.stat().st_size!=7786108: errs.append("PCK size")
b=pck.read_bytes()
for t in ["以父之名",new134[14:],new122[20:],newgold,newrare]:
    if b.count(t.encode("utf-8"))<11: errs.append("PCK missing text x11: "+t[:25])
for pth in [SRC/".build"/"dist"/"lib"/"0.115.0"/"HextechRunesrzdiy180.dll",SRC/".build"/"dist"/"lib"/"0.115.0"/"HextechRunesrzdiy180.dll",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll")]:
    if pth.exists() and sha(pth)!=h: errs.append("DLL not synced "+str(pth))
for pth in [SRC/".build"/"dist"/"HextechRunesrzdiy180.pck",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck")]:
    if pth.exists() and sha(pth)!=sha(pck): errs.append("PCK not synced "+str(pth))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
    if sha_bytes := hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=h: errs.append("zip dll hash")
    if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=sha(pck): errs.append("zip pck hash")
print("round98 balance/text/icon sync gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",h[:12],"pck",sha(pck)[:12],"zip",z.stat().st_size)
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
