#!/usr/bin/env python3
"""2026-12-21 17:08: round94 — rzdiy180 工坊封面中央海克斯图标 九龙之力 → 弑神者."""
import hashlib,pathlib,sys
from PIL import Image
ROOT=pathlib.Path(__file__).resolve().parent; W=ROOT.parent; REQ=pathlib.Path(r"C:\Users\何睿豪\Desktop\要求文档"); SRC=W/"repo"/"HextechRunesrzdiy180"; errs=[]
newsha="769a85e4341531de6eaaf12d90826f24a7a2498bca4bc08e68aa7b150e6ac6e5"; oldsha="5f169eb95b3ab54cde2331043f0aa7fcfdea85bd5f64c0b4fbf2f0934a323c90"
def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()
img=SRC/"workshop"/"image.png"
if sha(img)!=newsha: errs.append("workshop image hash != new godslayer cover")
with Image.open(img) as im:
    if im.size!=(512,512): errs.append("cover not 512x512: "+str(im.size))
    if im.mode!="RGB": errs.append("cover mode unexpected "+im.mode)
if img.stat().st_size!=154097: errs.append("cover size unexpected %d"%img.stat().st_size)
if img.stat().st_size>=1048576: errs.append("cover >=1MB")
# old cover backup
bak=W/"out"/"模组封面_旧_九龙之力_20261221.png"
if not bak.exists() or sha(bak)!=oldsha: errs.append("old cover backup missing/different")
# root copy + snapshot copy equal
for p in [REQ/"模组封面_弑神者_512x512.png",REQ/"源码改动"/"files"/"HextechRunesrzdiy180"/"workshop"/"image.png",W/"out"/"模组封面_弑神者_512x512.png"]:
    if not p.exists() or sha(p)!=newsha: errs.append("cover copy mismatch/missing "+str(p))
# generator now uses the pack's own 弑神者 icon, not old 九龙之力
s=(W/"make_workshop_cover.py").read_text(encoding="utf-8")
if 'icon=Image.open(root/"assets"/"images"/"relics"/"rzdiyHex093Rune.png").convert("RGBA")' not in s: errs.append("cover generator icon not switched to rzdiyHex093Rune")
if 'icon=Image.open(root/"assets"/"images"/"relics"/"trueNineDragonPowerRune.png")' in s: errs.append("cover generator still uses old icon")
if "弑神者" not in s: errs.append("cover generator comment missing 弑神者")
print("round94 cover弑神者 gate:", "PASS" if not errs else "FAIL", "errs=",len(errs), "newsha", sha(img)[:16])
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
