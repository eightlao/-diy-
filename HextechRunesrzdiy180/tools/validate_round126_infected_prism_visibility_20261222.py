#!/usr/bin/env python3
"""2026-12-22 11:50 round126: 感染棱柱触发加固 + 联机专属4枚取消UI隐藏（仍仅联机可选）+ 全180覆盖审计."""
import pathlib,hashlib,json,zipfile,sys,re,openpyxl
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
ip=(SRC/"src/Runes/InfectedPrismRune.cs").read_text(encoding="utf-8")
for n in ["caster.NetId == Owner.NetId","caster.Creature.Side != Owner.Creature?.Side","IsSkillForEffects(cardPlay.Card)","new BlockingPlayerChoiceContext()","cardPlay.Card);","HextechLog.Info(\"InfectedPrism\"","IsTeammateSkillPlay(CardPlay cardPlay)"]:
 if n not in ip: errs.append("infected hardening missing: "+n)
if "cardPlay.Player == Owner" in ip: errs.append("old player-reference condition remains")
me=(SRC/"src/ModEntry.cs").read_text(encoding="utf-8")
if "PackMultiplayerOnlyVisibility.Patch(harmony);" in me: errs.append("visibility patch still applied")
if "round126" not in me: errs.append("round126 ModEntry note missing")
# 4 MP-only effects present (including Infected)
for f,n in [("Runes/InfectedPrismRune.cs","AfterCardPlayed"),("Runes/HarmonicResonanceRune.cs","AfterCardChangedPiles"),("Runes/DivineResonanceRune.cs","AfterCurrentHpChanged"),("Runes/EternalEchoRune.cs","EchoAfterObtainAsync")]:
 if n not in (SRC/"src"/f).read_text(encoding="utf-8"): errs.append("MP effect missing "+f+" "+n)
# all 164 player classes exist + registered; 180 workbook entries
wb=openpyxl.load_workbook(W/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); s=wb["新增海克斯"]; rec=wb["改动记录"]; sp=wb["填写规范（必做前置）"]
wbc=set(); enemy=0; player=0
for r in range(2,s.max_row+1):
 if not s.cell(r,2).value: continue
 role=str(s.cell(r,3).value or ''); cls=str(s.cell(r,11).value or '').strip()
 if '敌方' in role: enemy+=1
 else: player+=1; wbc.add(cls)
alltext="\n".join(p.read_text(encoding='utf-8-sig') for p in (SRC/"src").rglob("*.cs"))
cat=(SRC/"src/Content/RzdiyBatchCatalog.cs").read_text(encoding="utf-8"); exp=(SRC/"src/Content/ExpansionCatalog.cs").read_text(encoding="utf-8")
reg=set(re.findall(r'typeof\((\w+Rune)\)',cat))|set(re.findall(r'typeof\((\w+Rune)\)',exp))
if (player,enemy,len(wbc),len(reg))!=(164,16,164,164): errs.append(f"coverage counts player={player} enemy={enemy} wbc={len(wbc)} reg={len(reg)}")
if wbc-reg: errs.append("workbook player classes not registered: "+str(sorted(wbc-reg)[:10]))
if reg-wbc: errs.append("registered classes not in workbook: "+str(sorted(reg-wbc)[:10]))
missing=[c for c in wbc if not re.search(r'class\s+'+re.escape(c)+r'\b',alltext)]
if missing: errs.append("missing source classes "+str(missing[:10]))
allrec="\n".join(str(rec.cell(r,c).value or '') for r in range(1,rec.max_row+1) for c in range(1,rec.max_column+1)); allspec="\n".join(str(sp.cell(r,c).value or '') for r in range(1,sp.max_row+1) for c in range(1,sp.max_column+1))
for tag in ["感染棱柱","全部","联机专属","round126"]:
 if tag not in allrec: errs.append("record missing "+tag)
if "一百一十六" not in allspec: errs.append("spec 116 missing")
if "round126" not in allspec: errs.append("old visibility rule not superseded in spec")
# artifacts
h=sha(W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"); pck=SRC/".build"/"dist"/"HextechRunesrzdiy180.pck"; ph=sha(pck)
if h!="240b670be79aa4133a3642985929caf5c61b2631bab6b31e7a86564eb1af4d44": errs.append("DLL hash")
if (W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll").stat().st_size!=577024: errs.append("DLL size")
if ph!="977b41231119407303429ecd7d01c2937bc4dba5dbe8799cbedbd95184f016e3": errs.append("PCK hash")
if pck.stat().st_size!=7786108: errs.append("PCK size")
for mp in [SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",SRC/".build"/"dist"/"hextech-runes-rzdiy180-variants.manifest",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\hextech-runes-rzdiy180-variants.manifest")]:
 if json.loads(mp.read_text(encoding="utf-8-sig"))["variants"][0]["sha256"]!=h: errs.append("manifest "+str(mp))
for pp in [SRC/".build"/"dist"/"HextechRunesrzdiy180.pck",pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll"),pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0\lib\0.115.0\HextechRunesrzdiy180.dll")]:
 if pp.exists() and pp.suffix==".pck" and sha(pp)!=ph: errs.append("pck sync "+str(pp))
 if pp.suffix==".dll" and sha(pp)!=h: errs.append("dll sync "+str(pp))
z=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
with zipfile.ZipFile(z) as zz:
 if hashlib.sha256(zz.read("HextechRunesrzdiy180.pck")).hexdigest()!=ph: errs.append("zip pck")
 if hashlib.sha256(zz.read("lib/0.115.0/HextechRunesrzdiy180.dll")).hexdigest()!=h: errs.append("zip dll")
if z.stat().st_size!=6979481: errs.append("zip size")
if not (W/"out"/"round126_infected_prism_audit_20261222.md").exists(): errs.append("audit missing")
r125=(W/"tools"/"validate_round125_curiosity_silver_revert_20261222.py").read_text(encoding="utf-8")
if "!=577024" not in r125: errs.append("round125 gate DLL size not synced to round126")
print("round126 infected-prism + visibility gate:", "PASS" if not errs else "FAIL", "errs=",len(errs),"dll",h[:12],"pck",ph[:12],"zip",z.stat().st_size)
for e2 in errs[:60]: print("ERR",e2)
sys.exit(1 if errs else 0)
