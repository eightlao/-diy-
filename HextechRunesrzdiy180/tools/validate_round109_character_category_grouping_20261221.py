#!/usr/bin/env python3
"""2026-12-21 22:08 round109: 重修角色海克斯归类 — 撤 CHARACTER_EXTENSION 新筛选；54条回各角色分类，分类内额外拓展包来源组."""
import pathlib,re,json,hashlib,zipfile,sys,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
te=(SRC/"src/Content/ExpansionCatalog.cs").read_text(encoding="utf-8"); tb=(SRC/"src/Content/RzdiyBatchCatalog.cs").read_text(encoding="utf-8")
if "CHARACTER_EXTENSION" in te or "CHARACTER_EXTENSION" in tb: errs.append("CHARACTER_EXTENSION still in catalogs")
if "CharacterExtensionPoolLabelKey" in te or "CharacterExtensionPoolLabelKey" in tb: errs.append("CharacterExtensionPoolLabelKey const remains")
if "if (pool.HasValue) continue;" not in te: errs.append("ExpansionCatalog must skip pool label for character-pool runes")
if "if (!characterPool.HasValue) { try { HextechRunesInterop.SetPlayerRunePoolLabel(rune, PoolLabelKey); } catch { } }" not in tb: errs.append("RzdiyBatchCatalog must only pool-label non-character runes")
for t,tag in [(te,"Expansion"),(tb,"Batch")]:
 if 'SetPlayerRunePoolLabel(rune, PoolLabelKey)' not in t: errs.append(tag+" no SPONSOR_PACK label for generic runes")
 if 'HEXTECH_CONFIG_SOURCE_EXTRA_PACK' not in (te if tag=='Expansion' else te+tb): errs.append("config source title key missing")
# count character-pool classification still 7+47 and requires no pool label
i=te.index("PlayerRunes ="); j=te.index("];",i); expchar=sum("PlayerRuneCharacterPool." in l for l in te[i:j].splitlines() if "Rune)" in l)
i=tb.index("CharacterPools ="); j=tb.index("};",i); batchchar=len(re.findall(r"\[typeof\(RzdiyHex\d+Rune\)\] = PlayerRuneCharacterPool\.",tb[i:j]))
if expchar!=7 or batchchar!=47: errs.append(f"character pool counts {expchar}+{batchchar} != 7+47")
# no obsolete locale files anywhere in assets / import_project; no HEXTECH_POOL.CHARACTER_EXTENSION in any locale
for f in [SRC/"assets"/"localization", SRC/".build"/"import_project"/"HextechRunesrzdiy180"/"localization"]:
 for p in f.glob("*/relic_collection.json"): errs.append("obsolete relic_collection file: "+str(p))
for p in (SRC/"assets"/"localization").glob("*/relics.json"):
 if "CHARACTER_EXTENSION" in p.read_text(encoding="utf-8"): errs.append("loca still has CHARACTER_EXTENSION: "+str(p))
# official fallback proof: GetPlayerRunePoolKey looks at CharacterRunePools when no external label
cat=(W/"repo"/"HextechRunes"/"src"/"Content"/"HextechCatalog.cs").read_text(encoding="utf-8")
if "GetPlayerRunePoolKey" not in cat or "CharacterRunePools" not in cat: errs.append("official GetPlayerRunePoolKey/CharacterRunePools missing")
# PCK has no CHARACTER_EXTENSION; pool/source needed
pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; pb=pck.read_bytes()
if b"CHARACTER_EXTENSION" in pb: errs.append("PCK still contains CHARACTER_EXTENSION")
# workbook
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); rec=wb["改动记录"]; spec=wb["填写规范（必做前置）"]
allrec="\n".join(str(rec.cell(r,c).value or '') for r in range(1,rec.max_row+1) for c in range(1,rec.max_column+1)); allspec="\n".join(str(spec.cell(r,c).value or '') for r in range(1,spec.max_row+1) for c in range(1,spec.max_column+1))
for tag in ["22:08","重修","角色","额外拓展包","CHARACTER_EXTENSION"]:
 if tag not in allrec: errs.append("record missing "+tag)
for tag in ["一百","CHARACTER_EXTENSION","额外拓展包"]:
 if tag not in allspec: errs.append("spec missing "+tag)
# artifacts
h=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll")
if h!="240b670be79aa4133a3642985929caf5c61b2631bab6b31e7a86564eb1af4d44": errs.append("DLL hash")
ph=sha(pck)
if ph!="977b41231119407303429ecd7d01c2937bc4dba5dbe8799cbedbd95184f016e3": errs.append("PCK hash")
if pck.stat().st_size!=7786108: errs.append("PCK size")
for mp in [SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest")]:
 m=json.loads(mp.read_text(encoding="utf-8-sig"))
 if m["variants"][0]["sha256"]!=h: errs.append("manifest sha != dll "+str(mp))
for pp in [SRC/".build"/"dist"/"HextechRunesrzdiy180.pck",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck")]:
 if pp.exists() and sha(pp)!=ph: errs.append("PCK sync "+str(pp))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
 if hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=h: errs.append("zip dll")
 if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("zip pck")
print("round109 character-category grouping gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"expchar",expchar,"batchchar",batchchar,"dll",h[:12],"pck",ph[:12],"zip",z.stat().st_size)
for e in errs[:40]: print("ERR",e)
sys.exit(1 if errs else 0)
