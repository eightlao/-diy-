#!/usr/bin/env python3
"""2026-12-21 12:31: 会员卡(115)+极速追杀 进特殊商店死机回归门禁 (round85).
日志根因: NMerchantInventory.GetWrappedStockedSlotInRow 在 UpdateNavigation 访问 Entry==null 的空槽
 (特殊商店过滤清零卡牌/药水/删牌后，空容器子槽未被填充却仍可见) → NMerchantRoom._Ready NRE。
修复: 在 NMerchantInventory.UpdateNavigation 前缀(仅 IsSpecialShopActive)清理 Entry==null 槽节点并摘掉空 _cardRemovalNode。
"""
import pathlib,sys
ROOT=pathlib.Path(__file__).resolve().parent; SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"
DEC=ROOT.parent.parent/"final"/"核心"/"参考工程"/"当前API反编译参考_v0.115.0_ILSpy"/"MegaCrit"/"sts2"/"Core"
errs=[]
p=SRC/"src/Runes/RzdiyBatch/RzdiyHexBatch_093_115.cs"; s=p.read_text(encoding="utf-8")
for n in ["SpecialShopNavigationSanitizePatch","NMerchantInventory","\"UpdateNavigation\"","rune.rdiy-115.shop-navigation",
          "\"_characterCardContainer\"","\"_colorlessCardContainer\"","\"_relicContainer\"","\"_potionContainer\"","\"_blitzContainer\"",
          "slot.Entry == null","container.RemoveChild(child)","child.QueueFree()","\"_cardRemovalNode\"","removal.Entry == null",
          "removalField.SetValue(__instance, null)","Pruned {removed} empty shop slot(s)","Special shop navigation sanitize failed",
          "IsSpecialShopActive()"]:
    if n not in s: errs.append("093_115 sanitize missing: "+n)
if "using MegaCrit.Sts2.Core.Nodes.Screens.Shops;" not in s: errs.append("missing Shops using")
# base code shape assumption: UpdateNavigation exists virtual; GetWrappedStockedSlotInRow derefs Entry
nd=DEC/"Nodes"/"Screens"/"Shops"/"NMerchantInventory.cs"
if nd.exists():
    t=nd.read_text(encoding="utf-8",errors="ignore")
    for n in ["protected virtual void UpdateNavigation()","GetWrappedStockedSlotInRow(List<NMerchantSlot> row, int idx, int dir)","nMerchantSlot.Entry.IsStocked"]:
        if n not in t: errs.append("base NMerchantInventory shape changed: "+n)
# existing EnsureSpecialShopRelicSlots + filter still present (regressions)
for n in ["EnsureSpecialShopRelicSlots","FilterSpecialShopInventory","SpecialShopInventorySetupPatch"]:
    if n not in s: errs.append("115 prior shop fix missing "+n)
# compile freshness
dll=ROOT.parent/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"
if dll.exists() and dll.stat().st_mtime < p.stat().st_mtime: errs.append("DLL older than 115 shop fix source")
print("round85 membership/rapid-hunt shop freeze gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for e in errs[:30]: print("ERR",e)
sys.exit(1 if errs else 0)
