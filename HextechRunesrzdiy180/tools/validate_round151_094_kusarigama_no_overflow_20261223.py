#!/usr/bin/env python3
"""2026-12-23 round151: 复核尖端发明家 094 × 锁镰 Kusarigama 是否存在金纸/音叉式超数."""
import pathlib,sys
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
b70=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
if "relic.ShowCounter || relic is Kunai or Shuriken or Kusarigama" not in b70: errs.append("Kusarigama not in candidate pool")
i=b70.index("private static bool TryGetCounterClamp"); j=b70.index("private static bool TryInferForeignCounterClamp",i); clamp=b70[i:j]
if "case Kusarigama kusarigama:" not in clamp or 'propertyName = "AttacksPlayedThisTurn"; threshold = kusarigama.DynamicVars.Cards.IntValue; return true;' not in clamp: errs.append("Kusarigama clamp case missing")
i=b70.index("private async Task<bool> TryTriggerCounterThresholdEffectAsync"); j=b70.index("private static bool TryGetCounterHardCap",i); trig=b70[i:j]
if "case Kusarigama kusarigama:" not in trig: errs.append("Kusarigama threshold dispatch missing")
for n in ["WriteIntCounter(relic, propertyName, after % threshold);","kusarigama.Owner.RunState.Rng.CombatTargets.NextItem(kusarigama.Owner.Creature.CombatState.HittableEnemies)","kusarigama.DynamicVars.Damage","kusarigama.Owner.Creature"]:
 if n not in trig: errs.append("Kusarigama trigger missing "+n)
# +2 的触发次数与“原版再打2次攻击”一致 (threshold 3); 显示值 = 会后 state % 3 始终一致
for before in range(0,40):
 after=before+2
 orig=(after//3)-(before//3)
 cond=(before%3)+2>=3
 via94=1 if cond else 0
 final94=(after%3) if cond else after
 if orig!=via94: errs.append("trigger count mismatch before="+str(before))
 if final94%3 != after%3: errs.append("display residue mismatch before="+str(before))
if (0%3)+2>=3: errs.append("0 +2 should not trigger")
base=pathlib.Path(r"C:\Users\何睿豪\Documents\deepseek-harness\default-workspace\sts2_research\final\核心\参考工程\当前API反编译参考_v0.115.0_ILSpy\MegaCrit\sts2\Core\Models\Relics\Kusarigama.cs")
if base.exists():
 t=base.read_text(encoding="utf-8",errors="ignore")
 for n in ["public override int DisplayAmount","AttacksPlayedThisTurn % DynamicVars.Cards.IntValue","AttacksPlayedThisTurn = 0;","AttacksPlayedThisTurn++;","if (AttacksPlayedThisTurn % intValue == 0)"]:
  if n not in t: errs.append("base Kusarigama anchor missing "+n)
 if "return AttacksPlayedThisTurn;" in t: errs.append("Kusarigama unexpectedly absolute display")
print("round151 094 x Kusarigama over-count gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs: print("ERR",e)
sys.exit(1 if errs else 0)
