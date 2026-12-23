#!/usr/bin/env python3
"""2026-12-21 12:20: 敌方海克斯悬浮多出 NOPE 红框的顶层兜底过滤门禁 (round84)."""
import pathlib,sys,re
ROOT=pathlib.Path(__file__).resolve().parent; SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"; BASE=ROOT.parent/"repo"/"HextechRunes"
errs=[]
p=SRC/"src/Hooks/PackEnemyHexPowerHoverFix.cs"; s=p.read_text(encoding="utf-8")
for n in ["GetEnemyHexHoverTipsPostfix","GetEnemyHexHoverTips\"","GetIconRelicForMonsterHex","__args","__result = [mainTip]","__result = Array.Empty<Type>()","ExpansionAssembly","typeof(PackEnemyHexPowerHoverFix).Assembly","Stripped {count - 1} extra hover tip(s)","Top-level enemy-hex hover filter failed"]:
    if n not in s: errs.append("PackEnemyHexPowerHoverFix missing "+n)
if "harmony.Patch(getHoverTips" not in s: errs.append("top-level GetEnemyHexHoverTips patch call missing")
if "typeof(ModEntry).Assembly" in s: errs.append("ambiguous ModEntry assembly comparison remains (binds base HextechRunes.ModEntry)")
if "try" not in s or "catch (Exception ex)" not in s: errs.append("top-level filter needs exception isolation")
# every listed external enemy-hex display relic type must be defined in our source (assembly check uses this)
me=(SRC/"src/ModEntry.cs").read_text(encoding="utf-8")
if "PackEnemyHexPowerHoverFix.Apply" not in me: errs.append("ModEntry missing hover fix Apply")
batch=(SRC/"src/EnemyHexes/RzdiyBatchEnemyHexes.cs").read_text(encoding="utf-8")
disps=re.findall(r"TryRegister\(ref failures, typeof\((Rzdiy\w+)\), typeof\((Rzdiy\w+)\)",batch)
if len(disps)!=13: errs.append(f"batch enemy hex registrations {len(disps)} != 13")
for rt,pt in disps:
    if not any(("class "+rt) in f.read_text(encoding="utf-8",errors="ignore") for f in (SRC/"src").rglob("*.cs")): errs.append("batch display class missing "+rt)
cat=(SRC/"src/Content/ExpansionCatalog.cs").read_text(encoding="utf-8")
for rt in ["RareTreasureRune","GoldRichesRune","BombardierRune"]:
    if f"RegisterEnemyHex(typeof({rt})" not in cat: errs.append("external enemy hex registration missing "+rt)
    # definition exists somewhere in src
    found=False
    for f in (SRC/"src").rglob("*.cs"):
        if ("class "+rt) in f.read_text(encoding="utf-8",errors="ignore"): found=True; break
    if not found: errs.append("display relic class missing in src: "+rt)
# official method signature remains what we target
b=(BASE/"src/EnemyHexes/MonsterHexCatalog.cs").read_text(encoding="utf-8")
if "public static IEnumerable<IHoverTip> GetEnemyHexHoverTips(MonsterHexKind hex)" not in b: errs.append("base GetEnemyHexHoverTips signature changed")
if "GetIconRelicForMonsterHex(MonsterHexKind hex)" not in b: errs.append("base GetIconRelicForMonsterHex signature changed")
# compiled DLL newer
dll=ROOT.parent/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"
if dll.exists() and dll.stat().st_mtime < p.stat().st_mtime: errs.append("DLL older than hover fix source")
print("round84 enemy hover UI gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
