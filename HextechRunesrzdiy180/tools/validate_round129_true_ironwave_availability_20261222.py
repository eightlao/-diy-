#!/usr/bin/env python3
"""2026-12-22 13:30 round129: 真.铁斩波 071 动态出现条件（无可用打击/全部已附魔不出现）+ 081/082/083 跨角色兼容."""
import pathlib,hashlib,json,zipfile,sys,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
b=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_047_069.cs").read_text(encoding="utf-8")
i=b.index("public sealed partial class RzdiyHex071Rune"); j=b.index("public sealed partial class RzdiyHex072Rune",i); blk=b[i:j]
for n in ["IsRoleAllowed(Player player)","player.RunState.CurrentActIndex < 2 && HasEnchantableStrike(player)","internal static bool HasEnchantableStrike(Player player)","player.Deck.Cards.Any(card => CanEnchantStrike(card, canonical))","private static bool CanEnchantStrike(CardModel card, EnchantmentModel canonical)","card.Tags.Contains(CardTag.Strike) && card.Enchantment == null && canonical.CanEnchant(card)","if (!CanEnchantStrike(card, canonical))"]:
 if n not in blk: errs.append("071 missing: "+n)
if "if (!card.Tags.Contains(CardTag.Strike) || card.Enchantment != null || !canonical.CanEnchant(card))" in blk: errs.append("old inline predicate remains")
if blk.count("CanEnchantStrike(")<3: errs.append("CanEnchantStrike not reused")
c=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
need="if (runeType == typeof(RzdiyHex071Rune)) return false;"
if need not in c: errs.append("cross-character 071 exclusion missing")
if "PlayerRuneCharacterPool? requiredPool = HextechRunesrzdiy180.RzdiyBatchCatalog.GetCharacterPool(runeType);" not in c: errs.append("round136 CharacterPools classification fix missing")
seg=c[c.index("internal static bool IsOtherCharacterExclusiveType"):c.index("internal static List<Type> GetOtherCharacterExclusiveTypes")]
if "typeof(RzdiyHex071Rune)" not in seg: errs.append("071 exclusion wrong scope")
# all 11 071 descriptions unchanged
locdir=SRC/"assets/localization"
for d in (x for x in locdir.iterdir() if x.is_dir()):
 jj=json.loads((d/"relics.json").read_text(encoding="utf-8"))
 if jj.get("RZDIY_HEX071_RUNE.description")!="为你的所有[gold]打击[/gold]附魔：[gold]伶俐[/gold][blue]6[/blue]。": errs.append(d.name+" 071 text changed")
# workbook
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); s=wb["新增海克斯"]; rec=wb["改动记录"]; sp=wb["填写规范（必做前置）"]
if "round129" not in str(s.cell(103,10).value or ""): errs.append("J103 note missing")
allrec="\n".join(str(rec.cell(r,c).value or '') for r in range(1,rec.max_row+1) for c in range(1,rec.max_column+1)); allspec="\n".join(str(sp.cell(r,c).value or '') for r in range(1,sp.max_row+1) for c in range(1,sp.max_column+1))
for tag in ["round129","真.铁斩波","HasEnchantableStrike","081/082/083"]:
 if tag not in allrec: errs.append("record missing "+tag)
if "一百一十九" not in allspec: errs.append("spec 119 missing")
# artifacts
h=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"); pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if h!="15dd7015606419fb160a5f0112c14612b728b3f5809935630fe05fce861ea754": errs.append("DLL hash")
if (W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll").stat().st_size!=574976: errs.append("DLL size")
if ph!="3bea100c2af7d4a6b788a0b3bc0e2f832a183b6719e418ece4e8403257260173": errs.append("PCK hash")
if pck.stat().st_size!=7786012: errs.append("PCK size")
for mp in [SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest")]:
 if json.loads(mp.read_text(encoding="utf-8-sig"))["variants"][0]["sha256"]!=h: errs.append("manifest "+str(mp))
for pp in [SRC/".build"/"dist"/"HextechRunesrzdiy180.pck",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck")]:
 if pp.exists() and sha(pp)!=ph: errs.append("pck sync "+str(pp))
for dp in [pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll")]:
 if not dp.exists() or sha(dp)!=h: errs.append("dll sync "+str(dp))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
 if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("zip pck")
 if hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=h: errs.append("zip dll")
if z.stat().st_size!=6978682: errs.append("zip size")
if not (W/"out"/"round129_true_ironwave_availability_20261222.md").exists(): errs.append("audit missing")
print("round129 true ironwave availability gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",h[:12],"zip",z.stat().st_size)
for e2 in errs[:60]: print("ERR",e2)
sys.exit(1 if errs else 0)
