#!/usr/bin/env python3
"""2026-12-21 23:28 round114: 弑神者093 灾厄秒杀只在 Doom.Amount == CurrentHp 时算无溢出；>剩余生命不算."""
import pathlib,hashlib,json,zipfile,sys,openpyxl,subprocess
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
src=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
i=src.index("public sealed partial class RzdiyHex093Rune"); j=src.index("/// <summary>所有遗物每回合计数额外加二",i); b=src[i:j]
for n in ["DoomExactPreKillCombatIds","bool exactDoom = DoomExactPreKillCombatIds.Remove(combatId);","!exactDoom","DoomExactKillPatch","[HarmonyPatch(typeof(DoomPower), nameof(DoomPower.DoomKill))]","[HarmonyPrefix]","private static void Prefix(IReadOnlyList<Creature> creatures)","!creature.IsDead && doom != null && doom.Amount == creature.CurrentHp"]:
 if n not in b: errs.append("093 missing "+n)
if b.count("DoomExactPreKillCombatIds.Clear();")<2: errs.append("DoomExactPreKillCombatIds not cleared before/after combat")
# exact gate must be part of qualification before add/reward
if "|| !exactDoom\n\t\t\t\t|| !nonMinion\n\t\t\t\t|| !_rewardedDoomKillIds.Add(combatId)" not in b: errs.append("exactDoom/nonMinion not guarding qualification")
# round113 DoT path still present
for n in ["IsOwnerDamageOverTimeKill","IsOwnerPowerSource<PoisonPower>(target)","IsOwnerPowerSource<HextechBurnPower>(target)","result.OverkillDamage > 0"]:
 if n not in b: errs.append("round113 DoT path lost: "+n)
# compiled ILSpy proof
il=W.parent.parent/"final"/"核心"/"研究笔记"/"decompile"/"tools"/"ilspycmd.exe"; dll=W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"
if il.exists():
 out=subprocess.run([str(il),"-t","HextechRunes.RzdiyHex093Rune",str(dll)],capture_output=True,text=True,encoding="utf-8",errors="ignore",timeout=90).stdout
 for n in ["DoomExactKillPatch","DoomExactPreKillCombatIds","doom.Amount == creature.CurrentHp","bool exactDoom"]:
  if n not in out: errs.append("compiled 093 missing "+n)
# workbook record/spec
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); rec=wb["改动记录"]; spec=wb["填写规范（必做前置）"]
allrec="\n".join(str(rec.cell(r,c).value or '') for r in range(1,rec.max_row+1) for c in range(1,rec.max_column+1)); allspec="\n".join(str(spec.cell(r,c).value or '') for r in range(1,spec.max_row+1) for c in range(1,spec.max_column+1))
for tag in ["23:28","灾厄值==剩余生命","HarmonyPrefix"]:
 if tag not in allrec: errs.append("record missing "+tag)
if "一百零五" not in allspec: errs.append("spec 105 missing")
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
print("round114 exact-Doom gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",h[:12],"pck",ph[:12],"zip",z.stat().st_size)
for e in errs[:50]: print("ERR",e)
sys.exit(1 if errs else 0)
