#!/usr/bin/env python3
"""2026-12-23 round146: 敌方 048 谁选的硫磺！按用户新 E80 同步效果与文本（我方得2力量 → 每友方 → 敌全体0/1/1）."""
import pathlib,json,hashlib,zipfile,sys,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; REQ=pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档"); errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
new="回合开始时，我方所有成员获得[blue]2[/blue]点[gold]力量[/gold]；每有一个友方因此获得[gold]力量[/gold]，所有敌人便获得[blue]0[/blue]/[blue]1[/blue]/[blue]1[/blue]点[gold]力量[/gold]。"
old="回合开始时，所有敌人获得[blue]2[/blue]点[gold]力量[/gold]；每有一个敌人因此获得[gold]力量[/gold]，所有玩家便获得[blue]0[/blue]/[blue]1[/blue]/[blue]1[/blue]点[gold]力量[/gold]。"
# source implementation
s=(SRC/"src"/"EnemyHexes"/"RzdiyBatchEnemyHexes.cs").read_text(encoding="utf-8")
i=s.index("public sealed class RzdiyHex048EnemyPower"); j=s.index("// 095 安东尼的怨恨",i); blk=s[i:j]
for n in ["side != CombatSide.Player","combatState.Allies","List<Creature> allies","foreach (Creature ally in allies)","PowerCmd.Apply<StrengthPower>(choiceContext, ally, BaseStrengthGain, Owner, null)","List<Creature> enemies = combatState.Enemies","decimal extra = (decimal)extraPerAlly * strengthened;","foreach (Creature enemy in enemies)","PowerCmd.Apply<StrengthPower>(choiceContext, enemy, extra, Owner, null)"]:
 if n not in blk: errs.append("048 effect missing: "+n)
if "side != CombatSide.Enemy" in blk: errs.append("048 old enemy-side trigger remains")
if blk.index("foreach (Creature ally in allies)")>blk.index("foreach (Creature enemy in enemies)"): errs.append("048 order wrong: players should be first")
# localization all 11 x 3
langs=[d.name for d in (SRC/"assets"/"localization").iterdir() if d.is_dir()]
for c in langs:
 r=json.loads((SRC/"assets"/"localization"/c/"relics.json").read_text(encoding="utf-8")); p=json.loads((SRC/"assets"/"localization"/c/"powers.json").read_text(encoding="utf-8"))
 for k in ["rzdiyHex047Rune.enemyDescription","RZDIY_HEX048_RUNE.description"]:
  if r.get(k)!=new: errs.append(c+" "+k+" != new")
 if p.get("RZDIY_HEX048_ENEMY_POWER.description")!=new: errs.append(c+" power description != new")
 ir=json.loads((SRC/".build"/"import_project"/"HextechRunesrzdiy180"/"localization"/c/"relics.json").read_text(encoding="utf-8")); ip=json.loads((SRC/".build"/"import_project"/"HextechRunesrzdiy180"/"localization"/c/"powers.json").read_text(encoding="utf-8"))
 if ir.get("rzdiyHex047Rune.enemyDescription")!=new or ip.get("RZDIY_HEX048_ENEMY_POWER.description")!=new: errs.append(c+" import_project loc not synced")
# workbook H80 / block / record; E80 new (user changed)
wb=openpyxl.load_workbook(REQ/"新增海克斯.xlsx",data_only=True); s1=wb["新增海克斯"]; ids=wb["图标与描述"]; rec=wb["改动记录"]
if new not in str(s1.cell(80,8).value or ""): errs.append("workbook H80 not new")
if "所有敌人便获得0/1/1点力量" not in str(s1.cell(80,5).value or ""): errs.append("workbook E80 missing")
found=False
for r in range(1,ids.max_row+1):
 v=str(ids.cell(r,2).value or "")
 if v.startswith("79. 谁选的硫磺！"):
  found=True
  if new not in v: errs.append("block79 not new")
if not found: errs.append("block79 missing")
if not any("round146" in str(rec.cell(r,1).value or "") for r in range(1,rec.max_row+1)): errs.append("record round146 missing")
# out workbook synced
wbo=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); so=wbo["新增海克斯"]
if new not in str(so.cell(80,8).value or ""): errs.append("out workbook H80 not new")
# pck has 33 new and 0 old occurrences
b=(SRC/".build"/"dist"/"HextechRunesrzdiy180.pck").read_bytes(); txt=b.decode('utf-8','ignore')
if txt.count(new)!=33: errs.append("pck new text count !=33: %d"%txt.count(new))
if txt.count(old)!=0: errs.append("pck old text remains: %d"%txt.count(old))
# hashes
hd="240b670be79aa4133a3642985929caf5c61b2631bab6b31e7a86564eb1af4d44"; ph="977b41231119407303429ecd7d01c2937bc4dba5dbe8799cbedbd95184f016e3"
if sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll")!=hd: errs.append("dll sha")
if sha(SRC/"workshop"/"content"/"HextechRunesrzdiy180.dll")!=hd: errs.append("content dll")
if sha(SRC/"workshop"/"content"/"HextechRunesrzdiy180.pck")!=ph: errs.append("content pck")
if sha(REQ/"HextechRunesrzdiy180_0.11.0.zip")!=sha(W/"out"/"HextechRunesrzdiy180_0.11.0_workshop_compliant.zip"): errs.append("canonical zip sync")
print("round146 048 sulfur effect+text sync gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:60]: print("ERR",e)
sys.exit(1 if errs else 0)
