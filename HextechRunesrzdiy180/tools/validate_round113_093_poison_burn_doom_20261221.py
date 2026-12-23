#!/usr/bin/env python3
"""2026-12-21 23:17 round113: 弑神者093 — 毒/灼烧(HextechBurnPower)刚好扣到0与灾厄Doom秒杀计入无溢出击杀；其它来源不误触."""
import pathlib,hashlib,json,zipfile,sys,openpyxl,subprocess
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
src=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
i=src.index("public sealed partial class RzdiyHex093Rune"); j=src.index("/// <summary>所有遗物每回合计数额外加二",i); b=src[i:j]
for n in ["IsOwnerDamageOverTimeKill(dealer, props, target, cardSource)","IsOwnerPowerSource<PoisonPower>(target)","IsOwnerPowerSource<HextechBurnPower>(target)","props.HasFlag(ValueProp.Unpowered)","dealer != null || cardSource != null","target.GetPower<T>()?.Applier is { } applier","PowerReceivedEntry","entry.Amount <= 0m","AfterDiedToDoom(PlayerChoiceContext choiceContext, IReadOnlyList<Creature> creatures)","IsOwnerPowerSource<DoomPower>(creature)","_rewardedDoomKillIds.Add(combatId)","_pendingKillRewards += qualifying.Count","com.qualifying"]:
 if n=="com.qualifying": continue
 if n not in b: errs.append("093 missing "+n)
if "result.OverkillDamage > 0" not in b: errs.append("OverkillDamage guard missing")
if "IsDamageFromOwner(dealer, cardSource)" not in b: errs.append("direct owner damage path lost")
if "IsOwnerOrOwnPet" not in b or "applier.PetOwner == Owner" not in b: errs.append("owner/pet applier check missing")
if "_pendingKillRewards++" not in b or "AfterCombatVictory(CombatRoom room)" not in b: errs.append("all-pending/reward-victory path missing")
if "GrantKillRewardsAsync(1, \"rzdiy-hex093-kill\")" in b: errs.append("still immediate mid-combat kill reward")
if "CombatManager.Instance.IsEnding" in b: errs.append("still IsEnding-only deferral")
if "_rewardedDoomKillIds.Clear();" not in b or b.count("_rewardedDoomKillIds.Clear();")<2: errs.append("doom dedupe set not cleared on start/end")
# evidence: official DOT damage flows are dealer=null/cardSource=null + Unpowered; Doom bypasses AfterDamageGiven
powfile=W/"repo"/"HextechRunes"/"src"/"Powers"/"HextechPowers.cs"
if powfile.exists():
 t=powfile.read_text(encoding="utf-8")
 if "ValueProp.Unpowered" not in t or "CreatureCmd.Damage(choiceContext, Owner, hpLoss, valueProps, null, null)" not in t: errs.append("HextechBurnPower damage-flow evidence changed")
poi=W.parent/"final"/"核心"/"参考工程"/"当前API反编译参考_v0.115.0_ILSpy"/"MegaCrit"/"sts2"/"Core"/"Models"/"Powers"/"PoisonPower.cs"
if poi.exists():
 t=poi.read_text(encoding="utf-8")
 if "CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Owner, Amount, ValueProp.Unblockable | ValueProp.Unpowered, null, null)" not in t: errs.append("PoisonPower damage-flow evidence changed")
doom=W.parent/"final"/"核心"/"参考工程"/"当前API反编译参考_v0.115.0_ILSpy"/"MegaCrit"/"sts2"/"Core"/"Models"/"Powers"/"DoomPower.cs"
if doom.exists():
 t=doom.read_text(encoding="utf-8")
 if "CreatureCmd.Kill(creature, null)" not in t or "Hook.AfterDiedToDoom" not in t: errs.append("DoomPower evidence changed")
# compiled DLL contains new members (optional ILSpy)
il=W.parent.parent/"final"/"核心"/"研究笔记"/"decompile"/"tools"/"ilspycmd.exe"; dll=W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"
if il.exists():
 out=subprocess.run([str(il),"-t","HextechRunes.RzdiyHex093Rune",str(dll)],capture_output=True,text=True,encoding="utf-8",errors="ignore",timeout=90).stdout
 for n in ["IsOwnerDamageOverTimeKill","IsOwnerPowerSource","AfterDiedToDoom","_rewardedDoomKillIds"]:
  if n not in out: errs.append("compiled 093 missing "+n)
# workbook record/spec
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); rec=wb["改动记录"]; spec=wb["填写规范（必做前置）"]
allrec="\n".join(str(rec.cell(r,c).value or '') for r in range(1,rec.max_row+1) for c in range(1,rec.max_column+1)); allspec="\n".join(str(spec.cell(r,c).value or '') for r in range(1,spec.max_row+1) for c in range(1,spec.max_column+1))
for tag in ["23:17","弑神者","HextechBurnPower","AfterDiedToDoom"]:
 if tag not in allrec: errs.append("record missing "+tag)
if "一百零四" not in allspec: errs.append("spec 104 missing")
# artifacts: DLL changed (round113), PCK unchanged (round112); validate both
h=sha(dll); pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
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
print("round113 093 poison/burn/doom gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",h[:12],"pck",ph[:12],"zip",z.stat().st_size)
for e in errs[:50]: print("ERR",e)
sys.exit(1 if errs else 0)
