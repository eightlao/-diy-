#!/usr/bin/env python3
"""2026-12-21 17:20: round95 — 上传助手：创意工坊导览图 previews 查看/增改删 + 工坊字段表单 + content清单 + 上传日志."""
import json,pathlib,subprocess,sys
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; REQ=pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档"); H=REQ/"上传创意工坊_一键助手"; errs=[]
ps=(H/"upload_helper.ps1").read_text(encoding="utf-8-sig")
for n in ["Show-GalleryMenu","Add-GalleryImages","Replace-GalleryImage","Remove-GalleryImage","Show-WorkshopFieldsMenu","Show-ContentListView","Show-UploadHistoryView","8  创意工坊导览图（previews）— 查看 / 添加 / 替换 / 删除","9  查看 / 修改工坊字段","10 查看上传内容清单","11 查看上次上传记录与日志","[还没有 previews 文件夹]","previews_backup","Steam 按【文件名】认导览图"]:
    if n not in ps: errs.append("helper missing "+n)
for n in ["1  查看某张导览图","2  添加导览图","3  替换某张导览图","4  删除某张导览图","6  内容分级 contentDescriptors","7  版本分支 minBranch / maxBranch","工坊设定摘要"]:
    if n not in ps: errs.append("helper missing new-ui text "+n)
g=(REQ/"上传创意工坊_方法与路径.md").read_text(encoding="utf-8")
for n in ["导览图（previews）","8 → 8","8 → 9","8 → 10","8 → 11","previews_backup","其它可查看 / 可修改的东西","工坊字段","内容分级","版本分支"]:
    if n not in g: errs.append("guide missing "+n)
qt=(REQ/"模组资料文件_在哪里_看这里.md").read_text(encoding="utf-8")
for n in ["导览图","8 → 8","8 → 9","content","mod-uploader.log"]:
    if n not in qt: errs.append("quick ref missing "+n)
# registry display names must match actual workshop.json titles
reg=json.loads((H/"上传模组清单.json").read_text(encoding="utf-8-sig"))
for m in reg["mods"]:
    cfg=json.loads((pathlib.Path(m["workspace"])/"workshop.json").read_text(encoding="utf-8-sig"))
    if m.get("name")!=cfg.get("title"): errs.append("registry name != title for "+m.get("key"))
    if m.get("workshopTitle")!=cfg.get("title"): errs.append("registry workshopTitle != title for "+m.get("key"))
# drive menus: select mod1 -> 8 files -> 8 gallery -> 0 -> 9 fields -> 0 -> 0 -> 0 -> 0 exit
try:
    r=subprocess.run(["powershell.exe","-NoProfile","-Sta","-ExecutionPolicy","Bypass","-File",str(H/"upload_helper.ps1")],input="1\n8\n8\n0\n9\n0\n0\n0\n0\n",capture_output=True,text=True,encoding="utf-8",errors="replace",timeout=60)
    if r.returncode!=0: errs.append("menu drive exit "+str(r.returncode)+" "+(r.stderr or "")[-300:])
    for n in ["创意工坊导览图（previews）· 海克斯大乱斗","工坊字段查看 / 修改 · 海克斯大乱斗","1  标题 title：海克斯大乱斗：弱智diy拓展包","6  内容分级 contentDescriptors：无","7  版本分支 minBranch / maxBranch：未设置","工坊设定摘要"]:
        if n not in r.stdout: errs.append("menu drive output missing "+n)
    if "还没有 previews 文件夹" not in r.stdout and "张导览图" not in r.stdout: errs.append("menu drive output missing gallery list/empty state")
except Exception as ex: errs.append("menu drive ex "+str(ex))
print("round95 previews gallery + workshop fields gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:40]: print("ERR",e)
sys.exit(1 if errs else 0)
