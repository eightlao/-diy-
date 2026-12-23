#!/usr/bin/env python3
"""2026-12-22 10:20 round119: 大奖 NRE 修复（瓶装风暴 AfterCardEnteredCombat 的 DeckVersion 判空）、弑神者全击杀挂起至 AfterCombatVictory、小屋子112 失物盒式奖励同步."""
import pathlib,hashlib,json,zipfile,sys,openpyxl,subprocess
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
# A. BottledStorm NRE (大奖 in the air): AfterCardEnteredCombat must null-check DeckVersion.
bs=(SRC/"src/Runes/BottledStormRune.cs").read_text(encoding="utf-8")
if "card.DeckVersion is { } deckVersion" not in bs: errs.append("BottledStorm DeckVersion null guard missing")
if "card.DeckVersion.Keywords.Contains" in bs: errs.append("BottledStorm unguarded DeckVersion dereference remains")
if "deckVersion.Keywords.Contains(CardKeyword.Innate)" not in bs: errs.append("BottledStorm innate restore logic lost")
ju=(W/"repo"/"HextechRunes"/"src"/"Runes"/"JackpotUpgradeRune.cs").read_text(encoding="utf-8")
if "AddGeneratedCardToCombat" not in ju or "CardCmd.Upgrade" not in ju: errs.append("official 升级大奖 generated-card flow changed")
cp=W.parent/"final"/"核心"/"参考工程"/"当前API反编译参考_v0.115.0_ILSpy"/"MegaCrit"/"sts2"/"Core"/"Commands"/"CardPileCmd.cs"
cpt=cp.read_text(encoding="utf-8")
if "await Hook.AfterCardEnteredCombat(card.CombatState, card);" not in cpt: errs.append("CardPileCmd AfterCardEnteredCombat evidence changed")
# B. 弑神者: all qualifying kills & Doom pending to AfterCombatVictory (no mid-combat AfterObtained).
src=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_070_092.cs").read_text(encoding="utf-8")
i=src.index("public sealed partial class RzdiyHex093Rune"); j=src.index("/// <summary>所有遗物每回合计数额外加二",i); b=src[i:j]
if "CombatManager.Instance.IsEnding" in b: errs.append("093 still IsEnding-only deferral")
if "GrantKillRewardsAsync(1, \"rzdiy-hex093-kill\")" in b: errs.append("093 still grants mid-combat before victim kill resolves")
if b.count("_pendingKillRewards++;")!=1: errs.append("093 expected single pending increment in AfterDamageGiven")
if "_pendingKillRewards += qualifying.Count;" not in b: errs.append("093 Doom pending count missing")
if "AfterCombatVictory(CombatRoom room)" not in b or "rzdiy-hex093-kill-deferred" not in b: errs.append("093 AfterCombatVictory drain missing")
if "AfterDamageGiven" not in b or "AfterDiedToDoom" not in b: errs.append("093 hooks missing")
if "GrantKillRewardsAsync" not in b.split("AfterCombatVictory(CombatRoom room)")[1]: errs.append("093 no grant in victory path")
# C. 小屋子 112: LostCoffer-style OfferCustom(CardReward 3, PotionReward); no old auto-card+Eternal.
s2=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_093_115.cs").read_text(encoding="utf-8")
i2=s2.index("public sealed partial class RzdiyHex112Rune"); j2=s2.index("/// <summary>在每回合开始时获得能量",i2); b2=s2[i2:j2]
for n in ["RewardsCmd.OfferCustom(Owner, rewards)","new CardReward(cardOptions, 3, Owner)","new PotionReward(potion.ToMutable(), Owner)","[Owner.Character.CardPool]","CardCreationSource.Other","CardRarityOddsType.RegularEncounter","CardCmd.Upgrade(chosen)","PickStableOutOfCombatPotion(Owner)"]:
 if n not in b2: errs.append("112 missing "+n)
for old in ["CardKeyword.Eternal","CardCmd.ApplyKeyword(result.cardAdded","BuildStableCombatGenerationPool","rdiy-112-card"]:
 if old in b2: errs.append("112 old direct-auto-card logic remains: "+old)
if "using MegaCrit.Sts2.Core.Rewards;" not in s2: errs.append("112 missing Rewards using")
# H / block / 11 locales
newH='拾起时，获得[blue]1[/blue]瓶药水，获得[blue]50[/blue]金币，最大生命值提高[blue]5[/blue]点，获得[blue]1[/blue]次卡牌奖励，随机升级[blue]1[/blue]张牌。'
oldH='拾起时，随机获得[blue]1[/blue]瓶药水与[blue]50[/blue]金币，最大生命值提高[blue]5[/blue]点；随机获得一张牌，并随机升级一张牌。'
for loc in (SRC/"assets/localization").iterdir():
 if not loc.is_dir(): continue
 jj=json.loads((loc/"relics.json").read_text(encoding="utf-8"))
 if jj.get("RZDIY_HEX112_RUNE.description")!=newH: errs.append(loc.name+" 112 description not synced")
 if oldH in (loc/"relics.json").read_text(encoding="utf-8"): errs.append(loc.name+" old 112 description remains")
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); s=wb["新增海克斯"]; ids=wb["图标与描述"]; rec=wb["改动记录"]; spec=wb["填写规范（必做前置）"]
if str(s.cell(144,8).value)!=newH: errs.append("H row144 not synced")
if "获得一张牌" not in str(s.cell(144,5).value) or "失物盒" not in str(s.cell(144,5).value): errs.append("E row144 changed unexpectedly")
found=False
for k in range(1,ids.max_row+1):
 t=str(ids.cell(k,2).value or '')
 if t.startswith('143. 小屋子 '):
  found=True
  if newH not in t or oldH in t: errs.append("block146 not synced")
if not found: errs.append("block146 missing")
allrec="\n".join(str(rec.cell(r,c).value or '') for r in range(1,rec.max_row+1) for c in range(1,rec.max_column+1)); allspec="\n".join(str(spec.cell(r,c).value or '') for r in range(1,spec.max_row+1) for c in range(1,spec.max_column+1))
for tag in ["小屋子","DeckVersion","AfterCombatVictory"]:
 if tag not in allrec: errs.append("record missing "+tag)
if "一百零九" not in allspec: errs.append("spec 109 missing")
# artifacts
h=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"); pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if h!="240b670be79aa4133a3642985929caf5c61b2631bab6b31e7a86564eb1af4d44": errs.append("DLL hash")
if ph!="977b41231119407303429ecd7d01c2937bc4dba5dbe8799cbedbd95184f016e3": errs.append("PCK hash")
if pck.stat().st_size!=7786108: errs.append("PCK size")
for mp in [SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest")]:
 if json.loads(mp.read_text(encoding="utf-8-sig"))["variants"][0]["sha256"]!=h: errs.append("manifest "+str(mp))
for pp in [SRC/".build"/"dist"/"HextechRunesrzdiy180.pck",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\HextechRunesrzdiy180.pck")]:
 if pp.exists() and sha(pp)!=ph: errs.append("pck sync "+str(pp))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
 if hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=h: errs.append("zip dll")
 if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("zip pck")
if z.stat().st_size!=6979481: errs.append("zip size")
print("round119 大奖/弑神者/小屋子 gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",h[:12],"pck",ph[:12],"zip",z.stat().st_size)
for e in errs[:50]: print("ERR",e)
sys.exit(1 if errs else 0)
