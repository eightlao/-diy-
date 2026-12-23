#!/usr/bin/env python3
"""2026-12-23 round155: 炸弹人每回合 / 有形幸运400 / 分裂金币12% / 撵轧文本 / 冠军腰带文本 / 老效果补奥斯提."""
import json, hashlib, zipfile, pathlib, sys, openpyxl
ROOT = pathlib.Path(__file__).resolve().parent; W = ROOT.parent; SRC = W/"repo"/"HextechRunesrzdiy180"; REQ = pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档"); errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
BOMB = {"zhs":"回合结束时，获得[blue]1[/blue]层[gold]炸弹[/gold]。","eng":"At the end of your turn, gain [blue]1[/blue] [gold]Bomb[/gold].","jpn":"ターンの終了時、[blue]1[/blue]つの[gold]爆弾[/gold]を得る。","kor":"턴 종료 시, [blue]1[/blue]개의 [gold]폭탄[/gold]을 얻습니다.","esp":"Al final de tu turno, obtienes [blue]1[/blue] [gold]Bomba[/gold].","spa":"Al final de tu turno, ganas [blue]1[/blue] [gold]Bomba[/gold].","ptb":"No final do seu turno, receba [blue]1[/blue] [gold]Bomba[/gold].","rus":"В конце вашего хода вы получаете [blue]1[/blue] [gold]Бомбу[/gold].","tha":"ตอนจบเทิร์น ได้รับ [gold]ระเบิด[/gold] [blue]1[/blue] ลูก","fra":"À la fin de votre tour, gagnez [blue]1[/blue] [gold]Bombe[/gold].","ara":"في نهاية دورك، احصل على [blue]1[/blue] [gold]قنبلة[/gold]."}
new400='每进入新的房间时，若你的[gold]金币[/gold]少于[blue]400[/blue]，则将金币补充至[blue]400[/blue]。'
new12='每经过一层，获得等同于当前[gold]金币[/gold][blue]12%[/blue]的金币。'
new127='所有玩家每攻击一次[gold]易伤[/gold]的敌人，其本回合失去[blue]2[/blue]点[gold]力量[/gold]。'
old127='所有人每攻击一次[gold]易伤[/gold]的敌人，其本回合失去[blue]2[/blue]点[gold]力量[/gold]。'
newchamp='每当你给予[blue]1[/blue]层[gold]易伤[/gold]时，会再附带[blue]1[/blue]层[gold]虚弱[/gold]。'
oldchamp='每当你给予[blue]1[/blue]层[gold]易伤[/gold]时，额外给予目标[blue]1[/blue]层[gold]虚弱[/gold]。'
new055="在你的回合开始时，所有玩家获得[blue]2[/blue]点[gold]敏捷[/gold]；敌人全体获得[blue]1[/blue]点[gold]力量[/gold]。"
old055="在你的回合开始时，获得[blue]2[/blue]点[gold]敏捷[/gold]；敌人全体获得[blue]1[/blue]点[gold]力量[/gold]。"
new089="商人售卖的普通稀有度货物价格减少[blue]80%[/blue]，并且在售卖后会立即补货。"
old089="商人售卖的普通稀有度货物价格减少[blue]90%[/blue]，并且在售卖后会立即补货。"
b=(SRC/"src/Runes/BombardierRune.cs").read_text(encoding="utf-8")
for n in ["Owner.PlayerCombatState?.TurnNumber ?? -1","_lastBombTurn","BeforeCombatStart","TheBombPower","PowerCmd.Apply<TheBombPower>","SetDamage(DynamicVars.Damage.BaseValue)"]:
    if n not in b: errs.append("Bombardier missing "+n)
for n in ["RoundNumber % 2","_lastBombRound","SavedBombStacks"]:
    if n in b: errs.append("Bombardier still has "+n)
z=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
if "private const int GoldFloor = 400;" not in z: errs.append("076 floor not 400")
if "GoldFloor = 300" in z: errs.append("076 old floor 300")
if "Owner.Gold * 0.12m" not in z or "0.08m" in z: errs.append("077 percent not 0.12m")
s1=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_001_023.cs").read_text(encoding="utf-8")
i=s1.index("public sealed partial class RzdiyHex003Rune"); j=s1.index("public sealed partial class RzdiyHex004Rune",i); b3=s1[i:j]
for n in ["combatState.Allies","List<Creature> targets","foreach (Creature target in targets)","PowerCmd.Apply<RzdiyHex003TemporaryDexterityPower>(target, 1m","PowerCmd.Apply<RzdiyHex003TemporaryThornsPower>(target, 1m","all-ally dex/thorns apply failed"]:
    if n not in b3: errs.append("003 missing "+n)
if "Owner.RunState.Players" in b3: errs.append("003 still enumerates Players only")
i=s1.index("public sealed class RzdiyHex003TemporaryDexterityPower"); j=s1.index("public sealed class RzdiyHex003TemporaryThornsPower",i); pd=s1[i:j]
for n in ["AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)","Owner.PetOwner?.Creature is not { } petOwnerCreature","participants.Contains(petOwnerCreature)","await PowerCmd.Remove(this)"]:
    if n not in pd: errs.append("003 pet-dex expiry missing "+n)
