#!/usr/bin/env python3
"""2026-12-22 10:55 round120: 炸弹人（敌28）多怪刷过多 GasBomb → 同时上限1 + 召唤后补调原版比例缩放."""
import pathlib,hashlib,json,zipfile,sys,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
e=(SRC/"src/EnemyHexes/ExternalEnemyHexes.cs").read_text(encoding="utf-8")
i=e.index("public sealed class BombardierEnemyPower"); k=e.find("internal static class GoldRichesEnemyHexHook", i); j=k if k>=0 else i+12000; b=e[i:j]
for n in ["MaxLiveGasBombs = 1","combatState.Enemies.Any(static enemy => enemy.IsAlive && enemy.Monster is GasBomb)","if (combatState.Enemies.Any(","summon skipped:","AdjustScaleForAspectRatioMethod","AdjustCreatureScaleForAspectRatio","AdjustCreatureScaleForAspectRatio failed"]:
 if n not in b: errs.append("Bombardier cap/refit missing: "+n[:70])
if b.index("combatState.Enemies.Any(") > b.index("_triggered = true;"): errs.append("cap check must precede _triggered set")
if b.index("AutoLayoutEnemiesMethod.Invoke") > b.index("AdjustScaleForAspectRatioMethod.Invoke"): errs.append("aspect refit must run after PositionEnemies")
ai=b.index("AdjustScaleForAspectRatioMethod.Invoke"); ni=b.find("room.UpdateCreatureNavigation();", ai)
if ni < 0: errs.append("aspect refit must be followed by nav refresh")
# official evidence: AdjustCreatureScaleForAspectRatio exists and reset/scale based on width
nc=(W.parent/"final"/"核心"/"参考工程"/"当前API反编译参考_v0.115.0_ILSpy"/"MegaCrit"/"sts2"/"Core"/"Nodes"/"Rooms"/"NCombatRoom.cs").read_text(encoding="utf-8")
if "private void AdjustCreatureScaleForAspectRatio()" not in nc: errs.append("official AdjustCreatureScaleForAspectRatio missing")
if "private void PositionEnemies(List<NCreature> creatures, float scaling)" not in nc: errs.append("official PositionEnemies missing")
# text: E/H/block/11 locales
newH='敌人每损失[blue]50%[/blue]/[blue]25%[/blue]/[blue]15%[/blue]生命值，召唤[blue]1[/blue]个气态炸弹；场上最多同时存在[blue]1[/blue]个气态炸弹。'
newE='敌人每损失50%/25%/15%血量，召唤一个气态炸弹；场上最多同时存在1个气态炸弹'
for d in (SRC/"assets/localization").iterdir():
 if d.is_dir():
  r=json.loads((d/"relics.json").read_text(encoding="utf-8"))
  if r.get("bombardierRune.enemyDescription")!=newH: errs.append(d.name+" bombardier enemyDescription not cap-synced")
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); s=wb["新增海克斯"]; ids=wb["图标与描述"]; rec=wb["改动记录"]; spec=wb["填写规范（必做前置）"]
if str(s.cell(29,5).value)!=newE: errs.append("E29 not new cap wording")
if str(s.cell(29,8).value)!=newH: errs.append("H29 not new cap wording")
found=False
for k in range(1,ids.max_row+1):
 t=str(ids.cell(k,2).value or '')
 if t.startswith('28. 炸弹人 ') and '敌方' in t:
  found=True
  if newH not in t: errs.append("block31 not cap-synced")
if not found: errs.append("Bombardier block missing")
allrec="\n".join(str(rec.cell(r,c).value or '') for r in range(1,rec.max_row+1) for c in range(1,rec.max_column+1)); allspec="\n".join(str(spec.cell(r,c).value or '') for r in range(1,spec.max_row+1) for c in range(1,spec.max_column+1))
for tag in ["炸弹人","气态炸弹","AdjustCreatureScaleForAspectRatio"]:
 if tag not in allrec: errs.append("record missing "+tag)
if "一百一十" not in allspec: errs.append("spec 110 missing")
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
print("round120 Bombardier cap/aspect gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",h[:12],"pck",ph[:12],"zip",z.stat().st_size)
for e2 in errs[:50]: print("ERR",e2)
sys.exit(1 if errs else 0)
