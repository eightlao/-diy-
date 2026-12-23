#!/usr/bin/env python3
"""2026-12-20 H 括号显示核对：
- 死亡证明 H 不得含页数括注；
- 带「括号内容不显示/括号内不显示」的 E，其 H 不得含括号（也不得残留 UI/设计词）；
- 149 条 H 只允许 71 幸运方块 / 178 冥想 这两条保留玩家机制括注；174 升级：刀刃陷阱已去括号。
"""
import json, pathlib, re, sys, openpyxl
ROOT=pathlib.Path(__file__).resolve().parent
WB=pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\新增海克斯.xlsx")
SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"
errs=[]
w=openpyxl.load_workbook(WB, data_only=True); s=w["新增海克斯"]
allow={71,178}; found=set()
def key_of(k):
    return re.sub(r"([a-z0-9])([A-Z])", r"\1_\2", k).upper()
keys={}
homoglyphs=("（","）","(",")")
for r in range(33,182):
    seq=int(s.cell(r,1).value); h=str(s.cell(r,8).value); e=str(s.cell(r,5).value); k=str(s.cell(r,11).value); keys[seq]=key_of(k)
    if any(ch in h for ch in homoglyphs):
        found.add(seq)
        if seq not in allow: errs.append(f"unexpected parentheses in H seq{seq} {s.cell(r,2).value}: {h[:200]}")
    if ("括号内容不显示" in e or "括号内不显示" in e) and any(ch in h for ch in homoglyphs):
        errs.append(f"bracket-note E leaks punctuation into H seq{seq}")
    for bad in ("一页","页签","重随次数为无限","选择一枚海克斯符文"):
        if bad in h: errs.append(f"UI/design text {bad} leaked into H seq{seq}")
if found!=allow: errs.append(f"parenthesis allowlist mismatch: found={sorted(found)} allow={sorted(allow)}")
h41=str(s.cell(42,8).value)
if h41!="移除该海克斯，选择一个本局游戏解锁的[gold]海克斯[/gold]并获得。": errs.append("deathproof H not exact cleaned text")
# localization: all 11 descriptions of DeathProof clean, no 一页 anywhere
for loc in (SRC/"assets/localization").iterdir():
    if not loc.is_dir(): continue
    j=json.loads((loc/"relics.json").read_text(encoding="utf-8"))
    if "一页" in j.get("RZDIY_HEX010_RUNE.description","") or "（" in j.get("RZDIY_HEX010_RUNE.description",""): errs.append(f"{loc.name}: deathproof loc still has parenthetical")
    for kk,v in j.items():
        if kk.startswith("RZDIY_HEX") and kk.endswith(".description") and "一页" in str(v): errs.append(f"{loc.name}: 一页 left in {kk}")
print("bracket visibility gate:", "PASS" if not errs else "FAIL", "H-with-parens=",sorted(found),"errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
