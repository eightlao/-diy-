#!/usr/bin/env python3
"""2026-12-21 18:00: round96 — rzdiy180 卡牌悬停预览修复.
恢复官方 HextechRunes 的 ExtraHoverTips + HoverTipFactory.FromCard 卡图预览；只允许卡图，不恢复旧文字类提示；
清理 20 个旧的全空覆盖（RelicModel 默认 Empty），并补齐审计中发现漏挂的卡牌引用. """
import pathlib,re,sys
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent
SRC=W/"repo"/"HextechRunesrzdiy180"/"src"
errs=[]
EXPECT={
 'ClearConscienceRune': (('Guilty',False),),
 'DeathReaperRune': (('DeathReaperCard',False),),
 'EternalFlameRune': (('Burn',False),),
 'NinjutsuTrainingRune': (('Shiv',False),),
 'RzdiyHex001Rune': (('RzdiyConsumeCard',False),),
 'RzdiyHex002Rune': (('Tank',False),('Colossus',False)),
 'RzdiyHex004Rune': (('EnergySurge',False),('Ignition',False)),
 'RzdiyHex005Rune': (('Largesse',True),),
 'RzdiyHex006Rune': (('LegionOfBone',False),('LegionOfBone',True),('GlimpseBeyond',True)),
 'RzdiyHex007Rune': (('Wound',False),),
 'RzdiyHex013Rune': (('Scrape',False),),
 'RzdiyHex014Rune': (('LeadingStrike',True),('SculptingStrike',True),('MeteorStrike',True)),
 'RzdiyHex015Rune': (('Stoke',False),),
 'RzdiyHex016Rune': (('CrashLanding',False),),
 'RzdiyHex018Rune': (('RzdiyNecronomicurseCard',False),),
 'RzdiyHex022Rune': (('Bully',False),),
 'RzdiyHex023Rune': (('RzdiyLessonLearnedCard',False),),
 'RzdiyHex028Rune': (('DeusExMachinaCard',False),('MiracleCard',False)),
 'RzdiyHex029Rune': (('BundleOfJoy',False),),
 'RzdiyHex033Rune': (('Clash',False),),
 'RzdiyHex035Rune': (('BiasedCognition',False),),
 'RzdiyHex037Rune': (('InfernalBlade',True),),
 'RzdiyHex038Rune': (('Distraction',True),),
 'RzdiyHex039Rune': (('WhiteNoise',True),),
 'RzdiyHex040Rune': (('InfernalBlade',True),('Distraction',True),('WhiteNoise',True)),
 'RzdiyHex049Rune': (('BallLightning',False),('ChargeBattery',False)),
 'RzdiyHex075Rune': (('Corruption',False),('WraithForm',False),('BiasedCognition',False)),
 'RzdiyHex084Rune': (('CrashLanding',False),('CollisionCourse',False),('Debris',False)),
 'RzdiyHex085Rune': (('RzdiyHex085Card',False),),
 'RzdiyHex090Rune': (('BootSequence',False),),
 'RzdiyHex102Rune': (('Slimed',False),),
 'RzdiyHex105Rune': (('Shiv',False),),
 'RzdiyHex106Rune': (('Shiv',False),),
 'RzdiyHex107Rune': (('Feed',False),),
 'RzdiyHex129Rune': (('RzdiyHex129Card',False),),
 'RzdiyHex132Rune': (('Soul',False),),
 'RzdiyHex135Rune': (('RzdiyHex135Card',False),),
 'RzdiyHex141Rune': (('Shiv',True),),
 'RzdiyHex142Rune': (('Shiv',False),),
 'RzdiyHex143Rune': (('KnifeTrap',False),('Shiv',False)),
 'ThrashUpgradeRune': (('Thrash',False),),
 'TrueNineDragonPowerRune': 'DRUGS',
}
parsed={}; empty=0; empty_bad=[]; noncards=[]
for p in SRC.rglob('*.cs'):
    t=p.read_text(encoding='utf-8-sig')
    cls_spans=[(m.start(),m.group(1)) for m in re.finditer(r'\bclass\s+(\w+)',t)]
    for m in re.finditer(r'ExtraHoverTips\s*=>\s*(.*?);',t,re.S):
        cls=next((n for pos,n in reversed(cls_spans) if pos<m.start()),'?')
        blk=m.group(1)
        if 'Array.Empty<IHoverTip>()' in blk:
            empty+=1
            if 'EnemyHexes' not in p.parts: empty_bad.append((cls,p.name))
            continue
        if cls in parsed: errs.append('duplicate ExtraHoverTips class '+cls)
        if 'HoverTipFactory.FromCard<' not in blk and 'Drugs.Select' not in blk: noncards.append((cls,p.name,blk[:120]))
        if 'Drugs.Select' in blk:
            if cls!='TrueNineDragonPowerRune': errs.append('unexpected Drugs.Select '+cls)
            parsed[cls]='DRUGS'
        else:
            pairs=[]
            for mm in re.finditer(r'HoverTipFactory\.FromCard<(\w+)>(\s*\(\s*upgrade\s*:\s*true\s*\))?',blk):
                pairs.append((mm.group(1), bool(mm.group(2))))
            parsed[cls]=tuple(pairs)
