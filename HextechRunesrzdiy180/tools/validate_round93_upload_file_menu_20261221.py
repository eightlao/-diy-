#!/usr/bin/env python3
"""2026-12-21 16:56: round93 — 上传助手新增「8 模组资料文件」直达菜单 + 文件位置速查."""
import json,pathlib,subprocess,sys
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; REQ=pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档"); H=REQ/"上传创意工坊_一键助手"; errs=[]
ps=(H/"upload_helper.ps1").read_text(encoding="utf-8-sig")
for n in ["Show-FilesMenu","Open-TextFile","Replace-CoverImage","New-DescriptionFromConfig","8  打开 / 修改工坊资料（标题、简介、封面、导览图…）","不知道 workshop.json / description.txt / image.png / mod_id.txt 在哪里？按 8","workshop.json   — 标题 / 可见性 / 依赖 / 更新说明","换一张封面","这个文件夹："]:
    if n not in ps: errs.append("helper missing "+n)
if "1  workshop.json" not in ps or "2  description.txt" not in ps or "3  image.png" not in ps or "4  mod_id.txt" not in ps: errs.append("file menu does not list all four files")
g=(REQ/"上传创意工坊_方法与路径.md").read_text(encoding="utf-8")
for n in ["## 文件在哪里 / 怎么改（不用自己找）","输入 8","workshop.json","description.txt","image.png","mod_id.txt","基石符文、解除手牌上限现在没有这个文件","按 **5** 选新的 PNG","按 **7** 自动"]:
    if n not in g: errs.append("guide missing "+n)
q=REQ/"模组资料文件_在哪里_看这里.md"
if not q.exists(): errs.append("quick reference missing")
else:
    qt=q.read_text(encoding="utf-8")
    reg=json.loads((H/"上传模组清单.json").read_text(encoding="utf-8-sig"))
    for m in reg["mods"]:
        if m["workspace"] not in qt: errs.append("quick ref missing workspace "+m["key"])
    for n in ["workshop.json","description.txt","image.png","mod_id.txt","按 8"]:
        if n not in qt: errs.append("quick ref missing "+n)
try:
    r=subprocess.run(["powershell.exe","-NoProfile","-Sta","-ExecutionPolicy","Bypass","-File",str(H/"upload_helper.ps1")],input="1\n8\n0\n0\n0\n",capture_output=True,text=True,encoding="utf-8",errors="replace",timeout=60)
    if r.returncode!=0: errs.append("menu drive exit "+str(r.returncode)+" "+r.stderr[-300:])
    for n in ["模组资料 / 工坊信息 · 海克斯大乱斗","这个文件夹：","1  workshop.json","2  description.txt","3  image.png","4  mod_id.txt","换一张封面","0  返回"]:
        if n not in r.stdout: errs.append("menu drive output missing "+n)
except Exception as ex: errs.append("menu drive ex "+str(ex))
print("round93 file-access UI gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
