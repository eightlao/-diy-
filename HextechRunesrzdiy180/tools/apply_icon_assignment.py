import openpyxl,json,shutil,pathlib
base=pathlib.Path(r"C:\Users\何睿豪\Documents\deepseek-harness\default-workspace\sts2_research\hextech_task")
w=openpyxl.load_workbook(r"C:\Users\何睿豪\Desktop\要求文档\新增海克斯.xlsx")
ws=w["新增海克斯"]; w2=w["图标与描述"]; lib=w["历史图标库"]
M=json.loads((base/"icon_assignment_proposal.json").read_text(encoding="utf-8"))
libmap={str(lib.cell(i,6).value):(i,str(lib.cell(i,1).value),str(lib.cell(i,2).value),str(lib.cell(i,4).value)) for i in range(3,lib.max_row+1)}
rsrc=base/"repo"/"HextechRunes"/"assets"/"images"/"relics"; rdst=base/"repo"/"HextechRunesrzdiy180"/"assets"/"images"/"relics"
missing=[]; bad=[]
for r in range(33,182):
    seq=str(ws.cell(r,1).value); f=M[seq]; info=libmap.get(f)
    if not info: missing.append((seq,f)); continue
    li,cls,cn,rar=info
    if rar != {"银":"Silver","金":"Gold","彩":"Prismatic"}.get(str(ws.cell(r,4).value)): bad.append((seq,f,rar))
    if not (rsrc/f).exists(): missing.append((seq,f,"file")); continue
    ws.cell(r,7).value=f"历史：{cn}（{cls}） ｜ {f}"
    k=str(ws.cell(r,11).value); fname=k[:1].lower()+k[1:]+".png"
    shutil.copyfile(rsrc/f, rdst/fname)
    # update 图标与描述 block icon source line
    er=35+(r-33); v=str(w2.cell(er,2).value or "");
    if "图标来源：" in v: w2.cell(er,2).value=v.split("图标来源：")[0]+"图标来源："+ws.cell(r,7).value
    # append target to library usage column
    old=str(lib.cell(li,7).value or "").strip(); tag=f"{seq} {ws.cell(r,2).value}"
    if old in ("","None"): lib.cell(li,7).value=tag
    elif tag not in old: lib.cell(li,7).value=old+"、"+tag
print("missing",missing[:20],"badrar",bad[:20])
wl=w["改动记录"]; wl.cell(25,1,"2026-12-19 149条海克斯图标补齐为历史图标库来源"); wl.cell(25,2,"按同稀有度+语义从历史图标库为149条逐一选图：G列改历史：中文名（类名）｜file；图标与描述区块图标来源同步；实际 assets/images/relics/rzdiyHexNNNRune.png 从主模组历史图标复制覆盖占位图；历史图标库第7列追加被用于。")
out=base/"out"/"新增海克斯_图标补齐_20261219.xlsx"; w.save(out); print("saved",out)