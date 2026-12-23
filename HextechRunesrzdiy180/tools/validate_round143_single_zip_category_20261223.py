#!/usr/bin/env python3
"""2026-12-23 round143/144: 最新 rzdiy180 成品 zip 直接放要求文档顶层；分类目录只留说明+工作簿副本."""
import pathlib,hashlib,zipfile,sys
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; REQ=pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档"); errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
cat=REQ/"模组分类"/"海克斯大乱斗_rzdiy180拓展包"
if not cat.is_dir(): errs.append("category folder missing")
zp=REQ/"HextechRunesrzdiy180_0.11.0.zip"
if not zp.exists(): errs.append("canonical zip missing at top-level REQ")
if (cat/"HextechRunesrzdiy180_0.11.0.zip").exists(): errs.append("duplicate zip remains in category")
if (REQ/"HextechRunesrzdiy180_0.11.0_workshop_compliant.zip").exists(): errs.append("old top-level compliant zip still exists")
tz=[p.name for p in REQ.iterdir() if p.is_file() and p.suffix=='.zip' and 'rzdiy180' in p.name.lower()]
if tz!=["HextechRunesrzdiy180_0.11.0.zip"]: errs.append("top-level rzdiy180 zips unexpected: "+str(tz))
names=sorted(p.name for p in cat.iterdir())
if names!=sorted(["说明.md","新增海克斯.xlsx"]): errs.append("category contents after moving zip: "+str(names))
if zp.exists():
 if sha(zp)!="b5c8641bd44ca5f0f21ad35d4f90baa073f1bbbb3451af8fc0e90ff181aa558a": errs.append("canonical zip sha")
 with zipfile.ZipFile(zp) as z:
  if sorted(z.namelist())!=["HextechRunesrzdiy180.dll","HextechRunesrzdiy180.json","HextechRunesrzdiy180.pck"]: errs.append("canonical zip not flat: "+str(z.namelist()))
  if hashlib.sha256(z.read("HextechRunesrzdiy180.dll")).hexdigest()!="15dd7015606419fb160a5f0112c14612b728b3f5809935630fe05fce861ea754": errs.append("zip dll hash")
  if hashlib.sha256(z.read("HextechRunesrzdiy180.pck")).hexdigest()!="3bea100c2af7d4a6b788a0b3bc0e2f832a183b6719e418ece4e8403257260173": errs.append("zip pck hash")
 if zp.stat().st_size!=6959681: errs.append("canonical zip size")
if not (cat/"说明.md").exists() or "直接放在要求文档顶层" not in (cat/"说明.md").read_text(encoding="utf-8"): errs.append("category README missing path note")
if not (cat/"新增海克斯.xlsx").exists() or sha(cat/"新增海克斯.xlsx")!=sha(REQ/"新增海克斯.xlsx"): errs.append("workbook copy mismatch")
print("round143 single canonical rzdiy180 zip at REQ top-level gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:40]: print("ERR",e)
sys.exit(1 if errs else 0)
