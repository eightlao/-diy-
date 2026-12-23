#!/usr/bin/env python3
"""2026-12-20 22:15: 炸弹人敌我效果同步(奇数回合 TheBombPower / 敌人失血阈值) + 压片战争 金/3/金图标."""
import json,pathlib,sys
ROOT=pathlib.Path(__file__).resolve().parent; SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"; errs=[]
# ---- Bombardier player: odd rounds + TheBombPower
b=(SRC/"src/Runes/BombardierRune.cs").read_text(encoding="utf-8")
for n in ["Owner.PlayerCombatState?.TurnNumber ?? -1","_lastBombTurn","BeforeCombatStart","TheBombPower","PowerCmd.Apply<TheBombPower>","SetDamage(DynamicVars.Damage.BaseValue)"]:
 if n not in b: errs.append("player Bombardier missing "+n)
if "SavedBombStacks" in b: errs.append("player Bombardier still uses old stack counter")
if "RoundNumber % 2" in b or "_lastBombRound" in b: errs.append("player Bombardier still uses odd-round gate")
# ---- Bombardier enemy: lost-HP thresholds per current text
e=(SRC/"src/EnemyHexes/ExternalEnemyHexes.cs").read_text(encoding="utf-8")
for n in ["decimal lostHpPercent = (decimal)(creature.MaxHp - creature.CurrentHp) * 100m / creature.MaxHp;","if (lostHpPercent < Amount) return;"]:
 if n not in e: errs.append("enemy Bombardier lost-threshold missing "+n)
if "(decimal)creature.CurrentHp > (decimal)creature.MaxHp * Amount / 100m" in e: errs.append("enemy Bombardier still uses remaining HP threshold")
# ---- 051 value/rarity
s=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_047_069.cs").read_text(encoding="utf-8")
i=s.index("public sealed partial class RzdiyHex051Rune"); j=s.index("public sealed partial class RzdiyHex052Rune",i); seg=s[i:j]
if "CreatureCmd.GainMaxHp(Owner.Creature, 3m)" not in seg: errs.append("051 heal value not 3m")
if "5m" in seg: errs.append("051 still has 5m")
cat=(SRC/"src/Content/RzdiyBatchCatalog.cs").read_text(encoding="utf-8")
if "(typeof(RzdiyHex051Rune), HextechRarityTier.Gold)" not in cat: errs.append("051 catalog not Gold")
if "(typeof(RzdiyHex051Rune), HextechRarityTier.Silver)" in cat: errs.append("051 catalog still Silver")
# icon mapping & bytes
for p in [ROOT.parent/"tools"/"icon_assignment_20261219.json", SRC/"tools"/"icon_assignment_20261219.json"]:
 jj=json.loads(p.read_text(encoding="utf-8"))
 if jj.get("82")!="vitalitySurgeRune.png": errs.append("assignment82 != vitalitySurgeRune")
src=ROOT.parent/"repo"/"HextechRunes"/"assets/images/relics"/"vitalitySurgeRune.png"; dst=SRC/"assets/images/relics"/"rzdiyHex051Rune.png"
if not dst.exists() or not src.exists() or dst.read_bytes()!=src.read_bytes(): errs.append("051 icon bytes != vitalitySurgeRune")
# ---- localization checks
bomb_new={"zhs":"回合结束时，获得[blue]1[/blue]层[gold]炸弹[/gold]。","eng":"At the end of your turn, gain [blue]1[/blue] [gold]Bomb[/gold].","jpn":"ターンの終了時、[blue]1[/blue]つの[gold]爆弾[/gold]を得る。","kor":"턴 종료 시, [blue]1[/blue]개의 [gold]폭탄[/gold]을 얻습니다."}
new051="获得时可以移除[gold]牌组[/gold]中一半的牌，每移除一张获得[blue]3[/blue]点最大生命。"
for loc in ["ara","eng","esp","fra","jpn","kor","ptb","rus","spa","tha","zhs"]:
 j=json.loads((SRC/"assets/localization"/loc/"relics.json").read_text(encoding="utf-8"))
 if j.get("RZDIY_HEX051_RUNE.description")!=new051: errs.append(loc+" 051 desc not 3")
 d=j.get("BOMBARDIER_RUNE.description","")
 if d==j.get("BOMBARDIER_RUNE.enemyDescription",""): errs.append(loc+" bomb player= enemy")
 if "40" in d: errs.append(loc+" bomb desc still mentions 40")
 if loc in bomb_new and d!=bomb_new[loc]: errs.append(loc+" bomb desc unexpected: "+d[:90])
# ---- workbook D/H/block/icon/history
try:
 import openpyxl
 wb=ROOT.parent/"out"/"新增海克斯_文案优化_20261219.xlsx"; w=openpyxl.load_workbook(wb); s=w["新增海克斯"]; ic=w["图标与描述"]; lib=w["历史图标库"]
 if str(s.cell(28,8).value)!="回合结束时，获得[blue]1[/blue]层[gold]炸弹[/gold]。": errs.append("H28 not synced")
 if s.cell(83,4).value!="金": errs.append("D83 not 金")
 if str(s.cell(83,4).fill.fgColor.rgb)!="FFFFEEAD": errs.append("D83 fill not gold")
 if str(s.cell(83,8).value)!=new051: errs.append("H83 not synced")
 if "VitalitySurgeRune" not in str(s.cell(83,7).value or ""): errs.append("G83 icon source not vitalitySurge")
 icb="\n".join(str(c.value or "") for row in ic.iter_rows() for c in row)
 if "82. 压片战争 ｜ 通用 ｜ 金（Gold）" not in icb: errs.append("block 82 header not gold")
 if "VitalitySurgeRune" not in icb: errs.append("block 82 icon source missing")
 for r in range(1,ic.max_row+1):
  bv=str(ic.cell(r,2).value or "")
  if bv.startswith("27. 炸弹人"):
   if "奇数回合结束" in bv or "回合结束时，获得[blue]1[/blue]层[gold]炸弹[/gold]。" not in bv: errs.append("bomb block not synced")
   break
 # block 85 K fill
 for r in range(1,ic.max_row+1):
  if str(ic.cell(r,2).value or "").startswith("82. 压片战争"):
   if ic.cell(r,11).value!="金": errs.append("block K85 not 金")
   if str(ic.cell(r,11).fill.fgColor.rgb)!="FFFFEEAD": errs.append("block K85 fill not gold")
 pl=vt=None
 for r in range(2,lib.max_row+1):
  f=str(lib.cell(r,6).value or ""); g=str(lib.cell(r,7).value or "")
  if f=="plateletRune.png": pl=g
  if f=="vitalitySurgeRune.png": vt=g
 if "82 压片战争" in pl: errs.append("platelet still claims 82")
 if "82 压片战争" not in vt: errs.append("vitalitySurge missing 82")
except Exception as ex: errs.append("workbook "+str(ex))
print("round76 Bombardier + 051 gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:40]: print("ERR",e)
sys.exit(1 if errs else 0)
