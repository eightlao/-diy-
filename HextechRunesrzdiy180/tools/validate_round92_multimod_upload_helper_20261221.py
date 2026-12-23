#!/usr/bin/env python3
"""2026-12-21 16:55: round92 — 上传助手多模组 + 路径自动重定位 + 可维护清单."""
import json,pathlib,subprocess,sys
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; REQ=pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档"); H=REQ/"上传创意工坊_一键助手"; errs=[]
reg=json.loads((H/"上传模组清单.json").read_text(encoding="utf-8-sig"))
mods=reg.get("mods",[])
if len(mods)!=3: errs.append("expected 3 mods, got %d"%len(mods))
keys=[m.get("key") for m in mods]
if keys!=["hextech-rzdiy180","keystone-runes","remove-hand-limit"]: errs.append("mod keys unexpected "+str(keys))
manifest_expect={"hextech-rzdiy180":"HextechRunesrzdiy180","keystone-runes":"KeystoneRunes","remove-hand-limit":"RemoveHandLimit"}
for m in mods:
    ws=pathlib.Path(m.get("workspace",""))
    if not (ws/"workshop.json").exists(): errs.append("workspace missing "+str(ws))
    if not (ws/"content").exists(): errs.append("content missing "+str(ws))
    if m.get("manifestId")!=manifest_expect.get(m.get("key")): errs.append("manifestId bad "+str(m.get("key")))
    mids=[]
    for f in (ws/"content").glob("*.json"):
        try: mids.append(json.loads(f.read_text(encoding="utf-8-sig")).get("id"))
        except Exception: pass
    if m.get("manifestId") not in mids: errs.append("manifest id not matched in content "+str(m.get("key")))
if not any("Desktop" in r for r in reg.get("searchRoots",[])) or "D:\\" not in reg.get("searchRoots",[]): errs.append("searchRoots not configured")
ps=(H/"upload_helper.ps1").read_text(encoding="utf-8-sig")
for n in ["Read-Registry","Get-WorkspaceIndex","Find-ModCandidates","Auto-LocateMissingMods","Add-ModFromPath","Invoke-ModMenu","上传模组清单.json","manifestId","workshopTitle","searchHints","HEXTECH_UPLOAD_HELPER_DRYRUN"]:
    if n not in ps: errs.append("helper missing "+n)
if "C:\\Users\\何睿豪\\Documents\\deepseek-harness\\default-workspace\\sts2_research\\hextech_task\\repo\\HextechRunesrzdiy180\\workshop" in ps: errs.append("helper still hardcodes rzdiy180 workspace")
if (H/"upload_helper.ps1").read_bytes()[:3]!=b"\xef\xbb\xbf": errs.append("helper missing UTF-8 BOM")
bat=(H/"上传助手.bat").read_text(encoding="ascii"); 
if "-Sta" not in bat or "upload_helper.ps1" not in bat: errs.append("bat not -Sta aware")
g=(REQ/"上传创意工坊_方法与路径.md").read_text(encoding="utf-8")
for n in ["多个模组","上传模组清单.json","自动找","manifest id","重新定位","基石符文","解除手牌上限","上传助手.bat"]:
    if n not in g: errs.append("guide missing "+n)
if "更新：2026-12-21" not in g: errs.append("guide timestamp not final")
# actual selftest of deployed helper
try:
    r=subprocess.run(["powershell.exe","-NoProfile","-Sta","-ExecutionPolicy","Bypass","-File",str(H/"upload_helper.ps1"),"-SelfTest"],capture_output=True,text=True,encoding="utf-8",errors="replace",timeout=60)
    if r.returncode!=0 or "SELFTEST_OK" not in r.stdout or "SELFTEST mods=3" not in r.stdout: errs.append("helper selftest failed: "+r.stdout[-500:]+r.stderr[-500:])
except Exception as ex: errs.append("selftest ex "+str(ex))
print("round92 multi-mod upload helper gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
