#!/usr/bin/env python3
"""2026-12-21 round107: 日志排查 — Rzdiy 32 个自定义 Power 的 power_atlas Missing sprite 告警；改 HarmonyPrefix 全量映射."""
import pathlib,re,json,hashlib,zipfile,sys,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
hk=(SRC/"src"/"Hooks"/"PackPowerIconHooks.cs").read_text(encoding="utf-8")
if hk.count("[HarmonyPrefix]")!=2: errs.append("need 2 HarmonyPrefix (Icon+BigIcon)")
if "[HarmonyPostfix]" in hk: errs.append("old HarmonyPostfix remains in power icon hooks")
if hk.count("HarmonyPriority(Priority.Low)")!=2: errs.append("need Priority.Low on both prefixes")
for n in ["PackPowerIconCatalog","Resolve(PowerModel power, bool big)","power.GetType().Assembly == typeof(PackPowerIconCatalog).Assembly","PackPowerIconCache.Load(HextechAssets.DivinityPowerIconPath)","RzdiyHex129Power => HeatsinkCardArtPath","RzdiyHex135Power => HextechAssets.FastingPowerIconPath","RzdiyHex003TemporaryDexterityPower or RzdiyHex060TemporaryDexterityPower => VanillaIcon<TemporaryDexterityPower>","RzdiyHex003TemporaryThornsPower => VanillaIcon<TemporaryThornsPower>","RzdiyHex060TemporaryStrengthPower or RzdiyHex127TemporaryStrengthPower => VanillaIcon<TemporaryStrengthPower>","RzdiyPenNibPower => ModelDb.Relic<MegaCrit.Sts2.Core.Models.Relics.PenNib>().BigIcon","RzdiyLastingCandyPower => ModelDb.Relic<MegaCrit.Sts2.Core.Models.Relics.LastingCandy>().BigIcon"]:
 if n not in hk: errs.append("hook missing: "+n)
# enumerate 32 Rzdiy PowerModel-derived classes from source
pnames=set()
for p in (SRC/"src").rglob("*.cs"):
 t=p.read_text(encoding="utf-8")
 for m in re.finditer(r"public sealed (?:partial )?class (\w+)\s*:\s*(?:PowerModel|Temporary\w*Power)\b",t):
  n=m.group(1)
  if n.endswith("Rune") or "Patch" in n: continue
  pnames.add(n)
if len(pnames)!=32: errs.append(f"expected 32 Rzdiy PowerModel classes, got {len(pnames)}")
for must in ["RzdiyDivinityPower","RzdiyMantraPower","RzdiyHex129Power","RzdiyHex135Power","RzdiyHex003TemporaryDexterityPower","RzdiyHex060TemporaryStrengthPower","RzdiyHex127TemporaryStrengthPower","MetenoloneTemporaryStrengthPower"]:
 if must not in pnames: errs.append("known class missing from source scan: "+must)
# repo/import hook presence
if not (SRC/"assets"/"images"/"cards"/"sts1_heatsinks_art.png").exists(): errs.append("heatsink card art asset missing")
rep=W/"out"/"round107_log_analysis_20261221.md"
if not rep.exists(): errs.append("log analysis report missing")
elif ("32 个" not in rep.read_text(encoding="utf-8")) or ("Missing sprite" not in rep.read_text(encoding="utf-8")): errs.append("analysis report incomplete")
# workbook
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); rec=wb["改动记录"]; spec=wb["填写规范（必做前置）"]
allrec="\n".join(str(rec.cell(r,c).value or '') for r in range(1,rec.max_row+1) for c in range(1,rec.max_column+1)); allspec="\n".join(str(spec.cell(r,c).value or '') for r in range(1,spec.max_row+1) for c in range(1,spec.max_column+1))
for tag in ["21:30","Missing sprite","HarmonyPrefix","32"]:
 if tag not in allrec: errs.append("record missing "+tag)
for tag in ["九十八","PackPowerIconCatalog"]:
 if tag not in allspec: errs.append("spec missing "+tag)
# artifacts
h=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll")
if h!="240b670be79aa4133a3642985929caf5c61b2631bab6b31e7a86564eb1af4d44": errs.append("DLL hash")
pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if ph!="977b41231119407303429ecd7d01c2937bc4dba5dbe8799cbedbd95184f016e3": errs.append("PCK hash")
if pck.stat().st_size!=7786108: errs.append("PCK size")
for mp in [SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest")]:
 m=json.loads(mp.read_text(encoding="utf-8-sig"))
 if m["variants"][0]["sha256"]!=h: errs.append("manifest sha != dll "+str(mp))
for pp in [SRC/".build"/"dist"/"HextechRunesrzdiy180.pck",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck")]:
 if pp.exists() and sha(pp)!=ph: errs.append("PCK sync "+str(pp))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
 if hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=h: errs.append("zip dll")
 if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("zip pck")
print("round107 log power-icon gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"powermodels=",len(pnames),"dll",h[:12],"pck",ph[:12],"zip",z.stat().st_size)
for e in errs[:40]: print("ERR",e)
sys.exit(1 if errs else 0)