if empty!=17: errs.append('empty ExtraHoverTips expected 17 enemy filters, got %d'%empty)
if empty_bad: errs.append('player-side empty ExtraHoverTips stubs remain: '+str(empty_bad[:5]))
if noncards: errs.append('non-card ExtraHoverTips: '+str(noncards[:5]))
missing=sorted(set(EXPECT)-set(parsed)); extra=sorted(set(parsed)-set(EXPECT))
if missing: errs.append('missing card preview classes: '+','.join(missing))
if extra: errs.append('unexpected card preview classes: '+','.join(extra))
for cls,want in EXPECT.items():
    got=parsed.get(cls)
    if got!=want: errs.append('mismatch '+cls+': want='+str(want)+' got='+str(got))
# ensure other text-only extras are not revived
alltxt="\n".join(p.read_text(encoding='utf-8-sig') for p in SRC.rglob('*.cs'))
for bad in ['FromPower<','FromKeyword(','FromRelic(','FromEnchantment<','FromPotion<','HoverTipFactory.Static']:
    # allow nothing in ExtraHover blocks (already checked); ensure old ExtraHover block leftovers gone completely
    if bad in alltxt: errs.append('unexpected old text-extra API in source: '+bad)
# built artifact exists
dll=W/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"
if not dll.exists(): errs.append('built DLL missing '+str(dll))
elif dll.stat().st_size < 518000: errs.append('built DLL looks stale/small: %d'%dll.stat().st_size)
# docs updated
wf=W/"out"/"HextechRunesrzdiy30_制作流程与成本统筹_20261219.md"
if wf.exists() and 'round96' not in wf.read_text(encoding='utf-8'): errs.append('workflow missing round96 record yet')
# artifact consistency: compiled DLL → dist → variant manifest → content → reqdist → zip → mods
import hashlib,json,zipfile
def _sha(path): return hashlib.sha256(pathlib.Path(path).read_bytes()).hexdigest()
dist=W/"repo"/"HextechRunesrzdiy180"/".build"/"dist"
content=W/"repo"/"HextechRunesrzdiy180"/"workshop"/"content"
reqdist=pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档\HextechRunesrzdiy180_0.11.0")
mods=pathlib.Path(r"D:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\HextechRunesrzdiy180_0.11.0")
dist_dll=dist/"lib"/"0.115.0"/"HextechRunesrzdiy180.dll"
h=_sha(dll)
if h!='15dd7015606419fb160a5f0112c14612b728b3f5809935630fe05fce861ea754': errs.append('built DLL sha unexpected '+h)
for q in [dist_dll,content/"HextechRunesrzdiy180.dll",reqdist/"lib"/"0.115.0"/"HextechRunesrzdiy180.dll",mods/"lib"/"0.115.0"/"HextechRunesrzdiy180.dll"]:
    if not q.exists() or _sha(q)!=h: errs.append('DLL not synced: '+str(q))
man=json.loads((dist/"hextech-runes-rzdiy180-variants.manifest").read_text(encoding='utf-8-sig'))
if man['variants'][0]['sha256']!=h: errs.append('variant manifest hash not updated')
zipf=W/"out"/"HextechRunesrzdiy180_0.11.0.zip"
try:
    with zipfile.ZipFile(zipf) as z:
        if hashlib.sha256(z.read('lib/0.115.0/HextechRunesrzdiy180.dll')).hexdigest()!=h: errs.append('zip DLL not updated')
except Exception as ex: errs.append('zip check ex '+str(ex))
print('artifact_sha',h[:12],'zip_bytes',zipf.stat().st_size)

print('round96 card-preview hover gate:', 'PASS' if not errs else 'FAIL', 'errs=',len(errs), 'preview_classes=',len(parsed), 'empty_enemy=',empty)
for e in errs[:30]: print('ERR',e)
sys.exit(1 if errs else 0)
