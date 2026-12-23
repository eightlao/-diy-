#!/usr/bin/env python3
"""2026-12-23 round152: 金币灿灿含自己 + 事件金币 / 升级我的小钱钱 / GainGold 余额兜底."""
import pathlib,hashlib,sys
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
g=(SRC/"src/Runes/GoldRichesRune.cs").read_text(encoding="utf-8")
for n in ["List<Player> recipients = Owner.RunState.Players","Where(static other => other.Creature != null && !other.Creature.IsDead)","OrderBy(static other => other.NetId)","foreach (Player recipient in recipients)","await PlayerCmd.GainGold(gained, recipient);","GoldGainBalancePrefixPatch","HarmonyPatch(typeof(PlayerCmd), nameof(PlayerCmd.GainGold), typeof(decimal), typeof(Player), typeof(bool))","rune._goldBeforeGain = player.Gold;"]:
 if n not in g: errs.append("GoldRiches round152 anchor missing: "+n)
code_only="\n".join(line.split("//")[0] for line in g.splitlines())
if "other != Owner" in code_only or "teammates" in code_only: errs.append("GoldRiches old owner-excluding path remains")
if "含你自己" not in g: errs.append("self-inclusive comment missing")
ev=(W/"out/round152_gold_riches_test_run.txt").read_text(encoding="utf-8")
for n in ["6/6 tests passed","PASS Round152GoldRichesEventGoldIncludesSelf","PASS Round152GoldRichesSinglePlayerEventGold","PASS Round152GoldRichesWithMyShiniesUpgradeIncludesSelf","PASS Round152GoldRichesTwoOwnersDoesNotLoop","PASS Round152GoldRichesWithMyShiniesCombatContext","PASS Round152GoldRichesGainGoldPrefixFallback"]:
 if n not in ev: errs.append("round152 evidence missing "+n)
if not (W/"out/round152_gold_riches_probe_tests.cs").exists(): errs.append("probe source archive missing")
hs=(W/"out/round152_reflect_harness_summary_20261223.txt").read_text(encoding="utf-8")
if "classpatch ok=77 bad=0" not in hs: errs.append("harness 77 summary missing")
if not (W/"out/round152_gold_riches_self_share_20261223.md").exists(): errs.append("round152 audit missing")
hd="240b670be79aa4133a3642985929caf5c61b2631bab6b31e7a86564eb1af4d44"; ph="977b41231119407303429ecd7d01c2937bc4dba5dbe8799cbedbd95184f016e3"; jh="11e70e9c837b9eddeebc132e86277d291566131c861dca8c2eaabd9d2a76cdd9"
dll=W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"
if sha(dll)!=hd or dll.stat().st_size!=577024: errs.append("new DLL hash/size")
for p in [SRC/"workshop"/"content"/"HextechRunesrzdiy180.dll",SRC/".build"/"dist"/"lib"/"0.115.0"/"HextechRunesrzdiy180.dll",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll")]:
 if not p.exists() or sha(p)!=hd: errs.append("dll sync "+str(p))
if sha(SRC/"workshop"/"content"/"HextechRunesrzdiy180.pck")!=ph: errs.append("PCK changed unexpectedly")
if sha(SRC/"workshop"/"content"/"HextechRunesrzdiy180.json")!=jh: errs.append("JSON changed unexpectedly")
for z,zsize,zsha in [(W/"out"/"HextechRunesrzdiy180_0.11.0.zip",6979481,"688fdc47f068ca075dab561a7d8fe1fda382e43356f775cc72fe60c9aca7fcfb"),(W/"out"/"HextechRunesrzdiy180_0.11.0_workshop_compliant.zip",6960480,"d5a77bb50fd7e4e8871de762f39b5788821186719a76d4b38cdc3ee63265444d"),(pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0.zip"),6960480,"d5a77bb50fd7e4e8871de762f39b5788821186719a76d4b38cdc3ee63265444d")]:
 if not z.exists() or z.stat().st_size!=zsize or sha(z)!=zsha: errs.append("zip mismatch "+z.name)
if "v4.20" not in (SRC/"README.md").read_text(encoding="utf-8"): errs.append("README v4.20 missing")
print("round152 GoldRiches self/event/MyShinies gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs: print("ERR",e)
sys.exit(1 if errs else 0)
