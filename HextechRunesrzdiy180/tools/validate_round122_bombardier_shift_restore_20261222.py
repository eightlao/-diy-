#!/usr/bin/env python3
"""2026-12-22 11:30 round122: 炸弹人撤销每场1只硬上限→同时1只可反复；GasBomb死亡右移补偿（仅本海克斯）；描述回退；蛇吞象5%保留."""
import pathlib,hashlib,json,zipfile,sys,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
e=(SRC/"src/EnemyHexes/ExternalEnemyHexes.cs").read_text(encoding="utf-8")
i=e.index("public sealed class BombardierEnemyPower"); k=e.find("internal static class GoldRichesEnemyHexHook",i); j=k if k>=0 else i+16000; b=e[i:j]
# per-combat CWT removed -> active cap restored, death shift compensation added
for n in ["MaxLiveGasBombs = 1","combatState.Enemies.Any(static enemy => enemy.IsAlive && enemy.Monster is GasBomb)","private sealed class BombardierBombShift","public float LeftShift;","ConditionalWeakTable<Creature, BombardierBombShift> GasBombLeftShifts = new()","float beforeX = (bombNode.GetParent() as Control)?.Position.X ?? 0f;","float afterX = (bombNode.GetParent() as Control)?.Position.X ?? beforeX;","float leftShift = beforeX - afterX;","GasBombLeftShifts.Add(bomb, new BombardierBombShift { LeftShift = leftShift });","public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)","wasRemovalPrevented","creature.Monster is not GasBomb","GasBombLeftShifts.TryGetValue(creature, out BombardierBombShift? shift)","GasBombLeftShifts.Remove(creature);","GetCreatureNodeIncludingDying(creature)","node?.GetParent() is not Control enemyContainer","enemyContainer.Position += new Vector2(shift.LeftShift, 0f);","room.UpdateCreatureNavigation();","GasBomb died: enemy container shifted right"]:
 if n not in b: errs.append("round122 shift/death missing: "+n[:80])
if "BombardierCombatState" in b or "MaxGasBombsPerCombat" in b: errs.append("round121 per-combat CWT cap remains")
if b.index("combatState.Enemies.Any(") > b.index("_triggered = true;"): errs.append("active cap check must precede _triggered")
if b.index("float leftShift = beforeX - afterX") > b.index("GasBombLeftShifts.Add(bomb"): errs.append("leftShift add ordering")
if b.index("enemyContainer.Position += new Vector2(shift.LeftShift, 0f);") > b.index("room.UpdateCreatureNavigation();"): errs.append("right shift must precede nav update")
if "AdjustScaleForAspectRatioMethod" not in b: errs.append("aspect refit missing")
# no per-combat cap; active cap allows "每回合能再出" (after bomb dies) -> ensure _triggered not set on skip path
if "summon skipped: {MaxLiveGasBombs} live GasBomb cap reached" not in b: errs.append("live cap skip log missing")
# 蛇吞象5%
s47=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_047_069.cs").read_text(encoding="utf-8")
i2=s47.index("public sealed partial class RzdiyHex065Rune"); j2=s47.index("public sealed partial class RzdiyHex066Rune",i2); sn=s47[i2:j2]
if 'new DynamicVar("PoisonPercent", 5m)' not in sn or 'new DynamicVar("PoisonPercent", 8m)' in sn: errs.append("065 PoisonPercent not 5m")
# text round120 (revert) + snake5
newB='敌人每损失[blue]50%[/blue]/[blue]25%[/blue]/[blue]15%[/blue]生命值，召唤[blue]1[/blue]个气态炸弹；场上最多同时存在[blue]1[/blue]个气态炸弹。'
oldB='敌人每损失[blue]50%[/blue]/[blue]25%[/blue]/[blue]15%[/blue]生命值，召唤[blue]1[/blue]个气态炸弹；每场战斗最多召唤[blue]1[/blue]个气态炸弹。'
newS='每回合你第一次对敌人造成伤害时，该敌人会获得等同于其当前生命值[blue]5%[/blue]的[gold]中毒[/gold]。'
for d in (SRC/"assets/localization").iterdir():
 if not d.is_dir(): continue
 r=json.loads((d/"relics.json").read_text(encoding="utf-8"))
 if r.get("bombardierRune.enemyDescription")!=newB: errs.append(d.name+" bombardier desc not round120 revert")
 if r.get("RZDIY_HEX065_RUNE.description")!=newS: errs.append(d.name+" snake desc not 5%")
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); sx=wb["新增海克斯"]; ids=wb["图标与描述"]; rec=wb["改动记录"]; spec=wb["填写规范（必做前置）"]
if str(sx.cell(29,8).value)!=newB: errs.append("H29 not round120 revert")
if str(sx.cell(29,5).value)!='敌人每损失50%/25%/15%血量，召唤一个气态炸弹；场上最多同时存在1个气态炸弹': errs.append("E29 not round120 revert")
if str(sx.cell(97,8).value)!=newS: errs.append("H97 not snake5")
fb=fs=False
for r in range(1,ids.max_row+1):
 t=str(ids.cell(r,2).value or '')
 if t.startswith('28. 炸弹人 ') and '敌方' in t: fb = newB in t and oldB not in t
 if t.startswith('96. 蛇吞象 '): fs = newS in t
if not fb: errs.append("block31 not reverted")
if not fs: errs.append("block96 not snake5")
allrec="\n".join(str(rec.cell(r,c).value or '') for r in range(1,rec.max_row+1) for c in range(1,rec.max_column+1)); allspec="\n".join(str(spec.cell(r,c).value or '') for r in range(1,spec.max_row+1) for c in range(1,spec.max_column+1))
for tag in ["11:30","GasBombLeftShifts","右移","蛇吞象"]:
 if tag not in allrec: errs.append("record missing "+tag)
if "一百一十二" not in allspec: errs.append("spec 112 missing")
# artifacts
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
print("round122 GasBomb death-shift restore gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",h[:12],"pck",ph[:12],"zip",z.stat().st_size)
for e2 in errs[:60]: print("ERR",e2)
sys.exit(1 if errs else 0)
