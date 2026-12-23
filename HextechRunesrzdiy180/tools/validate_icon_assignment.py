#!/usr/bin/env python3
"""海克斯图标对齐门禁：要求所有新海克斯(序号32-180)的 G 列、图标与描述区块都指向「历史图标库」，且 mod 实际图标文件与主模组历史图一致。
用法: python validate_icon_assignment.py [工作簿] [主模组历史图标目录] [rzdiy180图标目录]
exit 0 = 通过；exit 1 = 失败（禁止带着占位图构建/交付）。
"""
import sys, hashlib, re, pathlib, openpyxl

HERE = pathlib.Path(__file__).resolve().parent
REPO = HERE.parent / "repo"
wb_path = pathlib.Path(sys.argv[1]) if len(sys.argv) > 1 else pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\新增海克斯.xlsx")
hist_dir = pathlib.Path(sys.argv[2]) if len(sys.argv) > 2 else REPO / "HextechRunes/assets/images/relics"
dst_dir = pathlib.Path(sys.argv[3]) if len(sys.argv) > 3 else REPO / "HextechRunesrzdiy180/assets/images/relics"
w = openpyxl.load_workbook(wb_path, data_only=True)
ws = w["新增海克斯"]; w2 = w["图标与描述"]
errs = []
for r in range(33, 182):
    seq = str(ws.cell(r, 1).value); g = str(ws.cell(r, 7).value or "")
    if "自动补齐" in g: errs.append(f"{seq}: G 仍是自动补齐/占位: {g}")
    if not g.startswith("历史：") or " ｜ " not in g or not g.endswith(".png"):
        errs.append(f"{seq}: G 格式不是「历史：中文名（类名） ｜ file」: {g}")
        continue
    fn = g.rsplit(" ｜ ", 1)[1].strip()
    k = str(ws.cell(r, 11).value); target = k[:1].lower() + k[1:] + ".png"
    a = hist_dir / fn; b = dst_dir / target
    if not a.exists(): errs.append(f"{seq}: 历史图标文件不存在 {a}"); continue
    if not b.exists(): errs.append(f"{seq}: rzdiy 实际图标不存在 {b}"); continue
    if hashlib.sha256(a.read_bytes()).hexdigest() != hashlib.sha256(b.read_bytes()).hexdigest():
        errs.append(f"{seq}: 实际图标 {b.name} 与历史来源 {fn} 不一致（仍是占位/未复制）")
    bt = str(w2.cell(35 + (r - 33), 2).value or "")
    if "图标来源：" not in bt or g not in bt: errs.append(f"{seq}: 图标与描述区块未同步 G")
    if "自动补齐" in bt: errs.append(f"{seq}: 图标与描述区块仍写自动补齐")
print(f"checked 149 rows; errors={len(errs)}")
for e in errs[:30]: print("ERR", e)
sys.exit(1 if errs else 0)
