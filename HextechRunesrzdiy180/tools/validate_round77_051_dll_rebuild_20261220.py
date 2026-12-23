#!/usr/bin/env python3
"""2026-12-20 22:20: 压片战争 金/3 生效门禁 — DLL 必须真的重新编译到 051 Gold + 3m."""
import pathlib,subprocess,sys
ROOT=pathlib.Path(__file__).resolve().parent; SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"; errs=[]
cat=(SRC/"src/Content/RzdiyBatchCatalog.cs").read_text(encoding="utf-8")
if "(typeof(RzdiyHex051Rune), HextechRarityTier.Gold)" not in cat: errs.append("source catalog 051 not Gold")
src=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_047_069.cs").read_text(encoding="utf-8")
i=src.index("public sealed partial class RzdiyHex051Rune"); j=src.index("public sealed partial class RzdiyHex052Rune",i); seg=src[i:j]
if "CreatureCmd.GainMaxHp(Owner.Creature, 3m)" not in seg: errs.append("source 051 GainMaxHp not 3m")
dll=ROOT.parent/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"
if not dll.exists(): errs.append("missing build dll")
else:
    st=dll.stat(); latest=max((SRC/"src/Content/RzdiyBatchCatalog.cs").stat().st_mtime,(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_047_069.cs").stat().st_mtime)
    if st.st_mtime < latest: errs.append("build dll older than 051 source — csc not rerun")
    # Prefer actual decompilation proof (ilspycmd); fallback to mtime check only if missing.
    il=ROOT.parent.parent/"final"/"核心"/"研究笔记"/"decompile"/"tools"/"ilspycmd.exe"
    if il.exists():
        try:
            out=subprocess.run([str(il),"-t","HextechRunesrzdiy180.RzdiyBatchCatalog",str(dll)],capture_output=True,text=True,encoding="utf-8",errors="ignore",timeout=90).stdout
            catlines=[l.strip() for l in out.splitlines() if "RzdiyHex051Rune" in l]
            if not any("(HextechRarityTier)1)" in l for l in catlines): errs.append("DLL catalog 051 not Gold: "+str(catlines[:2]))
            out2=subprocess.run([str(il),"-t","HextechRunes.RzdiyHex051Rune",str(dll)],capture_output=True,text=True,encoding="utf-8",errors="ignore",timeout=90).stdout
            if "GainMaxHp(((RelicModel)this).Owner.Creature, 3m)" not in out2: errs.append("DLL 051 GainMaxHp not 3m")
        except Exception as ex: errs.append("ilspy check failed: "+str(ex))
print("round77 051 DLL rebuild gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