s2=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_024_046.cs").read_text(encoding="utf-8"); i=s2.index("public sealed partial class RzdiyHex047Rune"); j=s2.index("public sealed partial class RzdiyHex049Rune",i); b47=s2[i:j]
for n in ["combatState.Allies","List<Creature> allies","foreach (Creature ally in allies)","PowerCmd.Apply<StrengthPower>(choiceContext, ally, allyAmount, Owner.Creature, null)","all-ally Strength apply failed"]:
    if n not in b47: errs.append("047 missing "+n)
if "List<Player> allies" in b47: errs.append("047 still Players list")
s3=(SRC/"src/EnemyHexes/RzdiyBatchEnemyHexes.cs").read_text(encoding="utf-8"); i=s3.index("public sealed class RzdiyHex048EnemyPower"); j=s3.index("// 095 安东尼的怨恨",i); b48=s3[i:j]
for n in ["combatState.Allies","List<Creature> allies","foreach (Creature ally in allies)","PowerCmd.Apply<StrengthPower>(choiceContext, ally, BaseStrengthGain, Owner, null)","all-ally Strength apply failed"]:
    if n not in b48: errs.append("048 missing "+n)
if "List<Player> allies" in b48: errs.append("048 still Players list")
if b48.index("foreach (Creature ally in allies)")>b48.index("foreach (Creature enemy in enemies)"): errs.append("048 order wrong")
s5=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_047_069.cs").read_text(encoding="utf-8")
i=s5.index("public sealed partial class RzdiyHex055Rune"); j=s5.index("public sealed partial class RzdiyHex056Rune",i); b55=s5[i:j]
for n in ["combatState.Players","List<Creature> targets","OrderBy(static target => target.NetId)","Select(static target => target.Creature)","PowerCmd.Apply<DexterityPower>(choiceContext, target, 2m, Owner.Creature, null)","all-player dexterity apply failed"]:
    if n not in b55: errs.append("055 missing "+n)
if "Apply<DexterityPower>(choiceContext, Owner.Creature, 2m" in b55: errs.append("055 still owner-only dex")
if "IsRoleAllowed(Player player) => IsNetworkMultiplayer();" not in b55: errs.append("055 not multiplayer-only IsRoleAllowed")
s55all=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
mi=s55all.index("MultiplayerOnlyTypes ="); mj=s55all.index("];",mi); mm=s55all[mi:mj]
if "typeof(RzdiyHex055Rune)" not in mm: errs.append("055 missing from cross-character multiplayer-only list")
s6=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
i=s6.index("public sealed partial class RzdiyHex089Rune"); j=s6.index("public sealed partial class RzdiyHex090Rune",i); b89=s6[i:j]
for n in ["private const decimal DiscountMultiplier = 0.2m;","ModifyMerchantPrice(Player player, MerchantEntry entry, decimal cost)","ShouldRefillMerchantEntry(MerchantEntry entry, Player player)"]:
    if n not in b89: errs.append("089 missing "+n)
if "DiscountMultiplier = 0.3m" in b89: errs.append("089 still 0.3m discount")
s4=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_116_136.cs").read_text(encoding="utf-8")
if "dealer?.Side != CombatSide.Player" not in s4: errs.append("127 dealer.Side Player anchor missing")
if "combatState.Creatures" not in s4: errs.append("133 Creatures anchor missing")
locs=["ara","eng","esp","fra","jpn","kor","ptb","rus","spa","tha","zhs"]
for loc in locs:
    j1=json.loads((SRC/"assets/localization"/loc/"relics.json").read_text(encoding="utf-8"))
    j2=json.loads((SRC/".build/import_project"/"HextechRunesrzdiy180"/"localization"/loc/"relics.json").read_text(encoding="utf-8"))
    for d in (j1,j2):
        if d.get("BOMBARDIER_RUNE.description")!=BOMB[loc]: errs.append(loc+" bomb desc is not new")
        if d.get("RZDIY_HEX076_RUNE.title")!="有形幸运": errs.append(loc+" 076 title")
        if d.get("RZDIY_HEX076_RUNE.description")!=new400: errs.append(loc+" 076 desc")
        if d.get("RZDIY_HEX077_RUNE.description")!=new12: errs.append(loc+" 077 desc")
        if d.get("RZDIY_HEX127_RUNE.description")!=new127: errs.append(loc+" 127 desc")
        if loc=="zhs" and d.get("CHAMPION_BELT_RUNE.description")!=newchamp: errs.append("zhs champion belt desc")
        if d.get("RZDIY_HEX055_RUNE.description")!=new055: errs.append(loc+" 055 desc")
        if d.get("RZDIY_HEX089_RUNE.description")!=new089: errs.append(loc+" 089 desc")
