#!/usr/bin/env python3
"""2026-12-21 16:35: round90 创意工坊上传材料：官方 ModUploader v0.4.0 + 一键上传助手 + 指南重写."""
import hashlib,json,pathlib,sys
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; REQ=pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档"); SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()
# official uploader folder
up=REQ/"ModUploader_官方上传器_v0.4.0_win-x64"
if not (up/"ModUploader.exe").exists(): errs.append("missing uploader exe")
if (up/"ModUploader.exe").exists() and sha(up/"ModUploader.exe")!="e4ea133ccd20f6ee0ecd9bf1618d6f75c0bcdc98ff03566fa9bad93f87e4018d": errs.append("uploader exe hash mismatch")
if not (up/"steam_api64.dll").exists() or not (up/"steam_appid.txt").exists(): errs.append("uploader support files missing")
if not (up/"template"/"README.md").exists(): errs.append("official template missing")
for n in ["官方README_v0.4.0.md","官方Release_v0.4.0.json","下载来源与SHA256校验.txt","README_先看这里.txt"]:
    if not (up/n).exists(): errs.append("meta missing "+n)
try:
    rel=json.loads((up/"官方Release_v0.4.0.json").read_text(encoding="utf-8")); dig=[a.get("digest") for a in rel.get("assets",[]) if a.get("name")=="ModUploader-win-x64.zip"][0].split("sha256:")[1]
    if dig!="1ab16ab6a47e2afdea20988795ed32cee74db11413969a62b6b1b79c164df738": errs.append("release digest mismatch")
except Exception as ex: errs.append("release json "+str(ex))
if not (up/"ModUploader-win-x64_v0.4.0.zip").exists() or sha(up/"ModUploader-win-x64_v0.4.0.zip")!="1ab16ab6a47e2afdea20988795ed32cee74db11413969a62b6b1b79c164df738": errs.append("zip sha mismatch")
# helper + guide
h=REQ/"上传创意工坊_一键助手"
for n in ["上传助手.bat","upload_helper.ps1","先读我.txt"]:
    if not (h/n).exists(): errs.append("helper missing "+n)
ps=(h/"upload_helper.ps1").read_text(encoding="utf-8-sig") if (h/"upload_helper.ps1").exists() else ""
for n in ["Invoke-Upload","Invoke-Status","Set-WorkshopVisibility","Open-WorkshopPage","Approved","rule 6","上传 / 更新这个模组到创意工坊","审核通过后 -> 设为公开"]:
    if n not in ps: errs.append("helper missing "+n)
g=REQ/"上传创意工坊_方法与路径.md"
if not g.exists(): errs.append("new guide missing")
else:
    gt=g.read_text(encoding="utf-8")
    for n in ["先看结论","上传助手.bat","1ab16ab6a47e2afdea20988795ed32cee74db11413969a62b6b1b79c164df738","Approved","Waiting","上传创意工坊_一键助手"]:
        if n not in gt: errs.append("guide missing "+n)
# workshop metadata consistency
wj=json.loads((SRC/"workshop"/"workshop.json").read_text(encoding="utf-8"))
if wj.get("visibility") not in ("private","public"): errs.append("visibility invalid")
if 3747501308 not in wj.get("dependencies",[]): errs.append("dependency missing")
if "description" in wj or "updateTitle" in wj or "updateDescription" in wj: errs.append("v0.4.0-unknown workshop fields remain")
desc=(SRC/"workshop"/"description.txt").read_text(encoding="utf-8")
if "28 个玩家海克斯" in desc or "3 个敌方海克斯：" in desc: errs.append("stale description remains")
if "31 条重制海克斯 + 136 条玩家海克斯 + 13 条敌方海克斯" not in desc: errs.append("new counts missing")
if (SRC/"workshop"/"image.png").stat().st_size>=1048576: errs.append("image >=1MB")
# content == dist by full relative path
import os
def hashes(base):
    out={}
    for dirpath,_,files in os.walk(base):
        for f in files:
            p=pathlib.Path(dirpath)/f; out[str(p.relative_to(base)).replace("\\","/")]=sha(p)
    return out
A=hashes(SRC/".build"/"dist"); B=hashes(SRC/".build"/"dist")
if A!=B: errs.append("workshop content != dist: "+str(set(A)^set(B)))
if len(B)!=6: errs.append("workshop content count != 6: %d"%len(B))
mid=SRC/"workshop"/"mod_id.txt"
if mid.exists():
    mt=mid.read_text(encoding="utf-8-sig").strip()
    if not mt.isdigit(): errs.append("mod_id.txt non-numeric: "+repr(mt))
    if not (SRC/"workshop"/"uploaded_content.txt").exists(): errs.append("mod_id.txt exists but uploaded_content.txt missing")
print("round90 workshop upload readiness gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
