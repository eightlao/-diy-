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
 if sha(zp)!="d5a77bb50fd7e4e8871de762f39b5788821186719a76d4b38cdc3ee63265444d": errs.append("canonical zip sha")
 with zipfile.ZipFile(zp) as z:
  if sorted(z.namelist())!=["HextechRunesrzdiy180.dll","HextechRunesrzdiy180.json","HextechRunesrzdiy180.pck"]: errs.append("canonical zip not flat: "+str(z.namelist()))
  if hashlib.sha256(z.read("HextechRunesrzdiy180.dll")).hexdigest()!="240b670be79aa4133a3642985929caf5c61b2631bab6b31e7a86564eb1af4d44": errs.append("zip dll hash")
  if hashlib.sha256(z.read("HextechRunesrzdiy180.pck")).hexdigest()!="977b41231119407303429ecd7d01c2937bc4dba5dbe8799cbedbd95184f016e3": errs.append("zip pck hash")
 if zp.stat().st_size!=6960480: errs.append("canonical zip size")
if not (cat/"说明.md").exists() or "直接放在要求文档顶层" not in (cat/"说明.md").read_text(encoding="utf-8"): errs.append("category README missing path note")
if not (cat/"新增海克斯.xlsx").exists() or sha(cat/"新增海克斯.xlsx")!=sha(REQ/"新增海克斯.xlsx"): errs.append("workbook copy mismatch")
print("round143 single canonical rzdiy180 zip at REQ top-level gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:40]: print("ERR",e)
sys.exit(1 if errs else 0)
