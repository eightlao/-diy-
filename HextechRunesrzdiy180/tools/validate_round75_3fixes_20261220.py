#!/usr/bin/env python3
"""2026-12-20 22:00: 巨型产业混池(先古+普通) / 会员卡 AfterObtained 补房间节点 / 异蛇精华丢弃UI卡死修复."""
import pathlib,sys
ROOT=pathlib.Path(__file__).resolve().parent; SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"; errs=[]
# 063: mixed shop (1 ancient + normal 2 slots), not all ancient
b063=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_047_069.cs").read_text(encoding="utf-8")
for n in ["BuildMixedShopRelicEntries","i == 0 && ancient != null","RelicFactory.RollRarity(player.PlayerRng.Shops)","__instance.Model?.Rarity != RelicRarity.Ancient"]:
 if n not in b063: errs.append("063 mixed shop missing "+n)
if "BuildAncientRelicEntries" in b063: errs.append("063 still builds all-ancient entries")
if "PickDistinct(\n\t\t\tpool,\n\t\t\t3" in b063: errs.append("063 still picks 3 ancient")
# 115: current-map append on AfterObtained for any-time acquisition
b115=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_093_115.cs").read_text(encoding="utf-8")
for n in ["public override async Task AfterObtained()","TryAppendSpecialShopToCurrentMap","runState.Map = wrapper;","InvokeMapChanged(clearDrawings: false)","Quests.Any(static q => q is RzdiyHex115Rune)","SavedShopAct = actIndex","AfterObtained map append failed"]:
 if n not in b115: errs.append("115 afterobtained map fix missing "+n)
if "class MapRefreshAfterSelectionPatch" not in b115: errs.append("115 selection fallback patch missing")
if "runState.Map is RzdiyExtraShopActMap" not in b115: errs.append("115 duplicate-wrap guard missing")
# 026: prevent UI freeze from discard: intercept NPotionPopup button before DisableUntilPotionRemoved
b026=(SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_024_046.cs").read_text(encoding="utf-8")
for n in ["SneckoOilDiscardButtonPatch","NPotionPopup","OnDiscardButtonPressed","PopupHolderField","__instance.Remove()","OnPotionUseOrDiscardCanceled","AfterUsageCanceled"]:
 if n not in b026: errs.append("026 discard UI fix missing "+n)
if "SneckoOilCannotBeDiscardedPatch" not in b026: errs.append("026 global discard guard missing")
# basic text sanity unchanged (E-aligned 147)
try:
 import openpyxl
 w=openpyxl.load_workbook(ROOT.parent/"out"/"新增海克斯_文案优化_20261219.xlsx",data_only=True); s=w["新增海克斯"]
 e=str(s.cell(147,5).value or "").strip(); h=str(s.cell(147,8).value or "").strip()
 if e!=h or "里面只会售卖商店遗物" not in h: errs.append("147 text changed unexpectedly")
except Exception as ex: errs.append("workbook "+str(ex))
print("round75 3-fix gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:40]: print("ERR",e)
sys.exit(1 if errs else 0)
