#!/usr/bin/env python3
"""融合之锤(113)+咖啡杯(114)同持 → 火堆 0 选项 deadlock 回归门禁（2026-12-20）"""
import pathlib, sys
ROOT=pathlib.Path(__file__).resolve().parent
SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"
t=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_093_115.cs").read_text(encoding="utf-8")
errs=[]
if "OptionId == \"SMITH\"" not in t or "OptionId == \"HEAL\"" not in t: errs.append("113/114 option removal missing")
for needle in ["RzdiyHex113114RestSiteCompletionPatch", "nameof(RestSiteSynchronizer.BeginRestSite)", "completionTaskSource", "TrySetResult", "RzdiyHex113114RestSiteProceedPatch", "nameof(NRestSiteRoom._Ready)", "ShowProceedButton"]:
    if needle not in t: errs.append("rest-site zero-option fix missing: "+needle)
if "using MegaCrit.Sts2.Core.Nodes.Rooms;" not in t: errs.append("missing NRestSiteRoom using")
print("rest-site zero-option fix gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs: print("ERR",e)
sys.exit(1 if errs else 0)
