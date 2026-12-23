#!/usr/bin/env python3
"""幸运方块=面包三明治式合成 + 常态不进池 门禁（2026-12-20）"""
import pathlib, re, sys
ROOT=pathlib.Path(__file__).resolve().parent
SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"
errs=[]
cat=(SRC/"src/Content/RzdiyBatchCatalog.cs").read_text(encoding="utf-8")
if "rune == typeof(RzdiyHex040Rune) ? PlayerRuneFlags.SelectionExcluded" not in cat: errs.append("040 not SelectionExcluded")
if "flags: flags" not in cat: errs.append("RegisterPlayerRune does not pass flags")
code=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_024_046.cs").read_text(encoding="utf-8")
i=code.index("public sealed partial class RzdiyHex037Rune"); j=code.index("public sealed partial class RzdiyHex040Rune")
s=code[i:j]
if s.count("RzdiyHex040AssemblyHelper.TryAssemble(Owner)")!=6: errs.append("037/038/039 must call TryAssemble after both branches")
if "RzdiyHex037Rune? weapon" not in s or "RzdiyHex038Rune? bag" not in s or "RzdiyHex039Rune? caseBox" not in s: errs.append("missing trio lookups")
for needle in ["if (player.GetRelic<RzdiyHex040Rune>() != null)", "foreach (RelicModel rune in new RelicModel[] { weapon, bag, caseBox })", "await RelicCmd.Remove(rune);", "ModelDb.GetId<RzdiyHex040Rune>()", "SaveManager.Instance.MarkRelicAsSeen(luckyBlock)", "await RelicCmd.Obtain(luckyBlock, player);"]:
    if needle not in s: errs.append("assembly helper missing: "+needle)
print("lucky block assembly gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs: print("ERR",e)
sys.exit(1 if errs else 0)
