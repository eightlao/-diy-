#!/usr/bin/env python3
"""2026-12-21 13:30: round88 — 敌炸弹人无 slot 遭遇不召唤 GasBomb 修复 + 多炸弹防重叠 + 新数值文案."""
import json,pathlib,sys
ROOT=pathlib.Path(__file__).resolve().parent; SRC=ROOT.parent/"repo"/"HextechRunesrzdiy180"; errs=[]
e=(SRC/"src/EnemyHexes/ExternalEnemyHexes.cs").read_text(encoding="utf-8")
i=e.index("public sealed class BombardierEnemyPower"); j=e.index("public sealed class GoldRichesEnemyPower",i) if "public sealed class GoldRichesEnemyPower" in e[i:] else i+12000; b=e[i:j]
for n in ["AutoLayoutEnemiesMethod","PositionEnemies","SummonGasBombAsync","usedSlot ? slot : null","RepairSummonedGasBombLayout","combatState.Encounter?.Slots.Count"]:
    if n not in b: errs.append("Bombardier fallback missing "+n)
if "if (string.IsNullOrEmpty(slot)) return;" in b: errs.append("old silent-return-on-empty-slot bug remains")
for n in ["NCombatRoom.Instance","GetCreatureNode(bomb)","room.UpdateCreatureNavigation()","OrderBy(static node => node.GlobalPosition.X)","ReferenceEquals(node, bombNode)","halfSum + 18f","room.Size.X"]:
    if n not in b: errs.append("Bombardier multi-bomb layout missing "+n)
if "using MegaCrit.Sts2.Core.Nodes.Combat;" not in e or "using MegaCrit.Sts2.Core.Nodes.Rooms;" not in e or "using Godot;" not in e: errs.append("Bombardier layout usings missing")
if "HextechLog.Info(\"RzdiyBombardier\"" not in b or "HextechLog.Warn(\"RzdiyBombardier\"" not in b: errs.append("Bombardier logs missing")
# thresholds + text
cat=(SRC/"src/Content/ExpansionCatalog.cs").read_text(encoding="utf-8")
if "typeof(BombardierEnemyPower), HextechRarityTier.Gold, 50, 25, 15" not in cat: errs.append("Bombardier registry not 50/25/15")
old75="75%"
newb="敌人每损失[blue]50%[/blue]/[blue]25%[/blue]/[blue]15%[/blue]生命值，召唤[blue]1[/blue]个气态炸弹；场上最多同时存在[blue]1[/blue]个气态炸弹。"
for d in (SRC/"assets/localization").iterdir():
    if d.is_dir():
        r=json.loads((d/"relics.json").read_text(encoding="utf-8"))
        if r.get("bombardierRune.enemyDescription")!=newb: errs.append(d.name+" bombardier text not synced")
        if "75%[/blue]" in r.get("bombardierRune.enemyDescription",""): errs.append(d.name+" old 75% remains")
# lazy text untouched
if "幸运方块" not in (SRC/"assets/localization/zhs/relics.json").read_text(encoding="utf-8"): errs.append("lucky block loc missing")
dll=ROOT.parent/"build"/"pack_standalone_115"/"HextechRunesrzdiy180.dll"
if dll.exists() and dll.stat().st_mtime < (SRC/"src/EnemyHexes/ExternalEnemyHexes.cs").stat().st_mtime: errs.append("DLL older than Bombardier source")
print("round88 Bombardier summon/multi-bomb gate:", "PASS" if not errs else "FAIL", "errs=",len(errs))
for x in errs[:30]: print("ERR",x)
sys.exit(1 if errs else 0)