b=(SRC/".build/dist/HextechRunesrzdiy180.pck").read_bytes()
for txt,exp in [(BOMB["zhs"],1),(new400,11),(new12,11),(new127,11),(newchamp,1),(new055,11),(new089,11)]:
    if b.count(txt.encode("utf-8"))!=exp: errs.append("pck count wrong "+txt[:25]+" got "+str(b.count(txt.encode("utf-8"))))
for txt in ["奇数回合结束时，获得[blue]1[/blue]层[gold]炸弹[/gold]。",old127,oldchamp,old055,old089]:
    if b.find(txt.encode("utf-8"))>=0: errs.append("pck old text remains "+txt[:25])
if b.find("有型幸运".encode("utf-8"))>=0: errs.append("pck old title remains")
w=openpyxl.load_workbook(REQ/"新增海克斯.xlsx",data_only=False); s=w["新增海克斯"]; ic=w["图标与描述"]; rec=w["改动记录"]; lib=w["历史图标库"]; sf=w["填写规范（必做前置）"]
if s.cell(28,8).value!=BOMB["zhs"]: errs.append("H28 not synced")
if s.cell(108,8).value!=new400: errs.append("H108 not synced")
if s.cell(109,8).value!=new12: errs.append("H109 not synced")
if s.cell(159,8).value!=new127: errs.append("H159 not synced")
if s.cell(32,8).value!=newchamp: errs.append("H32 champion not synced")
if s.cell(87,8).value!=new055: errs.append("H87 055 not synced")
if s.cell(121,8).value!=new089: errs.append("H121 089 not synced")
icb="\n".join(str(c.value or "") for row in ic.iter_rows() for c in row)
for txt in [BOMB["zhs"],new400,new12,new127,newchamp,new055,new089]:
    if txt not in icb: errs.append("icon-description block missing "+txt[:20])
if "86. 你强化不过我 ｜ 通用（联机专属，括号文本不显示） ｜ 金（Gold）" not in icb: errs.append("055 classification block header missing")
if s.cell(87,3).value!="通用（联机专属，括号文本不显示）": errs.append("055 C87 classification missing")
if any("有型幸运" in str(c.value or "") for row in lib.iter_rows() for c in row): errs.append("history library old title remains")
rt="\n".join(str(c.value or "") for row in rec.iter_rows(min_row=max(1,rec.max_row-3)) for c in row)
if "round155" not in rt: errs.append("changes record missing round155")
st="\n".join(str(c.value or "") for row in sf.iter_rows(min_row=max(1,sf.max_row-5)) for c in row)
if "round155" not in st: errs.append("filling spec missing round155")
DLL="240b670be79aa4133a3642985929caf5c61b2631bab6b31e7a86564eb1af4d44"; PCK="977b41231119407303429ecd7d01c2937bc4dba5dbe8799cbedbd95184f016e3"
LZIP="688fdc47f068ca075dab561a7d8fe1fda382e43356f775cc72fe60c9aca7fcfb"; FZIP="d5a77bb50fd7e4e8871de762f39b5788821186719a76d4b38cdc3ee63265444d"
for p,val in [(W/"build/pack_standalone_115/HextechRunesrzdiy180.dll",DLL),(SRC/".build/dist/lib/0.115.0/HextechRunesrzdiy180.dll",DLL),(SRC/"workshop/content/HextechRunesrzdiy180.dll",DLL),(SRC/"workshop/content/HextechRunesrzdiy180.pck",PCK),(REQ/"HextechRunesrzdiy180_0.11.0.zip",FZIP),(W/"out/HextechRunesrzdiy180_0.11.0_workshop_compliant.zip",FZIP),(W/"out/HextechRunesrzdiy180_0.11.0.zip",LZIP)]:
    if not p.exists() or sha(p)!=val: errs.append("hash/sync fail "+str(p))
if (W/"build/pack_standalone_115/HextechRunesrzdiy180.dll").stat().st_size!=577024: errs.append("dll size")
if (SRC/".build/dist/HextechRunesrzdiy180.pck").stat().st_size!=7786108: errs.append("pck size")
mf=json.loads((SRC/".build/dist/hextech-runes-rzdiy180-variants.manifest").read_text(encoding="utf-8"))
if mf["variants"][0]["sha256"]!=DLL: errs.append("manifest sha")
for zp in [W/"out/HextechRunesrzdiy180_0.11.0.zip", W/"out/HextechRunesrzdiy180_0.11.0_workshop_compliant.zip"]:
    with zipfile.ZipFile(zp) as zz:
        if zz.testzip() is not None: errs.append("zip corrupt "+zp.name)
with zipfile.ZipFile(W/"out/HextechRunesrzdiy180_0.11.0_workshop_compliant.zip") as zz:
    if zz.namelist()!=["HextechRunesrzdiy180.json","HextechRunesrzdiy180.dll","HextechRunesrzdiy180.pck"]: errs.append("flat zip names")
print("round155 sync/Osty gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:60]: print("ERR",e)
sys.exit(1 if errs else 0)