#!/usr/bin/env python3
"""角色专属海克斯 CharacterPool 归类门禁（2026-12-19）。
RzdiyBatchCatalog 必须把工作簿 C 列能单值归类的 47 条角色专属注册到 PlayerRuneCharacterPool（含 021 寰宇之王→Regent，18:35 起 022 欺凌→Ironclad / 029 新生之喜→Regent），
不能只给 rarity；通用/多角色/联机通用等保持 null。
"""
import re, pathlib, sys
ROOT = pathlib.Path(__file__).resolve().parent
SRC = ROOT.parent / "repo" / "HextechRunesrzdiy180"
CS = SRC / "src" / "Content" / "RzdiyBatchCatalog.cs"
s = CS.read_text(encoding="utf-8")
errs = []
if "CharacterPools.TryGetValue(rune" not in s or "characterPool: characterPool" not in s:
    errs.append("RegisterAll is not passing characterPool")
body = s.split("CharacterPools =",1)[1].split("};",1)[0]
pairs = re.findall(r"\[typeof\((\w+)\)\]\s*=\s*PlayerRuneCharacterPool\.(\w+),", body)
print("CharacterPools classified:", len(pairs))
for p in sorted(set(x[1] for x in pairs)):
    print(" ", p, sum(1 for _,q in pairs if q==p))
if len(pairs) != 47: errs.append(f"expected 47 classified, got {len(pairs)}")
for need,pool in [("RzdiyHex022Rune","Ironclad"),("RzdiyHex029Rune","Regent")]:
    if (need,pool) not in pairs: errs.append(f"missing class mapping {need}->{pool}")
class_set={x[0] for x in pairs}
for bad in ["RzdiyHex023Rune","RzdiyHex032Rune","RzdiyHex040Rune","RzdiyHex047Rune","RzdiyHex068Rune","RzdiyHex071Rune","RzdiyHex075Rune","RzdiyHex127Rune","RzdiyHex133Rune"]:
    if bad in class_set: errs.append(f"ambiguous/general type wrongly classified: {bad}")
print("character pool gate:", "PASS" if not errs else "FAIL")
for e in errs: print("ERR", e)
sys.exit(1 if errs else 0)
