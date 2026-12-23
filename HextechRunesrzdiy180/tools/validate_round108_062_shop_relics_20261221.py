#!/usr/bin/env python3
"""2026-12-21 round108: 宝藏发掘 Shop 稀有度遗物可达性检查 + 显式 Shop 并集与审计日志."""
import pathlib,re,json,hashlib,zipfile,sys,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
b47=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_047_069.cs").read_text(encoding="utf-8")
i=b47.index("private static List<RelicModel> BuildDigPool"); j=b47.index("public sealed partial class RzdiyHex063Rune",i); blk=b47[i:j]
for n in ["Rarity == RelicRarity.Shop","Concat(shopCandidates)","GroupBy(static relic => relic.Id)","Select(static group => group.First())","int shopCount = pool.Count(static relic => relic.Rarity == RelicRarity.Shop)","dig pool built: total={pool.Count} shop={shopCount}","dig pool contains 0 shop-rarity relics"]:
 if n not in blk: errs.append("BuildDigPool missing: "+n)
if "Rarity != RelicRarity.Shop" in blk: errs.append("BuildDigPool excludes Shop rarity")
if "Rarity != RelicRarity.None" not in blk: errs.append("BuildDigPool all-non-None filter lost")
# official decompiled evidence (may be absent outside dev workspace → skip only those facts)
final=W.parent/"final"/"核心"/"参考工程"/"当前API反编译参考_v0.115.0_ILSpy"/"MegaCrit"/"sts2"/"Core"
if final.exists():
 shop=[]
 for p in (final/"Models"/"Relics").glob("*.cs"):
  t=p.read_text(encoding="utf-8",errors="ignore")
  if "RelicRarity.Shop" in t: shop.append(re.search(r"public (?:sealed )?class (\w+)",t).group(1))
 if len(shop)!=31: errs.append(f"official shop relics count {len(shop)} != 31")
 pooltxt="\n".join(p.read_text(encoding="utf-8",errors="ignore") for p in (final/"Models"/"RelicPools").glob("*.cs"))
 miss=[x for x in shop if f"ModelDb.Relic<{x}>()" not in pooltxt]
 if miss: errs.append("shop relics not in any model pool: "+str(miss[:5]))
 rl=(final/"Helpers"/"RelicLists.cs").read_text(encoding="utf-8")
 b=rl.split("notAllowedInBlitz")[1].split("};")[0]; blitz=[x for x in shop if f"<{x}>" in b]
 if len(blitz)!=3: errs.append(f"expected 3 Shop in notAllowedInBlitz, got {len(blitz)}")
 late=rl.split("notAllowedLateInAct3")[1].split("};")[0]; l3=[x for x in shop if f"<{x}>" in late]
 if len(l3)!=1: errs.append(f"expected 1 Shop in notAllowedLateInAct3, got {len(l3)}")
# report + workbook
rp=W/"out"/"round108_shop_relic_dig_audit_20261221.md"
if not rp.exists(): errs.append("shop relic audit report missing")
elif "31" not in rp.read_text(encoding="utf-8"): errs.append("shop relic audit report lacks 31")
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); rec=wb["改动记录"]; spec=wb["填写规范（必做前置）"]
allrec="\n".join(str(rec.cell(r,c).value or '') for r in range(1,rec.max_row+1) for c in range(1,rec.max_column+1)); allspec="\n".join(str(spec.cell(r,c).value or '') for r in range(1,spec.max_row+1) for c in range(1,spec.max_column+1))
for tag in ["21:37","商店遗物","31","Shop"]:
 if tag not in allrec: errs.append("record missing "+tag)
for tag in ["九十九","Shop 并集","shop"]:
 if tag not in allspec: errs.append("spec missing "+tag)
# artifacts
h=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll")
if h!="15dd7015606419fb160a5f0112c14612b728b3f5809935630fe05fce861ea754": errs.append("DLL hash")
pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if ph!="3bea100c2af7d4a6b788a0b3bc0e2f832a183b6719e418ece4e8403257260173": errs.append("PCK hash")
if pck.stat().st_size!=7786012: errs.append("PCK size")
for mp in [SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest")]:
 m=json.loads(mp.read_text(encoding="utf-8-sig"))
 if m["variants"][0]["sha256"]!=h: errs.append("manifest sha != dll "+str(mp))
for pp in [SRC/".build"/"dist"/"HextechRunesrzdiy180.pck",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck")]:
 if pp.exists() and sha(pp)!=ph: errs.append("PCK sync "+str(pp))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
 if hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=h: errs.append("zip dll")
 if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("zip pck")
print("round108 062 shop relic gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",h[:12],"pck",ph[:12],"zip",z.stat().st_size)
for e in errs[:40]: print("ERR",e)
sys.exit(1 if errs else 0)
