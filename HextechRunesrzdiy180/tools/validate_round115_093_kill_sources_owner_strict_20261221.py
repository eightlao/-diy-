#!/usr/bin/env python3
"""2026-12-21 23:42 round115: 弑神者093 — 炸弹/历石/荆棘/充能球 exact-kill audit; strict 100%-owner DoT; multiplayer teammate credit."""
import pathlib,hashlib,json,zipfile,sys,openpyxl,subprocess
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
src=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
i=src.index("public sealed partial class RzdiyHex093Rune"); j=src.index("/// <summary>所有遗物每回合计数额外加二",i); b=src[i:j]
# strict 100%-owner DoT attribution
for n in ["bool sawAny = false;","foreach (PowerReceivedEntry entry in CombatManager.Instance.History.Entries.OfType<PowerReceivedEntry>())","entry.Actor != target || entry.Amount <= 0m || entry.Power is not T","sawAny = true;","if (IsOwnerOrOwnPet(entry.Applier))","return true;","target.GetPower<T>()?.Applier is { } applier && IsOwnerOrOwnPet(applier)","Player? applierPlayer = applier.Player ?? applier.PetOwner;","applierPlayer != null && applierPlayer.NetId == Owner.NetId","&& !IsOwnerOrOwnPet(dealer)"]:
 if n not in b: errs.append("093 missing strict attribution: "+n[:70])
if "entry.Applier is { } priorApplier" in b: errs.append("old any-owner history fallback remains")
if b.index("bool sawAny = false;") > b.index("target.GetPower<T>()?.Applier is { } applier"): errs.append("Power.Applier fast path still before strict history scan")
if "private bool IsOwnerOrOwnPet(Creature? applier)" not in b: errs.append("IsOwnerOrOwnPet nullable signature missing")
# round114 exact Doom still intact
for n in ["DoomExactPreKillCombatIds","bool exactDoom = DoomExactPreKillCombatIds.Remove(combatId);","!exactDoom","doom.Amount == creature.CurrentHp"]:
 if n not in b: errs.append("round114 exact doom lost: "+n[:60])
# official four damage sources: dealer is owner -> IsDamageFromOwner true; exact-zero already qualifies (OverkillDamage>0 stays excluded)
base=W.parent/"final"/"核心"/"参考工程"/"当前API反编译参考_v0.115.0_ILSpy"/"MegaCrit"/"sts2"/"Core"/"Models"
evidence={
 "Relics/StoneCalendar.cs":"CreatureCmd.Damage(choiceContext, Owner.Creature.CombatState.HittableEnemies, DynamicVars.Damage, Owner.Creature);",
 "Powers/TheBombPower.cs":"CreatureCmd.Damage(choiceContext, CombatState.HittableEnemies, DynamicVars.Damage, Owner);",
 "Powers/ThornsPower.cs":"CreatureCmd.Damage(choiceContext, dealer, Amount, ValueProp.Unpowered | ValueProp.SkipHurtAnim, Owner, null, null);",
 "Orbs/LightningOrb.cs":"CreatureCmd.Damage(choiceContext, targets, value, ValueProp.Unpowered, Owner.Creature);",
 "Orbs/DarkOrb.cs":"CreatureCmd.Damage(playerChoiceContext, weakestEnemy, EvokeVal, ValueProp.Unpowered, Owner.Creature);",
 "Orbs/GlassOrb.cs":"CreatureCmd.Damage(choiceContext, targets, passiveVal, ValueProp.Unpowered, Owner.Creature);",
}
for f,needle in evidence.items():
 p=base/f
 if p.exists() and needle not in p.read_text(encoding="utf-8"): errs.append("damage-source evidence changed: "+f)
hclean=(W/"repo"/"HextechRunes"/"src"/"Helpers"/"HextechCombatHistoryHelper.cs").read_text(encoding="utf-8")
for n in ["if (IsOwnerOrPet(owner, dealer))","if (dealer?.Side == CombatSide.Player)\n\t\t{\n\t\t\treturn false;\n\t\t}","cardOwner.NetId == owner.NetId"]:
 if n not in hclean: errs.append("official IsDamageFromOwner teammate guard missing: "+n[:60])
# compiled ILSpy proof
il=W.parent.parent/"final"/"核心"/"研究笔记"/"decompile"/"tools"/"ilspycmd.exe"; dll=W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"
if il.exists():
 out=subprocess.run([str(il),"-t","HextechRunes.RzdiyHex093Rune",str(dll)],capture_output=True,text=True,encoding="utf-8",errors="ignore",timeout=90).stdout
 for n in ["PowerReceivedEntry","NetId","sawAny","IsOwnerOrOwnPet"]: 
  if n not in out: errs.append("compiled 093 missing "+n)
# workbook record/spec
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); rec=wb["改动记录"]; spec=wb["填写规范（必做前置）"]
allrec="\n".join(str(rec.cell(r,c).value or '') for r in range(1,rec.max_row+1) for c in range(1,rec.max_column+1)); allspec="\n".join(str(spec.cell(r,c).value or '') for r in range(1,spec.max_row+1) for c in range(1,spec.max_column+1))
for tag in ["23:42","炸弹","历石","荆棘","充能球","NetId","100%"]:
 if tag not in allrec: errs.append("record missing "+tag)
if "一百零六" not in allspec: errs.append("spec 106 missing")
# artifacts
h=sha(dll); pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if h!="15dd7015606419fb160a5f0112c14612b728b3f5809935630fe05fce861ea754": errs.append("DLL hash")
if ph!="3bea100c2af7d4a6b788a0b3bc0e2f832a183b6719e418ece4e8403257260173": errs.append("PCK hash")
if pck.stat().st_size!=7786012: errs.append("PCK size")
for mp in [SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest")]:
 if json.loads(mp.read_text(encoding="utf-8-sig"))["variants"][0]["sha256"]!=h: errs.append("manifest "+str(mp))
for pp in [SRC/".build"/"dist"/"HextechRunesrzdiy180.pck",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck")]:
 if pp.exists() and sha(pp)!=ph: errs.append("pck sync "+str(pp))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
 if hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=h: errs.append("zip dll")
 if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("zip pck")
if z.stat().st_size!=6978682: errs.append("zip size")
print("round115 kill-source + strict owner gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",h[:12],"pck",ph[:12],"zip",z.stat().st_size)
for e in errs[:50]: print("ERR",e)
sys.exit(1 if errs else 0)
