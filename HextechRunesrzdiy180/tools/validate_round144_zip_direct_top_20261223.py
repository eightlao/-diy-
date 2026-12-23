#!/usr/bin/env python3
"""2026-12-23 round144: 用户要求最新压缩包直接显示在要求文档顶层（不藏分类子目录）."""
import pathlib,hashlib,sys
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; REQ=pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档"); errs=[]
zp=REQ/"HextechRunesrzdiy180_0.11.0.zip"; cat=REQ/"模组分类"/"海克斯大乱斗_rzdiy180拓展包"
if not zp.is_file(): errs.append("latest zip not directly in REQ")
if (cat/"HextechRunesrzdiy180_0.11.0.zip").exists(): errs.append("duplicate zip still in category")
if not (cat/"说明.md").exists(): errs.append("category readme missing")
if hashlib.sha256(zp.read_bytes()).hexdigest()!="b5c8641bd44ca5f0f21ad35d4f90baa073f1bbbb3451af8fc0e90ff181aa558a": errs.append("zip sha")
if not (W/"out"/"HextechRunesrzdiy180_0.11.0_workshop_compliant.zip").exists(): errs.append("out flat zip missing")
print("round144 zip direct top-level gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:20]: print("ERR",e)
sys.exit(1 if errs else 0)
