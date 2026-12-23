#!/usr/bin/env python3
"""2026-12-23 round156: 025 SavedActiveActIndex desync (Act0 value 0 omitted by SaveIfNotTypeDefault) + 055 联机专属 + 089 80%."""
import json, hashlib, pathlib, sys
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; REQ=pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档"); errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
src=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_024_046.cs").read_text(encoding="utf-8")
i=src.index("public sealed partial class RzdiyHex025Rune"); j=src.index("public sealed partial class RzdiyHex026Rune",i); b=src[i:j]
for n in ["[SavedProperty(SerializationCondition.SaveIfNotPropertyDefault)]","public int SavedActiveActIndex { get; set; } = -1;","public override Task AfterObtained()","SavedActiveActIndex = Owner.RunState.CurrentActIndex;","private bool IsActiveInCurrentAct()","return FloorAddedToDeck >= priorFloor;","if (!IsActiveInCurrentAct())"]:
    if n not in b: errs.append("025 desync fix missing: "+n)
if "SerializationCondition.SaveIfNotTypeDefault" in b: errs.append("025 still uses type-default serialization (Act0=0 omitted)")
is_i=b.index("private bool IsActiveInCurrentAct()"); is_j=b.index("public override Task AfterCombatVictory",is_i); leg=b[is_i:is_j]
if "SavedActiveActIndex = runState.CurrentActIndex" in leg: errs.append("025 legacy inference still writes back state")
if "SaveIfNotPropertyDefault" not in leg: pass
rt=(SRC/"src/Runes/RareTreasureRune.cs").read_text(encoding="utf-8")
i=rt.index("public sealed class RareTreasureRune"); j=rt.index("public override ActMap ModifyGeneratedMap",i); br=rt[i:j]
if "SerializationCondition.SaveIfNotPropertyDefault" not in br: errs.append("RareTreasure act index not fixed")
if "public int SavedDoubleTreasureActIndex { get; set; } = -1;" not in br: errs.append("RareTreasure act index missing")
b47=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_047_069.cs").read_text(encoding="utf-8")
i=b47.index("public sealed partial class RzdiyHex069Rune"); j=b47.index("public sealed partial class RzdiyHex070Rune",i); b69=b47[i:j]; k=b69.index("public int SavedBountyActIndex"); attr=b69[max(0,k-200):k]
if "SerializationCondition.SaveIfNotPropertyDefault" not in attr: errs.append("069 bounty act index not fixed")
i=b47.index("public sealed partial class RzdiyHex055Rune"); j=b47.index("public sealed partial class RzdiyHex056Rune",i); b55=b47[i:j]
if "IsRoleAllowed(Player player) => IsNetworkMultiplayer();" not in b55: errs.append("055 not classed multiplayer-only")
if "IsRoleAllowed(Player player) => true;" in b55: errs.append("055 still old universal role")
b92=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
mi=b92.index("MultiplayerOnlyTypes ="); mj=b92.index("];",mi); mm=b92[mi:mj]
if "typeof(RzdiyHex055Rune)" not in mm: errs.append("055 missing in cross-character multiplayer-only set")
i=b92.index("public sealed partial class RzdiyHex089Rune"); j=b92.index("public sealed partial class RzdiyHex090Rune",i); b89=b92[i:j]
if "private const decimal DiscountMultiplier = 0.2m;" not in b89: errs.append("089 discount not 20%")
if "0.3m" in b89 or "0.1m" in b89: errs.append("089 old discount remains")
new80="商人售卖的普通稀有度货物价格减少[blue]80%[/blue]，并且在售卖后会立即补货。"
new055="在你的回合开始时，所有玩家获得[blue]2[/blue]点[gold]敏捷[/gold]；敌人全体获得[blue]1[/blue]点[gold]力量[/gold]。"
for d in sorted((SRC/"assets/localization").iterdir()):
    if not d.is_dir(): continue
    j=json.loads((d/"relics.json").read_text(encoding="utf-8")); ij=json.loads((SRC/".build/import_project"/"HextechRunesrzdiy180"/"localization"/d.name/"relics.json").read_text(encoding="utf-8"))
    if j.get("RZDIY_HEX089_RUNE.description")!=new80 or ij.get("RZDIY_HEX089_RUNE.description")!=new80: errs.append(d.name+" 089 80 desc mismatch")
    if j.get("RZDIY_HEX055_RUNE.description")!=new055 or ij.get("RZDIY_HEX055_RUNE.description")!=new055: errs.append(d.name+" 055 desc mismatch")
pck=(SRC/".build/dist/HextechRunesrzdiy180.pck").read_bytes()
if pck.count(new80.encode("utf-8"))!=11: errs.append("pck 089 80 count != 11")
if pck.count(new055.encode("utf-8"))!=11: errs.append("pck 055 count != 11")
if pck.find("减少[blue]90%[/blue]".encode("utf-8"))>=0: errs.append("pck old 089 90% remains")
import openpyxl
w=openpyxl.load_workbook(REQ/"新增海克斯.xlsx",data_only=False); s=w["新增海克斯"]; ic=w["图标与描述"]
if s.cell(121,8).value!=new80: errs.append("H121 not 80")
if s.cell(87,3).value!="通用（联机专属，括号文本不显示）": errs.append("C87 classification not 联机专属")
icb="\n".join(str(c.value or "") for row in ic.iter_rows() for c in row)
if "86. 你强化不过我 ｜ 通用（联机专属，括号文本不显示） ｜ 金（Gold）" not in icb: errs.append("block86 classification header")
if new80 not in icb: errs.append("block 089 80 missing")
DLL="240b670be79aa4133a3642985929caf5c61b2631bab6b31e7a86564eb1af4d44"; PCK="977b41231119407303429ecd7d01c2937bc4dba5dbe8799cbedbd95184f016e3"
LZ="6979481"; FZ="6960480"
if sha(W/"build/pack_standalone_115/HextechRunesrzdiy180.dll")!=DLL: errs.append("DLL hash")
if sha(SRC/".build/dist/HextechRunesrzdiy180.pck")!=PCK: errs.append("PCK hash")
if (W/"out/HextechRunesrzdiy180_0.11.0.zip").stat().st_size!=int(LZ): errs.append("loader zip size")
if (W/"out/HextechRunesrzdiy180_0.11.0_workshop_compliant.zip").stat().st_size!=int(FZ): errs.append("flat zip size")
print("round156 025 desync + 055 联机专属 + 089 80 gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:60]: print("ERR",e)
sys.exit(1 if errs else 0)